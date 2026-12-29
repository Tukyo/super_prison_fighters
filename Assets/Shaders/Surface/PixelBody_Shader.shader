Shader "Custom/PixelBody_Shader"
{
    Properties
    {
        [HideInInspector] _Facing ("Facing", Float) = 1
        [HideInInspector] _AimAngle ("Aim Angle", Float) = 0
        [HideInInspector] _ShoulderHeight ("Shoulder Height", Float) = 0
        [HideInInspector] [NoScaleOffset] _Canvases ("Canvases", 2DArray) = "" {}
        [HideInInspector] [NoScaleOffset] _Palette ("Palette", 2D) = "white" {}
        _BackShade ("Back Side Shade", Range(0, 1)) = 0.73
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

            // These match PixelBody and BodySegment
            #define PIXELS_PER_UNIT 36
            #define CANVAS_SIZE int2(34, 50)
            #define CANVAS_CENTER float2(13, 25.5) // The body's centre on the canvas
            #define FEET_TO_CENTER 22.5
            #define SEGMENT_COUNT 16
            #define LAST_FRONT_ARM 3 // Up to here, and from FIRST_BACK_ARM on, a segment turns with the aim
            #define FIRST_BACK_LEG 10
            #define FIRST_BACK_ARM 13

            CBUFFER_START(UnityPerMaterial)
                float _Facing;
                float _AimAngle;
                float _ShoulderHeight;
                float _BackShade;
            CBUFFER_END

            TEXTURE2D(_Palette);
            TEXTURE2D_ARRAY(_Canvases);

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 pixel : TEXCOORD0; // Game pixels from the body's centre
            };

            Varyings Vertex(Attributes input)
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float2 center = unity_ObjectToWorld._m03_m13 * PIXELS_PER_UNIT;
                float2 snapped = float2(round(center.x), round(center.y - FEET_TO_CENTER) + FEET_TO_CENTER); // Keeps his pixels on the screen's

                Varyings output;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.pixel = positionWS.xy * PIXELS_PER_UNIT - snapped;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 pixel = float2(input.pixel.x * _Facing, input.pixel.y);

                float2 shoulder = float2(0, _ShoulderHeight * PIXELS_PER_UNIT);
                float2 fromShoulder = pixel - shoulder;
                float aimSin, aimCos;
                sincos(_AimAngle, aimSin, aimCos);
                float2 aimedPixel = shoulder + float2(aimCos * fromShoulder.x + aimSin * fromShoulder.y, aimCos * fromShoulder.y - aimSin * fromShoulder.x);

                for (int i = 0; i < SEGMENT_COUNT; i++)
                {
                    bool isAimed = i <= LAST_FRONT_ARM || i >= FIRST_BACK_ARM;
                    int2 cell = (int2)floor((isAimed ? aimedPixel : pixel) + CANVAS_CENTER);
                    if (any(cell < 0) || any(cell >= CANVAS_SIZE)) continue;

                    int shade = (int)round(LOAD_TEXTURE2D_ARRAY(_Canvases, cell, i).r * 255);
                    if (shade == 0) continue;

                    float3 color = LinearToSRGB(LOAD_TEXTURE2D(_Palette, int2(shade, 0)).rgb) * (i >= FIRST_BACK_LEG ? _BackShade : 1);
                    return half4(SRGBToLinear(color), 1);
                }

                discard;
                return 0;
            }
            ENDHLSL
        }
    }
}
