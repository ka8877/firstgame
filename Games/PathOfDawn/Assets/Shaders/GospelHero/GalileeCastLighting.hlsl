#ifndef FIRSTGAME_GALILEE_CAST_LIGHTING_INCLUDED
#define FIRSTGAME_GALILEE_CAST_LIGHTING_INCLUDED

// Sample the ambient probe against the broad surface. Pores and individual
// threads perturb direct light without turning the ambient term into speckle.
half3 CastAmbient(half3 normalWS)
{
    half3 probe = max(0.h, SampleSH(SafeNormalize(normalWS + half3(0, .28h, 0))));
    return .095h + .84h * min(probe, 1.8h);
}

half3 CastSkinDiffuse(half normalLight)
{
    // Long wavelengths scatter further across the terminator of a cheek or hand.
    return saturate((normalLight + half3(.43h, .34h, .28h)) / half3(1.43h, 1.34h, 1.28h));
}

half3 CastIlluminance(Light light)
{
    return light.color * min(light.distanceAttenuation, 2.5h);
}

#endif
