Shader "Custom/Smoke_Shader"
{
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "../Include/Light_Include.hlsl"

            #define PIXELS_PER_UNIT 36

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 puff : TEXCOORD0; // Pixels from its middle, its size, and how much of its time is over
                float2 seed : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
                float4 puff : TEXCOORD1;
                float seed : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS.xy;
                output.puff = input.puff;
                output.seed = input.seed.x;
                return output;
            }

            float GetRandom(float2 cell) { return frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453); }

            float GetNoise(float2 place)
            {
                float2 cell = floor(place);
                float2 share = place - cell;
                share = share * share * (3 - 2 * share);
                float bottom = lerp(GetRandom(cell), GetRandom(cell + float2(1, 0)), share.x);
                float top = lerp(GetRandom(cell + float2(0, 1)), GetRandom(cell + 1), share.x);
                return lerp(bottom, top, share.y);
            }

            // From 0 to 1, in a pattern of 4 by 4 pixels
            float GetDither(float2 pixel)
            {
                static const float pattern[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                int2 cell = (int2)pixel & 3;
                return pattern[cell.y * 4 + cell.x] / 16;
            }

            // Grows quickly, then thins out in dots
            half4 Fragment(Varyings input) : SV_Target
            {
                float2 pixel = floor(input.positionWS * PIXELS_PER_UNIT);
                float2 away = input.puff.xy + (pixel + 0.5 - input.positionWS * PIXELS_PER_UNIT); // The same all over one pixel
                float passed = input.puff.w;
                float size = input.puff.z * (0.5 + 0.9 * min(1, passed * 3));
                float thick = (1 - length(away) / size) * 1.6 + (GetNoise((pixel + input.seed * 9) / 5) - 0.5) * 0.9 - passed * 1.25;
                clip(thick - GetDither(pixel) * 0.55 - 0.01);

                float3 color = thick > 0.8 ? float3(0.37, 0.345, 0.37) : thick > 0.4 ? float3(0.26, 0.24, 0.27) : float3(0.17, 0.16, 0.196);
                return half4(ApplyLight(SRGBToLinear(color), input.positionWS, 0.85, 1.8, false), 1);
            }
            ENDHLSL
        }
    }
}
