Shader "HearthAndDominion/Bars"
{
    // Unlit vertex colours on top of the world: health bars and lightning.
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+100" "RenderType" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct A { float4 p : POSITION; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; };
            V Vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.c = half4(SRGBToLinear(i.c.rgb), i.c.a); return o; }
            half4 Frag(V i) : SV_Target { return i.c; }
            ENDHLSL
        }
    }
}
