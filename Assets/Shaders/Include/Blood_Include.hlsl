#ifndef BLOOD_INCLUDED
#define BLOOD_INCLUDED

// Set by BloodManager for everything bloody
float4 _BloodDark;
float4 _BloodBright;
float4 _AcidColors[4]; // From dark to bright
float4 _PoisonColors[4];
float _BloodThin;

// A stain as BloodAmount.GetShare writes it. Returns how full the pixel is, 0 to 1
float ReadStain(float stored, out int kind)
{
    float number = round(stored * 255);
    kind = number > 191.5 ? 2 : number > 127.5 ? 1 : 0;
    return kind == 0 ? number / 127 : (number - (kind == 1 ? 128 : 192)) / 63;
}

// The shade goes from 0 to 1, and the kind is a BloodKind
float3 GetBloodColor(float shade, int kind)
{
    int step = (int)min(3, saturate(shade) * 4);
    if (kind == 1) return _AcidColors[step].rgb;
    if (kind == 2) return _PoisonColors[step].rgb;
    return lerp(_BloodDark.rgb, _BloodBright.rgb, saturate(shade));
}

#endif
