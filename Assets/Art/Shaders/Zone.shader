// The edge of an area on the ground. The outer row of points has a normal: it moves out with the distance to the camera, so the line looks equally wide from everywhere. The colour of the points holds how strong it is.
Shader "HearthAndDominion/Zone"
{
    Properties { _Color ("Color", Color) = (1, 1, 1, 1) _Wide ("Line width in m", Float) = .12 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -4, -4
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float _Wide;
            CBUFFER_END
            struct Point { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct Spot { float4 p : SV_POSITION; half a : TEXCOORD0; };
            Spot Vert(Point v)
            {
                Spot o; float3 w = TransformObjectToWorld(v.p.xyz); w += v.n * (_Wide * max(1, distance(_WorldSpaceCameraPos, w) * .0375));
                o.p = TransformWorldToHClip(w); o.a = v.c.a; return o;
            }
            half4 Frag(Spot i) : SV_Target { return half4(_Color.rgb, _Color.a * i.a); }
            ENDHLSL
        }
    }
}
