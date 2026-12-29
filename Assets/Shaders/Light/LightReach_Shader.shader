Shader "Custom/LightReach_Shader"
{
    // One row per ray start of a light, one column per direction: how far it gets before the level, and before a player, is in the way
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Include/LightRays_Include.hlsl"

            float4 _LightArea;
            TEXTURE2D(_LightSolid);
            TEXTURE2D(_LightPlayers);

            float4 Vertex(uint index : SV_VertexID) : SV_POSITION { return float4(index == 1 ? 3 : -1, index == 2 ? 3 : -1, 0, 1); }

            float2 Fragment(float4 position : SV_POSITION) : SV_Target
            {
                int row = (int)position.y;
                int light = row / RAYS_PER_LIGHT;
                if (light >= (int)_LightSettings.w) return 0;

                bool isLamp = _LightPlaces[light].w > 0.5;
                if (!isLamp && row % RAYS_PER_LIGHT != 0) return 0;

                float2 start = GetRayStart(light, row % RAYS_PER_LIGHT);
                float turn = position.x / DIRECTIONS * (isLamp ? PI : TWO_PI) + (isLamp ? PI : 0); // Lamps only shine down
                float2 way = float2(cos(turn), sin(turn));
                float radius = _LightPlaces[light].z;
                float player = radius;

                [loop]
                for (float far = 1; far < radius; far++)
                {
                    int2 pixel = (int2)floor(start + way * far);
                    if (any(pixel < 0) || any(pixel >= (int2)_LightArea.zw)) return float2(far, min(player, far));
                    if (far > 4 && LOAD_TEXTURE2D_LOD(_LightSolid, pixel, 0).r > 0.5) return float2(far, player);
                    if (far > 7 && player == radius && LOAD_TEXTURE2D_LOD(_LightPlayers, pixel, 0).r > 0.5) player = far;
                }

                return float2(radius, player);
            }
            ENDHLSL
        }
    }
}
