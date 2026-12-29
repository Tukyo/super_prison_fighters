Shader "Custom/Impact_Shader"
{
    Properties
    {
        [HideInInspector] _Count ("Count", Float) = 0
        [HideInInspector] _Heat ("Heat", Float) = 0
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
                float _Count;
                float _Heat;
            CBUFFER_END

            float4 _Pieces[32]; // Offset from the middle, 1 while alive, radius
            float4 _PieceColors[32];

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
                    if (_Pieces[i].z < 0.5) continue;

                    float2 away = abs(input.local - _Pieces[i].xy);
                    if (max(away.x, away.y) < _Pieces[i].w) return half4(lerp(_PieceColors[i].rgb, 1, _Heat), 1);
                }

                discard;
                return 0;
            }

            ENDHLSL
        }
    }
}
