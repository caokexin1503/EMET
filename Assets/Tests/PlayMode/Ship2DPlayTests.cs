using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EMET.Tests
{
    /// <summary>
    /// 书房里的主要玩法：信件到达 → 打开 → 关闭触发反应对话；向左走触发“别回头”；
    /// 疑虑最后一句之后失控走向玻璃 → E 淡出 → 碎裂 → 切到 3D。
    /// </summary>
    public class Ship2DPlayTests
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator LetterThenGlass()
        {
            SceneManager.LoadScene("Ship2D");
            yield return null;
            yield return null;
            var gd = GameDirector.Instance;
            Assert.IsNotNull(gd);

            // 情报 1 在第 300 秒到；从 298 秒开始快进
            gd.DebugJumpTo(298f);
            gd.timeMultiplier = 10f;
            var letters = Object.FindFirstObjectByType<LetterSystem>();
            yield return WaitUntil(() => letters.UnreadCount > 0, 5f);
            gd.timeMultiplier = 1f;
            Assert.IsTrue(letters.HandleInteract(), "E 应先打开信件");
            Assert.IsTrue(letters.IsOpen);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(letters.HandleInteract(), "再按 E 关闭");
            Assert.IsFalse(letters.IsOpen);
            Assert.AreEqual(1, letters.LettersRead);
            Assert.IsTrue(DialogueRunner.Instance.IsPlaying, "关信后应播放博士开场或信件反应");

            // 失控走向玻璃
            var glass = Object.FindFirstObjectByType<GlassWall>();
            var player = Object.FindFirstObjectByType<PlayerController2D>();
            glass.BeginWalk();
            Assert.AreEqual(InputGateState.AutoWalk, InputGate.State);
            player.Teleport(glass.ContactX - 0.3f);
            yield return WaitUntil(() => EmetFade.Alpha <= 0.01f, 5f);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == SceneLoader.Field3DStyleB, 20f);
        }

        static IEnumerator WaitUntil(System.Func<bool> cond, float timeout)
        {
            float t = 0;
            while (!cond())
            {
                t += Time.unscaledDeltaTime;
                if (t > timeout) Assert.Fail("timeout");
                yield return null;
            }
        }
    }
}
