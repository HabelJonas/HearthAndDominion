// Trees, bushes and ferns, drawn in large groups. Crowns are lit as soft round volumes, leaves let the sun shine through and gusts of wind run over the forest.
Shader "HearthAndDominion/Foliage"
{
    Properties
    {
        _Sway ("Wind", Range(0, 2)) = 1
        _Round ("Soft Volume", Range(0, 1)) = .5
        _Through ("Sun Through Leaves", Range(0, 2)) = .38
        _Vary ("Colour Variation", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Sway, _Round, _Through, _Vary;
        CBUFFER_END
        #include "HDCommon.hlsl"
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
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
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half3 color : TEXCOORD2; half4 crown : TEXCOORD3; };
            Varyings Vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); float3 p = v.positionOS.xyz, root = TransformObjectToWorld(float3(0, 0, 0)); o.positionWS = WorldPosition(p); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                half3 c = SRGBToLinear(v.color.rgb); half green = saturate((c.g - max(c.r * .82, c.b)) * 9); half dice = HDHash(root.xz * .37), broad = HDNoise(root.xz * .028); half leaf = saturate(max(green, step(.9, p.y) * saturate(length(p.xz) - .55)));
                c *= lerp(1, lerp(half3(.76, .88, .94), half3(1.12, 1.02, .82), saturate(dice * .55 + broad * .6 - .08)), leaf * _Vary); o.color = c; o.crown = half4(normalize(TransformObjectToWorldDir(float3(p.x, max(.2, p.y * .32 - .6), p.z) + 1e-4, false)), leaf); return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS), n = normalize(i.normalWS); n = dot(n, v) < 0 ? -n : n; half leaf = i.crown.w; n = normalize(lerp(n, normalize(i.crown.xyz), _Round * leaf));
                HDSurface s = (HDSurface)0; s.albedo = i.color; s.normal = n; s.occlusion = 1; s.wrap = .35 * leaf; s.translucent = _Through * leaf; s.smoothness = .12; s.rim = 1.1;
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
            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); float3 n = TransformObjectToWorldNormal(v.normalOS); n = dot(n, _LightDirection) < 0 ? -n : n; return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(WorldPosition(v.positionOS.xyz), n, _LightDirection))); }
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
            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformWorldToHClip(WorldPosition(v.positionOS.xyz)); }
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
            Varyings Vert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionWS = WorldPosition(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 Frag(Varyings i) : SV_Target { half3 n = normalize(i.normalWS); n = dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS)) < 0 ? -n : n; return half4(n, 0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
