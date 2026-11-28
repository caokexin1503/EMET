using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EMET.Tests
{
    /// <summary>Field3D：跳过守则 → 能按 W 门控起跑 → 地块生成 → 各段截图到 Screenshots/（检查风格 B）。</summary>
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
            Assert.AreEqual(InputGateState.WOnly, InputGate.State, "0:20 后应进入 WOnly");

            var runner = Object.FindFirstObjectByType<FieldRunner>();
            var pixel = Object.FindFirstObjectByType<FieldPixelOutput>();
            Assert.IsNotNull(pixel.Output);
            Assert.Greater(Object.FindObjectsByType<FieldChunk>(FindObjectsSortMode.None).Length, 3, "前方应已生成地块");
            yield return Shot(pixel, "30_field_wheat");

            // 往前挪一段，看麦田夹废墟、废墟街道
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
            yield return null;   // WaitForEndOfFrame 在 batchmode 里不触发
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
