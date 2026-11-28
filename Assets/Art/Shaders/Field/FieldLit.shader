// Field3D 风格 B（像素黄昏）的统一材质：平直着色 + 顶点色（sRGB）+ 主光阴影 + 天空环境光 + 深度雾。
// 雾按《ArtPipeline》2.7.1：m = saturate((d − start) / depth)²，雾量 = max × m；只雾几何体，天空不加雾。
// 雾色、天空色、环境光强度是全局参数，由 FieldAtmosphere 设置。
// 麦丛：_WindAmp > 0 时按 UV0（u = 相位，v = 高度）做摆动，Cull Off。
Shader "EMET/FieldLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        [Toggle] _UseVertexColor ("Use Vertex Color (sRGB)", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _WindAmp ("Wind Amplitude (m)", Float) = 0
        _WindSpeed ("Wind Speed", Float) = 1.6
        _WindScale ("Wind Spatial Frequency", Float) = 0.35
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor;
        float _UseVertexColor;
        float _Cull;
        float _WindAmp;
        float _WindSpeed;
        float _WindScale;
    CBUFFER_END

    float3 FieldWind(float3 ws, float2 uv)
    {
        float w = sin(_Time.y * _WindSpeed + ws.x * _WindScale + ws.z * _WindScale * 0.7 + uv.x * 6.2831853)
                  * _WindAmp * uv.y * uv.y;
        return float3(w, 0, w * 0.4);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _EMET_FogColor;     // 线性色
            float4 _EMET_FogParams;    // x 起点 m，y 深度 m，z 最大雾量
            float4 _EMET_SkyHorizon;
            float4 _EMET_SkyZenith;
            float  _EMET_Ambient;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                ws += FieldWind(ws, i.uv);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS);
                n = front ? n : -n;
                float3 vc = _UseVertexColor > 0.5 ? SRGBToLinear(i.color.rgb) : float3(1, 1, 1);
                float3 albedo = _BaseColor.rgb * vc;

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float ndl = saturate(dot(n, mainLight.direction));
                float3 ambient = lerp(_EMET_SkyHorizon.rgb, _EMET_SkyZenith.rgb, saturate(n.y * 0.5 + 0.5)) * _EMET_Ambient;
                float3 col = albedo * (mainLight.color * ndl * mainLight.shadowAttenuation + ambient);

                float d = distance(i.positionWS, _WorldSpaceCameraPos);
                float m = saturate((d - _EMET_FogParams.x) / max(_EMET_FogParams.y, 0.001));
                col = lerp(col, _EMET_FogColor.rgb, _EMET_FogParams.z * m * m);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                ws += FieldWind(ws, i.uv);
                float3 nws = TransformObjectToWorldNormal(i.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, _LightDirection));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = cs;
                return o;
            }

            half4 frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                ws += FieldWind(ws, i.uv);
                o.positionCS = TransformWorldToHClip(ws);
                return o;
            }

            half4 frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
