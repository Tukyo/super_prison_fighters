#ifndef FOIL_INCLUDE
#define FOIL_INCLUDE

// A crumpled wrapper: every fold catches another color, by how it is turned. The same as foil() in handmade.py. On cards and on weapons
#define FOLD 9.0 // Pixels

float3 HashFold(float2 cell)
{
    float3 p = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.xxy + p.yzz) * p.zyx);
}

// The middle of the fold it's in, and its luck
float3 FindFold(float2 place)
{
    float2 cell = floor(place / FOLD);
    float nearest = 1e6;
    float3 fold = 0;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float3 random = HashFold(cell + float2(x, y));
            float2 middle = (cell + float2(x, y) + random.xy) * FOLD;
            float2 away = place - middle;
            float distance = dot(away, away);
            if (distance >= nearest) continue;

            nearest = distance;
            fold = float3(middle, random.z);
        }
    }

    return fold;
}

// In sRGB. The place is in pixels of a card; something smaller uses more of them for each of its own
float3 GetFoil(float2 place, float2 turn)
{
    static const float3 hues[7] = { float3(1, 0.561, 0.659), float3(1, 0.753, 0.478), float3(0.965, 0.933, 0.557), float3(0.596, 0.918, 0.627), float3(0.561, 0.863, 0.949), float3(0.639, 0.682, 1), float3(0.878, 0.627, 1) };

    float3 fold = FindFold(place);
    float along = (place.x * 0.35 + fold.x * 0.65) * 0.0085 - place.y * 0.0062 + turn.x * 0.9 + turn.y * 0.6 + (fold.z - 0.5) * 0.1;
    float3 hue = hues[(int)(frac(along) * 7)];
    float shine = frac(fold.z * 2.7 + turn.x * 1.3 + turn.y * 0.9);

    float3 color = hue * 0.62 + float3(0.075, 0.082, 0.098);
    if (shine > 0.24) color = hue * 0.85 + float3(0.087, 0.089, 0.093);
    if (shine > 0.62) color = hue * 0.55 + float3(0.393, 0.402, 0.42);
    if (shine > 0.9) color = 1;
    bool isEdge = any(FindFold(place - float2(1, 0)).xy != fold.xy) || any(FindFold(place + float2(0, 1)).xy != fold.xy);
    if (isEdge && shine > 0.45) color = color * 0.45 + 0.55;
    return saturate(color);
}

#endif
