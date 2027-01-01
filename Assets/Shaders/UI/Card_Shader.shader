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
            #include "../Include/Foil_Include.hlsl"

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

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 pixel = floor(input.place) + 0.5;
                float4 color;
                if (!FindCard(pixel, color))
                {
                    float2 away = float2(-4 - _Lift * 0.7, 5 + _Lift);
                    return half4(0, 0, 0, FindCard(pixel + away, color) ? 0.5 : 0);
                }

                if (color.b < 0) color.rgb = SRGBToLinear(GetFoil(-color.rg, _Turn.xy * 3)) * -color.b * -color.b; // The dark parts are in sRGB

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
