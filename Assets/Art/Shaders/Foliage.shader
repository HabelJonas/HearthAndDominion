// Trees, bushes and ferns, drawn in large groups. Crowns are lit as soft round volumes, leaves let the sun shine through and gusts of wind run over the forest.
// In autumn leaves turn and fall one by one (_Turns 1); what stays green does neither, and what only withers keeps its leaves (_Turns .5). The bare branches are models of their own, which only show when the leaves fall (_Turns .2, World/Forest.cs).
Shader "HearthAndDominion/Foliage"
{
    Properties
    {
        _Sway ("Wind", Range(0, 2)) = 1
        _Round ("Soft Volume", Range(0, 1)) = .5
        _Through ("Sun Through Leaves", Range(0, 2)) = .38
        _Vary ("Colour Variation", Range(0, 1)) = 1
        _Turns ("Turns In Autumn", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Sway, _Round, _Through, _Vary, _Turns;
        CBUFFER_END
        #include "HDCommon.hlsl"
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        half Leaf(half3 c, float3 p) { half green = saturate((c.g - max(c.r * .82, c.b)) * 9); return saturate(max(green, step(.9, p.y) * saturate(length(p.xz) - .55))); }
        half Withers(half3 c) { return max(saturate((c.g - max(c.r * .82, c.b)) * 9), smoothstep(.55, .64, (c.r - c.b) / max(c.r, 1e-3))); } // leaves are green or a strong brown, bark is grey
        // Leaves fall face by face: every corner of a face has the same normal, so all of them roll the same dice.
        float3 Shed(Attributes v)
        {
            float3 p = v.positionOS.xyz; if (_Turns > .1 && _Turns < .3) return _HDYear.z > 0 ? p : float3(0, -.6, 0); if (_Turns < .9 || _HDYear.z <= 0) return p; float3 root = TransformObjectToWorld(float3(0, 0, 0)); float dice = HDHash(v.normalOS.xz * 31.7 + v.normalOS.y * 17.3) * .72 + HDHash(root.xz * .61) * .28;
            return dice < _HDYear.z * 1.02 && Withers(SRGBToLinear(v.color.rgb)) > .3 ? float3(0, -.6, 0) : p;
        }
        float3 WorldPosition(float3 p)
        {
            float3 ws = TransformObjectToWorld(p), root = TransformObjectToWorld(float3(0, 0, 0)); float t = _Time.y, high = max(0, p.y);
            float gust = HDNoise(root.xz * .021 - t * float2(.23, .15)); float lean = (.25 + gust * 1.2) * high * high * .0042 * _Sway;
            ws.xz += float2(.86, .5) * lean * (1 + .35 * sin(t * 1.4 + root.x * .3)) + float2(sin(t * 1.9 + root.x + p.y * .6), cos(t * 1.6 + root.z + p.y * .5)) * high * .006 * _Sway;
            float leaf = saturate(length(p.xz) - .45) * _Sway; ws += float3(sin(t * 3.1 + p.x * 2.1 + root.z), sin(t * 2.7 + p.z * 2.3 + root.x), cos(t * 3.3 + p.z * 1.9)) * leaf * (.014 + .03 * gust);
            ws.y = lerp(min(ws.y, -4), ws.y, smoothstep(.15, .95, HDFog(root).y)); return ws;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_instancing
            #include "HDLight.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half3 color : TEXCOORD2; half4 crown : TEXCOORD3; half2 snow : TEXCOORD4; };
            Varyings Vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); float3 p = Shed(v), root = TransformObjectToWorld(float3(0, 0, 0)); o.positionWS = WorldPosition(p); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                half3 c = SRGBToLinear(v.color.rgb); half dice = HDHash(root.xz * .37), broad = HDNoise(root.xz * .028); half leaf = Leaf(c, v.positionOS.xyz);
                c *= lerp(1, lerp(half3(.76, .88, .94), half3(1.12, 1.02, .82), saturate(dice * .55 + broad * .6 - .08)), leaf * _Vary);
                if (_HDYear.y > 0 && _Turns > .3) { half turned = saturate(_HDYear.y * 1.7 - dice * .7) * Withers(SRGBToLinear(v.color.rgb)), lum = dot(c, half3(.3, .55, .15)); half3 hue = dice < .34 ? half3(1.75, .98, .22) : dice < .72 ? half3(1.85, .74, .20) : half3(1.45, .88, .42); c = lerp(c, lum * hue * 1.12, turned * .9); } o.color = c; o.snow = _HDYear.x > 0 ? half2(HDHash(v.normalOS.xz * 23.9 + v.normalOS.y * 41.3 + root.xz * .13), HDSnow(root.xz, 1)) : 0; o.crown = half4(normalize(TransformObjectToWorldDir(float3(p.x, max(.2, p.y * .32 - .6), p.z) + 1e-4, false)), leaf); return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS), n = normalize(i.normalWS); n = dot(n, v) < 0 ? -n : n; half leaf = i.crown.w; n = normalize(lerp(n, normalize(i.crown.xyz), _Round * leaf));
                half3 c = i.color; half up = normalize(i.normalWS).y * (dot(normalize(i.normalWS), v) < 0 ? -1 : 1), white = 0;
                if (_HDYear.x > 0) { white = smoothstep(-.03, .03, up + (i.snow.x - .5) * .46 - lerp(1.3, .48 - .11 * _HDIce.w, i.snow.y)); c = lerp(c * lerp(1, half3(.80, .86, .88), _HDYear.x), HDWhite * lerp(.90, 1.04, frac(i.snow.x * 7)), white); } // face by face, so that it stays crisp
                HDSurface s = (HDSurface)0; s.albedo = c; s.normal = n; s.occlusion = 1; s.wrap = .35 * leaf; s.translucent = _Through * leaf * (1 - white); s.smoothness = .12; s.rim = 1.1;
                return half4(HDApplyFog(HDShade(s, i.positionWS, i.positionCS), i.positionWS), 1);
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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); float3 n = TransformObjectToWorldNormal(v.normalOS); n = dot(n, _LightDirection) < 0 ? -n : n; return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(WorldPosition(Shed(v)), n, _LightDirection))); }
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
            #pragma multi_compile_instancing
            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformWorldToHClip(WorldPosition(Shed(v))); }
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
            #pragma multi_compile_instancing
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionWS = WorldPosition(Shed(v)); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 Frag(Varyings i) : SV_Target { half3 n = normalize(i.normalWS); n = dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS)) < 0 ? -n : n; return half4(n, 0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
