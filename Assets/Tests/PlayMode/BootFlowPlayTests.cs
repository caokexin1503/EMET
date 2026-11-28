using System.Collections;
using EMET.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EMET.Tests
{
    /// <summary>从标题一路走到书房：BEGIN → 提示屏 → 黑屏守则 → Ship2D。任何报错都会让测试失败。</summary>
    public class BootFlowPlayTests
    {
        [UnityTest, Timeout(90000)]
        public IEnumerator TitleToStudy()
        {
            CompletionFlag.Clear();
            SceneManager.LoadScene("Boot");
            yield return null;
            var title = Object.FindFirstObjectByType<TitleScreen>();
            Assert.IsNotNull(title);
            title.Begin();

            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsNotNull(GameObject.Find("Notice"), "提示屏应已显示");
            Assert.IsNull(GameObject.Find("Title"), "标题应已隐藏");
            yield return new WaitForSecondsRealtime(3f);
            title.Continue();

            var principle = Object.FindFirstObjectByType<PrincipleSequence>(FindObjectsInactive.Include);
            yield return WaitUntil(() => principle.Playing, 5f);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Ship2D", 30f);
            yield return new WaitForSecondsRealtime(1f);

            Assert.IsNotNull(GameDirector.Instance);
            Assert.AreEqual(GamePhase.Awake, GameDirector.Instance.Phase);
            var doctor = Object.FindFirstObjectByType<DoctorFollower>();
            Assert.IsFalse(doctor.GetComponent<SpriteRenderer>().enabled, "博士第 5 分钟才出现");

            // 镜子：打开特写
            var mirror = Object.FindFirstObjectByType<Mirror>();
            Object.FindFirstObjectByType<PlayerController2D>().Teleport(mirror.PromptAnchor.position.x);
            yield return new WaitForFixedUpdate();
            mirror.Interact();
            yield return new WaitForSecondsRealtime(0.5f);
            var closeup = Object.FindFirstObjectByType<MirrorCloseup>();
            Assert.IsNotNull(closeup);
            Assert.IsTrue(closeup.IsOpen);
            mirror.Interact();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(closeup.IsOpen);

            // 跳到第 5 分钟：博士出现
            GameDirector.Instance.DebugJumpTo(5 * 60 + 1);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(doctor.GetComponent<SpriteRenderer>().enabled, "博士应已出现");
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
