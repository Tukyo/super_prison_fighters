Shader "Custom/Matter_Shader"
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
            #include "../Include/Light_Include.hlsl"

            #define PIXELS_PER_UNIT 36

            // Set by MatterManager
            float4 _MatterArea; // The bottom left pixel, then the size
            TEXTURE2D(_Matter); // The color lying in each pixel of the level

            #include "../Include/Blood_Include.hlsl"

            // Set by BloodStains, for the same pixels
            TEXTURE2D(_Stains);

            #include "../Include/Burn_Include.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
                float4 color : TEXCOORD1; // Alpha 0 is for whatever lies there
                float amount : TEXCOORD2; // Of blood
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz).xy;
                output.color = input.color;
                output.amount = input.uv.x;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 lit = SRGBToLinear(input.color.rgb);
                float amount = input.amount;
                float heat = IsSlag(input.color.a) ? amount : 0; // Molten slag that flies, and nothing else, has heat there
                if (heat > 0) return half4(SRGBToLinear(GetHeatColor(heat)), 1);
                if (input.color.a == 0)
                {
                    int2 cell = (int2)(floor(input.positionWS * PIXELS_PER_UNIT) - _MatterArea.xy);
                    cell = clamp(cell, 0, (int2)_MatterArea.zw - 1);
                    float4 lying = LOAD_TEXTURE2D(_Matter, cell);
                    clip(lying.a - 0.001);
                    lit = lying.rgb;
                    amount = LOAD_TEXTURE2D(_Stains, cell).r;
                    if (IsSlag(lying.a)) heat = GetBurn(input.positionWS).r;
                }

                if (heat > 0) return half4(lerp(ApplyLight(lit, input.positionWS, 0.85, 1.8, false), SRGBToLinear(GetHeatColor(heat)), saturate(heat * 5)), 1);
                if (amount <= 0) return half4(ApplyLight(lit, input.positionWS, 0.85, 1.8, false), 1);

                // Keeps the shading of what's under it
                int bloodKind;
                amount = ReadStain(amount, bloodKind);
                float3 blood = GetBloodColor(dot(LinearToSRGB(lit), float3(0.3, 0.59, 0.11)) * 1.4, bloodKind);
                lit = lerp(lit, blood, lerp(_BloodThin, 1, amount));
                return half4(ApplyLight(lit, input.positionWS, 0.85, 1.8, false), 1);
            }
            ENDHLSL
        }
    }
}
