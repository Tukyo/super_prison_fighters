Shader "Custom/WindowLight_Shader"
{
    // Adds what falls in through every window: into its cell, and in stripes out through the bars
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define MOST_WINDOWS 64 // Matches LightManager
            #define HALF_CELL 31 // Pixels; the walls between cells keep light in
            #define BAR_DISTANCE 8

            float4 _LightArea;
            TEXTURE2D(_LightSolid);
            float4 _WindowPlaces[MOST_WINDOWS]; // Pixel in the arena under the glass, then how far it is to the floor
            float4 _WindowBeam; // Color, then how far it moves sideways for each pixel down
            float _WindowThrough; // How much gets out through the bars

            struct Varyings
            {
                float4 position : SV_POSITION;
                nointerpolation uint window : TEXCOORD0;
            };

            struct Targets
            {
                float4 inside : SV_Target0;
                float4 outside : SV_Target1;
            };

            Varyings Vertex(uint index : SV_VertexID, uint window : SV_InstanceID)
            {
                const float2 corners[6] = { float2(-1, 0), float2(1, 0), float2(-1, 1), float2(-1, 1), float2(1, 0), float2(1, 1) };
                float4 place = _WindowPlaces[window];
                float2 pixel = place.xy + float2(corners[index].x * HALF_CELL, -corners[index].y * place.z);

                Varyings output;
                output.position = float4(pixel / _LightArea.zw * 2 - 1, 0, 1);
                #if UNITY_UV_STARTS_AT_TOP
                output.position.y = -output.position.y;
                #endif
                output.window = window;
                return output;
            }

            Targets Fragment(Varyings input)
            {
                clip(0.5 - LOAD_TEXTURE2D(_LightSolid, (int2)input.position.xy).r); // Walls and pillars stand in front of the cells

                float4 place = _WindowPlaces[input.window];
                float down = place.y - input.position.y;
                float wide = 9 + down * 0.14;
                float across = input.position.x - place.x - _WindowBeam.w * down;

                float light = saturate((wide - abs(across)) / 3) * (1 - 0.35 * down / place.z);
                float2 toBar = abs(across / wide - float2(-0.5, 0.06)); // The window's own bars, thrown along with it
                light *= min(min(toBar.x, toBar.y), abs(across / wide - 0.61)) < 0.06 ? 0.6 : 1;

                float bar = frac((input.position.x - place.x - _WindowBeam.w * 14) / BAR_DISTANCE);
                Targets targets;
                targets.inside = float4(_WindowBeam.rgb * light, 0);
                targets.outside = float4(_WindowBeam.rgb * (light * _WindowThrough * (bar < 0.25 ? 0.25 : 1)), 0);
                return targets;
            }
            ENDHLSL
        }
    }
}
