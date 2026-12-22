#ifndef HD_LIGHT_INCLUDED
#define HD_LIGHT_INCLUDED
// One light for the whole world: warm sun with cloud shadows, cool sky, warm light from the ground, a bright rim.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
struct HDSurface { half3 albedo; half3 normal; half occlusion; half wrap; half translucent; half smoothness; half metallic; half rim; };
half3 HDSky(half3 r) { half up = saturate(r.y); half3 c = lerp(half3(.72, .82, .88), half3(.16, .38, .68), pow(up, .55)); half s = saturate(dot(r, _MainLightPosition.xyz)); return c + half3(1, .7, .4) * (pow(s, 8) * .35); }
half3 HDShade(HDSurface s, float3 ws, float4 cs)
{
    half3 v = GetWorldSpaceNormalizeViewDir(ws); half3 n = s.normal; Light sun = GetMainLight(TransformWorldToShadowCoord(ws), ws, half4(1, 1, 1, 1));
    half lit = sun.shadowAttenuation * (1 - .55 * HDClouds(ws.xz)), ao = s.occlusion, aoSun = 1;
    #if defined(_SCREEN_SPACE_OCCLUSION)
        AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(cs)); ao *= f.indirectAmbientOcclusion; aoSun = f.directAmbientOcclusion;
    #endif
    half nl = dot(n, sun.direction), diffuse = saturate((nl + s.wrap) / (1 + s.wrap)); diffuse *= diffuse * .25 + .75;
    half3 light = sun.color * (diffuse * lit * aoSun);
    half3 ambient = (SampleSH(n) + half3(.17, .13, .07) * saturate(.55 - n.y * .6)) * ao;
    half behind = pow(saturate(dot(-v, sun.direction) * .55 + .45), 2); light += sun.color * half3(1.05, 1.0, .55) * (s.translucent * lit * (saturate(-nl) * .55 + behind * .5));
    half3 c = s.albedo * (light + ambient) * (1 - s.metallic * .65);
    half3 h = normalize(v + sun.direction); half spec = pow(saturate(dot(n, h)), exp2(2 + 8 * s.smoothness)) * s.smoothness * s.smoothness * (1 + 6 * s.smoothness);
    c += lerp(half3(.35, .35, .35), s.albedo * 2.4, s.metallic) * sun.color * (spec * lit);
    half edge = pow(1 - saturate(dot(n, v)), 4); half3 r = reflect(-v, n); c += lerp(half3(1, 1, 1) * edge * .5 * s.smoothness, s.albedo * 1.2, s.metallic) * HDSky(r) * ao;
    c += HDSky(n) * s.albedo * (edge * s.rim * saturate(n.y * .5 + .6) * ao); return c;
}
#define HD_LIGHT_KEYWORDS
#endif
