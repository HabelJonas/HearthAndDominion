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
    return lerp(half3(.052, .067, .077), half3(.135, .160, .174), n);
}
TEXTURE2D(_HDHeightTex); SAMPLER(sampler_HDHeightTex); float4 _HDHeightParams; // x: 1 / map size, y: half map size, z: size of one sample in uv
TEXTURE2D(_HDCoverTex); TEXTURE2D(_HDTintTex); SAMPLER(sampler_HDCoverTex);
float2 HDMapUV(float2 xz) { float2 uv = (xz + _HDHeightParams.y) * _HDHeightParams.x; return uv * (1 - _HDHeightParams.z) + _HDHeightParams.z * .5; }
float HDHeight(float2 xz) { float2 uv = HDMapUV(xz); if (any(uv < 0) || any(uv > 1)) return -30; return SAMPLE_TEXTURE2D_LOD(_HDHeightTex, sampler_HDHeightTex, uv, 0).r; }
float3 HDGroundNormal(float2 xz) { const float e = 2.5; return normalize(float3(HDHeight(xz - float2(e, 0)) - HDHeight(xz + float2(e, 0)), 2 * e, HDHeight(xz - float2(0, e)) - HDHeight(xz + float2(0, e)))); }
// Shadows of clouds that drift over the land: 0 sunny, 1 under a cloud
half HDClouds(float2 xz) { float2 q = xz * .0046 + _Time.y * float2(.013, .007); float n = HDNoise(q) * .58 + HDNoise(q * 2.3 + 7) * .29 + HDNoise(q * 5.3 + 3) * .13; return smoothstep(.43, .70, n); }
// Banks of mist that creep over the sea and the low land
half HDVapour(float3 ws) { half low = smoothstep(10, 1, ws.y); if (low <= 0) return 0; float n = HDNoise(ws.xz * .012 + _Time.y * float2(.021, .012)) * .62 + HDNoise(ws.xz * .034 - _Time.y * float2(.014, .023)) * .38; return smoothstep(.5, .84, n) * low; }
// Heavy air between the camera and far places. It begins behind the middle of the picture, so that looking from high above stays clear.
half3 HDHaze(half3 c, float3 ws)
{
    float3 d = ws - _WorldSpaceCameraPos; float l = length(d); half a = 1 - exp(-max(0, l - 1.3 * abs(_WorldSpaceCameraPos.y) - 25) * .0021); half glow = pow(saturate(dot(d / l, _MainLightPosition.xyz) * .5 + .5), 5);
    return lerp(lerp(c, half3(.235, .262, .275), HDVapour(ws) * .26), lerp(half3(.27, .305, .325), half3(.55, .455, .35), glow * .5), a * .78);
}
half3 HDApplyFog(half3 c, float3 ws)
{
    half2 f = HDFog(ws); c = HDHaze(c, ws); half l = dot(c, half3(.2126, .7152, .0722));
    half3 remembered = lerp(l.xxx, c, .35) * half3(.40, .45, .52);
    c = lerp(remembered, c, smoothstep(.1, .9, f.x));
    return lerp(HDMist(ws), c, smoothstep(.25, .85, f.y));
}
#endif
