#ifndef GOLD_INCLUDED
#define GOLD_INCLUDED

// How bright one pixel of gold sparkles right now, 0 when it doesn't. By how many pixels of it there are, so a little sparkles as often as a lot
float GetGoldSparkle(int2 cell, float count)
{
    const float speed = 1.5; // Per second
    float time = _Time.y * speed + frac(sin(dot(cell, float2(41.3, 17.9))) * 9173.7);
    float luck = frac(sin(dot(float3(cell, floor(time)), float3(12.9898, 78.233, 37.719))) * 43758.5453);
    return luck < 1.6 / count ? sin(frac(time) * PI) : 0;
}

#endif
