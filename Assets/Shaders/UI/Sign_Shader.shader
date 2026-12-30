Shader "Custom/Sign_Shader"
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            float4 _AmbientLight; // Set by SkyManager. Alpha is 0 while there is no light

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : TEXCOORD0;
                float lamp : TEXCOORD1; // How much of the sign's own lamp gets there
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.lamp = input.uv.x;
                return output;
            }

            // The arena's lamps don't get here: a sign hangs in front of the bars, and only its own lamp lights it
            half4 Fragment(Varyings input) : SV_Target
            {
                const float ambient = 2.6; // Matches MenuPlate
                const float3 warm = float3(2, 1.35, 0.66);

                if (_AmbientLight.w < 0.5) return half4(SRGBToLinear(input.color.rgb), 1);

                float3 bright = input.color.rgb * (_AmbientLight.rgb * ambient + warm * input.lamp);
                bright = bright > 0.667 ? 0.667 + 0.333 * (1 - exp((0.667 - bright) / 0.333)) : bright;
                return half4(SRGBToLinear(bright), 1);
            }
            ENDHLSL
        }
    }
}
