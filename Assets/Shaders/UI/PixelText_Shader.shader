Shader "Custom/PixelText_Shader"
{
    Properties
    {
        [HideInInspector] [NoScaleOffset] _Pixels ("Pixels", 2D) = "black" {}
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_Pixels); // Every letter of the font side by side

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 place : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 place : TEXCOORD0; // Pixel within the strip
                half4 color : COLOR;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.place = input.place;
                output.color = half4(SRGBToLinear(input.color.rgb), input.color.a);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                clip(LOAD_TEXTURE2D(_Pixels, (int2)floor(input.place)).r - 0.5);
                return input.color;
            }
            ENDHLSL
        }
    }
}
