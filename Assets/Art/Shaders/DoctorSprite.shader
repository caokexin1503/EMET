// 博士精灵：透明度（观测值）+ 噪声闪烁 + 水平错位 + 像素块溶解（阶段五消失）。
// DoctorFollower 每帧通过 MaterialPropertyBlock 写 _Opacity 和 _Flicker；
// 阶段五由脚本把 _Dissolve 从 0 推到 1（按像素块消失，不是平滑溶解）。
// 所有偏移都按整像素取整，保持像素风。
Shader "EMET/DoctorSprite"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Opacity ("Opacity", Range(0,1)) = 1
        _Flicker ("Flicker", Range(0,1)) = 0
        _Glitch ("Max Row Shift (px)", Range(0,4)) = 1
        _FlickerRate ("Flicker Steps / sec", Float) = 12
        _Dissolve ("Pixel Dissolve", Range(0,1)) = 0
        _BlockSize ("Dissolve Block (px)", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            // 不写 LightMode = SRPDefaultUnlit，2D Renderer 和 Forward Renderer 都会画。
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                half4  _Color;
                half   _Opacity;
                half   _Flicker;
                half   _Glitch;
                float  _FlickerRate;
                half   _Dissolve;
                float  _BlockSize;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 texel = _MainTex_TexelSize.xy;
                float2 uv = i.uv;
                float tick = floor(_Time.y * _FlickerRate);

                // 水平错位：随机选几条 3 像素高的横带，整像素左右偏移
                float row = floor(uv.y / texel.y);
                float band = Hash21(float2(floor(row / 3.0), tick));
                if (band < _Flicker * 0.5)
                {
                    float shift = round((Hash21(float2(row, tick + 7.0)) - 0.5) * 2.0 * _Glitch);
                    uv.x += shift * texel.x;
                }

                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * i.color * _Color;

                // 透明度闪烁：每个 tick 随机掉一次亮度
                float n = Hash21(float2(tick, 1.7));
                float flick = 1.0 - _Flicker * 0.7 * step(n, 0.35);

                // 像素块溶解：按 _BlockSize 像素一块，随机阈值
                float2 block = floor(i.uv / (texel * max(_BlockSize, 1.0)));
                if (Hash21(block + 0.37) < _Dissolve) c.a = 0;

                c.a *= _Opacity * flick;
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
