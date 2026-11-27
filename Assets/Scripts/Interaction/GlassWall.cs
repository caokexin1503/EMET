using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 玻璃：平时按 E 播放凝视独白；阶段五疑虑对话最后一句结束后 → AutoWalk + EmetFade，
    /// 主角到达玻璃后每走一个像素推进一帧裂纹，最后一帧碎裂 → 黑屏 → Field3D。
    /// </summary>
    public class GlassWall : MonoBehaviour, IInteractable
    {
        public const string DoubtFinalKnot = "doubt_final";

        [SerializeField] Transform promptAnchor;
        [SerializeField] PlayerController2D player;
        [SerializeField] SpriteRenderer crackRenderer;
        [SerializeField] Sprite[] crackFrames = new Sprite[6];
        [SerializeField] float contactX = 8f;  // 玻璃表面的 x

        bool walking, broken;

        public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;
        public bool CanInteract => !walking;

        void OnEnable() => DialogueRunner.KnotFinished += OnKnotFinished;
        void OnDisable() => DialogueRunner.KnotFinished -= OnKnotFinished;

        public void Interact() => DialogueRunner.Instance?.Play("glass_gaze");

        void OnKnotFinished(string knot)
        {
            if (knot != DoubtFinalKnot || walking) return;
            walking = true;
            InputGate.Set(InputGateState.AutoWalk);
            StartCoroutine(EmetFade.Run(3f));
            if (player != null) player.maxX = contactX + crackFrames.Length / (float)PlayerController2D.PixelsPerUnit + 0.1f;
        }

        void Update()
        {
            if (!walking || broken || player == null) return;
            int px = Mathf.FloorToInt((player.transform.position.x - contactX) * PlayerController2D.PixelsPerUnit);
            if (px < 0) return;
            if (px < crackFrames.Length)
            {
                if (crackRenderer != null) crackRenderer.sprite = crackFrames[px];
                return;
            }
            broken = true;
            GameDirector.Instance?.SetPhase(GamePhase.Field);
            SceneLoader.Load(SceneLoader.Field3D, fadeOut: 0.05f, hold: 2f, fadeIn: 1f);
        }
    }
}
