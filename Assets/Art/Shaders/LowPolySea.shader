// The sea: clear in the shallows with the bed shining through, deep blue further out, moving surf along every shore, foam around hulls and piers, and a path of sun glitter.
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
            #pragma target 3.5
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
                p.y += w * _WaveHeight * saturate(d * .2 + .08); o.positionWS = p; o.positionCS = TransformWorldToHClip(p); o.screen = ComputeScreenPos(o.positionCS); return o;
            }
            float Ripple(float2 q) { float t = _Time.y; return HDNoise(q * .105 + t * float2(.17, .11)) * 1.7 + HDNoise(q * .27 - t * float2(.21, .29)) * .7 + HDNoise(q * .71 + t * float2(.5, -.37)) * .24 + HDNoise(q * 1.9 - t * float2(.7, .5)) * .07; }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS; float2 q = p.xz; float3 v = GetWorldSpaceNormalizeViewDir(p); float away = length(_WorldSpaceCameraPos - p), calm = saturate(1.35 - away / 620); const float e = .55; float at = Ripple(q);
                float3 facet = normalize(cross(ddy(p), ddx(p))); facet = facet.y < 0 ? -facet : facet; float3 n = normalize(float3(at - Ripple(q + float2(e, 0)), e * 2.1, at - Ripple(q + float2(0, e))) * float3(calm, 1, calm)); n = normalize(n + facet * float3(1, 0, 1) * _Facets * 1.6);

                float2 uv = i.screen.xy / i.screen.w; float self = i.screen.w; float2 bent = uv + n.xz * .035 * saturate(24 / self); float behind = LinearEyeDepth(SampleSceneDepth(bent), _ZBufferParams); if (behind < self) { bent = uv; behind = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
                float hull = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - self, bed = -HDHeight(q); float down = max(0, bed) * (.85 + .3 * HDNoise(q * .035)), thick = min((behind - self) * max(.35, v.y), down + 6);
                half3 scene = SampleSceneColor(bent); half3 passes = exp(-max(0, thick) * half3(.42, .235, .225) / _Clear);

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
                c = lerp(c, half3(.74, .78, .79) * (sun.color * lit * .42 + SampleSH(half3(0, 1, 0)) * .95), foam); return half4(HDApplyFog(c, p), 1);
            }
            ENDHLSL
        }
    }
}
