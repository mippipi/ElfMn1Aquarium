Shader "Aquarium/Plant"
{
    Properties
    {
        _SwayAmp ("Sway Amplitude", Float) = 0.02
        _SwayFreq ("Sway Frequency", Float) = 1.2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        Pass
        {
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
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float4 color      : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float _SwayAmp;
                float _SwayFreq;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 pos = IN.positionOS.xyz;
                // uv.y is 0 at the root and 1 at the tip.
                float bend = IN.uv.y * IN.uv.y;
                float3 originWS = TransformObjectToWorld(float3(0, 0, 0));
                float phase = originWS.x * 41.0 + originWS.z * 59.0;
                pos.x += sin(_Time.y * _SwayFreq + phase + IN.uv.y * 2.0) * _SwayAmp * bend;
                pos.z += cos(_Time.y * _SwayFreq * 0.8 + phase) * _SwayAmp * 0.6 * bend;
                OUT.positionCS = TransformObjectToHClip(pos);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = GetMainLight();
                float3 n = normalize(IN.normalWS);
                float ndotl = abs(dot(n, mainLight.direction)) * 0.5 + 0.5;
                float3 lit = IN.color.rgb * (mainLight.color.rgb * ndotl + 0.2);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
