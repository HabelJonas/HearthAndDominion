// The sea: clear in the shallows with the bed shining through, deep blue further out, moving surf along every shore, foam around hulls and piers, and a path of sun glitter.
// In winter it freezes from the shores outwards: single floes first, which grow until they touch. Before the ice breaks the cracks between them open again.
Shader "HearthAndDominion/Low Poly Sea"
{
    Properties
    {
        _Shallow ("Shallow", Color) = (.29, .40, .385, 1)
        _Mid ("Mid", Color) = (.15, .265, .295, 1)
        _Deep ("Deep", Color) = (.086, .172, .212, 1)
        _WaveHeight ("Wave Height", Range(0, 2)) = .55
        _Clear ("Clearness", Range(.1, 3)) = .55
        _Facets ("Facets", Range(0, 1)) = .35
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "HDCommon.hlsl"
            #include "HDLight.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Mid, _Deep;
                half _WaveHeight, _Clear, _Facets;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float4 screen : TEXCOORD1; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o; float3 p = TransformObjectToWorld(positionOS.xyz); float t = _Time.y, h = HDHash(positionOS.xz) * 6.283, d = -HDHeight(p.xz);
                float w = sin(p.x * .085 + p.z * .05 + t * .9) * .45 + sin(p.z * .115 - p.x * .06 + t * .7) * .4 + sin(p.x * .21 + p.z * .19 - t * 1.3) * .16 + sin(t * 1.3 + h) * .22;
                p.y += w * _WaveHeight * saturate(d * .2 + .08); if (_HDIce.x > 0) p.y = lerp(p.y, .1, saturate((_HDIce.x - HDShore(p.xz)) / 24 + .25) * (1 - _HDIce.z)); o.positionWS = p; o.positionCS = TransformWorldToHClip(p); o.screen = ComputeScreenPos(o.positionCS); return o;
            }
            float Ripple(float2 q) { float t = _Time.y; return HDNoise(q * .105 + t * float2(.17, .11)) * 1.7 + HDNoise(q * .27 - t * float2(.21, .29)) * .7 + HDNoise(q * .71 + t * float2(.5, -.37)) * .24 + HDNoise(q * 1.9 - t * float2(.7, .5)) * .07; }
            float Depth(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
            half3 Below(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, ClampAndScaleUVForBilinear(UnityStereoTransformScreenSpaceTex(uv), _CameraOpaqueTexture_TexelSize.xy), 0).rgb; }
            // Floes: distance to the next crack, a random number, and the middle of the floe, all in the size of one floe
            float2 Seat(float2 cell) { return cell + (HDLean((int2)cell) * .42 + .5); }
            float4 Floe(float2 p)
            {
                float2 n = floor(p), mid = 0, to = 0; float best = 99, edge = 99; int i;
                [unroll] for (i = 0; i < 9; i++) { float2 g = float2(i % 3 - 1, i / 3 - 1), r = Seat(n + g) - p; float d = dot(r, r); if (d < best) { best = d; to = r; mid = g; } }
                [unroll] for (i = 0; i < 25; i++) { if (i == 0 || i == 4 || i == 12 || i == 20 || i == 24) continue; float2 r = Seat(n + mid + float2(i % 5 - 2, i / 5 - 2)) - p, e = r - to; edge = min(edge, dot(to + r, e) * .5 / max(length(e), 1e-3)); }
                return float4(edge, HDLean((int2)(n + mid) + 91).x * .5 + .5, p + to);
            }
            // The colour of the ice, and in alpha where there is some
            half4 Ice(float3 p, float3 dx, float3 dy, float hull, float bed, float4 cs)
            {
                const float wide = 15; float2 q = p.xz - float2(5, 3) * _HDIce.z, w = float2(q.x * .79 + q.y * .61, q.y * .79 - q.x * .61); float thin = _HDIce.y, px = (length(dx.xz) + length(dy.xz)) * .5; float4 f = Floe(q / wide + (HDSwell(q * .10) - .5) * .16); float here = HDShore(p.xz);
                float grown = (_HDIce.x - HDShore(f.zw * wide) + (f.y - .5) * 15) / 19, gap = lerp(.75, -.02, smoothstep(0, 1, grown)); if (thin > 0) gap = max(gap, thin * thin * (.020 + .055 * f.y)) + _HDIce.z * (.22 + .5 * f.y); gap *= smoothstep(0, 5, here + _HDIce.z * 9); half solid = grown <= 0 ? 0 : smoothstep(gap - px / wide, gap + px / wide, f.x + 1e-4); if (solid <= 0) return 0;

                // snow that the wind has blown over the floes: long drifts with bare ice between them
                half age = saturate(grown * .16), foot = smoothstep(5, .8, here), hard = _HDIce.w; float drift = HDSwell(w * float2(.040, .125)) * .60 + HDSwell(w * float2(.13, .34) + 9) * .28 + HDSwell(w * float2(.55, 1.05) + 21) * .12;
                float cover = .40 + (f.y - .5) * .13 - age * .10 - hard * .05 + thin * .08; half snowy = max(smoothstep(cover, cover + .055, drift), foot * .85) * saturate(_HDYear.x * 1.3 + foot * _HDYear.x);
                half ridge = smoothstep(.085, .035, f.x + (HDSwell(q * .8) - .5) * .07) * smoothstep(.50, .60, HDSwell(q * .024 + 50)) * hard * saturate(grown - .6), seam = smoothstep(.030 + px / wide, .008, f.x) * saturate(grown) * (1 - ridge);
                float4 k = snowy < .99 && px < .5 ? Floe(q / 4.7 + 31) : 1; half hair = smoothstep(.035 + px / 5, .006, k.x) * step(.45, k.y) * saturate(1.6 - px * 2.2);

                half3 clear = lerp(half3(.070, .128, .158), half3(.165, .262, .305), HDSwell(q * .07 + 2) * .55 + f.y * .45) * lerp(1.25, .85, saturate(bed * .09)); clear = lerp(clear, half3(.34, .43, .47), hair * .5 + smoothstep(.10, .03, f.x) * .20); clear *= 1 - .3 * thin;
                half3 white = HDWhite * lerp(.88, 1.05, smoothstep(.3, .75, drift)) * lerp(.955, 1.02, f.y), c = lerp(clear, white, snowy * .95); c = lerp(c, half3(.050, .090, .114), seam * lerp(.85, .5, snowy)); half3 n = half3((f.y - .5) * .05, 1, (frac(f.y * 7) - .5) * .05); float h = snowy * (.16 + .55 * drift) + smoothstep(gap, gap + .035, f.x) * .55 * saturate(thin * 2 + 1 - grown) + foot * HDSwell(q * .9 + 5) * .5;
                if (ridge > .01) { float4 b = Floe(q / 1.7 + 77); half3 block = lerp(half3(.30, .41, .48), HDWhite * 1.04, smoothstep(.25, .65, b.y)) * lerp(.45, 1, smoothstep(.0, .10 + px, b.x)); c = lerp(c, block, ridge); n.xz += (half2(b.y, frac(b.y * 13)) - .5) * 1.5 * ridge * saturate(1.3 - px * 1.6); h *= 1 - ridge; } // where floes push against each other they break into blocks
                c = lerp(c, half3(.060, .105, .130), smoothstep(1.0, .1, hull) * step(1.2, bed) * .75);

                n = normalize(n); float3 cx = cross(dy, n), cy = cross(n, dx); float det = dot(dx, cx); half near = saturate(1.6 - length(_WorldSpaceCameraPos - p) / 230); float3 grad = sign(det) * (ddx_fine(h) * cx + ddy_fine(h) * cy) * near * .8; n = normalize(max(abs(det), 1e-5) * n - clamp(grad, -abs(det) * .9, abs(det) * .9));
                HDSurface s = (HDSurface)0; s.albedo = c; s.normal = n; s.occlusion = 1; s.wrap = .10; s.smoothness = lerp(.62, .14, max(snowy, ridge)) * (1 - seam * .5); s.rim = .3; return half4(HDShade(s, p, cs), solid);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS; float2 q = p.xz; float3 dx = ddx(p), dy = ddy(p); half4 ice = 0;
                if (_HDIce.x > 0) { ice = Ice(p, dx, dy, Depth(i.screen.xy / i.screen.w) - i.screen.w, -HDHeight(q), i.positionCS); if (ice.a > .999) return half4(HDApplyFog(ice.rgb, p), 1); }
                float3 v = GetWorldSpaceNormalizeViewDir(p); float away = length(_WorldSpaceCameraPos - p), calm = saturate(1.35 - away / 620); const float e = .55; float at = Ripple(q);
                float3 facet = normalize(cross(dy, dx)); facet = facet.y < 0 ? -facet : facet; float3 n = normalize(float3(at - Ripple(q + float2(e, 0)), e * 2.1, at - Ripple(q + float2(0, e))) * float3(calm, 1, calm)); n = normalize(n + facet * float3(1, 0, 1) * _Facets * 1.6);

                float2 uv = i.screen.xy / i.screen.w; float self = i.screen.w; float2 bent = uv + n.xz * .035 * saturate(24 / self); float behind = Depth(bent); if (behind < self) { bent = uv; behind = Depth(uv); }
                float hull = Depth(uv) - self, bed = -HDHeight(q); float down = max(0, bed) * (.85 + .3 * HDNoise(q * .035)), thick = min((behind - self) * max(.35, v.y), down + 6);
                half3 scene = Below(bent); half3 passes = exp(-max(0, thick) * half3(.42, .235, .225) / _Clear);

                Light sun = GetMainLight(TransformWorldToShadowCoord(p), p, half4(1, 1, 1, 1)); half lit = sun.shadowAttenuation * (1 - .5 * HDClouds(q)); half3 light = sun.color * (saturate(dot(n, sun.direction)) * lit) + SampleSH(n);
                half3 body = lerp(_Shallow.rgb, _Mid.rgb, smoothstep(.3, 5.5, down)); body = lerp(body, _Deep.rgb, smoothstep(4, 19, down)); body *= .9 + .2 * HDNoise(q * .017 + 3); half3 c = lerp(body * light * .82, scene, passes * smoothstep(16, 3, down));
                c += _Shallow.rgb * light * smoothstep(.62, 1, at / 2.7) * .16 * calm; // light in the crests

                half edge = pow(1 - saturate(dot(n, v)), 5); c = lerp(c, HDSky(reflect(-v, n)) * .85, saturate(.03 + edge * .75));
                half3 h = normalize(v + sun.direction); float glint = pow(saturate(dot(normalize(n + float3(HDNoise(q * 5.6 + _Time.y * 1.4) - .5, 0, HDNoise(q * 5.6 - _Time.y * 1.4 + 5) - .5) * .17 * calm), h)), 1100); c += sun.color * glint * lit * .8;

                // surf: a thin wet edge, lace behind it, and rings that run up the beach; lakes lie still
                half still = 1 - smoothstep(.08, .3, SAMPLE_TEXTURE2D(_HDCoverTex, sampler_HDCoverTex, HDMapUV(q)).b); float grain = HDNoise(q * .62 + _Time.y * .1) * .5 + HDNoise(q * 1.7 - _Time.y * .13) * .32 + HDNoise(q * 4.3) * .18, slow = HDNoise(q * .045);
                float web = abs(HDNoise(q * .85 + _Time.y * float2(.09, .05)) - HDNoise(q * .95 - _Time.y * float2(.06, .08) + 17)); half lace = 1 - smoothstep(.015, .13 + .12 * grain, web); float tide = sin(_Time.y * .8 + slow * 11);
                float run = down * 1.05 + _Time.y * .36 + slow * 6; float ring = 1 - abs(frac(run) - .5) * 2; half shore = step(.005, bed);
                half wash = 1 - smoothstep(.03, .15 + .05 * tide, down + (grain - .5) * .16), veil = lace * smoothstep(1.35 + .35 * tide, .1, down) * .62 * shore, surf = smoothstep(.58, .95, ring - (grain - .5) * 1.1) * smoothstep(2.6, .7, down) * smoothstep(.12, .5, down) * .62;
                half object = smoothstep(1.3, .05, hull / max(.25, v.y) * .75 + grain * .9) * step(1.2, bed) * .9; half crest = smoothstep(.985, 1.05, at / 2.7 + grain * .23) * .3 * saturate(down * .2) * calm;
                half foam = saturate(max(max(wash * lerp(.25, .9, still), object), max(veil, surf) * still) + crest);
                c = lerp(c, half3(.74, .78, .79) * (sun.color * lit * .42 + SampleSH(half3(0, 1, 0)) * .95), foam); c = lerp(c * lerp(1, half3(.86, .90, .93), _HDYear.x), ice.rgb, ice.a); return half4(HDApplyFog(c, p), 1);
            }
            ENDHLSL
        }
    }
}
