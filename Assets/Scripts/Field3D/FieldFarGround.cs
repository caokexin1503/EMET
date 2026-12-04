using UnityEngine;

namespace EMET
{
    /// <summary>The distant ground: a large Wheat Dark plane that follows the player and covers everything beyond the chunks and the wheat draw range (fog blends it into the horizon).</summary>
    public class FieldFarGround : MonoBehaviour
    {
        [SerializeField] Transform viewer;
        [SerializeField] float height = -0.03f;
        [Tooltip("Hidden once the wheat field section ends (the floating-debris section has no ground).")]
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
