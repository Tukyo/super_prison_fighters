Shader "Custom/Bullet_Shader"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.8, 0.2, 1)
        _TipColor ("Tip Color", Color) = (1, 1, 1, 1)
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
                half4 _Color;
                half4 _TipColor;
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
                float2 local : TEXCOORD1; // Units from the centre, before rotation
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
                if (input.uv.x > 0.6) return _TipColor;
                return half4(_Color.rgb * lerp(0.25, 1, input.uv.x / 0.6), 1);
            }
            ENDHLSL
        }
    }
}
