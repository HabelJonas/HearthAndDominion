// Smooth island ground: painted grass, sand, rock and trodden earth, blended by height, slope and wear.
// The tint map colours the grass, the cover map brings forest floor, dry meadows, marsh and gravel. The ground rises out of the sea mist when it is explored.
Shader "HearthAndDominion/Ground"
{
    Properties
    {
        [NoScaleOffset] _Grass ("Grass (128 grey is neutral, A height)", 2D) = "gray" {}
        [NoScaleOffset] _Sand ("Sand (A height)", 2D) = "white" {}
        [NoScaleOffset] _Rock ("Rock (A height)", 2D) = "gray" {}
        [NoScaleOffset] _Dirt ("Dirt (A height)", 2D) = "gray" {}
        _Relief ("Relief", Range(0, 2)) = .55
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Relief;
        CBUFFER_END
        #include "HDCommon.hlsl"
        float3 WorldPosition(float3 p) { float3 ws = TransformObjectToWorld(p); ws.y = lerp(min(ws.y, -4), ws.y, smoothstep(.15, .95, HDFog(ws).y)); return ws; }
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "HDLight.hlsl"
            TEXTURE2D(_Grass); TEXTURE2D(_Sand); TEXTURE2D(_Rock); TEXTURE2D(_Dirt); SAMPLER(sampler_Grass);

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; o.positionWS = WorldPosition(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 Tex(TEXTURE2D(t), float2 uv) { return SAMPLE_TEXTURE2D(t, sampler_Grass, uv); }
            // light that dances on the sea bed
            half Caustics(float2 q) { float t = _Time.y * .55; q *= 1.7; float2 w = float2(HDNoise(q * .5 + t), HDNoise(q * .5 - t + 9)); float a = HDNoise(q * .9 + w * 1.6 + t * .6), b = HDNoise(q * 1.05 - w * 1.4 - t * .5 + 31); return pow(saturate(1 - abs(a - b) * 6.5), 4); }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS; half3 n = normalize(i.normalWS); float2 q = p.xz; float2 r = float2(q.x * .8 - q.y * .6, q.x * .6 + q.y * .8);
                float broad = HDNoise(q * .045), fine = HDNoise(q * .23), tiny = HDNoise(q * 1.1); float2 uv = HDMapUV(q);
                half4 cover = SAMPLE_TEXTURE2D(_HDCoverTex, sampler_HDCoverTex, uv + (float2(fine, tiny) - .5) * .0016); half3 tint = SRGBToLinear(SAMPLE_TEXTURE2D(_HDTintTex, sampler_HDCoverTex, uv).rgb);
                half4 g1 = Tex(_Grass, q / 9.5), g2 = Tex(_Grass, r / 23); half4 g = lerp(g1, g2, .38); half detail = lerp(1, dot(LinearToSRGB(g.rgb) * 2, .333), .75);
                half3 grass = tint * detail * lerp(half3(.80, .88, .90), half3(1.12, 1.04, .90), broad); if (_HDDry > 0) grass = lerp(grass, dot(grass, half3(.3, .55, .15)) * half3(1.42, 1.02, .58), _HDDry * (.34 + .3 * fine));
                half4 sand = Tex(_Sand, r / 11), dirt = Tex(_Dirt, q / 6), d2 = Tex(_Dirt, r / 13);

                half slope = 1 - n.y, wear = HDWear(q);
                half forest = smoothstep(.25, .75, cover.r + (d2.a - .5) * .5 + (fine - .5) * .25), dry = smoothstep(.2, .85, cover.g + (g.a - .5) * .5), high = smoothstep(11, 15, p.y), wet = smoothstep(.25, .8, cover.b + (fine - .5) * .3) * (1 - high), gravel = smoothstep(.52, .85, cover.a + (dirt.a - .5) * .45 + (tiny - .5) * .3);
                half dirtAmount = smoothstep(.3, .62, wear + (dirt.a - .5) * .35 + (fine - .5) * .3 - (g.a - .5) * .25);
                half sandAmount = smoothstep(.55, -.45, (p.y - 1.75 - (fine - .5) * 1.1 - (broad - .5) * .8) * 1.3 + (g.a - .5) * .9) * (1 - wet * .75);
                half rockAmount = smoothstep(.21, .33, slope - .16 * smoothstep(5, 2.2, p.y) + (fine - .5) * .06 + (tiny - .5) * .03);

                half3 c = grass; half h = g.a * .8;
                c = lerp(c, c * half3(1.22, 1.02, .78) + half3(.010, .006, .001), dry * .6); // straw and heath
                half3 litter = lerp(half3(.080, .064, .043), half3(.150, .108, .066), d2.a) * lerp(.85, 1.2, tiny); litter = lerp(litter, half3(.050, .075, .032), smoothstep(.45, .75, HDNoise(q * .37 + 5)) * .7); if (_HDDry > 0) litter = lerp(litter, lerp(half3(.155, .062, .020), half3(.235, .140, .040), HDNoise(q * 2.3 + 40)) * lerp(.6, 1.15, d2.a), _HDDry * smoothstep(.36, .62, HDNoise(q * .83 + 9) * .6 + tiny * .4) * .8); c = lerp(c, litter, forest * .86); h = lerp(h, d2.a * .7, forest);
                c = lerp(c, half3(.046, .056, .034) * lerp(.8, 1.3, g.a), wet * .8);
                c = lerp(c, lerp(half3(.19, .184, .172), half3(.32, .310, .290), dirt.a) * lerp(.85, 1.15, tiny), gravel * .7); h = lerp(h, dirt.a, gravel * .7);
                half3 beach = lerp(dot(sand.rgb, half3(.3, .59, .11)).xxx, sand.rgb, .40) * half3(.76, .75, .73) * lerp(.92, 1.08, HDNoise(float2(q.x * .35 + q.y * .1, q.y * .9))); c = lerp(c, beach, sandAmount); h = lerp(h, sand.a * .35, sandAmount);
                half3 path = lerp(half3(.140, .102, .070), half3(.275, .212, .150), dirt.a); c = lerp(c, path * lerp(1, 1.2, sandAmount), dirtAmount * lerp(.92, .5, sandAmount)); h = lerp(h, dirt.a * .5, dirtAmount);

                // cliffs: broad facets with layers of stone, moss on every ledge
                float3 dx = ddx(p), dy = ddy(p); half3 facet = normalize(cross(dy, dx)); facet = facet.y < 0 ? -facet : facet; half3 cliff = normalize(lerp(n, facet, .72));
                float strata = p.y * .62 + HDNoise(q * .06) * 3 + dot(facet.xz, float2(.7, .4)) * .6; half layer = HDNoise(float2(strata * 1.7, dot(q, float2(.03, .04)))), band = HDNoise(float2(strata * .5, dot(q, float2(.05, .02)) + 9));
                half3 stone = lerp(half3(.165, .156, .150), half3(.37, .348, .322), layer * .42 + band * .58); stone *= lerp(.82, 1.16, HDNoise(p.xz * .3 + p.y * .4)); stone = lerp(stone, half3(.17, .185, .20), smoothstep(20, 34, p.y) * .5);
                stone = lerp(stone, grass * .9, smoothstep(.70, .88, n.y + (tiny - .5) * .22 + (fine - .5) * .12) * .75); c = lerp(c, stone, rockAmount); h = lerp(h, layer, rockAmount);
                half snow = smoothstep(.35, .6, cover.b + (fine - .5) * .35) * high * smoothstep(.56, .36, slope + (tiny - .5) * .1 + (1 - facet.y) * .12); c = lerp(c, half3(.60, .645, .69), snow);

                // the wet edge, and the sea bed below it
                half under = smoothstep(.15, -.5, p.y); c *= lerp(half3(.60, .60, .62), 1, smoothstep(.02, .8, p.y + (fine - .5) * .35)); c = lerp(c, c * half3(.95, 1.02, 1) + .02, under);

                // winter: snow that the wind has combed. It leaves cliffs bare up to their ledges, lies thin under trees, and turns to slush where people walk
                half white = HDSnow(q, 0), clean = 0;
                if (white > 0)
                {
                    float comb = HDSwell(float2(q.x * .33 + q.y * .165, q.y * .92 - q.x * .46)) * .66 + HDSwell(float2(q.x * .82 + q.y * .45, q.y * 2.2 - q.x * 1.08) + 7) * .34; half trod = smoothstep(.20, .56, wear + (fine - .5) * .26 + (tiny - .5) * .16);
                    half lies = white * max(smoothstep(.37, .23, slope + (tiny - .5) * .09), rockAmount * smoothstep(.68, .84, facet.y + (tiny - .5) * .24) * .92); lies *= smoothstep(.06, .5, p.y + (fine - .5) * .45) * (1 - forest * smoothstep(.45, .72, HDNoise(q * .57 + 23) * .7 + tiny * .3) * .62);
                    half3 pure = HDWhite * lerp(.90, 1.06, comb) * lerp(half3(.97, .985, 1), half3(1.02, 1, .98), broad), slush = lerp(path * .62, half3(.33, .345, .36), smoothstep(.2, .85, tiny * .5 + fine * .5)); clean = lies * (1 - trod);
                    c = lerp(c, lerp(pure, slush, trod), lies * lerp(1, .78, trod)); h = lerp(h, .56 + comb * .30, clean);
                }

                // the relief: with _fine, or Vulkan takes one slope for every four pixels and the ground turns coarse
                float3 cx = cross(dy, n), cy = cross(n, dx); float det = dot(dx, cx); half near = saturate(1.6 - length(_WorldSpaceCameraPos - p) / 190);
                float3 grad = sign(det) * (ddx_fine(h) * cx + ddy_fine(h) * cy) * _Relief * near * (1 - rockAmount); half3 bumped = normalize(max(abs(det), 1e-5) * n - clamp(grad, -abs(det) * .8, abs(det) * .8)); bumped = normalize(lerp(bumped, cliff, rockAmount));

                HDSurface s = (HDSurface)0; s.albedo = c; s.normal = bumped; s.occlusion = lerp(1, .74 + .26 * saturate(h * 1.6), .7) * lerp(1, .8, forest * .7); s.wrap = .08; s.smoothness = max(max(wet * .55, (1 - smoothstep(0, .7, p.y)) * .5) * (1 - clean), clean * .16) * (1 - under); s.rim = .25;
                half3 lit = HDShade(s, p, i.positionCS); lit += c * _MainLightColor.rgb * Caustics(q * .55) * smoothstep(-.15, -.9, p.y) * smoothstep(-9, -2, p.y) * .16; return half4(HDApplyFog(lit, p), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(Attributes v) : SV_POSITION { return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(WorldPosition(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS), _LightDirection))); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Attributes v) : SV_POSITION { return TransformWorldToHClip(WorldPosition(v.positionOS.xyz)); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes v) { Varyings o; o.positionCS = TransformWorldToHClip(WorldPosition(v.positionOS.xyz)); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
