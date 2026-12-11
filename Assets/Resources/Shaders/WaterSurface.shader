Shader "Aquarium/WaterSurface"
{
    Properties
    {
        _Color ("Color", Color) = (0.35, 0.65, 0.85, 0.35)
        _WaveAmp ("Wave Amplitude", Float) = 0.004
        _WaveFreq ("Wave Frequency", Float) = 60.0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _WaveAmp;
                float _WaveFreq;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 pos = IN.positionOS.xyz;
                float3 posWS = TransformObjectToWorld(pos);
                pos.y += sin(posWS.x * _WaveFreq + _Time.y * 2.0) * _WaveAmp
                       + cos(posWS.z * _WaveFreq * 0.8 + _Time.y * 1.6) * _WaveAmp;
                OUT.positionCS = TransformObjectToHClip(pos);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float sparkle = 0.5 + 0.5 * sin(IN.uv.x * 80.0 + _Time.y * 3.0)
                                      * sin(IN.uv.y * 70.0 - _Time.y * 2.4);
                float3 col = _Color.rgb + sparkle * 0.25;
                return half4(col, _Color.a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
