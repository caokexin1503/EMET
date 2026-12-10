using System.Linq;
using EMET.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EMET.Tests
{
    /// <summary>Checks for the pixel font, the title screen and art integration.</summary>
    public class TitleAndArtTests
    {
        [Test]
        public void PixelFontCoversPrintableAscii()
        {
            for (char c = ' '; c <= '~'; c++) Assert.IsTrue(PixelFont.Has(c), $"missing glyph '{c}'");
            Assert.IsTrue(PixelFont.Has(PixelFont.Cursor));
        }

        [Test]
        public void PrincipleTextIsTheTwoRules()
        {
            var lines = PrincipleSequence.DefaultText.Split('\n');
            Assert.AreEqual("principle:", lines[0]);
            Assert.AreEqual("move forward", lines[1].Trim());
            Assert.AreEqual("do not harm humans", lines[2].Trim());
        }

        [Test]
        public void PixelFontMeasure()
        {
            Assert.AreEqual(new Vector2Int(16, 3), PixelFont.MeasureCells("principle:\n    move forward\nab"));
        }

        [Test]
        public void CharacterSheetsAreSlicedIntoSquareFrames()
        {
            foreach (var (sheet, n, size) in new[] { ("Adam_Walk", 8, 80), ("Adam_Idle", 4, 80), ("Loew_Walk", 8, 72), ("Loew_Talk", 4, 72) })
            {
                var path = $"Assets/Art/Sprites/Characters/{sheet}_Sheet.png";
                var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
                Assert.AreEqual(n, sprites.Length, sheet);
                foreach (var s in sprites)
                {
                    Assert.AreEqual(size, (int)s.rect.width, s.name);
                    Assert.AreEqual(16f, s.pixelsPerUnit, s.name);
                    Assert.AreEqual(0f, s.pivot.y, 0.01f, s.name + " pivot should be at the feet");
                }
            }
        }

        [Test]
        public void BootSceneIsWired()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity");
            var title = Object.FindFirstObjectByType<TitleScreen>();
            Assert.IsNotNull(title);
            var so = new SerializedObject(title);
            foreach (var f in new[] { "titleGroup", "keycap", "met", "begin", "noticeGroup", "noticeText", "principle" })
                Assert.IsNotNull(so.FindProperty(f).objectReferenceValue, f);
            StringAssert.Contains("cannot be paused or saved", so.FindProperty("notice").stringValue);
        }

        [Test]
        public void MirrorCloseupHasAllStates()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Ship2D.unity");
            var c = Object.FindObjectsByType<MirrorCloseup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            var so = new SerializedObject(c);
            foreach (var arr in new[] { "open", "blink", "tentacles" })
            {
                var p = so.FindProperty(arr);
                for (int i = 0; i < p.arraySize; i++) Assert.IsNotNull(p.GetArrayElementAtIndex(i).objectReferenceValue, $"{arr}[{i}]");
            }
            Assert.IsNotNull(so.FindProperty("skeleton").objectReferenceValue);
            var face = (UnityEngine.UI.Image)so.FindProperty("face").objectReferenceValue;
            Assert.AreEqual(new Vector2(720, 960), face.rectTransform.sizeDelta, "240×320 shown at 3x");
        }
    }
}
