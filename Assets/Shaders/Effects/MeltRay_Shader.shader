Shader "Custom/MeltRay_Shader"
{
    Properties
    {
        [HideInInspector] _Place ("Place", Vector) = (0, 0, 15, 100)
        [HideInInspector] _Times ("Times", Vector) = (0, 1, 1, 1)
        _Core ("Core", Color) = (1, 0.97, 0.88, 1)
        _Edge ("Edge", Color) = (1, 0.52, 0.14, 1)
        _Warning ("Warning", Color) = (1, 0.27, 0.12, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define PIXELS_PER_UNIT 36
            #define SPARKS 14

            CBUFFER_START(UnityPerMaterial)
                float4 _Place; // Middle, floor, radius, top, in pixels
                float4 _Times; // Its age, then how long it warns, burns and fades
                float4 _Core;
                float4 _Edge;
                float4 _Warning;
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

            float GetNoise(float2 cell) { return frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453); }

            // Red lines close in, and the floor between them blinks faster and faster
            half4 ShowWarning(float2 away)
            {
                float share = _Times.x / _Times.y;
                bool isLit = frac(_Times.x * (3 + 7 * share)) < 0.55;
                float width = round(_Place.z * (1.7 - 0.7 * min(1, share * 1.4)));
                float side = abs(away.x);

                if (away.y < 1 && away.y >= -1 && side <= width) return half4(_Warning.rgb, isLit ? 0.95 : 0.4);
                if (side == width && fmod(away.y + floor(_Times.x * 90), 6) < 3) return half4(_Warning.rgb, isLit ? 0.85 : 0.4);
                return half4(_Edge.rgb, away.x == 0 ? 0.6 * share : 0);
            }

            bool IsSpark(float2 away, float time)
            {
                for (int i = 0; i < SPARKS; i++)
                {
                    float born = GetNoise(float2(i, _Place.x)) * _Times.z * 0.8;
                    float age = time - born;
                    if (age < 0 || age > 0.6) continue;

                    float2 speed = float2((GetNoise(float2(i, 5)) - 0.5) * 130, 50 + 90 * GetNoise(float2(i, 9)));
                    float2 place = float2((GetNoise(float2(i, 2)) - 0.5) * 2 * _Place.z, 2) + speed * age - float2(0, 130 * age * age);
                    if (all(floor(place) == away)) return true;
                }

                return false;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 pixel = floor(input.positionWS * PIXELS_PER_UNIT);
                float2 away = pixel - _Place.xy;
                float height = _Place.w - _Place.y;
                clip(height - away.y - 1);

                float time = _Times.x - _Times.y;
                if (time < 0) return ShowWarning(away);

                clip(away.y);
                if (IsSpark(away, time)) return half4(1, 0.75, 0.3, 1);

                float strength = saturate((_Times.z + _Times.w - time) / _Times.w) * saturate(time / 0.04);
                float fade = saturate((height - away.y) / 38);
                float side = abs(away.x);
                float edge = saturate((_Place.z + 4 - side) / 5) * fade * strength;
                float core = saturate((_Place.z - 2 - side) / 4) * fade * strength * (0.92 + 0.08 * sin(time * 90));
                float alpha = 1 - (1 - edge * 0.85) * (1 - core);
                return half4(lerp(_Edge.rgb, _Core.rgb, core / max(alpha, 0.001)), alpha);
            }
            ENDHLSL
        }
    }
}
