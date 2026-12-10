// Full-screen pixel effects: horizontal ripple (whole-pixel row offsets), chromatic aberration (whole-pixel RGB split), vignette, desaturation.
// Usage: Renderer2D (the one the world camera uses) → Add Renderer Feature → Full Screen Pass Renderer Feature,
//       Pass Material = a material using this shader, Injection Point = Before Rendering Post Processing.
// Parameters are globals set every frame by PixelFXController; with all of them at 0 the image is unchanged.
// The world camera renders into a RenderTexture sized to the current zoom level, so "1 pixel" here is 1 art pixel.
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

            float _EMET_Aberration;   // pixels
            float _EMET_Wave;         // pixels
            float _EMET_Vignette;     // 0–1
            float _EMET_Desaturate;   // 0–1

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 texel = 1.0 / _ScreenParams.xy;
                float2 uv = i.texcoord;

                // Horizontal ripple: each row offset by a whole-pixel sine, flowing over time
                float row = floor(uv.y / texel.y);
                float shift = round(sin(row * 0.35 + _Time.y * 6.0) * _EMET_Wave);
                uv.x += shift * texel.x;

                // Chromatic aberration: R to the right, B to the left, whole pixels
                float ab = round(_EMET_Aberration) * texel.x;
                half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);
                c.r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv + float2(ab, 0)).r;
                c.b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv - float2(ab, 0)).b;

                // Desaturation
                half lum = dot(c.rgb, half3(0.299, 0.587, 0.114));
                c.rgb = lerp(c.rgb, lum.xxx, saturate(_EMET_Desaturate));

                // Vignette: quantized into 6 steps to keep a pixel-art color banding feel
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
