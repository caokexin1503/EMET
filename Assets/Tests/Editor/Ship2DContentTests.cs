using System.Linq;
using EMET.UI;
using Ink.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EMET.Tests
{
    /// <summary>2D content and wiring: every knot present, all four letter styles wired, dialogue bubbles / doctor / sound / cracks in the scene.</summary>
    public class Ship2DContentTests
    {
        const string InkJsonPath = "Assets/Ink/main.json";
        Story story;
        TextAsset json;

        [OneTimeSetUp]
        public void Load()
        {
            json = AssetDatabase.LoadAssetAtPath<TextAsset>(InkJsonPath);
            Assert.IsNotNull(json, "Ink not compiled: " + InkJsonPath);
            story = new Story(json.text);
        }

        bool HasKnot(string k) => story.mainContentContainer.namedContent.ContainsKey(k);

        [Test]
        public void InteractionAndPoolKnotsExist()
        {
            foreach (var k in new[]
                     {
                         AmbientLines.DontLookBackKnot, AmbientLines.IdleReturnKnot, DoctorFollower.TalkKnot,
                         GlassWall.GazeKnot, GlassWall.DoubtFinalKnot, "bookshelf", "screen_notice", PlaytimeHUD.HintKnot,
                     })
                Assert.IsTrue(HasKnot(k), "Missing knot " + k);
        }

        [Test]
        public void EveryMirrorStateHasDoctorTalkAndPoolLines()
        {
            foreach (var knot in new[] { DoctorFollower.TalkKnot, AmbientLines.DontLookBackKnot, AmbientLines.IdleReturnKnot })
                for (int ms = 0; ms <= 5; ms++)
                {
                    var s = new Story(json.text);
                    s.variablesState["phase"] = (int)GamePhase.Voyage;
                    s.variablesState["mirror_state"] = ms;
                    s.ChoosePathString(knot);
                    string text = s.ContinueMaximally().Trim();
                    Assert.IsNotEmpty(text, $"{knot} @ mirror_state {ms}");
                }
        }

        [Test]
        public void LettersAreReadableLength()
        {
            for (int n = 1; n <= 10; n++)
            {
                story.ChoosePathString(LetterSystem.KnotFor(n));
                string body = story.ContinueMaximally();
                Assert.Greater(body.Length, 300, $"letter {n} too short");
                Assert.Less(body.Length, 3000, $"letter {n} too long for one screen");
            }
        }

        [Test]
        public void LetterStylesFollowOutline()
        {
            Assert.AreEqual(LetterStyle.SystemLog, LetterSystem.StyleFor(1));
            Assert.AreEqual(LetterStyle.SystemLog, LetterSystem.StyleFor(3));
            Assert.AreEqual(LetterStyle.ArchiveReport, LetterSystem.StyleFor(4));
            Assert.AreEqual(LetterStyle.ArchiveReport, LetterSystem.StyleFor(6));
            Assert.AreEqual(LetterStyle.Manuscript, LetterSystem.StyleFor(7));
            Assert.AreEqual(LetterStyle.Manuscript, LetterSystem.StyleFor(9));
            Assert.AreEqual(LetterStyle.Corrupted, LetterSystem.StyleFor(10));
        }

        [Test]
        public void NoticeComesFromInk()
        {
            string notice = TitleScreen.NoticeFromInk(json);
            Assert.IsNotNull(notice);
            StringAssert.Contains("two hours", notice);
            StringAssert.Contains("cannot be paused or saved", notice);
            StringAssert.Contains("suicide", notice);
            foreach (char c in notice) if (c != '\n') Assert.IsTrue(PixelFont.Has(c), $"pixel font lacks '{c}'");
        }

        [Test]
        public void Ship2DIsWired()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ship2D.unity");
            T One<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            void Wired(Object o, params string[] fields)
            {
                var so = new SerializedObject(o);
                foreach (var f in fields) Assert.IsNotNull(so.FindProperty(f).objectReferenceValue, $"{o.GetType().Name}.{f}");
            }

            var letters = One<LetterSystem>();
            Wired(letters, "icon", "inkJson");
            var panels = new SerializedObject(letters).FindProperty("stylePanels");
            Assert.AreEqual(4, panels.arraySize);
            for (int i = 0; i < 4; i++)
            {
                var view = (LetterView)panels.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.IsNotNull(view, $"panel {(LetterStyle)i}");
                Assert.AreEqual((LetterStyle)i, view.Style);
                Wired(view, "header", "body");
            }

            Wired(One<DialogueRunner>(), "inkJson", "text", "bubble", "worldCamera", "uiCanvas", "playerHead", "doctorHead", "bubbleBackground");
            var doctor = One<DoctorFollower>();
            Wired(doctor, "player", "spriteRenderer", "promptAnchor");
            Assert.IsNotNull(doctor.GetComponent<Collider2D>(), "The doctor needs a trigger area to talk with E");
            Wired(One<AmbientLines>(), "player");
            Wired(One<AudioDirector>(), "player");
            Wired(One<FrameCrackOverlay>(), "mask", "edge");
            Wired(One<PlaytimeHUD>(), "inkJson", "counter", "hint");
            Wired(One<Interactor>(), "letters", "prompt", "animator");
            Assert.GreaterOrEqual(Object.FindObjectsByType<InkInteractable>(FindObjectsSortMode.None).Length, 6, "Zooming out should reveal more bookshelves on the left");
        }
    }
}
