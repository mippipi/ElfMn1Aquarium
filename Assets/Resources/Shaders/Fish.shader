Shader "Aquarium/Fish"
{
    Properties
    {
        _WiggleAmp ("Wiggle Amplitude", Float) = 0.15
        _WiggleFreq ("Wiggle Frequency", Float) = 10.0
        _BodyLength ("Body Length", Float) = 0.03
        _Emission ("Emission Strength", Float) = 0.25
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float4 color      : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float _WiggleAmp;
                float _WiggleFreq;
                float _BodyLength;
                float _Emission;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 pos = IN.positionOS.xyz;

                // Per-instance phase from the object's world position so that
                // each fish wiggles out of sync with the others.
                float3 originWS = TransformObjectToWorld(float3(0, 0, 0));
                float phase = originWS.x * 37.0 + originWS.y * 53.0 + originWS.z * 71.0;

                // Fish forward is +Z, tail is at -Z. Wiggle grows toward the tail.
                float tailFactor = saturate(0.5 - pos.z / max(_BodyLength, 0.0001));
                float sway = sin(_Time.y * _WiggleFreq + phase - pos.z / max(_BodyLength, 0.0001) * 4.0);
                pos.x += sway * _WiggleAmp * _BodyLength * tailFactor * tailFactor;

                OUT.positionCS = TransformObjectToHClip(pos);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = GetMainLight();
                float3 n = normalize(IN.normalWS);
                // abs(): fins are single-sided planes drawn double-sided (Cull Off),
                // so back faces must not go black.
                float ndotl = abs(dot(n, mainLight.direction)) * 0.5 + 0.5;
                float3 lit = IN.color.rgb * (mainLight.color.rgb * ndotl + _Emission);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
