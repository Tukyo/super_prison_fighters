#ifndef BLOOD_INCLUDED
#define BLOOD_INCLUDED

// Set by BloodManager for everything bloody
float4 _BloodDark;
float4 _BloodBright;
float4 _AcidColors[4]; // From dark to bright
float _BloodThin;

// A stain as BloodAmount.GetShare writes it. Returns how full the pixel is, 0 to 1
float ReadStain(float stored, out bool isAcid)
{
    float number = round(stored * 255);
    isAcid = number > 127.5;
    return (isAcid ? number - 128 : number) / 127;
}

// The shade goes from 0 to 1
float3 GetBloodColor(float shade, bool isAcid)
{
    if (isAcid) return _AcidColors[(int)min(3, saturate(shade) * 4)].rgb;
    return lerp(_BloodDark.rgb, _BloodBright.rgb, saturate(shade));
}

#endif
