Shader "Custom/Wall_Writing_Shader"
{
    Properties
    {
        [HideInInspector] _Light ("Light", Vector) = (1, 1, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Include/Light_Include.hlsl"

            float4 _Light; // The wall's: how much lamp light gets there, and how much of all other light

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0; // 1 for a patch of color, 0 for chalk
                float4 color : COLOR; // Alpha is how much of the wall is covered
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
                float4 color : TEXCOORD1;
                float isColored : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz).xy;
                output.color = input.color;
                output.isColored = input.uv.x;
                return output;
            }

            // Chalk gets darker with the wall, but stays white: the lamp's color only shows on the wall itself
            half4 Fragment(Varyings input) : SV_Target
            {
                const float gray = 0.2;
                const float strength = 0.92;

                if (input.isColored > 0.5) return half4(ApplyLight(SRGBToLinear(input.color.rgb), input.positionWS, _Light.x, _Light.y, true), 1);

                float3 lit = LinearToSRGB(ApplyLight(SRGBToLinear(gray.xxx), input.positionWS, _Light.x, _Light.y, true)) / gray;
                float light = clamp(dot(lit, float3(0.3, 0.59, 0.11)) * strength, 0.3, 1);
                return half4(SRGBToLinear(input.color.rgb * light), pow(input.color.a, 1.45));
            }
            ENDHLSL
        }
    }
}
