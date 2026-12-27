// A building before it is placed: green or red, but with light and shade, so that one can see which way it looks. What lies behind its front does not shine through itself.
Shader "HearthAndDominion/Ghost"
{
    Properties { _Color ("Color", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" }
        Cull Off Offset -1, -1
        Pass { Tags { "LightMode" = "SRPDefaultUnlit" } ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct Seen { float4 at : SV_POSITION; float3 world : TEXCOORD0; half3 paint : COLOR; };
            Seen Vert(float4 p : POSITION, half4 c : COLOR) { Seen s; s.world = TransformObjectToWorld(p.xyz); s.at = TransformWorldToHClip(s.world); s.paint = c.rgb; return s; }
            half4 Frag(Seen s) : SV_Target
            {
                float3 n = normalize(cross(ddy(s.world), ddx(s.world))), eye = _WorldSpaceCameraPos - s.world; if (dot(n, eye) < 0) n = -n;
                half light = .42 + .75 * saturate(dot(n, normalize(float3(-.5, .75, -.42)))), paint = .55 + .75 * dot(s.paint, half3(.3, .55, .15)); return half4(_Color.rgb * light * paint, _Color.a);
            }
            ENDHLSL
        }
    }
}
