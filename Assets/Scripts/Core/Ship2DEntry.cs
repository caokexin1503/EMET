using UnityEngine;

namespace EMET
{
    /// <summary>Starts the master clock once the Ship2D scene has loaded.</summary>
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
