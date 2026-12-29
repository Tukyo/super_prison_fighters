#ifndef SKY_INCLUDED
#define SKY_INCLUDED

// Set by SkyManager. One sky behind the whole arena, so every window shows its own bit of it
float4 _SkyTop;
float4 _SkyBottom;
float4 _SkyBody; // The sun or moon: its pixel from the middle, 1 for the sun, then how clear the stars are
float4 _SkyBodyColor;

float SkyNoise(float2 pixel) { return frac(sin(dot(pixel, float2(12.9898, 78.233))) * 43758.5453); }

float3 GetSky(float2 positionWS)
{
    float2 pixel = floor(positionWS * 36);
    float height = saturate(pixel.y / 540 + 0.5);
    float3 sky = lerp(_SkyBottom.rgb, _SkyTop.rgb, floor(height * 24 + frac((pixel.x + pixel.y) * 0.5)) / 24);

    float star = SkyNoise(pixel);
    if (star > 0.9965) sky = lerp(sky, float3(0.75, 0.8, 0.9), _SkyBody.w * (0.6 + 0.4 * sin(_Time.y * 2 + star * 9000)));

    float away = length(pixel - _SkyBody.xy);
    float size = lerp(6, 8, _SkyBody.z);
    if (away < size * 5) sky += _SkyBodyColor.rgb * 0.07;
    if (away < size) sky = _SkyBodyColor.rgb;
    if (_SkyBody.z < 0.5 && length(pixel - _SkyBody.xy - float2(-2, 1)) < 2) sky *= 0.87;

    float drift = _Time.y * 1.5;
    float cloud = sin((pixel.x + drift) * 0.021 + pixel.y * 0.06) + sin((pixel.x + drift) * 0.047 - pixel.y * 0.03 + 2);
    if (cloud > 1.05) sky = lerp(sky, _SkyBottom.rgb * 1.15 + 0.03, 0.55);
    return sky;
}

#endif
