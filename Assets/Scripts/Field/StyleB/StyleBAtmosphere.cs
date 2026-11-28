using UnityEngine;

namespace EMET.StyleB
{
    /// <summary>
    /// Style-B test scene: sun, sky and fog as global shader values (_SB_*) for EMET/StyleB/FieldLit and
    /// EMET/StyleB/FieldSky. Numbers are the Blender render parameters of style_B.png (Docs/ArtPipeline.md 2.7.1).
    /// Runs in edit mode too, so the Scene view shows the same light and fog.
    /// </summary>
    [ExecuteAlways]
    public class StyleBAtmosphere : MonoBehaviour
    {
        [Header("Sun")]
        [Tooltip("Degrees above the horizon.")] public float sunElevation = 7f;
        [Tooltip("Degrees to the right of straight down the road (+Z).")] public float sunAzimuth = 25f;
        public Color sunColor = new Color(1.0f, 0.62f, 0.32f);   // linear
        [Tooltip("Blender sun strength (W/m², white diffuse at normal incidence = this value).")]
        public float sunIntensity = 4.5f;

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
        }
    }
}
