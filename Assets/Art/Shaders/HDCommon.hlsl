#ifndef HD_COMMON_INCLUDED
#define HD_COMMON_INCLUDED
// Shared by all world shaders: fog of war plus small noise helpers.
TEXTURE2D(_HDFogTex);
SAMPLER(sampler_HDFogTex);
float4 _HDFogParams; // x: 1 / map size, y: half map size, z: 1 when the fog of war is active

float HDHash(float2 p) { float3 a = frac(p.xyx * float3(.1031, .1030, .0973)); a += dot(a, a.yzx + 33.33); return frac((a.x + a.y) * a.z); }
float2 HDHash2(float2 p) { return float2(HDHash(p), HDHash(p + 17.3)); }
float HDNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(HDHash(i), HDHash(i + float2(1, 0)), f.x), lerp(HDHash(i + float2(0, 1)), HDHash(i + 1), f.x), f.y);
}
// Random value per Voronoi cell, used for angular foam and mist
float HDCell(float2 p)
{
    float2 n = floor(p), f = frac(p), id = 0; float best = 9;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
    {
        float2 g = float2(x, y), r = g + HDHash2(n + g) - f; float d = dot(r, r);
        if (d < best) { best = d; id = n + g; }
    }
    return HDHash(id + 7.7);
}
TEXTURE2D(_HDWearTex); SAMPLER(sampler_HDWearTex);
float4 _HDWearParams; // x: 1 / map size, y: half map size
// 0 untouched ground, 1 a trodden path or yard
half HDWear(float2 xz) { return SAMPLE_TEXTURE2D_LOD(_HDWearTex, sampler_HDWearTex, (xz + _HDWearParams.y) * _HDWearParams.x, 0).r; }
// x: currently visible, y: explored
half2 HDFog(float3 ws)
{
    if (_HDFogParams.z < .5) return 1;
    float2 uv = (ws.xz + _HDFogParams.y) * _HDFogParams.x;
    float2 e = saturate(min(uv, 1 - uv) * 30);
    return SAMPLE_TEXTURE2D_LOD(_HDFogTex, sampler_HDFogTex, uv, 0).rg * e.x * e.y;
}
half3 HDMist(float3 ws)
{
    float n = HDNoise(ws.xz * .010 + _Time.y * .03) * .6 + HDNoise(ws.xz * .031 - _Time.y * .02) * .4;
    return lerp(half3(.075, .135, .19), half3(.19, .275, .34), n);
}
TEXTURE2D(_HDHeightTex); SAMPLER(sampler_HDHeightTex); float4 _HDHeightParams; // x: 1 / map size, y: half map size, z: size of one sample in uv
TEXTURE2D(_HDCoverTex); TEXTURE2D(_HDTintTex); SAMPLER(sampler_HDCoverTex);
float2 HDMapUV(float2 xz) { float2 uv = (xz + _HDHeightParams.y) * _HDHeightParams.x; return uv * (1 - _HDHeightParams.z) + _HDHeightParams.z * .5; }
float HDHeight(float2 xz) { float2 uv = HDMapUV(xz); if (any(uv < 0) || any(uv > 1)) return -30; return SAMPLE_TEXTURE2D_LOD(_HDHeightTex, sampler_HDHeightTex, uv, 0).r; }
float3 HDGroundNormal(float2 xz) { const float e = 2.5; return normalize(float3(HDHeight(xz - float2(e, 0)) - HDHeight(xz + float2(e, 0)), 2 * e, HDHeight(xz - float2(0, e)) - HDHeight(xz + float2(0, e)))); }
// Shadows of clouds that drift over the land: 0 sunny, 1 under a cloud
half HDClouds(float2 xz) { float2 q = xz * .0046 + _Time.y * float2(.013, .007); float n = HDNoise(q) * .58 + HDNoise(q * 2.3 + 7) * .29 + HDNoise(q * 5.3 + 3) * .13; return smoothstep(.5, .74, n); }
// Air between the camera and far places
half3 HDHaze(half3 c, float3 ws)
{
    float3 d = ws - _WorldSpaceCameraPos; float l = length(d); half a = 1 - exp(-max(0, l - 140) * .00115); half glow = pow(saturate(dot(d / l, _MainLightPosition.xyz) * .5 + .5), 5);
    return lerp(c, lerp(half3(.36, .54, .69), half3(.95, .74, .5), glow * .55), a * .7);
}
half3 HDApplyFog(half3 c, float3 ws)
{
    half2 f = HDFog(ws); c = HDHaze(c, ws); half l = dot(c, half3(.2126, .7152, .0722));
    half3 remembered = lerp(l.xxx, c, .5) * half3(.40, .47, .58);
    c = lerp(remembered, c, smoothstep(.1, .9, f.x));
    return lerp(HDMist(ws), c, smoothstep(.25, .85, f.y));
}
#endif
