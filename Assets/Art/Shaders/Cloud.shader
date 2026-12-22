// Dust, smoke and spray: faceted puffs that are thin at the edge, soft where they touch the ground, and lit by the sun. Drawn instanced, colour and thickness per puff.
Shader "HearthAndDominion/Cloud"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "HDCommon.hlsl"
            UNITY_INSTANCING_BUFFER_START(Puff)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Puff)
            UNITY_INSTANCING_BUFFER_END(Puff)
            struct Attributes { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 flat : TEXCOORD1; half3 round : TEXCOORD2; float4 tint : TEXCOORD3; float size : TEXCOORD4; };
            Varyings Vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionWS = TransformObjectToWorld(v.p.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.flat = TransformObjectToWorldNormal(v.n); float3 r = o.positionWS - TransformObjectToWorld(float3(0, 0, 0)); o.size = length(r); o.round = r / max(o.size, 1e-4); o.tint = UNITY_ACCESS_INSTANCED_PROP(Puff, _Puff); return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS), n = normalize(i.flat + i.round * .8); half thin = smoothstep(.34, .98, dot(normalize(i.round), v));
                float behind = LinearEyeDepth(LoadSceneDepth(uint2(i.positionCS.xy)), _ZBufferParams) - LinearEyeDepth(i.positionCS.z, _ZBufferParams); half soft = saturate(behind / (i.size * .9 + .05));
                half3 light = _MainLightColor.rgb * (saturate(dot(n, _MainLightPosition.xyz) * .6 + .4) * .62) + SampleSH(n) * .95; return half4(HDApplyFog(i.tint.rgb * light, i.positionWS), i.tint.a * thin * soft);
            }
            ENDHLSL
        }
    }
}
