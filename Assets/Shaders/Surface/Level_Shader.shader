Shader "Custom/Level_Shader"
{
    Properties
    {
        _FillColor ("Fill Color", Color) = (0.09, 0.07, 0.16, 1)
        _SeamColor ("Seam Color", Color) = (0.05, 0.04, 0.1, 1)
        _EdgeColor ("Edge Color", Color) = (0.45, 0.2, 0.75, 1)
        _BlockSize ("Block Size", Vector) = (1, 0.5, 0, 0)
        _LineWidth ("Line Width", Float) = 0.027778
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

            CBUFFER_START(UnityPerMaterial)
                half4 _FillColor;
                half4 _SeamColor;
                half4 _EdgeColor;
                float4 _BlockSize;
                float _LineWidth;
            CBUFFER_END

            // Set by BloodManager and BloodStains
            float4 _BloodDark;
            float4 _BloodBright;
            float _BloodThin;
            float4 _StainArea; // The bottom left pixel, then the size; nothing outside of play
            TEXTURE2D(_Stains);

            #define PIXELS_PER_UNIT 36

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
                float2 fromCorner : TEXCOORD1; // Units from the bottom left corner
                float2 size : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz).xy;
                output.size = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));
                output.fromCorner = input.uv * output.size;
                return output;
            }

            half4 ReadLevel(Varyings input)
            {
                float2 toEdge = min(input.fromCorner, input.size - input.fromCorner);
                if (min(toEdge.x, toEdge.y) < _LineWidth) return _EdgeColor;

                float row = floor(input.positionWS.y / _BlockSize.y);
                float shift = frac(row * 0.5) * _BlockSize.x;
                float2 inBlock = frac((input.positionWS + float2(shift, 0)) / _BlockSize.xy) * _BlockSize.xy;
                if (min(inBlock.x, inBlock.y) < _LineWidth) return _SeamColor;

                return _FillColor;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 level = ReadLevel(input);

                float2 pixel = floor(input.positionWS * PIXELS_PER_UNIT);
                float2 cell = pixel - _StainArea.xy;
                if (any(cell < 0) || any(cell >= _StainArea.zw)) return level;

                float amount = LOAD_TEXTURE2D(_Stains, (int2)cell).r;
                if (amount <= 0) return level;

                float shade = frac(sin(dot(pixel, float2(12.9898, 78.233))) * 43758.5453);
                half3 blood = lerp(_BloodDark.rgb, _BloodBright.rgb, shade);
                return half4(lerp(level.rgb, blood, lerp(_BloodThin, 1, amount)), 1);
            }
            ENDHLSL
        }
    }
}
