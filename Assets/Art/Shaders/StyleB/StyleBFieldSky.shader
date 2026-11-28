// Field3D style-B sky (Docs/ArtPipeline.md 2.7.1): two-colour gradient by sin(elevation), linear space.
// 0 -> horizon colour, 0.45 (~27 deg) -> zenith colour, clamped outside. No fog on the sky.
// _SB_SkyExposure matches Blender's world strength (0.7), which scales the visible sky as well as its light.
// Optional sun disc (Blender's EEVEE doesn't draw one; set _SunDisc to 0 to match the reference exactly).
Shader "EMET/StyleB/FieldSky"
{
    Properties
    {
        _SunDisc ("Sun Disc Brightness", Range(0, 4)) = 1.2
        _SunSize ("Sun Angular Diameter (deg)", Range(0.1, 5)) = 1.5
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
                float _SunSize;
            CBUFFER_END

            float4 _SB_SunDir;
            float4 _SB_SunColor;
            float4 _SB_SkyHorizon;
            float4 _SB_SkyZenith;
            float  _SB_SkyExposure;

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
                float c = dot(d, normalize(_SB_SunDir.xyz));
                float r = cos(radians(_SunSize * 0.5));
                float disc = smoothstep(r - 0.00002, r + 0.00002, c);
                col = lerp(col, normalize(_SB_SunColor.rgb) * 1.7 * _SunDisc, disc * saturate(_SunDisc));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
