Shader "Custom/PixelBody_Shader"
{
    Properties
    {
        [HideInInspector] _Facing ("Facing", Float) = 1
        [HideInInspector] _Origin ("Origin", Vector) = (0, 0, 0, 0)
        [HideInInspector] _EmberShade ("Ember Shade", Float) = 0
        [HideInInspector] _HeadInFront ("Head In Front", Float) = 0
        [HideInInspector] [NoScaleOffset] _Canvases ("Canvases", 2DArray) = "" {}
        [HideInInspector] [NoScaleOffset] _GhostCanvases ("Ghost Canvases", 2DArray) = "" {}
        [HideInInspector] _Ghost ("Ghost", Float) = 0
        [HideInInspector] [NoScaleOffset] _StainCanvases ("Stain Canvases", 2DArray) = "" {}
        [HideInInspector] [NoScaleOffset] _Palette ("Palette", 2D) = "white" {}
        [HideInInspector] _Line ("Line", Float) = 0
        [HideInInspector] _Glint ("Glint", Float) = 0
        [HideInInspector] _Gleam ("Gleam", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Blade ("Blade", Vector) = (0, 0, 0, 0)
        [HideInInspector] _LineColor ("Line Color", Color) = (1, 0.89, 0.59, 1)
        [HideInInspector] _Arrival ("Arrival", Float) = 1
        [HideInInspector] _Flash ("Flash", Float) = 0
        [HideInInspector] _Fade ("Fade", Float) = 0
        [HideInInspector] _ArrivalColor ("Arrival Color", Color) = (1, 1, 1, 1)
        _BackShade ("Back Side Shade", Range(0, 1)) = 0.73
        _LampReach ("Lamp Reach", Float) = 0.85
        _Ambient ("Ambient", Float) = 2
        _Tint ("Tint", Range(0, 1)) = 1
        [Toggle] _IsShadowed ("Players Throw Shadows On It", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

            HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "../Include/Light_Include.hlsl"

            // These match PixelBody and BodySegment
            #define PIXELS_PER_UNIT 36
            #define CANVAS_SIZE int2(34, 58)
            #define CANVAS_CENTER float2(13, 25.5) // The body's centre on the canvas
            #define FEET_TO_CENTER 22.5
            #define SEGMENT_COUNT 16
            #define HEAD 4
            #define WEAPON 3
            #define FIRST_BACK_LEG 10

            CBUFFER_START(UnityPerMaterial)
                float4 _Origin; // Where a severed piece's middle was on its body
                float _Facing;
                float _HeadInFront;
                float _BackShade;
                float _EmberShade;
                float _LampReach;
                float _Ambient;
                float _Tint;
                float _IsShadowed;
                float _Ghost; // How much you see of what he took off in the menu, 0 for nothing
                float _Line; // Around something you can pick up
                float _Glint;
                float4 _LineColor;
                float4 _Gleam; // How far down the blade, how many pixels to each side, how bright, and how far its star sticks out
                float4 _ArrivalColor;
                float _Arrival; // How much of him has appeared, from his feet up
                float _Flash;
                float _Fade; // How much is left of an afterimage, 0 for the real one
                float4 _Blade; // Its first row on the canvas, the one after its last, and its middle column
            CBUFFER_END

            float _Order[SEGMENT_COUNT]; // Segments, closest to you first; below 0 for none

            float _Glows[SEGMENT_COUNT]; // 1 for what is lit up in the menu

            float4 _Poses[SEGMENT_COUNT]; // Cosine and sine of the turn, then an offset
            TEXTURE2D(_Palette);
            float4 _Smoke; // Where a cigarette smokes, then 1 if there is one
            TEXTURE2D_ARRAY(_Canvases); // The shade showing at each pixel
            TEXTURE2D_ARRAY(_GhostCanvases); // The same with everything on
            TEXTURE2D_ARRAY(_StainCanvases); // How full of blood each pixel is

            // Set by BloodManager
            float4 _BloodDark;
            float4 _BloodBright;
            float _BloodThin;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 pixel : TEXCOORD0; // Game pixels from the body's centre
                float2 positionWS : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float2 center = unity_ObjectToWorld._m03_m13 * PIXELS_PER_UNIT;
                float2 snapped = float2(round(center.x), round(center.y - FEET_TO_CENTER) + FEET_TO_CENTER); // Keeps his pixels on the screen's

                Varyings output;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS.xy;

                // A severed piece can lie at any angle, so this turns back to how it stood
                float2 away = positionWS.xy * PIXELS_PER_UNIT - snapped;
                float2 right = normalize(unity_ObjectToWorld._m00_m10);
                output.pixel = float2(dot(away, right), dot(away, float2(-right.y, right.x))) + _Origin.xy;
                return output;
            }

            int2 GetCell(float2 pixel, int segment)
            {
                float4 pose = _Poses[segment];
                float2 drawn = float2(pose.x * pixel.x + pose.y * pixel.y, pose.x * pixel.y - pose.y * pixel.x) + pose.zw;
                return (int2)floor(drawn + CANVAS_CENTER);
            }

            int ReadSegment(float2 pixel, int segment, bool isGhost)
            {
                int2 cell = GetCell(pixel, segment);
                if (any(cell < 0) || any(cell >= CANVAS_SIZE)) return 0;

                if (isGhost) return (int)round(LOAD_TEXTURE2D_ARRAY(_GhostCanvases, cell, segment).r * 255);
                return (int)round(LOAD_TEXTURE2D_ARRAY(_Canvases, cell, segment).r * 255);
            }

            // A thin line of loose pixels that sways and thins out on its way up
            bool IsSmoke(float2 pixel)
            {
                float2 away = floor(pixel) - floor(_Smoke.xy);
                if (_Smoke.z < 0.5 || away.y < 2 || away.y > 15) return false;

                float rise = away.y - _Time.y * 9;
                if (away.x != round(sin(rise * 0.55) * away.y * 0.16)) return false;
                return frac(sin(floor(rise) * 12.9898) * 43758.5453) > 0.25 + away.y * 0.045;
            }

            int FindShade(float2 pixel, bool isGhost, out int segment)
            {
                segment = HEAD;
                int shade = _HeadInFront > 0.5 ? ReadSegment(pixel, HEAD, isGhost) : 0;

                for (int i = 0; i < SEGMENT_COUNT && shade == 0; i++)
                {
                    if (_Order[i] < 0) continue;

                    segment = (int)_Order[i];
                    shade = ReadSegment(pixel, segment, isGhost);
                }

                return shade;
            }

            // Up, down and to the sides on the screen, however it lies
            bool IsNextToIt(float2 pixel)
            {
                float2 right = normalize(unity_ObjectToWorld._m00_m10);
                float2 across = float2(right.x * _Facing, -right.y);
                float2 up = float2(right.y * _Facing, right.x);

                int segment;
                return FindShade(pixel + across, false, segment) != 0 || FindShade(pixel - across, false, segment) != 0
                    || FindShade(pixel + up, false, segment) != 0 || FindShade(pixel - up, false, segment) != 0;
            }

            // A small star in its middle, straight on the screen however it lies
            float GetGlint(float2 positionWS)
            {
                if (_Glint <= 0) return 0;

                float2 away = abs(floor(positionWS * PIXELS_PER_UNIT) - floor(unity_ObjectToWorld._m03_m13 * PIXELS_PER_UNIT));
                if (min(away.x, away.y) > 0.5) return 0;
                return saturate(1 - max(away.x, away.y) * 0.36) * _Glint;
            }

            // Light running along the blade of what he holds
            float GetGleam(float2 pixel, int segment)
            {
                if (_Gleam.z <= 0 || segment != WEAPON) return 0;

                int row = GetCell(pixel, segment).y;
                if (row < _Blade.x || row >= _Blade.y) return 0;

                float away = abs(row - lerp(_Blade.x, _Blade.y - 1, _Gleam.x));
                return saturate(1.5 - away / _Gleam.y) * _Gleam.z;
            }

            // The star on the glint, straight on the screen however he holds it
            float GetStar(float2 pixel)
            {
                if (_Gleam.z <= 0 || _Gleam.w <= 0) return 0;

                float4 pose = _Poses[WEAPON];
                float2 drawn = float2(_Blade.z, lerp(_Blade.x, _Blade.y - 1, _Gleam.x) + 0.5) - CANVAS_CENTER - pose.zw;
                float2 middle = float2(pose.x * drawn.x - pose.y * drawn.y, pose.y * drawn.x + pose.x * drawn.y);
                float2 away = abs(floor(pixel) - floor(middle));
                if (min(away.x, away.y) > 0.5) return 0;
                return saturate(1.2 - max(away.x, away.y) / _Gleam.w) * _Gleam.z;
            }

            float3 GetColor(int shade, int segment)
            {
                float3 color = LinearToSRGB(LOAD_TEXTURE2D(_Palette, int2(shade, 0)).rgb) * (segment >= FIRST_BACK_LEG ? _BackShade : 1) * _Tint;
                float glow = _Glows[segment] * (0.7 + 0.3 * sin(_Time.y * 6));
                return saturate(color * (1 + 0.35 * glow) + 0.1 * glow);
            }

            float GetNoise(float2 cell) { return frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453); }

            // How long ago this pixel of his appeared, in rows. Below 0 when it hasn't yet. From his feet up, one pixel after the other
            float GetArrival(float2 pixel)
            {
                const float tallest = 56; // Pixels from his feet, with the highest hair
                const float loose = 5; // Rows in which only some of the pixels are there yet
                float row = clamp(floor(pixel.y + FEET_TO_CENTER), 0, tallest);
                return _Arrival * (tallest + loose + 12) - row - GetNoise(floor(pixel)) * loose;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 pixel = float2(input.pixel.x * _Facing, input.pixel.y);
                if (_Arrival < 1) clip(GetArrival(pixel));

                int segment;
                int shade = FindShade(pixel, false, segment);

                float glint = GetGlint(input.positionWS);
                if (glint > 0) return half4(1, 1, 1, glint);
                float star = GetStar(pixel);
                if (star > 0) return half4(1, 1, 1, star);
                if (shade == 0 && _Flash > 0 && IsNextToIt(pixel)) return half4(_ArrivalColor.rgb, _Flash);
                if (shade == 0 && _Line > 0 && IsNextToIt(pixel)) return half4(_LineColor.rgb, _Line);

                int ghostSegment = 0;
                int ghost = _Ghost > 0 ? FindShade(pixel, true, ghostSegment) : 0;
                if (shade == 0 && ghost != 0) return half4(ApplyLight(SRGBToLinear(GetColor(ghost, ghostSegment)), input.positionWS, _LampReach, _Ambient, false), _Ghost);

                if (shade == 0 && IsSmoke(pixel)) return half4(0.2, 0.2, 0.23, 1);
                clip(shade - 1);

                float gleam = GetGleam(pixel, segment);
                float3 color = GetColor(shade, segment);
                if (_Fade > 0) // Crumbles away one pixel after the other
                {
                    clip(_Fade - GetNoise(floor(pixel)));
                    return half4(SRGBToLinear(color), 0.25 + 0.5 * _Fade);
                }

                if (ghost != 0 && ghost != shade) color = lerp(color, GetColor(ghost, ghostSegment), _Ghost);
                float isNew = _Arrival < 1 ? saturate(1.4 - GetArrival(pixel) / 8) : 0; // Each pixel lights up first, then turns into its real color
                float3 lit = SRGBToLinear(color);
                if (shade == (int)_EmberShade) return half4(lit * (0.6 + 0.8 * abs(sin(_Time.y * 2.3))), 1);

                float amount = LOAD_TEXTURE2D_ARRAY(_StainCanvases, GetCell(pixel, segment), segment).r;
                if (amount <= 0) return half4(lerp(lerp(lerp(ApplyLight(lit, input.positionWS, _LampReach, _Ambient, _IsShadowed > 0.5), 1, gleam), _ArrivalColor.rgb, isNew), _ArrivalColor.rgb, _Flash), 1);

                // Keeps the shading of what's under it
                float3 blood = lerp(_BloodDark.rgb, _BloodBright.rgb, saturate(dot(color, float3(0.3, 0.59, 0.11)) * 1.4));
                lit = lerp(lit, blood, lerp(_BloodThin, 1, amount));
                return half4(lerp(lerp(lerp(ApplyLight(lit, input.positionWS, _LampReach, _Ambient, _IsShadowed > 0.5), 1, gleam), _ArrivalColor.rgb, isNew), _ArrivalColor.rgb, _Flash), 1);
            }

            half4 MaskFragment(Varyings input) : SV_Target
            {
                int segment;
                if (_Arrival < 1) clip(GetArrival(float2(input.pixel.x * _Facing, input.pixel.y)));
                clip(FindShade(float2(input.pixel.x * _Facing, input.pixel.y), false, segment) - 1);
                return 1;
            }
            ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            ENDHLSL
        }

        // Only the outline, for the shadow a player throws
        Pass
        {
            Tags { "LightMode" = "ArenaMask" }
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment MaskFragment
            ENDHLSL
        }
    }
}
