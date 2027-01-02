Shader "Custom/Arena_Shader"
{
    Properties
    {
        [HideInInspector] [NoScaleOffset] _Pixels ("Pixels", 2D) = "black" {}
        [HideInInspector] _Size ("Size", Vector) = (1, 1, 1, 0)
        [HideInInspector] _Borders ("Borders", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Light ("Light", Vector) = (1, 1, 0, 0)
        [HideInInspector] _Motion ("Motion", Vector) = (0, 0, 0, 0)
        [HideInInspector] _IsSolid ("Is Solid", Float) = 0
        [HideInInspector] _Gold ("Gold", Float) = 0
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
            #include "../Include/Light_Include.hlsl"
            #include "../Include/Sky_Include.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Size; // Pixels, then frames and frames per second
                float4 _Borders; // Left, right, bottom, top
                float4 _Light; // How much lamp light gets there, and how much of all other light
                float4 _Motion; // Pixels it sways
                float _IsSolid;
                float _Gold; // How many of its pixels are
            CBUFFER_END

            TEXTURE2D(_Pixels); // Alpha is 0 for nothing, a quarter for shade, a half for glass, three quarters for gold, 1 for a color

            #include "../Include/Blood_Include.hlsl"

            // Set by BloodStains
            float4 _StainArea; // The bottom left pixel, then the size; nothing outside of play
            TEXTURE2D(_Stains);

            #include "../Include/Burn_Include.hlsl"
            #include "../Include/Gold_Include.hlsl"

            // Set by TitleCollapse
            float _FallTime; // Seconds since the title started to break
            float4 _BrokenArea; // The bottom left pixel
            TEXTURE2D(_BrokenLook); // What each pixel's piece is made of inside, and how bright it is there

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 place : TEXCOORD0;
                float4 fall : TEXCOORD1; // Pixels per second it flies off with, when, and 1 if it falls as a broken piece, 2 as it is
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
                float4 place : TEXCOORD1; // Pixel within the piece, then its size
                float2 moved : TEXCOORD2; // Units it fell from its place, so its blood comes along
                nointerpolation float isBroken : TEXCOORD3;
            };

            // In whole pixels. It cracks apart a moment before it goes
            float2 GetFall(float4 fall)
            {
                const float crackTime = 0.12; // Matches TitleCollapse
                const float gravity = 1620;

                float time = _FallTime - fall.z;
                if (fall.w < 0.5 || time <= -crackTime) return 0;
                if (time <= 0) return sign(fall.xy);
                return round(fall.xy * time - float2(0, 0.5 * gravity * time * time));
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.moved = GetFall(input.fall) / 36;
                output.isBroken = input.fall.w > 0.5 && input.fall.w < 1.5 && _FallTime > input.fall.z;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz) + float3(output.moved, 0);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS.xy;
                output.place = input.place;
                return output;
            }

            // Where a pixel of a stretched piece is in its drawing: the borders stay, the middle repeats
            float Repeat(float pixel, float size, float drawn, float first, float last)
            {
                if (pixel < first) return pixel;
                if (pixel >= size - last) return drawn - (size - pixel);

                float middle = max(1, drawn - first - last);
                return first + fmod(pixel - first, middle);
            }

            float2 Sway(float2 pixel, float2 size, float seed)
            {
                float swing = sin(_Time.y * 1.9 + seed);
                if (_Motion.y == 0)
                {
                    float down = saturate(1 - pixel.y / size.y);
                    pixel.x -= _Motion.x * swing * pow(down, 1.3);
                    return pixel;
                }

                float across = pixel.x / size.x * 2 - 1;
                float slack = saturate(1 - across * across);
                pixel.x -= round(_Motion.x * swing * slack);
                pixel.y += round(_Motion.y * swing * slack);
                return pixel;
            }

            // Fresh stone inside, lit from above, the same way the rubble is drawn
            float3 ShowBroken(float3 color, float2 place)
            {
                float4 look = LOAD_TEXTURE2D(_BrokenLook, (int2)(place - _BrokenArea.xy));
                float3 drawn = LinearToSRGB(color);
                if (any(look.rgb > 0)) drawn = lerp(drawn, look.rgb, 0.65);
                return SRGBToLinear(min(drawn * look.a * 2.5, 0.92));
            }

            bool IsGold(float alpha) { return alpha > 0.6 && alpha < 0.9; }

            float GetSparkle(int2 pixel)
            {
                if (any(pixel < 0) || any(pixel >= _Size.xy) || !IsGold(LOAD_TEXTURE2D(_Pixels, pixel).a)) return 0;
                return GetGoldSparkle(pixel, _Gold);
            }

            // A small star on top of it, which reaches past its edge. The same as on weapons
            float GetGoldStar(int2 pixel)
            {
                float star = GetSparkle(pixel);
                for (int i = 0; i < 4; i++)
                {
                    int2 way = int2(i < 2 ? i * 2 - 1 : 0, i < 2 ? 0 : i * 2 - 5);
                    star = max(star, GetSparkle(pixel + way) * 1.5 - 0.6);
                    star = max(star, GetSparkle(pixel + way * 2) * 2.5 - 2);
                }

                return saturate(star);
            }

            // A band of light that runs through the whole room, over everything gold on its way
            float GetSweep(float2 place)
            {
                const float every = 2.4; // Seconds
                const float apart = 75; // Pixels from one to the next
                float away = frac(_Time.y / every - (place.x * 0.6 + place.y) / apart) * apart;
                return saturate(1.3 - abs(away - 8) * 0.42) * 0.9;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 size = input.place.zw;
                float2 pixel = floor(input.place.xy) + 0.5;
                float goldStar = _Gold > 0 ? GetGoldStar((int2)floor(pixel)) : 0;
                if (goldStar > 0 && (any(pixel < 0) || any(pixel > size))) return half4(1, 0.93, 0.62, goldStar);

                if (any(_Motion.xy != 0)) pixel = Sway(pixel, size, floor(unity_ObjectToWorld._m03 * 3));
                clip(pixel);
                clip(size - pixel - 0.001);

                float2 drawn = float2(Repeat(pixel.x, size.x, _Size.x, _Borders.x, _Borders.y), Repeat(pixel.y, size.y, _Size.y, _Borders.z, _Borders.w));
                float frame = _Size.z > 1 ? floor(fmod(_Time.y * _Size.w, _Size.z)) : 0;
                float4 color = LOAD_TEXTURE2D(_Pixels, int2(drawn.x, drawn.y + frame * _Size.y));
                if (color.a < 0.1 && goldStar > 0) return half4(1, 0.93, 0.62, goldStar);
                clip(color.a - 0.1);
                if (color.a < 0.4) return half4(0, 0, 0, LinearToSRGB(color.rgb).r);
                if (color.a < 0.6) return half4(SRGBToLinear(GetSky(input.positionWS)), 1);

                float2 place = floor((input.positionWS - input.moved) * 36);
                if (input.isBroken > 0.5) color.rgb = ShowBroken(color.rgb, place);

                if (IsGold(color.a)) color.rgb = SRGBToLinear(lerp(LinearToSRGB(color.rgb), float3(1, 0.97, 0.78), GetSweep(place)));

                float2 cell = place - _StainArea.xy;
                bool isInArea = all(cell >= 0) && all(cell < _StainArea.zw);
                int bloodKind;
                float amount = ReadStain(_IsSolid > 0.5 && isInArea ? LOAD_TEXTURE2D(_Stains, (int2)cell).r : 0, bloodKind);
                if (amount > 0)
                {
                    float3 blood = GetBloodColor(SkyNoise(cell), bloodKind);
                    color.rgb = lerp(color.rgb, blood, lerp(_BloodThin, 1, amount));
                }

                float2 burn = _IsSolid > 0.5 ? GetBurn(input.positionWS) : 0;
                color.rgb *= pow(1 - 0.88 * burn.g, 2.2);

                float2 reach = input.isBroken > 0.5 ? float2(0.85, 1.8) : _Light.xy; // Like loose matter
                float3 lit = ApplyLight(color.rgb, input.positionWS, reach.x, reach.y, _IsSolid < 0.5);
                lit = lerp(lit, 1, goldStar);
                return half4(lerp(lit, SRGBToLinear(GetHeatColor(burn.r)), saturate(burn.r * 1.5) * 0.8), 1);
            }
            ENDHLSL
        }
    }
}
