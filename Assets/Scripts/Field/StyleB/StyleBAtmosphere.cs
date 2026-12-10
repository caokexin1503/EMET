using UnityEngine;

namespace EMET.StyleB
{
    /// <summary>
    /// Style-B test scene: sun, sky and fog as global shader values (_SB_*) for EMET/StyleB/FieldLit and
    /// EMET/StyleB/FieldSky. Numbers are the Blender render parameters of style_B.png (Docs/ArtPipeline.md 2.7.1).
    /// Runs in edit mode too, so the Scene view shows the same light and fog.
    /// Ending sequence: the sun sits dead ahead on the road's axis, low on the horizon; <see cref="glare"/> (0 = normal,
    /// 1 = liftoff peak, 2 = whiteout) brightens the sun's halo, the sky and the fog toward the sun.
    /// </summary>
    [ExecuteAlways]
    public class StyleBAtmosphere : MonoBehaviour
    {
        [Header("Sun")]
        [Tooltip("Degrees above the horizon.")] public float sunElevation = 4f;
        [Tooltip("Degrees to the right of straight down the road (+Z). 0 = dead ahead on the road's axis.")] public float sunAzimuth = 0f;
        public Color sunColor = new Color(1.0f, 0.62f, 0.32f);   // linear
        [Tooltip("Blender sun strength (W/m², white diffuse at normal incidence = this value).")]
        public float sunIntensity = 4.5f;

        [Header("Sun glare (sky and fog)")]
        [Tooltip("Hot core angular radius, degrees.")] public float sunCoreRadius = 1.1f;
        [Tooltip("Halo falloff width, degrees (exp(-angle / width)).")] public float sunHaloWidth = 6f;
        [Tooltip("Halo brightness added to the sky.")] public float sunHaloStrength = 0.7f;
        [Tooltip("Broad brightening of sky and fog toward the sun.")] public float sunGlowStrength = 0.25f;
        [Tooltip("Colour of the glare (linear).")] public Color glareColor = new Color(1.0f, 0.86f, 0.62f);
        [Tooltip("Scripted glare ramp: 0 normal, 1 liftoff peak, 2 whiteout. Multiplies halo and glow.")]
        public float glare = 0f;

        [Header("Sky (linear)")]
        public Color skyHorizon = new Color(1.0f, 0.62f, 0.34f);
        public Color skyZenith = new Color(0.20f, 0.26f, 0.48f);
        [Tooltip("Blender world strength: the sky as light source.")] public float ambient = 0.7f;
        [Tooltip("Blender world strength also scales the visible sky.")] public float skyExposure = 0.7f;

        [Header("Fog (linear)")]
        public Color fogColor = new Color(0.98f, 0.66f, 0.40f);
        public float fogStart = 30f;
        public float fogDepth = 800f;
        [Range(0f, 1f)] public float fogMax = 0.6f;

        [Header("Void (ending shatter)")]
        [Tooltip("0 = normal sky; 1 = below the horizon the sky is void (seen only where the ground has broken away). Set by StyleBSequence.")]
        [Range(0f, 1f)] public float voidAmount = 0f;
        [Tooltip("Void just below the horizon: Space Blue #262b4a (sRGB).")] public Color voidHorizon = new Color32(0x26, 0x2b, 0x4a, 0xff);
        [Tooltip("Void straight down: Deep Navy #14132a (sRGB).")] public Color voidDeep = new Color32(0x14, 0x13, 0x2a, 0xff);

        public Vector3 SunDirection
        {
            get
            {
                float e = sunElevation * Mathf.Deg2Rad, a = sunAzimuth * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
            }
        }

        void OnEnable() => Apply();
        void OnValidate() => Apply();
        void Update() => Apply();

        public void Apply()
        {
            Shader.SetGlobalVector("_SB_SunDir", SunDirection);
            Shader.SetGlobalVector("_SB_SunColor", (Vector4)(sunColor * sunIntensity));
            Shader.SetGlobalVector("_SB_SkyHorizon", (Vector4)skyHorizon);
            Shader.SetGlobalVector("_SB_SkyZenith", (Vector4)skyZenith);
            Shader.SetGlobalFloat("_SB_Ambient", ambient);
            Shader.SetGlobalFloat("_SB_SkyExposure", skyExposure);
            Shader.SetGlobalVector("_SB_FogColor", (Vector4)fogColor);
            Shader.SetGlobalVector("_SB_FogParams", new Vector4(fogStart, fogDepth, fogMax, 0));
            Shader.SetGlobalVector("_SB_GlareColor", (Vector4)glareColor);
            Shader.SetGlobalVector("_SB_SunGlare", new Vector4(sunCoreRadius * Mathf.Deg2Rad, Mathf.Max(0.01f, sunHaloWidth) * Mathf.Deg2Rad,
                sunHaloStrength, sunGlowStrength));
            Shader.SetGlobalFloat("_SB_Glare", glare);
            Shader.SetGlobalFloat("_SB_Void", voidAmount);
            Shader.SetGlobalVector("_SB_VoidHorizon", (Vector4)voidHorizon.linear);
            Shader.SetGlobalVector("_SB_VoidDeep", (Vector4)voidDeep.linear);
        }
    }
}
