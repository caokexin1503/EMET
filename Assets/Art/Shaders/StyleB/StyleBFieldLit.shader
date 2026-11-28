// Field3D style-B test scene (Docs/ArtPipeline.md 2.7.1). Self-contained: one unlit URP pass, no
// Unity lights, no shadows. Flat shading from ddx/ddy of the world position, one sun, ambient from
// the sky gradient integrated over the normal's hemisphere, quadratic depth fog on geometry only.
// Globals (_SB_*) are set by StyleBAtmosphere. Wheat: _WindAmp > 0 sways by UV0 (u = phase, v = height).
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

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _Tint;
                float _UseVertexColor;
                float _Cull;
                float _SunScale;
                float _WindAmp;
                float _WindSpeed;
                float _WindScale;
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
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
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

                float ndl = saturate(dot(n, _SB_SunDir.xyz));
                // Cosine-weighted average of the sky gradient over the normal's hemisphere
                // (fit of a numerical integral: 0 = all horizon colour, 1 = all zenith colour).
                float ny = n.y;
                float wz = saturate(0.3575 + 0.46 * ny + 0.11 * ny * ny);
                float3 ambient = lerp(_SB_SkyHorizon.rgb, _SB_SkyZenith.rgb, wz) * _SB_Ambient;
                float3 col = albedo * (_SB_SunColor.rgb * (ndl * _SunScale) + ambient);

                float d = length(toCam);
                float m = saturate((d - _SB_FogParams.x) / max(_SB_FogParams.y, 0.001));
                // fog brightens (and thickens a little) toward the sun, more as the glare ramps up
                float s = saturate(dot(-toCam / max(d, 0.001), _SB_SunDir.xyz));
                float g = 1 + _SB_Glare * 1.5;
                float3 fogCol = _SB_FogColor.rgb + _SB_GlareColor.rgb * (pow(s, 6) * _SB_SunGlare.w * 0.7 + pow(s, 48) * 0.4) * g;
                float fogAmt = saturate(_SB_FogParams.z * (1 + 0.2 * pow(s, 4) + 0.25 * _SB_Glare)) * m * m;
                col = lerp(col, fogCol, fogAmt);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
