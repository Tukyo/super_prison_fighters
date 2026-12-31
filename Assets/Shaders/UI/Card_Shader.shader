Shader "Custom/Card_Shader"
{
    // An upgrade card: a page of a notebook with tape around it. Its drawing comes from CardData, first drawn in Tools/Art/Cards
    Properties
    {
        [HideInInspector] [NoScaleOffset] _Drawing ("Drawing", 2D) = "black" {}
        [HideInInspector] _Turn ("Turn", Vector) = (0, 0, 0, 1)
        [HideInInspector] _Lift ("Lift", Float) = 0
        [HideInInspector] _Middle ("Middle", Vector) = (0, 0, 0, 0)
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            #define SIZE float2(140, 188) // Pixels, the same as CardView.Size
            #define EYE 520.0 // Pixels from the eye to the board, for how strong the perspective is

            CBUFFER_START(UnityPerMaterial)
                float4 _Drawing_TexelSize;
                float4 _Turn; // Tilted sideways and up, rolled (all in radians), and how much bigger
                float4 _Middle; // From the middle of the screen, in pixels
                float _Lift; // Pixels it is off the board
            CBUFFER_END

            TEXTURE2D(_Drawing);

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 place : TEXCOORD0; // Pixels from its middle, up is positive
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.place = input.positionOS.xy * 36;
                return output;
            }

            // Goes back from a pixel on the screen to one on the card
            bool FindCard(float2 pixel, out float4 color)
            {
                float2 roll, side, up;
                sincos(-_Turn.z, roll.x, roll.y);
                sincos(_Turn.x, side.x, side.y);
                sincos(_Turn.y, up.x, up.y);

                float2 at = pixel / _Turn.w;
                at = float2(at.x * roll.y - at.y * roll.x, at.x * roll.x + at.y * roll.y);

                float2 depth = float2(-side.x * up.y, up.x) / EYE;
                float4 back = float4(side.y - at.x * depth.x, -at.x * depth.y, side.x * up.x - at.y * depth.x, up.y - at.y * depth.y);
                float2 place = float2(at.x * back.w - back.y * at.y, back.x * at.y - at.x * back.z) / (back.x * back.w - back.y * back.z);

                int2 cell = (int2)floor(place + SIZE * 0.5);
                color = 0;
                if (any(cell < 0) || any(cell >= (int2)SIZE)) return false;

                color = LOAD_TEXTURE2D(_Drawing, cell);
                bool isThere = color.a > 0.45;
                bool isFoil = isThere && color.a < 0.95; // How dark it is there is in its alpha
                if (isFoil) color.rgb = -float3(cell, (color.a * 255 - 128) / 100);
                return isThere;
            }

            // A crumpled wrapper: every fold catches another color, by how the card is turned. The same as foil() in handmade.py
            #define FOLD 9.0 // Pixels

            float3 Hash(float2 cell)
            {
                float3 p = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.xxy + p.yzz) * p.zyx);
            }

            // The middle of the fold it's in, and its luck
            float3 FindFold(float2 place)
            {
                float2 cell = floor(place / FOLD);
                float nearest = 1e6;
                float3 fold = 0;
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float3 random = Hash(cell + float2(x, y));
                        float2 middle = (cell + float2(x, y) + random.xy) * FOLD;
                        float2 away = place - middle;
                        float distance = dot(away, away);
                        if (distance >= nearest) continue;

                        nearest = distance;
                        fold = float3(middle, random.z);
                    }
                }

                return fold;
            }

            float3 Foil(float2 place)
            {
                static const float3 hues[7] = { float3(1, 0.561, 0.659), float3(1, 0.753, 0.478), float3(0.965, 0.933, 0.557), float3(0.596, 0.918, 0.627), float3(0.561, 0.863, 0.949), float3(0.639, 0.682, 1), float3(0.878, 0.627, 1) };

                float3 fold = FindFold(place);
                float2 turn = _Turn.xy * 3;
                float along = (place.x * 0.35 + fold.x * 0.65) * 0.0085 - place.y * 0.0062 + turn.x * 0.9 + turn.y * 0.6 + (fold.z - 0.5) * 0.1;
                float3 hue = hues[(int)(frac(along) * 7)];
                float shine = frac(fold.z * 2.7 + turn.x * 1.3 + turn.y * 0.9);

                float3 color = hue * 0.62 + float3(0.075, 0.082, 0.098);
                if (shine > 0.24) color = hue * 0.85 + float3(0.087, 0.089, 0.093);
                if (shine > 0.62) color = hue * 0.55 + float3(0.393, 0.402, 0.42);
                if (shine > 0.9) color = 1;
                bool isEdge = any(FindFold(place - float2(1, 0)).xy != fold.xy) || any(FindFold(place + float2(0, 1)).xy != fold.xy);
                if (isEdge && shine > 0.45) color = color * 0.45 + 0.55;
                return SRGBToLinear(saturate(color));
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 pixel = floor(input.place) + 0.5;
                float4 color;
                if (!FindCard(pixel, color))
                {
                    float2 away = float2(-4 - _Lift * 0.7, 5 + _Lift);
                    return half4(0, 0, 0, FindCard(pixel + away, color) ? 0.5 : 0);
                }

                if (color.b < 0) color.rgb = Foil(-color.rg) * -color.b * -color.b; // The dark parts are in sRGB

                // The lamp over the board, as in Gate_Shader but softer, or the writing gets hard to read
                float2 onScreen = floor(_Middle.xy + input.place);
                float down = max(0, 246 - onScreen.y);
                float cone = saturate(1 - abs(onScreen.x) / (70 + down * 0.95)) * saturate(1 - down / 560);
                float light = 0.86 + 0.2 * sqrt(cone);
                return half4(min(1, color.rgb * light * light), 1);
            }
            ENDHLSL
        }
    }
}
