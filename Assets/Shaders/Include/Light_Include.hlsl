#ifndef LIGHT_INCLUDED
#define LIGHT_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

// Set by LightManager and SkyManager. Without them, as in the editor, everything shows its plain colors
float4 _LightArea; // The bottom left pixel of the arena, then its size
float4 _AmbientLight; // Alpha is 0 while there is no light
TEXTURE2D(_LampLight); // With the players' shadows
TEXTURE2D(_LampLightOpen);

// Lights a color. Reach is how much of the lamps gets there, ambient how much of everything else
float3 ApplyLight(float3 color, float2 positionWS, float reach, float ambient, bool isShadowed)
{
    if (_AmbientLight.w < 0.5) return color;

    int2 pixel = (int2)(floor(positionWS * 36) - _LightArea.xy);
    pixel = clamp(pixel, 0, (int2)_LightArea.zw - 1);
    float3 lamps = isShadowed ? LOAD_TEXTURE2D(_LampLight, pixel).rgb : LOAD_TEXTURE2D(_LampLightOpen, pixel).rgb;

    // In steps with a checkered edge, so light looks drawn too
    float checker = ((pixel.x + pixel.y) & 1) * 0.5;
    lamps = floor(lamps * 14 + checker) / 14;

    float3 bright = LinearToSRGB(color) * (_AmbientLight.rgb * ambient + lamps * reach);
    bright = bright > 0.667 ? 0.667 + 0.333 * (1 - exp((0.667 - bright) / 0.333)) : bright; // Never quite burns out
    return SRGBToLinear(bright);
}

#endif
