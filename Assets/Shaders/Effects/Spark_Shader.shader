Shader "Custom/Spark_Shader"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.8, 0.2, 1)
        [HideInInspector] _Count ("Count", Float) = 0
        [HideInInspector] _Progress ("Progress", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Count;
                float _Progress;
            CBUFFER_END

            float4 _Sparks[16]; // Offset from the centre, 1 while alive, radius

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1; // Units from the centre, before rotation
            };

            Varyings Vertex(Attributes input)
            {
                float2 size = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));

                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.local = (input.uv - 0.5) * size;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                for (int i = 0; i < (int)_Count; i++)
                {
                    if (_Sparks[i].z < 0.5) continue;

                    float2 away = abs(input.local - _Sparks[i].xy);
                    if (max(away.x, away.y) < _Sparks[i].w) return lerp(half4(1, 1, 1, 1), _Color, saturate(_Progress * 4));
                }

                discard;
                return 0;
            }

            ENDHLSL
        }
    }
}
