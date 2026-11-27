using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 博士：跟在主角身后约 1.5 单位，SmoothDamp 平滑跟随。
    /// 主角调头时从一侧绕到另一侧（经过时稍微下沉/后移，不穿过主角）。
    /// 不透明度由 DoctorMood 与观测值共同决定。
    /// </summary>
    public class DoctorFollower : MonoBehaviour
    {
        [SerializeField] PlayerController2D player;
        [SerializeField] float followDistance = 1.5f;
        [SerializeField] float smoothTime = 0.45f;
        [SerializeField] SpriteRenderer spriteRenderer;

        public DoctorMood Mood { get; private set; } = DoctorMood.Gentle;

        float velX;
        static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        static readonly int FlickerId = Shader.PropertyToID("_Flicker");
        MaterialPropertyBlock block;

        void OnEnable() => GameDirector.DoctorMoodChanged += OnMood;
        void OnDisable() => GameDirector.DoctorMoodChanged -= OnMood;
        void OnMood(DoctorMood m) => Mood = m;

        void LateUpdate()
        {
            if (player == null) return;
            float targetX = player.transform.position.x - player.Facing * followDistance;
            var p = transform.position;
            p.x = Mathf.SmoothDamp(p.x, targetX, ref velX, smoothTime);
            transform.position = p;

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = velX < -0.05f || (Mathf.Abs(velX) < 0.05f && player.transform.position.x < p.x);
                block ??= new MaterialPropertyBlock();
                spriteRenderer.GetPropertyBlock(block);
                block.SetFloat(OpacityId, Observation.Value);
                block.SetFloat(FlickerId, MoodFlicker(Mood));
                spriteRenderer.SetPropertyBlock(block);
            }
        }

        static float MoodFlicker(DoctorMood m) => m switch
        {
            DoctorMood.Gentle => 0f,
            DoctorMood.Sermon => 0.1f,
            DoctorMood.Fanatic => 0.3f,
            _ => 0.6f,
        };
    }
}
