// Snow that falls around the camera, and leaves that the wind carries off in autumn. One mesh of loose triangles: every one of them keeps its place in a box that travels with the camera and starts again at the top.
// Position: the place in the box, 0 to 1. UV: which corner, a random number, another one.
Shader "HearthAndDominion/Flakes"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+40" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "HDCommon.hlsl"
            float4 _HDWind; // how far the wind has carried the snow, and how much of it falls
            float4 _HDBox; // the middle of the box, and how large it is
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half4 color : TEXCOORD1; float3 spot : TEXCOORD2; };
            Varyings Vert(float3 seat : POSITION, float3 uv : TEXCOORD0)
            {
                Varyings o; float dice = uv.y, other = uv.z, t = _Time.y; bool leaf = dice < .12; // one in eight is a leaf, and rests while it snows
                float size = _HDBox.w, slow = leaf ? .42 : lerp(.8, 1.25, other); float3 p = seat * size + _HDWind.xyz * slow + (leaf ? float3(sin(t * 1.7 + dice * 90), 0, cos(t * 1.3 + other * 40)) * .8 : float3(sin(t * 1.1 + other * 50), 0, sin(t * .9 + dice * 70)) * .35);
                p = _HDBox.xyz + (frac((p - _HDBox.xyz) / size + .5) - .5) * size; float away = length(p - _WorldSpaceCameraPos); half fade = saturate((away - 6) / 9) * saturate((size * .5 - max(abs(p.x - _HDBox.x), abs(p.z - _HDBox.z))) / 9);
                float big; half4 c; if (leaf) { half woods = SAMPLE_TEXTURE2D_LOD(_HDCoverTex, sampler_HDCoverTex, HDMapUV(p.xz), 0).r; float above = p.y - HDHeight(p.xz); fade *= step(other, _HDYear.y * (1 - _HDYear.z) * 1.1) * smoothstep(.12, .4, woods) * smoothstep(0, .6, above) * smoothstep(15, 8, above); big = .15 + .07 * other; c = half4(lerp(half3(.33, .13, .035), half3(.42, .25, .06), frac(dice * 91)), 1); }
                else { fade *= step((dice - .12) / .88, _HDWind.w); big = max(.050 + .045 * other, away * .0019); c = half4(.80, .84, .88, .92); }
                float a = t * (1.5 + other * 3) + dice * 60; float3 u = leaf ? normalize(float3(cos(a), sin(a * .7) * .8, sin(a))) : UNITY_MATRIX_V[0].xyz, w = leaf ? normalize(cross(u, float3(sin(a * .6), .6, cos(a * .6)))) : UNITY_MATRIX_V[1].xyz; float2 k = uv.x < .5 ? float2(-.87, -.5) : uv.x < 1.5 ? float2(.87, -.5) : float2(0, 1); if (!leaf) { float r = other * 40; k = float2(k.x * cos(r) - k.y * sin(r), k.x * sin(r) + k.y * cos(r)); }
                p += (u * k.x + w * k.y) * big * (fade > 0 ? 1 : 0); if (fade <= 0) p.y = -400; o.spot = float3(k, leaf ? 0 : 1); o.positionWS = p; o.positionCS = TransformWorldToHClip(p); c.a *= fade; o.color = c; return o;
            }
            half4 Frag(Varyings i) : SV_Target { half3 light = _MainLightColor.rgb * .34 + SampleSH(half3(0, 1, 0)) * .85; half round = i.spot.z > .5 ? smoothstep(.5, .28, length(i.spot.xy)) : 1; return half4(HDApplyFog(i.color.rgb * light, i.positionWS), i.color.a * round); } // snow is round, leaves have corners
            ENDHLSL
        }
    }
}
