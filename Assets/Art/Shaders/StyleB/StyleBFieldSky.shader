// Field3D style-B sky (Docs/ArtPipeline.md 2.7.1): two-colour gradient by sin(elevation), linear space.
// 0 -> horizon colour, 0.45 (~27 deg) -> zenith colour, clamped outside. No fog on the sky.
// _SB_SkyExposure matches Blender's world strength (0.7), which scales the visible sky as well as its light.
// Sun (ending sequence): a hot white core with a soft edge, a wide exponential halo and a broad glow that
// brightens the whole sky toward the sun; all scaled up by _SB_Glare (StyleBAtmosphere.glare).
Shader "EMET/StyleB/FieldSky"
{
    Properties
    {
        _SunDisc ("Sun Core (0 = off)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _SunDisc;
            CBUFFER_END

            float4 _SB_SunDir;
            float4 _SB_SunColor;
            float4 _SB_SkyHorizon;
            float4 _SB_SkyZenith;
            float  _SB_SkyExposure;
            float4 _SB_GlareColor;
            float4 _SB_SunGlare;    // x core radius (rad), y halo width (rad), z halo strength, w glow strength
            float  _SB_Glare;
            float  _SB_Void;        // 0 = normal sky, 1 = void below the horizon (StyleBAtmosphere.voidAmount)
            float4 _SB_VoidHorizon; // linear
            float4 _SB_VoidDeep;    // linear

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.dir = i.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float t = saturate(d.y / 0.45);
                float3 col = lerp(_SB_SkyHorizon.rgb, _SB_SkyZenith.rgb, t) * _SB_SkyExposure;
                float c = clamp(dot(d, normalize(_SB_SunDir.xyz)), -1, 1);
                float ang = acos(c);
                float g = 1 + _SB_Glare * 1.5;
                float halo = exp(-ang / _SB_SunGlare.y) * _SB_SunGlare.z;
                float wide = exp(-ang / (_SB_SunGlare.y * 4)) * _SB_SunGlare.z * 0.35;
                float glow = pow(saturate(c * 0.5 + 0.5), 8) * _SB_SunGlare.w;
                col += _SB_GlareColor.rgb * (halo + wide + glow) * g;
                float coreR = _SB_SunGlare.x * (1 + _SB_Glare * 0.6);
                float core = 1 - smoothstep(coreR * 0.55, coreR, ang);
                col = lerp(col, float3(1, 1, 1), core * _SunDisc);
                // ending shatter: below the horizon the sky turns to void (only visible where the ground has broken away)
                float3 voidCol = lerp(_SB_VoidHorizon.rgb, _SB_VoidDeep.rgb, smoothstep(-0.02, -0.35, d.y));
                col = lerp(col, voidCol, _SB_Void * smoothstep(0.015, -0.06, d.y));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
