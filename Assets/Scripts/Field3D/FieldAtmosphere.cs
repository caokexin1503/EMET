using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Field3D 风格 B 的大气参数（《ArtPipeline》2.7.1），作为全局 Shader 参数给 EMET/FieldLit 和 EMET/FieldSky：
    /// 天空两色渐变（地平线 / 天顶）、环境光强度 0.7、雾（起点 30 m、深度 800 m、二次衰减、最多 60%）。
    /// 颜色按文档给的线性值填写。编辑器里也生效，Scene 视图就能看到同样的天空和雾。
    /// </summary>
    [ExecuteAlways]
    public class FieldAtmosphere : MonoBehaviour
    {
        static readonly int FogColorId = Shader.PropertyToID("_EMET_FogColor");
        static readonly int FogParamsId = Shader.PropertyToID("_EMET_FogParams");
        static readonly int HorizonId = Shader.PropertyToID("_EMET_SkyHorizon");
        static readonly int ZenithId = Shader.PropertyToID("_EMET_SkyZenith");
        static readonly int AmbientId = Shader.PropertyToID("_EMET_Ambient");

        [Header("天空（线性色）")]
        public Color skyHorizon = new Color(1.0f, 0.62f, 0.34f);
        public Color skyZenith = new Color(0.20f, 0.26f, 0.48f);
        [Range(0f, 2f)] public float ambient = 0.7f;

        [Header("雾（线性色）")]
        public Color fogColor = new Color(0.98f, 0.66f, 0.40f);
        public float fogStart = 30f;
        public float fogDepth = 800f;
        [Range(0f, 1f)] public float fogMax = 0.6f;

        /// <summary>消散时由 FieldDirector 等调整（0 = 正常，1 = 全部被雾吞掉）。</summary>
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
