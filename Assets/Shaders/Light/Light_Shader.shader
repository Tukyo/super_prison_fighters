Shader "Custom/Light_Shader"
{
    // Adds one light to every pixel it gets to: once with the shadows players throw, once without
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
            #include "../Include/LightRays_Include.hlsl"

            float4 _LightArea;
            TEXTURE2D(_LightSolid);
            TEXTURE2D(_LightReach);

            struct Varyings
            {
                float4 position : SV_POSITION;
                nointerpolation uint light : TEXCOORD0;
            };

            struct Targets
            {
                float4 shadowed : SV_Target0;
                float4 open : SV_Target1;
            };

            Varyings Vertex(uint index : SV_VertexID, uint light : SV_InstanceID)
            {
                const float2 corners[6] = { float2(-1, -1), float2(1, -1), float2(-1, 1), float2(-1, 1), float2(1, -1), float2(1, 1) };
                float4 place = _LightPlaces[light];
                float2 corner = (place.xy + corners[index] * (place.z + 8)) / _LightArea.zw * 2 - 1;

                Varyings output;
                output.position = float4(corner, 0, 1);
                #if UNITY_UV_STARTS_AT_TOP
                output.position.y = -output.position.y; // So the bottom row of the arena is the first row of the texture
                #endif
                output.light = light;
                return output;
            }

            Targets Fragment(Varyings input)
            {
                float4 place = _LightPlaces[input.light];
                bool isLamp = place.w > 0.5;
                bool isSolid = LOAD_TEXTURE2D(_LightSolid, (int2)input.position.xy).r > 0.5;
                int rays = isLamp ? RAYS_PER_LIGHT : 1;
                float shadowed = 0;
                float open = 0;

                for (int ray = 0; ray < rays; ray++)
                {
                    float2 way = input.position.xy - GetRayStart(input.light, ray);
                    float far = max(length(way), 0.5);
                    if (far >= place.z) continue;

                    float turn = atan2(way.y, way.x);
                    if (turn < 0) turn += TWO_PI;
                    if (isLamp && turn < PI) continue;

                    float column = isLamp ? (turn - PI) / PI : turn / TWO_PI;
                    int2 cell = int2(min(column * DIRECTIONS, DIRECTIONS - 1), input.light * RAYS_PER_LIGHT + ray);
                    float2 reach = LOAD_TEXTURE2D(_LightReach, cell).rg;

                    float light = saturate(1 - (far - reach.x) / (isSolid ? _LightSettings.y : 1.5));
                    light *= pow(1 - far / place.z, 1.5);
                    if (isLamp) light *= saturate((-way.y / far - 0.12) / 0.35);

                    open += light;
                    shadowed += light * (1 - _LightSettings.z * saturate((far - reach.y) / 5));
                }

                Targets targets;
                targets.shadowed = float4(_LightColors[input.light].rgb * shadowed / rays, 0);
                targets.open = float4(_LightColors[input.light].rgb * open / rays, 0);
                return targets;
            }
            ENDHLSL
        }
    }
}
