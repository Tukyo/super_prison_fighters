Shader "Custom/Blood_Shader"
{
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
            #include "../Include/Light_Include.hlsl"

            #include "../Include/Blood_Include.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float shade : TEXCOORD0;
                float2 positionWS : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.shade = input.uv.x;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz).xy;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                bool isAcid = input.shade > 1.5; // See BloodManager.GetShade
                float shade = isAcid ? input.shade - 2 : input.shade;
                return half4(ApplyLight(GetBloodColor(shade, isAcid) * max(1, shade), input.positionWS, 0.9, 2, false), 1);
            }
            ENDHLSL
        }
    }
}
