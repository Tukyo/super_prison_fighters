Shader "Custom/PixelBody_Shader"
{
    Properties
    {
        [HideInInspector] _Facing ("Facing", Float) = 1
        [HideInInspector] _Origin ("Origin", Vector) = (0, 0, 0, 0)
        [HideInInspector] _HeadInFront ("Head In Front", Float) = 0
        [HideInInspector] [NoScaleOffset] _Canvases ("Canvases", 2DArray) = "" {}
        [HideInInspector] [NoScaleOffset] _StainCanvases ("Stain Canvases", 2DArray) = "" {}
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
            #define HEAD 4
            #define FIRST_BACK_LEG 10

            CBUFFER_START(UnityPerMaterial)
                float4 _Origin; // Where a severed piece's middle was on its body
                float _Facing;
                float _HeadInFront;
                float _BackShade;
            CBUFFER_END

            float4 _Poses[SEGMENT_COUNT]; // Cosine and sine of the turn, then an offset
            TEXTURE2D(_Palette);
            TEXTURE2D_ARRAY(_Canvases);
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
            };

            Varyings Vertex(Attributes input)
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float2 center = unity_ObjectToWorld._m03_m13 * PIXELS_PER_UNIT;
                float2 snapped = float2(round(center.x), round(center.y - FEET_TO_CENTER) + FEET_TO_CENTER); // Keeps his pixels on the screen's

                Varyings output;
                output.positionCS = TransformWorldToHClip(positionWS);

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

            int ReadSegment(float2 pixel, int segment)
            {
                int2 cell = GetCell(pixel, segment);
                if (any(cell < 0) || any(cell >= CANVAS_SIZE)) return 0;

                // Red is skin, green muscle, blue bone, and alpha is how many of them are gone
                int4 layers = (int4)round(LOAD_TEXTURE2D_ARRAY(_Canvases, cell, segment) * 255);
                if (layers.r == 0 || layers.a > 2) return 0;
                if (layers.a == 0) return layers.r;
                return layers.a == 1 && layers.g > 0 ? layers.g : layers.b;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 pixel = float2(input.pixel.x * _Facing, input.pixel.y);
                int segment = HEAD;
                int shade = _HeadInFront > 0.5 ? ReadSegment(pixel, HEAD) : 0;

                for (int i = 0; i < SEGMENT_COUNT && shade == 0; i++)
                {
                    segment = i;
                    shade = ReadSegment(pixel, i);
                }

                clip(shade - 1);

                float3 color = LinearToSRGB(LOAD_TEXTURE2D(_Palette, int2(shade, 0)).rgb) * (segment >= FIRST_BACK_LEG ? _BackShade : 1);
                float3 lit = SRGBToLinear(color);

                float amount = LOAD_TEXTURE2D_ARRAY(_StainCanvases, GetCell(pixel, segment), segment).r;
                if (amount <= 0) return half4(lit, 1);

                // Keeps the shading of what's under it
                float3 blood = lerp(_BloodDark.rgb, _BloodBright.rgb, saturate(dot(color, float3(0.3, 0.59, 0.11)) * 1.4));
                return half4(lerp(lit, blood, lerp(_BloodThin, 1, amount)), 1);
            }
            ENDHLSL
        }
    }
}
