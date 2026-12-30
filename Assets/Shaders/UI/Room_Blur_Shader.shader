Shader "Custom/Room_Blur_Shader"
{
    Properties
    {
        [HideInInspector] [NoScaleOffset] _Picture ("Picture", 2D) = "black" {}
        [HideInInspector] _Amount ("Amount", Float) = 0
        _Size ("Size In Pixels", Float) = 2.6
        _Dim ("Brightness", Range(0, 1)) = 0.72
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
                float4 _Picture_TexelSize;
                float _Amount;
                float _Size;
                float _Dim;
            CBUFFER_END

            TEXTURE2D(_Picture); // One texel for each game pixel

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            // Still in whole game pixels, so it fits the rest
            half4 Fragment(Varyings input) : SV_Target
            {
                const int reach = 6;

                int2 last = (int2)_Picture_TexelSize.zw - 1;
                int2 pixel = (int2)floor(input.uv * _Picture_TexelSize.zw);
                float width = max(0.01, _Size * _Amount);
                float3 sum = 0;
                float weights = 0;
                for (int y = -reach; y <= reach; y++)
                {
                    for (int x = -reach; x <= reach; x++)
                    {
                        float weight = exp(-(x * x + y * y) / (2 * width * width));
                        sum += LOAD_TEXTURE2D(_Picture, clamp(pixel + int2(x, y), 0, last)).rgb * weight;
                        weights += weight;
                    }
                }

                return half4(sum / weights * lerp(1, _Dim, _Amount), 1);
            }
            ENDHLSL
        }
    }
}
