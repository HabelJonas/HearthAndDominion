// The sky, only seen when the camera looks far. Its colours are in HDCommon.hlsl, because what is unknown has the same.
Shader "HearthAndDominion/Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Art/Shaders/HDCommon.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float3 way : TEXCOORD0; };
            Varyings Vert(float4 p : POSITION) { Varyings o; o.positionCS = TransformObjectToHClip(p.xyz); o.way = p.xyz; return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                return half4(HDSky(normalize(i.way)), 1);
            }
            ENDHLSL
        }
    }
}
