using System.Linq;
using Ink.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EMET.Tests
{
    /// <summary>Technical Design · automated tests: events sorted by time, no missing Ink knots, every letter has a reaction dialogue.</summary>
    public class TimelineConfigTests
    {
        const string ConfigPath = "Assets/Config/TimelineConfig.asset";
        const string InkJsonPath = "Assets/Ink/main.json";

        TimelineConfig config;
        Story story;

        [OneTimeSetUp]
        public void Load()
        {
            config = AssetDatabase.LoadAssetAtPath<TimelineConfig>(ConfigPath);
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(InkJsonPath);
            Assert.IsNotNull(config, "TimelineConfig missing: " + ConfigPath);
            Assert.IsNotNull(json, "Ink not compiled: " + InkJsonPath);
            story = new Story(json.text);
        }

        bool HasKnot(string knot) => story.mainContentContainer.namedContent.ContainsKey(knot);

        [Test]
        public void EventsAreSortedByTime() => Assert.IsTrue(config.IsSorted());

        [Test]
        public void AllDialogueKnotsExist()
        {
            var missing = config.events.Where(e => e.type == TimelineEventType.StartDialogue && !HasKnot(e.stringParam))
                                       .Select(e => e.stringParam).ToList();
            CollectionAssert.IsEmpty(missing, "Missing knot: " + string.Join(", ", missing));
        }

        [Test]
        public void EveryLetterHasBodyAndReaction()
        {
            var letters = config.events.Where(e => e.type == TimelineEventType.DeliverLetter).Select(e => e.intParam).ToList();
            CollectionAssert.AreEquivalent(Enumerable.Range(1, 10), letters, "There should be exactly one each of letters 1–10");
            foreach (var n in letters)
            {
                Assert.IsTrue(HasKnot(LetterSystem.KnotFor(n)), $"Missing {LetterSystem.KnotFor(n)}");
                Assert.IsTrue(HasKnot(LetterSystem.ReactionKnotFor(n)), $"Missing {LetterSystem.ReactionKnotFor(n)}");
            }
        }

        [Test]
        public void MirrorKnotsExist()
        {
            for (int s = 0; s <= 5; s++) Assert.IsTrue(HasKnot($"mirror_{s}"), $"Missing mirror_{s}");
        }

        [Test]
        public void ZoomStepsAreIntegerAndDescending()
        {
            var zooms = config.events.Where(e => e.type == TimelineEventType.ZoomStep).Select(e => e.intParam).ToList();
            CollectionAssert.AreEqual(new[] { 6, 5, 4, 3, 2, 1 }, zooms);
        }

        [Test]
        public void OrthoSizesMatchOutline()
        {
            Assert.AreEqual(5.625f, PixelZoomController.OrthoSize(6), 1e-4);
            Assert.AreEqual(33.75f, PixelZoomController.OrthoSize(1), 1e-4);
        }

        [Test]
        public void ExponentialSpeedHits300After90s()
        {
            Assert.AreEqual(300f, FieldRunner.SpeedAt(90f), 0.5f);
        }
    }
}
