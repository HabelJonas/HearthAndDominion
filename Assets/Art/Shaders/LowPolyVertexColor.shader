// Flat shaded, vertex coloured surface for people, buildings, ships and props.
// Vertex colours are authored in sRGB, alpha 0 marks what takes the colour of the owner. Faces are two sided because the generated models have mixed winding.
// People, animals, ships and machines bend: every corner hangs on the bone whose number is in UV0, and all bones are in one table (Animation/Figure.cs).
// Buildings carry their pieces in UV0/UV1 (order, dice, centre): they are put together piece by piece (_Built 0..1) and fall apart (_Ruin, seconds since the end).
// In winter a second mesh lies on every building, the snow on its roofs and walls (World/SnowCaps.cs, _Cap). Stones, ships and other things without one just turn white on top (_Snowy).
Shader "HearthAndDominion/Low Poly Vertex Color"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.12
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Glow ("Glow", Range(0, 10)) = 0
        _Translucency ("Translucency", Range(0, 1)) = 0
        _TeamColor ("Team Color", Color) = (1, 1, 1, 1)
        _TeamAmount ("Team Amount", Range(0, 1)) = 0
        _Sway ("Wind Sway", Range(0, 1)) = 0
        _FogRise ("Rise Out Of The Fog", Range(0, 1)) = 0
        _Built ("Built", Range(0, 1)) = 1
        _Begun ("Begun 1/4, 2/4, 3/4 And 4/4 Of A Fall Ago", Vector) = (1, 1, 1, 1)
        _Ruin ("Ruin", Float) = 0
        _Char ("Blackened By Fire", Range(0, 1)) = 0
        _Cap ("This Is Snow", Range(0, 1)) = 0
        _Snowy ("Turns White On Top", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half _Smoothness;
            half _Metallic;
            half _Glow;
            half _Translucency;
            half4 _TeamColor;
            half _TeamAmount;
            half _Sway;
            half _FogRise;
            float _Built;
            float4 _Begun;
            float _Ruin;
            half _Char;
            half _Cap;
            half _Snowy;
        CBUFFER_END
        #include "HDCommon.hlsl"
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 piece : TEXCOORD0; float2 spotXZ : TEXCOORD1; float2 spotY : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float3 Spin(float3 p, float3 axis, float a) { float s = sin(a), c = cos(a); return p * c + cross(axis, p) * s + axis * dot(axis, p) * (1 - c); }
        TEXTURE2D_FLOAT(_HDBones);
        // Puts a corner of a figure where its bone is now. The renderer of a figure carries the number of its first bone, everything else carries nothing. Every pass must begin with this.
        static half ship = 0; // 1 for figures that carry snow
        void Bend(inout Attributes v)
        {
            if (_Cap > 0)
            {
                float3 at = TransformObjectToWorld(v.positionOS.xyz); half lies = HDSnow(at.xz, smoothstep(1.4, 3.4, at.y - TransformObjectToWorld(float3(0, 0, 0)).y)) * saturate(1 - _Char * 2); if (v.color.r < .99) lies *= smoothstep(-.09, .09, v.color.r + .16 * _HDIce.w - HDNoise(at.xz * .36 + at.y * .23)); // the wind sweeps patches of steep roofs bare, on every house in other places
                v.positionOS.xyz += v.normalOS * lies - float3(0, .03, 0) * (1 - lies); v.normalOS = float3(0, 1, 0); return;
            }
            uint mark = unity_RendererUserValue; if ((mark >> 23) != 127) return; ship = (mark >> 22) & 1; uint at = ((mark & 0x3FFFFF) + (uint)(v.piece.x + .5)) * 3; float4 m[3]; [unroll] for (uint i = 0; i < 3; i++) m[i] = LOAD_TEXTURE2D_LOD(_HDBones, uint2((at + i) & 1023, (at + i) >> 10), 0);
            float4 p = float4(v.positionOS.xyz, 1); float3 n = v.normalOS; v.positionOS.xyz = float3(dot(m[0], p), dot(m[1], p), dot(m[2], p)); v.normalOS = normalize(float3(dot(m[0].xyz, n), dot(m[1].xyz, n), dot(m[2].xyz, n)));
            v.piece = v.spotXZ = v.spotY = 0; // Unity fills missing channels with the first one, so without this the number of the bone would make a wall of everybody
        }
        // Moves the pieces of a building while it is put together or falls down. Every pass must use this.
        void Assemble(inout Attributes v)
        {
            float free = v.spotY.y; if (free > 0) { float t = _Time.y * 4.6 + v.spotXZ.x * 3; v.positionOS.z += sin(t - free * 2.1) * min(free * .19, .42); v.positionOS.y += sin(t * .7 - free * 1.6) * free * .045 - free * free * .02; } // flags fly from their pole
            if (_Built >= 1 && _Ruin <= 0) return; float3 spot = float3(v.spotXZ.x, v.spotY.x, v.spotXZ.y), p = v.positionOS.xyz - spot; float dice = v.piece.y;
            if (_Built < 1)
            {
                const float w = .09; float x = v.piece.x / (1 + w); if (x >= _Built) { v.positionOS.xyz = float3(spot.x, -40, spot.z); return; }
                float4 young = float4(_Built, _Begun.xyz); float t = saturate(max((_Built - x) * (1 + w) / w, dot(saturate((young - x) / max(young - _Begun, 1e-6)), .25))); // how far it has fallen: every piece takes the same time, and none waits in the air when nobody builds
                float fall = 1 - t, land = t < .62 ? 1 - (t / .62) * (t / .62) : .10 * sin((t - .62) / .38 * 3.14159); p *= lerp(.55, 1, smoothstep(0, .5, t)); p = Spin(p, normalize(float3(dice - .5, .3, .5 - frac(dice * 7))), fall * fall * (dice - .5) * 2.4); spot.y += land * 3.4; v.positionOS.xyz = spot + p;
            }
            if (_Ruin > 0)
            {
                float home = v.spotY.x, loose = v.piece.x < .0005 && home < 1 ? 0 : smoothstep(-.6, -.2, home); // floors and the rock below a castle stay on the ground and sink away later, only what stands on them breaks apart
                float t = max(0, _Ruin - dice * .5 - spot.y * .02); float3 away = normalize(float3(spot.x + .01, 1.5 + dice * 3, spot.z)) * (1.5 + dice * 3.5) * loose; float3 q = spot + away * t - float3(0, 8.5 * t * t, 0); q.y = max(q.y, lerp(home, -.2, loose) - smoothstep(2.6, 5, _Ruin) * 4);
                float3 axis = normalize(float3(dice - .5, .2, frac(dice * 5) - .5)); float a = min(t, 1.1) * (2 + dice * 5) * loose; v.positionOS.xyz = q + Spin(p, axis, a); v.normalOS = Spin(v.normalOS, axis, a);
            }
        }
        // The direction of a flat face, from the picture itself
        float3 Facet(float3 ws) { float3 n = normalize(cross(ddy(ws), ddx(ws)) + float3(0, 1e-9, 0)); return dot(n, _WorldSpaceCameraPos - ws) < 0 ? -n : n; }
        float3 WorldPosition(float3 positionOS)
        {
            float3 ws = TransformObjectToWorld(positionOS), root = TransformObjectToWorld(float3(0, 0, 0)); float bend = _Sway * positionOS.y * positionOS.y * .006;
            ws.xz += float2(sin(_Time.y * 1.3 + root.x * .13 + root.z * .07), cos(_Time.y * 1.1 + root.z * .11)) * bend;
            ws.y = lerp(ws.y, lerp(min(ws.y, -4), ws.y, smoothstep(.15, .95, HDFog(ws).y)), _FogRise); return ws;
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
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half3 color : TEXCOORD2; float4 place : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            // Shingles on every slope of a building and courses of stone in its grey walls. Fades out from far away.
            half3 Masonry(half3 c, float3 p, float3 dx, float3 dy)
            {
                float3 m = normalize(cross(dy, dx)); float up = abs(m.y), px = length(dx) + length(dy); half near = saturate(1.7 - px * 7); if (near <= 0) return c; float u = dot(p, normalize(cross(float3(0, 1, 0), m) + 1e-5));
                if (up > .3 && up < .95) { float r = p.y / sqrt(1 - up * up) / .46, row = floor(r), f = frac(r), a = u / .40 + .5 * fmod(abs(row), 2), tile = floor(a), g = abs(frac(a) - .5) * 2; half tone = (HDHash(float2(row, tile)) - .5) * .26 + (.5 - f) * .16; half gap = max(1 - smoothstep(0, .16 + px, f), smoothstep(.86 - px, 1, g) * .6); c = lerp(c, dot(c, half3(.3, .5, .2)) * half3(1.05, 1, .94), .1) + half3(.022, .02, .016); return c * (1 + near * (tone - gap * .32)); }
                half hi = max(c.r, max(c.g, c.b)), lo = min(c.r, min(c.g, c.b)); half stone = smoothstep(.30, .16, (hi - lo) / max(hi, .01)) * smoothstep(.07, .13, hi) * lerp(1, .35, smoothstep(.5, .7, hi)); if (up > .25 || stone <= 0) return c;
                float r2 = p.y / .62, row2 = floor(r2), f2 = min(frac(r2), 1 - frac(r2)) * .62, a2 = u / 1.15 + HDHash(row2) * 3, s2 = floor(a2), g2 = min(frac(a2), 1 - frac(a2)) * 1.15; half tone2 = (HDHash(float2(row2, s2)) - .5) * .24, joint = 1 - smoothstep(.015, .05 + px, min(f2, g2)); return c * (1 + near * stone * (tone2 - joint * .22));
            }
            // What years of rain and mud do to a building: no wall is clean, dirt runs down under the eaves, the foot is splashed, moss sits on the slopes.
            half3 Weather(half3 c, float3 p, float2 root, float3 dx, float3 dy)
            {
                float3 m = normalize(cross(dy, dx)); float up = abs(m.y), u = dot(p, normalize(cross(float3(0, 1, 0), m) + 1e-5)); half wall = 1 - smoothstep(.2, .45, up), broad = HDNoise(p.xz * .19 + p.y * .23 + root * .37), fine = HDNoise(float2(u * .95 + root.x, p.y * .8 + p.x * .3));
                c *= lerp(.74, 1.05, broad * .55 + fine * .45); half runs = smoothstep(.48, .82, HDNoise(float2(u * 2.1 + root.y, p.y * .17 + root.x))); c = lerp(c, c * half3(.55, .555, .54), runs * wall * .6);
                half splash = smoothstep(1.9, .1, p.y + (fine - .5) * 1.8) * wall * smoothstep(-1.5, -.2, p.y); c = lerp(c, half3(.105, .083, .060) * (.65 + .7 * broad), splash * .6);
                half moss = smoothstep(.5, .8, HDNoise(p.xz * .43 + root)) * smoothstep(.2, .5, up); return lerp(c, lerp(half3(.062, .074, .038), half3(.105, .098, .082), smoothstep(.93, .99, up)), moss * .4);
            }
            // Large dark patches with ragged edges that grow together, and between them the paint loses its colour.
            half3 Soot(half3 c, float3 p)
            {
                float3 q = p * .42; float a = sin(q.x * 1.7 + sin(q.z * 1.3 + 2) * 1.6) + sin(q.z * 1.9 + sin(q.y * 1.5) * 1.4) + sin(q.y * 2.3 + q.x * .7), b = HDHash(floor(p.xz * 2.6) + floor(p.y * 2.6) * 7.3); half dark = smoothstep(-.35, .35, _Char * 3.4 - 1.5 - a * .55 + (b - .5) * .5 + p.y * .02);
                return lerp(lerp(c, dot(c, half3(.3, .55, .15)), _Char * .5), half3(.016, .014, .013) + c * .07, dark * saturate(.35 + _Char));
            }
            // The snow on a roof: flat facets with a soft swell, and icicles that let some light through
            half3 Lying(float3 p, half3 marks, inout float3 n)
            {
                float2 q = p.xz + p.y * .35; half near = saturate(1.5 - length(_WorldSpaceCameraPos - p) / 150); half3 c = HDWhite * lerp(.80, 1, marks.g) * lerp(.94, 1.05, HDSwell(q * .55)); if (marks.b < .5) return half3(.36, .50, .59) * marks.g;
                if (near > 0) { const float e = .09; float a = HDSwell(q * .80) * .62 + HDSwell(q * 2.6 + 5) * .12, b = HDSwell((q + float2(e, 0)) * .80) * .62 + HDSwell((q + float2(e, 0)) * 2.6 + 5) * .12, d = HDSwell((q + float2(0, e)) * .80) * .62 + HDSwell((q + float2(0, e)) * 2.6 + 5) * .12; n = normalize(n + float3(a - b, 0, a - d) / e * .42 * near); } return c;
            }
            // Winter: things without a cap turn white on top, and the wind piles snow up at the foot of every wall
            half3 Frost(half3 c, float3 ws, half up, half wall, float high)
            {
                half lies = HDSnow(ws.xz, wall > 0 ? 0 : 1); if (lies <= 0) return c; half grain = HDNoise(ws.xz * 1.7 + ws.y * 1.3) * .6 + HDNoise(ws.xz * 5.1 + ws.y * 3.7) * .4;
                half amount = wall > 0 ? smoothstep(.95, .12, high + (grain - .5) * .9 + abs(up) * .4) * .9 : smoothstep(.34, .62, up + (grain - .5) * .42); return lerp(c, HDWhite * lerp(.92, 1.04, grain), amount * lies);
            }
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); Bend(v); o.place = float4(v.positionOS.xyz, v.spotY.x > .02 && v.spotY.y <= 0); if (ship > 0) o.place.w = -1; Assemble(v); o.positionWS = WorldPosition(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                half3 base = SRGBToLinear(v.color.rgb), team = _TeamColor.rgb; team = lerp(team, lerp(dot(team, half3(.2126, .7152, .0722)), team, .6) * .88, o.place.w); // roofs are slate and clay with a touch of the owner's colour, flags and people wear it openly
                o.color = _Cap > 0 ? v.color.rgb : lerp(base, team * saturate(base.r * 1.9), (1 - v.color.a) * _TeamAmount); return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS), n = normalize(i.normalWS); n = dot(n, v) < 0 ? -n : n;
                HDSurface s = (HDSurface)0; s.albedo = i.color * _Tint.rgb; float3 dx = ddx(i.place.xyz), dy = ddy(i.place.xyz); if (_Cap > 0) { float3 face = Facet(i.positionWS); s.albedo = Lying(i.positionWS, i.color, face); n = face; } if (_Cap <= 0 && i.place.w > .99 && _Glow <= 0 && _Metallic < .2 && i.color.g < max(i.color.r, i.color.b) * 1.04) s.albedo = Masonry(s.albedo, i.place.xyz, dx, dy); if (_Cap <= 0 && i.place.w > .99 && _Glow <= 0) s.albedo = Weather(s.albedo, i.place.xyz, UNITY_MATRIX_M._m03_m23, dx, dy);
                if (_HDYear.x > 0 && _Glow <= 0 && _Cap <= 0) { if (_Snowy > 0 || i.place.w < -.99) s.albedo = Frost(s.albedo, i.positionWS, n.y, 0, 0); else if (i.place.w > .99) s.albedo = Frost(s.albedo, i.positionWS, n.y, 1, i.place.y); }
                if (_Char > 0) s.albedo = Soot(s.albedo, i.place.xyz); s.normal = n; s.occlusion = 1; s.wrap = .06 + _Translucency * .3 + .16 * _Cap; s.translucent = _Translucency; s.smoothness = _Smoothness; s.metallic = _Metallic; s.rim = .9;
                half3 c = HDShade(s, i.positionWS, i.positionCS); if (_Glow > 0) { half warm = saturate((s.albedo.r - s.albedo.b) * 1.5); half3 light = s.albedo * lerp(1, half3(1, .7, .38), warm); light.g = lerp(light.g, min(light.g, light.r * .22), warm); c = c * .3 + light * _Glow; } return half4(HDApplyFog(c, i.positionWS), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); Bend(v); Assemble(v); float3 n = TransformObjectToWorldNormal(v.normalOS); n = dot(n, _LightDirection) < 0 ? -n : n; return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(WorldPosition(v.positionOS.xyz), n, _LightDirection))); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); Bend(v); Assemble(v); return TransformWorldToHClip(WorldPosition(v.positionOS.xyz)); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); Bend(v); Assemble(v); o.positionWS = WorldPosition(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 Frag(Varyings i) : SV_Target { if (_Cap > 0) return half4(Facet(i.positionWS), 0); half3 n = normalize(i.normalWS); n = dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS)) < 0 ? -n : n; return half4(n, 0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
