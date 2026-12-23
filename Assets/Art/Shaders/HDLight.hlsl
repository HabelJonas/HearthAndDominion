#ifndef HD_LIGHT_INCLUDED
#define HD_LIGHT_INCLUDED
// One light for the whole world: a low pale sun behind drifting clouds, a grey sky, little light from the ground, a thin rim. Every colour is muted here, only what glows by itself keeps its strength.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
struct HDSurface { half3 albedo; half3 normal; half occlusion; half wrap; half translucent; half smoothness; half metallic; half rim; };
half3 HDSky(half3 r) { half up = saturate(r.y); half3 c = lerp(half3(.50, .54, .56), half3(.15, .20, .245), pow(up, .55)); half s = saturate(dot(r, _MainLightPosition.xyz)); return c + half3(.9, .68, .45) * (pow(s, 8) * .22); }
half3 HDMute(half3 c) { return lerp(dot(c, half3(.2126, .7152, .0722)).xxx, c, .82) * half3(.98, .97, .96); }
half3 HDShade(HDSurface s, float3 ws, float4 cs)
{
    s.albedo = HDMute(s.albedo); half3 v = GetWorldSpaceNormalizeViewDir(ws); half3 n = s.normal; Light sun = GetMainLight(TransformWorldToShadowCoord(ws), ws, half4(1, 1, 1, 1));
    half lit = sun.shadowAttenuation * (1 - .32 * HDClouds(ws.xz)), ao = s.occlusion, aoSun = 1;
    #if defined(_SCREEN_SPACE_OCCLUSION)
        AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(cs)); ao *= f.indirectAmbientOcclusion; aoSun = f.directAmbientOcclusion;
    #endif
    half nl = dot(n, sun.direction), diffuse = saturate((nl + s.wrap) / (1 + s.wrap)); diffuse *= diffuse * .25 + .75;
    half3 light = sun.color * (diffuse * lit * aoSun);
    half3 ambient = (SampleSH(n) + half3(.075, .060, .042) * saturate(.55 - n.y * .6)) * ao;
    half behind = pow(saturate(dot(-v, sun.direction) * .55 + .45), 2); light += sun.color * half3(.92, .88, .55) * (s.translucent * lit * (saturate(-nl) * .55 + behind * .5));
    half3 c = s.albedo * (light + ambient) * (1 - s.metallic * .65);
    half3 h = normalize(v + sun.direction); half spec = pow(saturate(dot(n, h)), exp2(2 + 8 * s.smoothness)) * s.smoothness * s.smoothness * (1 + 6 * s.smoothness);
    c += lerp(half3(.35, .35, .35), s.albedo * 2.4, s.metallic) * sun.color * (spec * lit);
    half edge = pow(1 - saturate(dot(n, v)), 4); half3 r = reflect(-v, n); c += lerp(half3(1, 1, 1) * edge * .5 * s.smoothness, s.albedo * 1.2, s.metallic) * HDSky(r) * ao;
    c += HDSky(n) * s.albedo * (edge * s.rim * saturate(n.y * .5 + .6) * ao); return c;
}
#define HD_LIGHT_KEYWORDS
#endif
