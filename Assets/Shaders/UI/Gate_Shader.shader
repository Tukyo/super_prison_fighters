Shader "Custom/Gate_Shader"
{
    // The gate that closes in front of the arena between rounds, and the board that hangs on it. Drawn first in Tools/Art/Rounds/gate.py
    Properties
    {
        [HideInInspector] [NoScaleOffset] _Chalk ("Chalk", 2D) = "black" {}
        [HideInInspector] _Open ("Open", Float) = 1
        [HideInInspector] _Drop ("Drop", Float) = -500
        [HideInInspector] _Swing ("Swing", Float) = 0
        [HideInInspector] _Lamp ("Lamp", Float) = 0
        [HideInInspector] _Eraser ("Eraser", Vector) = (0, 0, 0, 0)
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

            // Everything in pixels from the top left of the screen
            #define SCREEN float2(960, 540)
            #define MIDDLE 480
            #define BOARD float4(246, 112, 468, 300) // Its top left, then its size
            #define FRAME 13
            #define CHAIN_FROM_SIDE 34

            CBUFFER_START(UnityPerMaterial)
                float4 _Chalk_TexelSize;
                float _Open; // 0 closed, 1 out of sight
                float _Drop; // Pixels the board is lower than where it hangs
                float _Swing; // Degrees
                float _Lamp; // 0 off, 1 on
                float4 _Eraser; // Its middle on the screen, how far it is turned (radians), and how far it is rolled over: 0 lies in the tray, 1 has its felt against the board
            CBUFFER_END

            TEXTURE2D(_Chalk); // What's written on it. Alpha is how much of it covers the slate

            static const float3 Iron[5] = { float3(15, 18, 24), float3(29, 34, 43), float3(49, 56, 69), float3(76, 85, 100), float3(116, 127, 144) };
            static const float3 Steel[5] = { float3(27, 29, 36), float3(51, 55, 66), float3(82, 88, 102), float3(124, 132, 148), float3(180, 188, 200) };
            static const float3 Rust = float3(143, 74, 40);

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.place = float2(input.positionOS.x, -input.positionOS.y) * 36 + SCREEN * 0.5;
                return output;
            }

            float Hash(float2 cell)
            {
                uint2 whole = (uint2)(int2)cell;
                uint mixed = whole.x * 1597334677u ^ whole.y * 3812015801u;
                mixed = (mixed ^ (mixed >> 15)) * 2246822519u;
                return (mixed >> 8 & 0xFFFF) / 65535.0;
            }

            float Noise(float2 place)
            {
                float2 cell = floor(place);
                float2 share = place - cell;
                share = share * share * (3 - 2 * share);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), share.x), lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), share.x), share.y);
            }

            bool IsRusty(float2 pixel, float amount) { return Noise(pixel / 11 + 40) * 0.7 + Noise(pixel / 4 + 9) * 0.3 > amount && Hash(pixel) > 0.4; }

            // A round bar, lit from the front left
            float3 GetBar(float share, bool isSteel)
            {
                int shade = share > 0.9 ? 0 : share > 0.68 || share < 0.07 ? 1 : share > 0.2 && share < 0.34 ? 4 : share < 0.46 ? 3 : 2;
                return isSteel ? Steel[shade] : Iron[shade];
            }

            bool FindBolt(float2 away, out float3 color)
            {
                color = Steel[3];
                if (any(away < -2) || any(away > 2)) return false;
                if (away.x > 1 || away.y > 1) color = Iron[0];
                else if (away.x < 0 && away.y < 0) color = Steel[4];
                else if (away.x >= 0 && away.y >= 0) color = Steel[2];
                return true;
            }

            // How far a pixel is from the nearest upright bar's middle. The bars are 40 apart, starting 34 from the seam
            float GetFromBar(float fromSeam) { return fromSeam < 14 ? 100 : fromSeam - 34 - round((fromSeam - 34) / 40) * 40; }

            // One closed gate. Each half slides away as a whole
            bool FindGate(float2 pixel, out float3 color)
            {
                color = 0;
                float shift = floor(_Open * 500);
                bool isLeft = pixel.x < MIDDLE;
                pixel.x += isLeft ? shift : -shift;
                if (isLeft != pixel.x < MIDDLE) return false;

                float fromSeam = isLeft ? MIDDLE - 1 - pixel.x : pixel.x - MIDDLE;
                float fromBar = GetFromBar(fromSeam);
                bool isFound = false;

                if (abs(fromBar) <= 5.5)
                {
                    color = GetBar(((isLeft ? -fromBar : fromBar) + 6) / 12, false);
                    isFound = true;
                }

                float4 tops = float4(0, 150, 376, 520);
                float4 heights = float4(20, 14, 14, 20);
                for (int i = 0; i < 4; i++)
                {
                    float down = pixel.y - tops[i];
                    if (down < 0 || down >= heights[i]) continue;

                    color = down < 2 ? Steel[4] : down < 4 ? Steel[3] : down >= heights[i] - 1 ? Steel[0] : down >= heights[i] - 3 ? Steel[1] : Steel[2];
                    isFound = true;
                }

                if (fromSeam < 22) // Where the halves meet
                {
                    color = fromSeam < 1 ? Iron[0] : GetBar((isLeft ? 21 - fromSeam : fromSeam) / 21, true);
                    isFound = true;
                }

                if (!isFound) return false;
                if (IsRusty(pixel, 0.62)) color = color * 0.35 + Rust * 0.55;

                float3 bolt;
                float fromMiddle = fromSeam < 22 ? fromSeam - 11 : fromBar;
                if (FindBolt(float2(fromMiddle, pixel.y - 157), bolt) || FindBolt(float2(fromMiddle, pixel.y - 383), bolt)) color = bolt;
                return true;
            }

            // Links seen from the front and from the side, in turn
            bool FindLink(float2 away, out float3 color)
            {
                color = 0;
                float row = away.y - floor(away.y / 24) * 24;
                float across = away.x;
                if (row < 16)
                {
                    float side = abs(across);
                    bool isEdge = side >= 3 || row < 3 || row > 12;
                    bool isCorner = side > 4 && (row < 2 || row > 13) || side > 3 && (row < 1 || row > 14);
                    if (side <= 5 && isEdge && !isCorner)
                    {
                        color = across <= -4 || row < 1 ? Steel[4] : across >= 3 || row > 13 ? Steel[1] : Steel[3];
                        return true;
                    }
                }

                bool isBetween = row >= 12 || row < 4;
                if (abs(across) > 1 || !isBetween) return false;

                color = across < 0 ? Steel[3] : across < 1 ? Steel[2] : Steel[0];
                return true;
            }

            // In the tray its side shows, wood with felt under it. In a hand it rolls over until only its wooden back shows
            bool FindEraser(float2 pixel, out float3 color)
            {
                float2 turn;
                sincos(_Eraser.z, turn.x, turn.y);
                float2 away = pixel + 0.5 - _Eraser.xy;
                float2 roll;
                sincos(_Eraser.w * HALF_PI, roll.x, roll.y);
                float back = round(30 * roll.x);
                float side = round(14 * roll.y);
                float2 at = floor(float2(away.x * turn.y + away.y * turn.x, away.y * turn.y - away.x * turn.x) + float2(38, (back + side) * 0.5)); // From its top left corner
                color = 0;
                if (any(at < 0) || at.x >= 76 || at.y >= back + side) return false;

                if (at.y < back)
                {
                    bool isDark = at.y >= back - 1 || at.x >= 75;
                    bool isGroove = at.x >= 10 && at.x < 66 && abs(at.y - floor(back * 0.5)) < 1; // Where fingers hold it
                    color = at.y < 1 || at.x < 1 ? float3(205, 150, 98) : isDark ? float3(96, 60, 34) : isGroove ? float3(122, 78, 45) : float3(160, 106, 62);
                    return true;
                }

                at.y = (at.y - back) * 14 / side;
                if (at.y >= 9) color = at.y >= 13 ? float3(52, 52, 58) : float3(74, 74, 80);
                else color = at.y < 1 || at.x < 1 ? float3(185, 129, 80) : at.y >= 8 || at.x >= 75 ? float3(96, 60, 34) : float3(138, 90, 52);
                return true;
            }

            // The board and its chains, where they hang when nothing moves
            bool FindBoard(float2 pixel, out float3 color)
            {
                color = 0;
                float2 at = pixel - BOARD.xy;
                float2 fromEdge = min(at, BOARD.zw - 1 - at);
                float edge = min(fromEdge.x, fromEdge.y);

                float fromChain = fromEdge.x - CHAIN_FROM_SIDE;
                if (at.y < 0) return FindLink(float2(at.x < BOARD.z * 0.5 ? fromChain : -fromChain, pixel.y - 2), color);

                // The tray sticks out at the bottom
                bool isTray = fromEdge.x >= 24 && at.y >= BOARD.w - 7 && at.y < BOARD.w + 3;
                if (edge < 0 && !isTray) return false;
                if (edge >= 0 && fromEdge.x + fromEdge.y < 3) return false;

                bool isLitSide = at.y == edge || at.x == edge;
                if (edge < FRAME)
                {
                    color = Steel[2];
                    if (edge < 2) color = isLitSide ? Steel[4] : Steel[0];
                    else if (edge >= FRAME - 3) color = isLitSide ? Steel[0] : Steel[3];
                    if (IsRusty(pixel + 200, 0.6)) color = color * 0.35 + Rust * 0.55;
                }
                else
                {
                    float wiped = Noise(float2(pixel.x / 62, pixel.y / 7)) * 0.65 + Noise(float2(pixel.x / 24, pixel.y / 3) + 70) * 0.35;
                    float haze = round(saturate((wiped - 0.48) * 1.6) * 5) / 10;
                    color = float3(37, 46, 45) * (0.88 + 0.24 * Hash(pixel)) + haze * float3(62, 66, 64);
                    if (edge < FRAME + 5 && isLitSide) color *= 0.6;

                    float2 cell = float2(at.x - FRAME, BOARD.w - FRAME - 1 - at.y);
                    float4 chalk = LOAD_TEXTURE2D(_Chalk, (int2)cell);
                    color = lerp(color, LinearToSRGB(chalk.rgb) * 255, chalk.a);
                }

                if (isTray) color = at.y < BOARD.w - 3 ? Steel[3] : at.y < BOARD.w + 2 ? Steel[1] : Steel[0];
                float stick = at.y - (BOARD.w - 10);
                if (stick >= 0 && stick < 3)
                {
                    float3 chalkStick = at.x >= 252 && at.x < 267 ? float3(236, 238, 234) : at.x >= 273 && at.x < 282 ? float3(240, 164, 110) : at.x >= 100 && at.x < 112 ? float3(150, 200, 230) : 0;
                    if (chalkStick.r > 0) color = chalkStick * (stick < 2 ? 1 : 0.7);
                }

                float3 eraser;
                if (FindEraser(pixel, eraser)) color = eraser;
                else if (_Eraser.w > 0 && FindEraser(pixel - float2(3, 5) * _Eraser.w, eraser)) color *= 0.55;

                float3 bolt;
                float2 fromCorner = float2(fromEdge.x, min(at.y, BOARD.w - 1 - at.y)) - 7;
                if (FindBolt(fromCorner, bolt) || FindBolt(float2(fromChain, at.y - 6), bolt)) color = bolt;
                return true;
            }

            float2 GetHanging(float2 pixel)
            {
                float2 pivot = float2(MIDDLE, -60);
                float2 turn;
                sincos(radians(_Swing), turn.x, turn.y);
                float2 away = pixel - pivot;
                float2 hanging = pivot + float2(turn.y * away.x + turn.x * away.y, turn.y * away.y - turn.x * away.x);
                return floor(hanging + float2(0.5, 0.5 - _Drop));
            }

            bool IsUnderBoard(float2 pixel)
            {
                float2 at = GetHanging(pixel - float2(9, 12)) - BOARD.xy;
                return all(at >= 0) && all(at < BOARD.zw);
            }

            bool FindLamp(float2 pixel, out float3 color, out bool isBulb)
            {
                isBulb = false;
                color = 0;
                float2 at = float2(pixel.x - MIDDLE + 0.5, pixel.y - min(0, _Drop * 0.2) - 26);
                if (abs(at.x) < 2 && at.y < 0)
                {
                    color = Iron[2];
                    return true;
                }

                if (at.y < 0 || at.y >= 9) return false;
                float width = min(23, 8 + at.y * 3);
                if (at.y >= 6)
                {
                    isBulb = true;
                    color = lerp(float3(70, 74, 84), float3(255, 240, 205), _Lamp);
                    return abs(at.x) < 21;
                }

                color = at.y < 2 ? Steel[3] : Steel[2];
                return abs(at.x) < width;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 pixel = floor(input.place);
                float closed = 1 - saturate(_Open);

                float down = max(0, pixel.y - 24);
                float cone = saturate(1 - abs(pixel.x - MIDDLE) / (70 + down * 0.95)) * saturate(1 - down / 560) * (pixel.y > 24) * _Lamp;
                float checker = fmod(pixel.x + pixel.y, 2) * 0.5;
                float light = floor((0.42 + sqrt(cone)) * 14 + checker) / 14;
                float3 tint = lerp(float3(0.8, 0.88, 1.1), float3(1.05, 0.98, 0.86), saturate(cone * 1.6));

                float3 color;
                bool isBulb;
                if (FindLamp(pixel, color, isBulb)) return half4(SRGBToLinear(saturate(color / 255 * (isBulb ? 1 : light * 1.1))), 1);

                bool isFound = FindBoard(GetHanging(pixel), color);
                if (!isFound)
                {
                    isFound = FindGate(pixel, color);
                    if (isFound && IsUnderBoard(pixel)) color *= 0.4;
                }

                if (isFound) return half4(SRGBToLinear(min(1, color / 255 * light * tint)), 1);

                // The arena behind it, in the dark, with the shadow of the bars
                float3 other;
                float dark = 0.86 * closed;
                if (FindGate(pixel - float2(5, 6), other) || IsUnderBoard(pixel)) dark = 1 - (1 - dark) * 0.35;
                return half4(0, 0, 0, dark);
            }
            ENDHLSL
        }
    }
}
