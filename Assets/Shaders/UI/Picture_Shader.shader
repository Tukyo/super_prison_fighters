Shader "Custom/Picture_Shader"
{
    // A picture as it was drawn, without any light on it
    Properties
    {
        [HideInInspector] [NoScaleOffset] _Picture ("Picture", 2D) = "black" {}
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

            TEXTURE2D(_Picture);
            float4 _Picture_TexelSize; // Its size in z and w

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                return half4(LOAD_TEXTURE2D(_Picture, (int2)floor(input.uv * _Picture_TexelSize.zw)).rgb, 1);
            }
            ENDHLSL
        }
    }
}
