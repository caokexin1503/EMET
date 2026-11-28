// Field3D style-B last step, run on the 480x270 frame by StyleBPixelOutput (Graphics.Blit):
// 1. sun glare (ending sequence): god-rays = radial blur of the bright pixels toward the sun's screen
//    position, a soft screen-space halo around it, a veil over the whole image that grows as the view turns
//    toward the sun, faint lens-flare ghosts mirrored through the centre, then the scripted whiteout.
//    Parameters come from StyleBPixelOutput (_Sun*, _Glare*, _Whiteout).
// 2. optional (_Quantize, off in the ending sequence): linear -> sRGB 0-255, + 4x4 Bayer ((v/16 - 0.5) x 22, aligned to the 480x270 grid, row 0 at the top
// like the Blender post script), -> nearest EMET 24 colour with weights sqrt(.30, .59, .11).
// The result is shown full-screen by a RawImage with point filtering (the x4 upscale).
Shader "EMET/StyleB/PalettePresent"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _DitherAmount ("Dither (0-255 units)", Float) = 22
        [Toggle] _Quantize ("Quantize", Float) = 1
        _RayStrength ("God-ray Strength", Float) = 0.45
        _RayLength ("God-ray Length (0-1 of the way to the sun)", Float) = 0.75
        _RayThreshold ("God-ray Bright-pass Threshold", Float) = 0.8
        _HaloStrength ("Screen Halo Strength", Float) = 0.22
        _VeilStrength ("Veil Strength", Float) = 0.1
        _GhostStrength ("Lens Ghost Strength", Float) = 0.04
    }
    SubShader
    {
        ZTest Always Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _DitherAmount;
            float _Quantize;
            float _RayStrength, _RayLength, _RayThreshold, _HaloStrength, _VeilStrength, _GhostStrength;
            float4 _SunScreen;    // xy = sun in uv, z = 1 if in front of the camera, w = facing (dot(view fwd, sun dir))
            float4 _GlareTint;    // linear
            float _Glare;         // scripted ramp (0 normal, 1 liftoff, 2 whiteout)
            float _Whiteout;      // 0..1

            static const float3 GhostTint[4] = { float3(1.0, 0.55, 0.25), float3(0.45, 0.8, 1.0), float3(1.0, 0.85, 0.5), float3(0.7, 0.5, 1.0) };
            static const float GhostPos[4] = { 0.45, 1.25, 1.55, 1.9 };
            static const float GhostRad[4] = { 0.05, 0.11, 0.035, 0.16 };

            float3 Glare(float2 uv, float3 col)
            {
                float2 sp = _SunScreen.xy;
                float front = _SunScreen.z;
                float facing = saturate(_SunScreen.w);
                float aspect = _MainTex_TexelSize.z / _MainTex_TexelSize.w;
                float g = 1 + _Glare * 1.2;

                // god-rays: march from this pixel toward the sun, collecting bright (sky/sun) pixels
                float3 rays = 0;
                if (front > 0.5)
                {
                    const int N = 28;
                    float2 delta = (sp - uv) * (_RayLength / N);
                    float2 p = uv;
                    float decay = 1;
                    [loop] for (int k = 0; k < N; k++)
                    {
                        p += delta;
                        float2 q = saturate(p);
                        float3 s = tex2Dlod(_MainTex, float4(q, 0, 0)).rgb;
                        float l = dot(s, float3(0.2126, 0.7152, 0.0722));
                        rays += smoothstep(_RayThreshold, 1.0, l) * decay;
                        decay *= 0.93;
                    }
                    rays /= N;
                }
                float2 dv = (uv - sp) * float2(aspect, 1);
                float r = length(dv);
                float halo = front * (exp(-r * 5.0) * 0.7 + exp(-r * 1.6) * 0.3);
                float veil = pow(facing, 6) * (0.6 + 0.4 * front) * (1 + _Glare);

                float3 add = _GlareTint.rgb * (rays * _RayStrength * front + halo * _HaloStrength + veil * _VeilStrength) * g;

                // ghosts on the line sun -> centre -> beyond, only when the sun is on screen
                float onScreen = front * saturate(1 - 2 * max(abs(sp.x - 0.5), abs(sp.y - 0.5)) + 0.4);
                [unroll] for (int j = 0; j < 4; j++)
                {
                    float2 gp = sp + (float2(0.5, 0.5) - sp) * GhostPos[j];
                    float gr = length((uv - gp) * float2(aspect, 1));
                    float disc = 1 - smoothstep(GhostRad[j] * 0.6, GhostRad[j], gr);
                    add += GhostTint[j] * disc * _GhostStrength * onScreen * g * (j == 3 ? 0.5 : 1);
                }

                col = col + add;
                // highlights burn toward white instead of clipping to a hue
                float over = max(col.r, max(col.g, col.b));
                col = lerp(col, float3(1, 1, 1), saturate(over - 1) * 0.6);
                return lerp(saturate(col), float3(1, 1, 1), saturate(_Whiteout));
            }

            static const float3 Palette[24] =
            {
                float3(7, 6, 13), float3(20, 19, 42), float3(38, 43, 74), float3(62, 74, 114),
                float3(111, 134, 176), float3(201, 214, 234), float3(244, 241, 230), float3(42, 27, 23),
                float3(77, 47, 36), float3(122, 74, 50), float3(176, 120, 72), float3(227, 180, 106),
                float3(138, 90, 74), float3(201, 144, 122), float3(232, 194, 168), float3(58, 45, 63),
                float3(107, 80, 112), float3(143, 122, 58), float3(216, 194, 122), float3(91, 93, 99),
                float3(154, 154, 150), float3(79, 209, 139), float3(200, 50, 75), float3(178, 58, 138)
            };
            static const float Bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            float3 LinToSrgb(float3 c)
            {
                c = saturate(c);
                return c <= 0.0031308 ? c * 12.92 : 1.055 * pow(c, 1.0 / 2.4) - 0.055;
            }
            float3 SrgbToLin(float3 c)
            {
                return c <= 0.04045 ? c / 12.92 : pow((c + 0.055) / 1.055, 2.4);
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 lin = Glare(i.uv, tex2D(_MainTex, i.uv).rgb);
                if (_Quantize < 0.5) return fixed4(lin, 1);
            #ifdef UNITY_COLORSPACE_GAMMA
                float3 srgb = saturate(lin) * 255.0;
            #else
                float3 srgb = LinToSrgb(lin) * 255.0;
            #endif
                int2 px = int2(floor(i.uv * _MainTex_TexelSize.zw));
                px.y = int(_MainTex_TexelSize.w) - 1 - px.y;   // row 0 = top
                px &= 3;
                srgb += (Bayer[px.y * 4 + px.x] / 16.0 - 0.5) * _DitherAmount;

                const float3 w = float3(0.5477226, 0.7681146, 0.3316625);
                float best = 1e9;
                float3 pick = Palette[0];
                [unroll] for (int k = 0; k < 24; k++)
                {
                    float3 d = (srgb - Palette[k]) * w;
                    float dd = dot(d, d);
                    if (dd < best) { best = dd; pick = Palette[k]; }
                }
            #ifdef UNITY_COLORSPACE_GAMMA
                return fixed4(pick / 255.0, 1);
            #else
                return fixed4(SrgbToLin(pick / 255.0), 1);
            #endif
            }
            ENDCG
        }
    }
}
