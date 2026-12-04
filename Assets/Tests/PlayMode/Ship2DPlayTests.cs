using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EMET.Tests
{
    /// <summary>
    /// Main gameplay in the study: a letter arrives → open → closing triggers the reaction dialogue; walking left triggers "don't look back";
    /// after the last doubt line, control is lost and he walks to the glass → E fades → shatter → cut to 3D.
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

            // Letter 1 arrives at second 300; fast-forward from 298
            gd.DebugJumpTo(298f);
            gd.timeMultiplier = 10f;
            var letters = Object.FindFirstObjectByType<LetterSystem>();
            yield return WaitUntil(() => letters.UnreadCount > 0, 5f);
            gd.timeMultiplier = 1f;
            Assert.IsTrue(letters.HandleInteract(), "E should open the letter first");
            Assert.IsTrue(letters.IsOpen);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(letters.HandleInteract(), "E again closes it");
            Assert.IsFalse(letters.IsOpen);
            Assert.AreEqual(1, letters.LettersRead);
            Assert.IsTrue(DialogueRunner.Instance.IsPlaying, "After closing the letter, the doctor's intro or the letter reaction should play");

            // Losing control and walking to the glass
            var glass = Object.FindFirstObjectByType<GlassWall>();
            var player = Object.FindFirstObjectByType<PlayerController2D>();
            glass.BeginWalk();
            Assert.AreEqual(InputGateState.AutoWalk, InputGate.State);
            player.Teleport(glass.ContactX - 0.3f);
            yield return WaitUntil(() => EmetFade.Alpha <= 0.01f, 5f);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == SceneLoader.Field3DStyleB, 40f);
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
