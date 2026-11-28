// Field3D 天空盒：按视线仰角两色渐变（线性空间）。sin(仰角) = 0 为地平线色，= 0.45（约 27°）为天顶色，
// 以上保持天顶色、地平线以下保持地平线色。颜色是全局参数（FieldAtmosphere）。
Shader "EMET/FieldSky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _EMET_SkyHorizon;
            float4 _EMET_SkyZenith;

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
                float s = normalize(i.dir).y;
                float t = saturate(s / 0.45);
                return half4(lerp(_EMET_SkyHorizon.rgb, _EMET_SkyZenith.rgb, t), 1);
            }
            ENDHLSL
        }
    }
}
