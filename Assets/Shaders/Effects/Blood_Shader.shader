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

            // Set by BloodManager for everything bloody
            float4 _BloodDark;
            float4 _BloodBright;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float shade : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.shade = input.uv.x;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                return half4(lerp(_BloodDark.rgb, _BloodBright.rgb, input.shade), 1);
            }
            ENDHLSL
        }
    }
}
