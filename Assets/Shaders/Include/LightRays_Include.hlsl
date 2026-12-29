#ifndef LIGHT_RAYS_INCLUDED
#define LIGHT_RAYS_INCLUDED

// These match LightManager
#define MOST_LIGHTS 32
#define RAYS_PER_LIGHT 5
#define DIRECTIONS 1024

float4 _LightPlaces[MOST_LIGHTS]; // Pixel in the arena, radius, 1 for a lamp
float4 _LightColors[MOST_LIGHTS];
float4 _LightSettings; // Lamp width, glow into solids, player shadow, number of lights

// A lamp shines from a few spots along its width, which makes the edges of shadows soft
float2 GetRayStart(int light, int ray)
{
    float2 start = _LightPlaces[light].xy;
    if (_LightPlaces[light].w > 0.5) start += float2((ray / (RAYS_PER_LIGHT - 1.0) - 0.5) * _LightSettings.x, 0);
    return start;
}

#endif
