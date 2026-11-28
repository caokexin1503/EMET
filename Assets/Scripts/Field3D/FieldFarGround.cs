using UnityEngine;

namespace EMET
{
    /// <summary>远处的地面：一块很大的 Wheat Dark 平面，跟着主角走，盖住地块外面和麦田画不到的地方（雾会把它融进地平线）。</summary>
    public class FieldFarGround : MonoBehaviour
    {
        [SerializeField] Transform viewer;
        [SerializeField] float height = -0.03f;
        [Tooltip("麦田段结束后隐藏（悬浮碎块段没有地面）。")]
        public bool visible = true;

        Renderer rend;

        void Awake() => rend = GetComponent<Renderer>();

        void LateUpdate()
        {
            if (rend != null) rend.enabled = visible;
            if (viewer == null) return;
            var p = viewer.position;
            transform.position = new Vector3(Mathf.Round(p.x / 10f) * 10f, height, Mathf.Round(p.z / 10f) * 10f);
        }
    }
}
