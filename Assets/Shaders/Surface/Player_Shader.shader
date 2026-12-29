Shader "Custom/Player_Shader"
{
    Properties
    {
        _BodyColor ("Body Color", Color) = (0.13, 0.85, 0.95, 1)
        _ShadeColor ("Shade Color", Color) = (0.07, 0.36, 0.6, 1)
        _VisorColor ("Visor Color", Color) = (1, 0.2, 0.6, 1)
        [HideInInspector] _Facing ("Facing", Float) = 1
        [HideInInspector] _Stride ("Stride", Float) = 0
        [HideInInspector] _Airborne ("Airborne", Float) = 0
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
                half4 _BodyColor;
                half4 _ShadeColor;
                half4 _VisorColor;
                float _Facing;
                float _Stride;
                float _Airborne;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 body : TEXCOORD0; // Units from the feet, x mirrored so forward is always positive
            };

            Varyings Vertex(Attributes input)
            {
                float2 size = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));

                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.body = (input.uv - float2(0.5, 0)) * size;
                output.body.x *= _Facing;
                return output;
            }

            bool InBox(float2 position, float2 boxMin, float2 boxMax)
            {
                return all(position >= boxMin) && all(position < boxMax);
            }

            bool InLeg(float2 position, float swing)
            {
                float down = saturate(1 - position.y / 0.416667);
                float center = swing * down * 0.2;
                return position.y < 0.416667 && abs(position.x - center) < 0.0625;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 body = input.body;
                float swing = lerp(sin(_Stride * 3), 0.9, _Airborne);
                float spread = _Stride == 0 && _Airborne == 0 ? 0.6 : swing;

                bool isHead = InBox(body, float2(-0.1875, 0.875), float2(0.1875, 1.25));
                bool isVisor = InBox(body, float2(0.020833, 1), float2(0.1875, 1.125));
                bool isTorso = InBox(body, float2(-0.1875, 0.416667), float2(0.1875, 0.833333));
                bool isNeck = InBox(body, float2(-0.0625, 0.833333), float2(0.0625, 0.875));
                bool isFrontLeg = InLeg(body, spread);
                bool isBackLeg = InLeg(body, -spread);

                bool isBody = isHead || isTorso || isNeck || isFrontLeg || isBackLeg;
                clip(isBody ? 1 : -1);

                if (isVisor) return _VisorColor;
                if (isBackLeg && !isFrontLeg) return _ShadeColor;
                if (isNeck || body.x < -0.0625) return _ShadeColor;
                return _BodyColor;
            }
            ENDHLSL
        }
    }
}
