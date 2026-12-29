Shader "Custom/MuzzleFlash_Shader"
{
    Properties
    {
        _FlashColor ("Flash Color", Color) = (1, 0.8, 0.2, 1)
        [HideInInspector] _FlashSize ("Flash Size", Vector) = (0.277778, 0.2, 0, 0)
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
                half4 _FlashColor;
                float4 _FlashSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1; // Units from the muzzle, before rotation
            };

            Varyings Vertex(Attributes input)
            {
                float2 size = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));

                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.local = (input.uv - 0.5) * size;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float shape = input.local.x / _FlashSize.x + abs(input.local.y) * 2 / _FlashSize.y;
                clip(input.local.x >= 0 && shape < 1 ? 1 : -1);

                return shape < 0.44 ? 1 : _FlashColor;
            }
            ENDHLSL
        }
    }
}
