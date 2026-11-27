// 全屏像素特效：横向波纹（整像素行偏移）、色差（整像素 RGB 分离）、暗角、去饱和。
// 用法：Renderer2D（世界相机用的那个）→ Add Renderer Feature → Full Screen Pass Renderer Feature，
//       Pass Material 选用此 shader 的材质，Injection Point = Before Rendering Post Processing。
// 参数是全局变量，由 PixelFXController 每帧设置；全部为 0 时画面不变。
// 世界相机渲染到当前档位大小的 RenderTexture，这里的“1 像素”就是 1 个美术像素。
Shader "EMET/PixelFX"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "EMET PixelFX"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _EMET_Aberration;   // 像素
            float _EMET_Wave;         // 像素
            float _EMET_Vignette;     // 0–1
            float _EMET_Desaturate;   // 0–1

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 texel = 1.0 / _ScreenParams.xy;
                float2 uv = i.texcoord;

                // 横向波纹：每行按正弦整像素偏移，随时间流动
                float row = floor(uv.y / texel.y);
                float shift = round(sin(row * 0.35 + _Time.y * 6.0) * _EMET_Wave);
                uv.x += shift * texel.x;

                // 色差：R 往右、B 往左，整像素
                float ab = round(_EMET_Aberration) * texel.x;
                half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);
                c.r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv + float2(ab, 0)).r;
                c.b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv - float2(ab, 0)).b;

                // 去饱和
                half lum = dot(c.rgb, half3(0.299, 0.587, 0.114));
                c.rgb = lerp(c.rgb, lum.xxx, saturate(_EMET_Desaturate));

                // 暗角：分 6 级量化，保持像素风的色阶感
                float2 d = i.texcoord - 0.5;
                float v = smoothstep(0.15, 0.55, dot(d, d) * 2.0);
                v = floor(v * 6.0) / 6.0;
                c.rgb *= 1.0 - v * saturate(_EMET_Vignette);
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
