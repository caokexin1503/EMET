// Field3D style-B test scene (Docs/ArtPipeline.md 2.7.1). Self-contained: one unlit URP pass, no
// Unity lights, no shadows. Flat shading from ddx/ddy of the world position, one sun, ambient from
// the sky gradient integrated over the normal's hemisphere, quadratic depth fog on geometry only.
// Globals (_SB_*) are set by StyleBAtmosphere. Wheat: _WindAmp > 0 sways by UV0 (u = phase, v = height).
// Ending shatter (StyleBShatter.hlsl, off unless _SB_Shatter.x = 1), by _ShatterMode:
//   1 rigid   - the whole instance falls with the cell under its origin (wheat, poles, debris, ruins)
//   2 surface - big ground/road meshes: pale cracks ahead of the front, the fragment is clipped once its cell breaks
//   3 shard   - instanced cell plates (StyleBWorld): each shows exactly its own Voronoi cell of ground/road and falls
Shader "EMET/StyleB/FieldLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Tint ("Tint (linear multiplier, may exceed 1)", Vector) = (1,1,1,1)
        [Toggle] _UseVertexColor ("Use Vertex Color (sRGB)", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _SunScale ("Sun Scale (stands in for shadows: low sun + wheat shades the ground)", Range(0, 1)) = 1
        _WindAmp ("Wind Amplitude (m)", Float) = 0
        _WindSpeed ("Wind Speed", Float) = 1.6
        _WindScale ("Wind Spatial Frequency", Float) = 0.35
        [Enum(None,0,Rigid,1,Surface,2,Shard,3)] _ShatterMode ("Shatter Mode", Float) = 0
        _ShardRoad ("Shard: road albedo (linear)", Vector) = (0.5,0.4,0.3,1)
        _ShardRut ("Shard: rut albedo (linear)", Vector) = (0.4,0.3,0.2,1)
        _ShardVerge ("Shard: verge albedo (linear)", Vector) = (0.4,0.4,0.2,1)
        _ShardGround ("Shard: ground albedo (linear)", Vector) = (0.4,0.35,0.3,1)
        _ShardSun ("Shard: sun scale road / ground", Vector) = (0.15,0.3,0,0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "StyleBForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "StyleBShatter.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _Tint;
                float _UseVertexColor;
                float _Cull;
                float _SunScale;
                float _WindAmp;
                float _WindSpeed;
                float _WindScale;
                float _ShatterMode;
                float4 _ShardRoad;
                float4 _ShardRut;
                float4 _ShardVerge;
                float4 _ShardGround;
                float4 _ShardSun;
            CBUFFER_END

            float4 _SB_SunDir;      // xyz = direction toward the sun
            float4 _SB_SunColor;    // linear colour x intensity
            float4 _SB_SkyHorizon;  // linear
            float4 _SB_SkyZenith;   // linear
            float  _SB_Ambient;     // sky as light source
            float4 _SB_FogColor;    // linear
            float4 _SB_FogParams;   // x start (m), y depth (m), z max amount
            float4 _SB_GlareColor;  // linear
            float4 _SB_SunGlare;    // w = glow strength toward the sun
            float  _SB_Glare;       // scripted glare ramp

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 color      : COLOR;
                float4 shatter    : TEXCOORD1;   // x fall progress (rigid / shard), yz shard: original shatter-frame xz
                float2 cellId     : TEXCOORD2;   // shard: own cell
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                if (_WindAmp > 0)
                {
                    float w = sin(_Time.y * _WindSpeed + ws.x * _WindScale + ws.z * _WindScale * 0.7 + i.uv.x * 6.2831853)
                              * _WindAmp * i.uv.y * i.uv.y;
                    ws += float3(w, 0, w * 0.4);
                }
                o.shatter = float4(-1, 0, 0, 0);
                o.cellId = 0;
                if (SB_ShatterOn() && (_ShatterMode == 1 || _ShatterMode == 3))
                {
                    float3 origin = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                    float g = _SB_Shatter.w;
                    float2 seed;
                    int2 id;
                    if (_ShatterMode == 3)
                    {
                        id = (int2)floor(SB_Frame(origin) / g);   // a shard instance sits on its grid cell's centre
                        seed = SB_Seed(id, g);
                        o.shatter.yz = SB_Frame(ws);
                        o.cellId = float2(id);
                    }
                    else id = SB_Nearest(SB_Frame(origin), g, seed);
                    float f = SB_Fall(id, seed);
                    o.shatter.x = f;
                    ws = SB_FallMove(ws, id, seed, saturate(f));
                }
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                if (_ShatterMode == 3 && !(o.shatter.x > 0 && o.shatter.x < 1)) o.positionCS = float4(0, 0, -10, 1);   // not falling: no shard
                o.color = i.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 ws = i.positionWS;
                float3 toCam = _WorldSpaceCameraPos - ws;
                // Face normal from screen-space derivatives; flip toward the camera so the sign
                // convention of the graphics API (and two-sided wheat) doesn't matter.
                float3 n = normalize(cross(ddy(ws), ddx(ws)));
                n = dot(n, toCam) < 0 ? -n : n;

                float3 vc = _UseVertexColor > 0.5 ? SRGBToLinear(i.color.rgb) : float3(1, 1, 1);
                float3 albedo = _BaseColor.rgb * _Tint.rgb * vc;
                float sunScale = _SunScale;
                float crack = 0, crackHot = 0;

                if (SB_ShatterOn() && _ShatterMode > 0.5)
                {
                    float g = _SB_Shatter.w;
                    if (_ShatterMode == 2)
                    {
                        float2 p = SB_Frame(ws);
                        float2 seed;
                        int2 id = SB_Nearest(p, g, seed);
                        float f = SB_Fall(id, seed);
                        if (f > 0) discard;                     // broken off: its shard (or nothing) takes over
                        crack = SB_Cracks(p, id, seed, g);
                        crackHot = saturate(1 + f * 6);         // brighter just before the cell breaks
                    }
                    else
                    {
                        float f = i.shatter.x;
                        if (_ShatterMode == 3)
                        {
                            float2 p = i.shatter.yz;
                            float2 seed;
                            int2 id = SB_Nearest(p, g, seed);
                            int2 own = (int2)round(i.cellId);
                            if (any(id != own)) discard;        // outside this shard's own Voronoi cell
                            float ax = abs(p.x);
                            albedo = ax < 0.85 || (ax > 1.45 && ax < 2.2) ? _ShardRoad.rgb : ax < 1.45 ? _ShardRut.rgb : ax < 3.0 ? _ShardVerge.rgb : _ShardGround.rgb;
                            sunScale = ax < 3.0 ? _ShardSun.x : _ShardSun.y;
                            float px = max(fwidth(p.x) + fwidth(p.y), 1e-5);
                            crack = (1 - saturate(SB_Border(p, own, seed, g) / (px * 0.7))) * saturate(1.2 - f);
                            crackHot = 1 - f;
                        }
                        if (f > 0) SB_ClipFall(f, i.positionCS.xy);
                    }
                }

                float ndl = saturate(dot(n, _SB_SunDir.xyz));
                // Cosine-weighted average of the sky gradient over the normal's hemisphere
                // (fit of a numerical integral: 0 = all horizon colour, 1 = all zenith colour).
                float ny = n.y;
                float wz = saturate(0.3575 + 0.46 * ny + 0.11 * ny * ny);
                float3 ambient = lerp(_SB_SkyHorizon.rgb, _SB_SkyZenith.rgb, wz) * _SB_Ambient;
                float3 col = albedo * (_SB_SunColor.rgb * (ndl * sunScale) + ambient);

                float d = length(toCam);
                float m = saturate((d - _SB_FogParams.x) / max(_SB_FogParams.y, 0.001));
                // fog brightens (and thickens a little) toward the sun, more as the glare ramps up
                float s = saturate(dot(-toCam / max(d, 0.001), _SB_SunDir.xyz));
                float g = 1 + _SB_Glare * 1.5;
                float3 fogCol = _SB_FogColor.rgb + _SB_GlareColor.rgb * (pow(s, 6) * _SB_SunGlare.w * 0.7 + pow(s, 48) * 0.4) * g;
                float fogAmt = saturate(_SB_FogParams.z * (1 + 0.2 * pow(s, 4) + 0.25 * _SB_Glare)) * m * m;
                col = lerp(col, fogCol, fogAmt);
                if (crack > 0) col = lerp(col, SB_CrackColor(crackHot), crack * (1 - fogAmt * 0.5));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
