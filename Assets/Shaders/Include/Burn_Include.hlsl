#ifndef BURN_INCLUDED
#define BURN_INCLUDED

// Set by BurnMarks
float4 _BurnArea; // The bottom left pixel, then the size; nothing outside of an arena
TEXTURE2D(_Burns); // Heat, then scorch

#define SLAG 10 // SurfaceID.Slag + 1, as in MatterColors

bool IsSlag(float alpha) { return abs(alpha * 255 - SLAG) < 0.5; }

float2 GetBurn(float2 positionWS)
{
    float2 cell = floor(positionWS * 36) - _BurnArea.xy;
    if (any(cell < 0) || any(cell >= _BurnArea.zw)) return 0;
    return LOAD_TEXTURE2D(_Burns, (int2)cell).rg;
}

// From cold and dark over red and orange to white
float3 GetHeatColor(float heat)
{
    if (heat < 0.35) return lerp(float3(0.18, 0.16, 0.18), float3(0.59, 0.17, 0.07), heat / 0.35);
    if (heat < 0.6) return lerp(float3(0.59, 0.17, 0.07), float3(0.93, 0.4, 0.08), (heat - 0.35) / 0.25);
    if (heat < 0.8) return lerp(float3(0.93, 0.4, 0.08), float3(1, 0.73, 0.27), (heat - 0.6) / 0.2);
    return lerp(float3(1, 0.73, 0.27), float3(1, 0.98, 0.89), (heat - 0.8) / 0.2);
}

#endif
