using System;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Floating origin: when the player is more than 1000 m away, shift all root objects together with the player back near the origin.
    /// World-space particle systems must be shifted too (ShiftParticles).
    /// </summary>
    public class FloatingOrigin : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] float threshold = 1000f;

        public static event Action<Vector3> Shifted;

        readonly ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[4096];

        void LateUpdate()
        {
            if (player == null) return;
            Vector3 p = player.position;
            if (p.magnitude < threshold) return;

            Vector3 offset = -p;
            foreach (var root in gameObject.scene.GetRootGameObjects())
                root.transform.position += offset;

            foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                if (ps.main.simulationSpace == ParticleSystemSimulationSpace.World) ShiftParticles(ps, offset);

            Shifted?.Invoke(offset);
        }

        void ShiftParticles(ParticleSystem ps, Vector3 offset)
        {
            int n = ps.GetParticles(buffer);
            for (int i = 0; i < n; i++) buffer[i].position += offset;
            ps.SetParticles(buffer, n);
        }
    }
}
