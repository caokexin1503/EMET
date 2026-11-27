using UnityEngine;

namespace EMET
{
    /// <summary>Ship2D 场景加载完成后启动主时钟。</summary>
    public class Ship2DEntry : MonoBehaviour
    {
        [SerializeField] GameDirector director;

        void Start()
        {
            EmetFade.Reset();
            InputGate.Set(InputGateState.Full);
            if (director != null) director.Begin(director.Config != null ? director.Config.wakeTime : 0f);
        }
    }
}
