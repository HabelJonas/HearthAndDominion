#ifndef HD_COMMON_INCLUDED
#define HD_COMMON_INCLUDED
// Shared by all world shaders: fog of war, the time of the year, plus small noise helpers.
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
// Smooth noise for snow and ice. It shows no grid, and it is exact: HDNoise is off by a hair at the edges of its cells, which a relief would turn into dashed lines.
float2 HDLean(int2 i) { uint2 v = uint2(i) * uint2(1597334673u, 3812015801u); uint h = (v.x ^ v.y) * 1597334673u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return float2(h & 0xFFFFu, h >> 16) / 32767.5 - 1; }
float HDSwell(float2 p)
{
    float2 c = floor(p), f = p - c, u = f * f * f * (f * (f * 6 - 15) + 10); int2 i = (int2)c;
    return .5 + .72 * lerp(lerp(dot(HDLean(i), f), dot(HDLean(i + int2(1, 0)), f - float2(1, 0)), u.x), lerp(dot(HDLean(i + int2(0, 1)), f - float2(0, 1)), dot(HDLean(i + 1), f - 1), u.x), u.y);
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
// ---------- the time of the year ----------
// Set by World/SeasonView.cs. In summer, and in a match without winters, all of it is 0.
float4 _HDYear; // how white the land is, how far the leaves have turned, how many have fallen, and the number of warm places
float _HDDry; // how yellow the grass is
float4 _HDIce; // how far the ice reaches from the shores in metres, how thin it is, how far its broken floes have melted, and how hard the winter is
float4 _HDWarm[8]; // a warm place: x, z, radius, and 1 when it also melts what lies on roofs and trees
TEXTURE2D(_HDShoreTex); SAMPLER(sampler_HDShoreTex); float _HDShoreSpan; // 1 / width of that picture: it holds whole squares and can be a little wider than the world
static const half3 HDWhite = half3(.585, .630, .680);
float HDShore(float2 xz) { return SAMPLE_TEXTURE2D_LOD(_HDShoreTex, sampler_HDShoreTex, xz * _HDShoreSpan + .5, 0).r; } // metres to the closest shore
half HDThaw(float2 xz, half high)
{
    half t = 0; int n = (int)_HDYear.w; [loop] for (int i = 0; i < n; i++) { float4 w = _HDWarm[i]; t = max(t, (1 - smoothstep(w.z * .62, w.z, length(xz - w.xy))) * max(w.w, 1 - high)); } return t;
}
// How much snow lies here, from 0 to 1. It comes and goes in patches, and melts around hearths and fires. high: 0 on the ground, 1 on roofs and trees
half HDSnow(float2 xz, half high)
{
    if (_HDYear.x <= 0) return 0; float n = HDNoise(xz * .055 + 3) * .52 + HDNoise(xz * .27) * .30 + HDNoise(xz * 1.3 + 11) * .18; return smoothstep(n - .13, n + .13, _HDYear.x * 1.32 - .16 - HDThaw(xz + (n - .5) * 7, high) * 1.4);
}
// The colour of the air towards the horizon, warmer below the sun.
half3 HDAir(float3 d) { half glow = pow(saturate(dot(d, _MainLightPosition.xyz) * .5 + .5), 5); return lerp(lerp(half3(.27, .305, .325), half3(.37, .405, .435), _HDYear.x), half3(.55, .455, .35), glow * (.5 - .2 * _HDYear.x)); }
// Heavy air between the camera and far places. It begins behind the middle of the picture, so that looking from high above stays clear.
half3 HDHaze(half3 c, float3 ws)
{
    float3 d = ws - _WorldSpaceCameraPos; float l = length(d); half a = 1 - exp(-max(0, l - 1.3 * abs(_WorldSpaceCameraPos.y) - 25) * .0021);
    return lerp(lerp(c, lerp(half3(.235, .262, .275), half3(.36, .39, .42), _HDYear.x), HDVapour(ws) * .26), HDAir(d / l), a * .78);
}
// The sky: the same heavy air at the horizon, bluer and deeper further up, with thin veils of cloud.
half3 HDSky(float3 d)
{
    half up = saturate(d.y); half3 air = HDAir(d), high = lerp(half3(.115, .175, .245), half3(.245, .285, .335), _HDYear.x); float2 q = d.xz / (up + .16); float n = HDNoise(q * 1.7 + _Time.y * .012) * .6 + HDNoise(q * 4.3 - _Time.y * .009) * .4;
    return lerp(lerp(air, high, 1 - exp(-up * 3.4)), air * 1.12, smoothstep(.48, .9, n) * smoothstep(.02, .16, up) * .55);
}
// What nobody has seen yet looks exactly like the mist or the sky behind it, so that no tree and no hill gives it away.
half3 HDUnknown(float3 ws)
{
    float3 d = normalize(ws - _WorldSpaceCameraPos); half3 c = 0; if (d.y >= 0) c = HDSky(d); else c = lerp(HDMist(_WorldSpaceCameraPos + d * min(_WorldSpaceCameraPos.y / max(-d.y, .001), 4000)), HDAir(d), 1 - smoothstep(0, .27, -d.y)); return c;
}
// A place somebody has seen, but where nobody is now.
half3 HDRemember(half3 c) { return lerp(dot(c, half3(.2126, .7152, .0722)).xxx, c, .35) * half3(.40, .45, .52); }
half3 HDApplyFog(half3 c, float3 ws)
{
    half2 f = HDFog(ws); half3 near = c; c = HDHaze(c, ws); half3 remembered = HDRemember(c); half flat = smoothstep(.27, .05, (_WorldSpaceCameraPos.y - ws.y) / distance(ws, _WorldSpaceCameraPos)); if (flat > 0) remembered = lerp(remembered, HDHaze(HDRemember(near), ws), flat); // looking along the land, far places lie behind the air and not in front of it
    c = lerp(remembered, c, smoothstep(.1, .9, f.x));
    return lerp(HDUnknown(ws), c, smoothstep(.25, .85, f.y));
}
#endif
