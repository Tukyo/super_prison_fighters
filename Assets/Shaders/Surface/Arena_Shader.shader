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
            #include "../Include/Light_Include.hlsl"
            #include "../Include/Sky_Include.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Size; // Pixels, then frames and frames per second
                float4 _Borders; // Left, right, bottom, top
                float4 _Light; // How much lamp light gets there, and how much of all other light
                float4 _Motion; // Pixels it sways
                float _IsSolid;
            CBUFFER_END

            TEXTURE2D(_Pixels); // Alpha is 0 for nothing, a half for glass, 1 for a color

            // Set by BloodManager and BloodStains
            float4 _BloodDark;
            float4 _BloodBright;
            float _BloodThin;
            float4 _StainArea; // The bottom left pixel, then the size; nothing outside of play
            TEXTURE2D(_Stains);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 place : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
                float4 place : TEXCOORD1; // Pixel within the piece, then its size
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz).xy;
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

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 size = input.place.zw;
                float2 pixel = floor(input.place.xy) + 0.5;
                if (any(_Motion.xy != 0)) pixel = Sway(pixel, size, floor(unity_ObjectToWorld._m03 * 3));
                clip(pixel);
                clip(size - pixel - 0.001);

                float2 drawn = float2(Repeat(pixel.x, size.x, _Size.x, _Borders.x, _Borders.y), Repeat(pixel.y, size.y, _Size.y, _Borders.z, _Borders.w));
                float frame = _Size.z > 1 ? floor(fmod(_Time.y * _Size.w, _Size.z)) : 0;
                float4 color = LOAD_TEXTURE2D(_Pixels, int2(drawn.x, drawn.y + frame * _Size.y));
                clip(color.a - 0.1);
                if (color.a < 0.9) return half4(SRGBToLinear(GetSky(input.positionWS)), 1);

                float2 cell = floor(input.positionWS * 36) - _StainArea.xy;
                bool isInArea = all(cell >= 0) && all(cell < _StainArea.zw);
                float amount = _IsSolid > 0.5 && isInArea ? LOAD_TEXTURE2D(_Stains, (int2)cell).r : 0;
                if (amount > 0)
                {
                    float3 blood = lerp(_BloodDark.rgb, _BloodBright.rgb, SkyNoise(cell));
                    color.rgb = lerp(color.rgb, blood, lerp(_BloodThin, 1, amount));
                }

                return half4(ApplyLight(color.rgb, input.positionWS, _Light.x, _Light.y, _IsSolid < 0.5), 1);
            }
            ENDHLSL
        }
    }
}
