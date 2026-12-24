// Meadows around the camera. One patch of blades is drawn many times: the shader finds the ground, asks the maps how much grows there, and lets the wind run over it.
// Position: xz = offset of the corner from the root, y = 0 root, 1 tip. UV0: xy = root in the patch, z = dice, w = height. UV1: x = 0 blade, 1 stem, 2 petal, y = second dice.
Shader "HearthAndDominion/Grass"
{
    Properties { _Height ("Height", Range(.2, 2)) = .95 _Width ("Width", Range(.5, 3)) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+5" }
        Cull Off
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Height, _Width;
            CBUFFER_END
            #include "HDCommon.hlsl"
            #include "HDLight.hlsl"
            struct Attributes { float4 positionOS : POSITION; float4 uv : TEXCOORD0; float2 kind : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 color : TEXCOORD2; };
            Varyings Vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); float2 origin = TransformObjectToWorld(float3(0, 0, 0)).xz, cell = floor(origin / 10 + .5); float a = floor(HDHash(cell) * 4) * 1.5708; float2x2 turn = float2x2(cos(a), -sin(a), sin(a), cos(a));
                float2 root = origin + mul(turn, v.uv.xy), corner = mul(turn, v.positionOS.xz); float up = v.positionOS.y, dice = v.uv.z, high = v.uv.w; float2 uv = HDMapUV(root); float ground = HDHeight(root);
                half4 tint = SAMPLE_TEXTURE2D_LOD(_HDTintTex, sampler_HDCoverTex, uv, 0), cover = SAMPLE_TEXTURE2D_LOD(_HDCoverTex, sampler_HDCoverTex, uv, 0); half gone = smoothstep(.22, .46, HDWear(root)); half away = length(_WorldSpaceCameraPos - float3(root.x, ground, root.y));
                half density = tint.a * (1 - gone) * (1 - smoothstep(.55, .95, cover.a) * .75); half grows = smoothstep(dice - .08, dice + .08, density); half flower = HDNoise(root * .07 + 40) + (dice - .5) * .25;
                if (v.kind.x > .5) grows *= smoothstep(.73, .80, flower) * (1 - cover.r) * (1 - max(_HDYear.x, _HDDry * .7));
                half white = 0; if (_HDYear.x > 0) { white = saturate(_HDYear.x * 1.6 - HDNoise(root * .11 + 3) * .6 - HDThaw(root, 0) * 1.6); grows *= 1 - white * smoothstep(.30, .16, frac(dice * 7.3)); } // only the longest stalks look out of the snow
                float tall = _Height * high * (ground > 15 ? 1 - cover.b : 1) * lerp(1, 1.45, cover.g) * lerp(1, .55, cover.r) * lerp(1, 1.6, cover.b * smoothstep(15, 11, ground)) * grows * lerp(1, .82, saturate(away / 300)) * lerp(1, .55, white); float gust = HDNoise(root * .055 - _Time.y * float2(.75, .5)); float wave = (gust - .3) * 1.1 + .16 * sin(_Time.y * 3.1 + root.x * 1.3 + root.y);
                float3 p = float3(root.x, ground - .05, root.y); p.xz += corner * _Width * (1 + away / 170) * saturate(grows * 2); p.y += up * tall; p.xz += float2(.8, .5) * (up * up * tall * wave * .75); if (v.kind.x > 1.5) p.y += .02;
                p.y = lerp(min(p.y, -4), p.y, smoothstep(.15, .95, HDFog(float3(root.x, 0, root.y)).y)); if (grows < .03 || ground < 1.2) p = float3(root.x, -30, root.y);
                half3 c = SRGBToLinear(tint.rgb); c *= lerp(half3(.80, .88, .90), half3(1.12, 1.04, .90), HDNoise(root * .045)); c = lerp(c, c * half3(1.28, 1.06, .78) + half3(.016, .010, .002), cover.g * (.45 + .4 * v.kind.y)); cover.b *= smoothstep(15, 11, ground); c = lerp(c, half3(.064, .080, .042), cover.b * .55);
                half dead = max(_HDDry * .55, white); if (dead > 0) c = lerp(c, dot(c, half3(.3, .55, .15)) * half3(1.75, 1.32, .76) + half3(.020, .014, .006), dead); c = lerp(c, HDWhite * .9, white * up * .45);
                c *= lerp(.76, 1.22 + .45 * saturate(gust - .45), up) * lerp(.86, 1.14, v.kind.y);
                if (v.kind.x > 1.5) { half sort = frac(HDNoise(root * .021 + 7) * 7); c = sort < .36 ? half3(.36, .345, .31) : sort < .54 ? half3(.30, .22, .09) : sort < .86 ? half3(.21, .145, .235) : half3(.22, .065, .05); c *= lerp(.85, 1.1, v.kind.y); } // yarrow, tansy, heather, dock
                o.color = half4(c, up); o.positionWS = p; o.positionCS = TransformWorldToHClip(p); o.normalWS = HDGroundNormal(root); return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                HDSurface s = (HDSurface)0; s.albedo = i.color.rgb; s.normal = normalize(i.normalWS); s.occlusion = lerp(.72, 1, i.color.a); s.wrap = .12; s.translucent = .3 * i.color.a; s.smoothness = 0; return half4(HDApplyFog(HDShade(s, i.positionWS, i.positionCS), i.positionWS), 1);
            }
            ENDHLSL
        }
    }
}
