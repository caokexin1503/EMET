using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Atmosphere parameters for Field3D style B (ArtPipeline 2.7.1), set as global shader parameters for EMET/FieldLit and EMET/FieldSky:
    /// two-color sky gradient (horizon / zenith), ambient strength 0.7, fog (start 30 m, depth 800 m, quadratic falloff, 60% max).
    /// Colors are the linear values given in the doc. Also applies in the editor, so the Scene view shows the same sky and fog.
    /// </summary>
    [ExecuteAlways]
    public class FieldAtmosphere : MonoBehaviour
    {
        static readonly int FogColorId = Shader.PropertyToID("_EMET_FogColor");
        static readonly int FogParamsId = Shader.PropertyToID("_EMET_FogParams");
        static readonly int HorizonId = Shader.PropertyToID("_EMET_SkyHorizon");
        static readonly int ZenithId = Shader.PropertyToID("_EMET_SkyZenith");
        static readonly int AmbientId = Shader.PropertyToID("_EMET_Ambient");

        [Header("Sky (linear color)")]
        public Color skyHorizon = new Color(1.0f, 0.62f, 0.34f);
        public Color skyZenith = new Color(0.20f, 0.26f, 0.48f);
        [Range(0f, 2f)] public float ambient = 0.7f;

        [Header("Fog (linear color)")]
        public Color fogColor = new Color(0.98f, 0.66f, 0.40f);
        public float fogStart = 30f;
        public float fogDepth = 800f;
        [Range(0f, 1f)] public float fogMax = 0.6f;

        /// <summary>Adjusted by FieldDirector and others when fading out (0 = normal, 1 = fully swallowed by fog).</summary>
        [Range(0f, 1f)] public float fade;

        void OnEnable() => Apply();
        void OnValidate() => Apply();
        void Update() => Apply();

        public void Apply()
        {
            Shader.SetGlobalColor(HorizonId, skyHorizon);
            Shader.SetGlobalColor(ZenithId, skyZenith);
            Shader.SetGlobalFloat(AmbientId, ambient);
            Shader.SetGlobalColor(FogColorId, fogColor);
            Shader.SetGlobalVector(FogParamsId, new Vector4(fogStart, fogDepth, Mathf.Lerp(fogMax, 1f, fade), 0));
        }
    }
}
