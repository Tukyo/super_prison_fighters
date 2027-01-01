Shader "Custom/Explosion_Shader"
{
    Properties
    {
        [Toggle] _IsSmoke ("Is Smoke", Float) = 0
        [HideInInspector] _Reached ("Reached", 2D) = "black" {}
        [HideInInspector] _Place ("Place", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Fire ("Fire", Vector) = (40, 26, 2.4, 100)
        [HideInInspector] _SmokeTime ("Smoke Time", Float) = 1.85
        [HideInInspector] _Age ("Age", Float) = 0
        [HideInInspector] _Seed ("Seed", Float) = 0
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "../Include/Light_Include.hlsl"
            #include "../Include/Burn_Include.hlsl"

            #define PIXELS_PER_UNIT 36

            TEXTURE2D(_Reached); // Pixels the blast has to travel to get to each pixel

            CBUFFER_START(UnityPerMaterial)
                float _IsSmoke;
                float4 _Place; // The pixel it went off in, then how far floors and walls push it away
                float4 _Fire; // Size, how fast it rises and cools, and how many pixels the texture goes to each side
                float _SmokeTime;
                float _Age;
                float _Seed;
                float4 _SmokeColors[3]; // From thin to thick
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS.xy;
                return output;
            }

            float GetRandom(float2 cell, float number) { return frac(sin(dot(cell, float2(12.9898, 78.233)) + number * 37.719) * 43758.5453); }

            float GetNoise(float2 place, float number)
            {
                float2 cell = floor(place);
                float2 share = place - cell;
                share = share * share * (3 - 2 * share);
                float bottom = lerp(GetRandom(cell, number), GetRandom(cell + float2(1, 0), number), share.x);
                float top = lerp(GetRandom(cell + float2(0, 1), number), GetRandom(cell + 1, number), share.x);
                return lerp(bottom, top, share.y);
            }

            float GetBillows(float2 place) { return GetNoise(place, 3) * 0.6 + GetNoise(place * 2.1, 4) * 0.28 + GetNoise(place * 4.3, 5) * 0.12; }

            // Hard steps, like everything drawn in pixels
            float StepHeat(float heat)
            {
                if (heat < 0.3) return 0.38;
                if (heat < 0.48) return 0.58;
                if (heat < 0.68) return 0.74;
                return heat < 0.86 ? 0.88 : 1;
            }

            // From 0 to 1, in a pattern of 4 by 4 pixels
            float GetDither(float2 pixel)
            {
                static const float pattern[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                int2 cell = (int2)pixel & 3;
                return pattern[cell.y * 4 + cell.x] / 16;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 pixel = floor(input.positionWS * PIXELS_PER_UNIT);
                float2 away = pixel - _Place.xy;
                int2 cell = (int2)(away + _Fire.w);
                int width = (int)_Fire.w * 2 + 1;
                clip(any(cell < 0) || any(cell >= width) ? -1 : 1);
                float travelled = LOAD_TEXTURE2D(_Reached, cell).r;
                clip(5000 - travelled);

                float size = _Fire.x * (1 - exp(-_Age * 17)) + _Fire.x * 0.175 * min(_Age, 1.4) + 0.01;
                float rise = _Fire.y * _Age;
                float2 middle = _Place.zw + float2(0, rise + size * 0.22);
                float2 around = away - middle;
                float scale = _Fire.x * 0.325; // Bigger ones have bigger billows
                float billows = GetBillows(float2(away.x, away.y - rise * 1.6) / scale + 50 + _Seed + _Age) - 0.5;

                float detour = max(0, travelled - length(away) * 1.09); // Less gets around corners
                float density = 1 - (length(float2(around.x / 1.08, around.y)) + detour) / size + billows * 1.25;
                float heat = density * 1.15 + 0.62 - _Age * _Fire.z + billows * 0.6;
                if (heat > 0.12)
                {
                    clip(0.5 - _IsSmoke);
                    return half4(SRGBToLinear(GetHeatColor(StepHeat(heat))), 1);
                }

                float smoke = saturate(density * 1.5 + 0.2) * saturate(1.25 * (1 - _Age / _SmokeTime));
                clip(_IsSmoke - 0.5);
                clip(smoke - GetDither(pixel) * 0.9 - 0.05);

                float thick = smoke * 1.5 + (density > 0.3 ? 0.2 : 0);
                float3 color = _SmokeColors[thick < 0.5 ? 0 : thick < 0.85 ? 1 : 2].rgb;
                return half4(ApplyLight(SRGBToLinear(color), input.positionWS, 0.85, 1.8, false), 1);
            }
            ENDHLSL
        }
    }
}
