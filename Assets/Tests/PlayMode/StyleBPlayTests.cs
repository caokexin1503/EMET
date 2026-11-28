using System.Collections;
using EMET.StyleB;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EMET.Tests
{
    /// <summary>Field3D_StyleB test scene: loads, runs forward, draws the world, and logs the average frame time.</summary>
    public class StyleBPlayTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator StyleBSceneRuns()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Field3D_StyleB.unity", new UnityEngine.SceneManagement.LoadSceneParameters());
#endif
            yield return null;
            var runner = Object.FindFirstObjectByType<StyleBRunner>();
            var world = Object.FindFirstObjectByType<StyleBWorld>();
            Assert.IsNotNull(runner);
            Assert.IsNotNull(world);

            double start = runner.Distance;
            float t0 = Time.realtimeSinceStartup;
            int frames = 0;
            while (Time.realtimeSinceStartup - t0 < 3f) { frames++; yield return null; }
            float ms = (Time.realtimeSinceStartup - t0) * 1000f / frames;
            Debug.Log($"[StyleB] {frames} frames, {ms:F2} ms/frame avg, {world.LastInstanceCount} instances, ran {runner.Distance - start:F1} m");
            Assert.Greater(runner.Distance - start, 5.0, "runner should move forward");
            Assert.Greater(world.LastInstanceCount, 1000, "world should draw");

            // jump across a wrap and far down the road: still drawing
            runner.transform.position += Vector3.forward * 2500f;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.Less(runner.transform.position.z, StyleBRunner.WrapLength + 1f);
            Assert.Greater(world.LastInstanceCount, 1000);
        }
    }
}
