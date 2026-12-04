using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EMET.Tests
{
    /// <summary>Field3D: skip the principle → the W gate allows running → chunks generate → screenshots of each section to Screenshots/ (checks style B).</summary>
    public class FieldPlayTests
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator FieldRunsAndRenders()
        {
            SceneManager.LoadScene("Field3D");
            yield return null;
            var director = FieldDirector.Instance;
            Assert.IsNotNull(director);
            director.DebugJumpTo(20.5f);
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(InputGateState.WOnly, InputGate.State, "Should be WOnly after 0:20");

            var runner = Object.FindFirstObjectByType<FieldRunner>();
            var pixel = Object.FindFirstObjectByType<FieldPixelOutput>();
            Assert.IsNotNull(pixel.Output);
            Assert.Greater(Object.FindObjectsByType<FieldChunk>(FindObjectsSortMode.None).Length, 3, "Chunks should have been generated ahead");
            yield return Shot(pixel, "30_field_wheat");

            // Move forward a bit to see the field with ruins and the ruined street
            director.DebugJumpTo(70f);
            yield return null;
            runner.transform.position += Vector3.forward * 300f;
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot(pixel, "31_field_mixed");

            director.DebugJumpTo(95f);
            yield return null;
            runner.transform.position += Vector3.forward * 300f;
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot(pixel, "32_field_ruins");

            pixel.quantize = false;
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot(pixel, "33_field_ruins_raw");
            pixel.quantize = true;

            director.DebugJumpTo(125f);
            yield return null;
            runner.transform.position += Vector3.forward * 300f;
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot(pixel, "34_field_floating");
        }

        static IEnumerator Shot(FieldPixelOutput pixel, string name)
        {
            yield return null;   // WaitForEndOfFrame doesn't fire in batchmode
            var rt = pixel.Output;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Directory.CreateDirectory("Screenshots");
            File.WriteAllBytes(Path.Combine("Screenshots", name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
