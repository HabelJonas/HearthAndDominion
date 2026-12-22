// Foam behind a ship: two arms that spread and a churned band in the middle. UV: x across (-1..1), y age (0 fresh, 1 gone), z strength, w metres sailed.
Shader "HearthAndDominion/Wake"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-90" }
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
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float4 uv : TEXCOORD1; };
            Varyings Vert(float4 p : POSITION, float4 uv : TEXCOORD0) { Varyings o; float t = _Time.y; p.y += .2 + .55 * (sin(p.x * .085 + p.z * .05 + t * .9) * .45 + sin(p.z * .115 - p.x * .06 + t * .7) * .4 + sin(p.x * .21 + p.z * .19 - t * 1.3) * .16); // rides on the same waves as the sea
                o.positionWS = p.xyz; o.positionCS = TransformWorldToHClip(p.xyz); o.uv = uv; return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                float x = i.uv.x, age = saturate(i.uv.y), ax = abs(x); float2 q = i.positionWS.xz;
                float2 drift = float2(HDNoise(q * .35 + _Time.y * .12), HDNoise(q * .35 + 17 - _Time.y * .1)) * 2.4; float lace = abs(HDNoise(q * .55 + drift) * 2 - 1) * .6 + abs(HDNoise(q * 1.5 - drift) * 2 - 1) * .4, grain = HDNoise(q * 3.1 + _Time.y * .25); // foam breaks up into a net of threads
                float crest = saturate(1 - abs(ax - .8) / lerp(.17, .11, age)), wash = smoothstep(lerp(.62, .5, age), .0, ax), fresh = 1 - age;
                float foam = max(crest * lerp(1.05, .5, sqrt(age)), wash * lerp(1.15, .12, sqrt(age))); float white = smoothstep(.0, .42, foam - lace * lerp(.55, 1.25, age) - grain * .22) * i.uv.z * fresh * (2 - fresh);
                float milk = (wash * .5 + crest * .22) * fresh * i.uv.z; // water full of air is pale and green
                half3 light = _MainLightColor.rgb * .42 + SampleSH(half3(0, 1, 0)) * .9, c = lerp(half3(.30, .66, .68), half3(.92, .97, 1), saturate(white * 1.6)); float alpha = saturate(max(white * .86, milk * .62)); return half4(HDApplyFog(c * light, i.positionWS), alpha);
            }
            ENDHLSL
        }
    }
}
