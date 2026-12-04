using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 房间里镜子的倒影（PhilC 2026-12-04）：主角当前帧的精灵左右翻转、缩小一点、压暗偏蓝、半透明，
    /// 用 SpriteMask 裁在镜面范围内——主角走过镜子前，镜子里有他的影子。镜子当作微微侧着：
    /// 主角在镜子左边时倒影在镜面右侧，走到右边时倒影移到左侧。
    /// 后期（镜子状态 2 起）倒影慢半拍：用的是 lag 秒之前的位置和帧。
    /// </summary>
    public class MirrorReflection : MonoBehaviour
    {
        [SerializeField] SpriteRenderer source;           // 主角
        [Tooltip("镜面（世界坐标，S01 x 143–171、y 74–133）。")]
        [SerializeField] Rect glass = new Rect(-1.0625f, 0.75f, 1.8125f, 3.75f);
        [SerializeField] Color tint = new Color(0.30f, 0.38f, 0.56f, 0.55f);
        [Tooltip("倒影比本人小一点（在镜子后面）。")]
        [SerializeField] float scale = 0.85f;
        [Tooltip("倒影脚底的高度（世界 y）。")]
        [SerializeField] float footY = 0.35f;
        [Tooltip("镜子微微侧着：倒影 x = 镜面中心 + (镜面中心 - 主角 x) × 这个值。主角从左边走近时，倒影出现在镜面右侧，不会被本人挡住。")]
        [SerializeField] float angle = 0.45f;
        [Tooltip("各镜子状态下倒影落后多少秒（0 年轻 … 5）。")]
        [SerializeField] float[] lagByState = { 0f, 0f, 0.18f, 0.35f, 0.5f, 0.5f };

        SpriteRenderer sr;
        int state;
        readonly List<(float t, float x, Sprite s, bool flip)> history = new List<(float, float, Sprite, bool)>();

        public float Lag => lagByState.Length > 0 ? lagByState[Mathf.Clamp(state, 0, lagByState.Length - 1)] : 0f;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.color = tint;
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

            // 镜面遮罩：1 单位的白方块按镜面大小拉伸
            var maskGo = new GameObject("GlassMask");
            maskGo.transform.SetParent(transform.parent, false);
            maskGo.transform.position = new Vector3(glass.center.x, glass.center.y, 0f);
            maskGo.transform.localScale = new Vector3(glass.width, glass.height, 1f);
            var mask = maskGo.AddComponent<SpriteMask>();
            var tex = Texture2D.whiteTexture;
            mask.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
        }

        void OnEnable() => GameDirector.MirrorStateChanged += OnState;
        void OnDisable() => GameDirector.MirrorStateChanged -= OnState;
        void OnState(int s) => state = s;

        void LateUpdate()
        {
            if (source == null || sr == null) return;
            float now = Time.unscaledTime;
            history.Add((now, source.transform.position.x, source.sprite, source.flipX));
            float lag = Lag;
            // 找 lag 秒前的那一帧（没有就用最早的）
            int i = history.Count - 1;
            while (i > 0 && history[i].t > now - lag) i--;
            var h = history[i];
            if (i > 0) history.RemoveRange(0, i);

            sr.enabled = source.enabled && h.s != null;
            sr.sprite = h.s;
            sr.flipX = !h.flip;
            float x = glass.center.x + (glass.center.x - h.x) * angle;
            transform.position = new Vector3(Mathf.Round(x * 16f) / 16f, footY, 0f);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
