using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Tests
{
    /// <summary>
    /// Edit Mode tests checking canonical LevelAssets, power-up forecast parity, RouteSpec building,
    /// runtime immutability, and seedless species shuffling.
    /// </summary>
    public class GeneratedLevels
    {
        /// <summary>Verifies Hint, Thimble, and Spyglass forecasts match live ticks without mutating saved LevelAssets.</summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void ToolsPreserveAssetReplayAndImmutability(int stage)
        {
            var asset = Replays.Data.GetLevel(stage);
            Assert.IsNotNull(asset);
            string beforeJson = JsonUtility.ToJson(asset);

            var a = new Core.GameSession(asset.Convert());
            var b = new Core.GameSession(asset.Convert());
            a.Refill(32);
            b.Refill(32);

            var hint = a.Use(Core.Tool.Hint);
            Assert.True(hint.Accepted);
            Assert.AreEqual(hint.Target, b.Use(Core.Tool.Hint).Target);
            Assert.True(a.State.Preview(hint.Target).Accepted);
            Assert.Zero(a.State.Tick);

            var id = a.State.Boxes.First(x => a.Eligible(Core.Tool.Thimble, x)).Id;
            Assert.True(a.Use(Core.Tool.Thimble, id).Accepted);
            Assert.True(b.Use(Core.Tool.Thimble, id).Accepted);
            a.Refill();
            var preview = a.Use(Core.Tool.Spyglass);
            foreach (var frame in preview.Frames.Skip(1))
            {
                b.Advance(b.State.Interval);
                Assert.AreEqual(frame.Tick, b.State.Tick);
                CollectionAssert.AreEqual(frame.Slots, b.State.Slots);
                CollectionAssert.AreEqual(frame.Boxes.Select(x => x.Count), b.State.Boxes.Select(x => x.Count));
            }
            Assert.Zero(a.State.Tick);
            Assert.AreEqual(1, a.State.Pending);
            Assert.AreEqual(beforeJson, JsonUtility.ToJson(asset), "Runtime gameplay must never mutate LevelAsset.");
        }

        /// <summary>Verifies RouteBuilder constructs valid layouts matching expected slot and dock counts for presets 1–3.</summary>
        [TestCase(1, 14, 3)]
        [TestCase(2, 22, 5)]
        [TestCase(3, 20, 6)]
        public void PresetRoutesBuildCleanly(int preset, int capacity, int boxes)
        {
            var level = ScriptableObject.CreateInstance<LevelAsset>();
            PuzzleGenerator.FillOriginal(level, preset);
            var built = RouteBuilder.Build(level, code => new GameObject(code));
            try
            {
                Assert.AreEqual(capacity, built.slots.Length);
                Assert.AreEqual(boxes, built.docks.Length);
                Assert.IsEmpty(LevelChecks.Level(level).Errors);
                PuzzleGenerator.ShuffleSpecies(level);
                Assert.IsEmpty(LevelChecks.Level(level).Errors);
            }
            finally
            {
                Object.DestroyImmediate(built.gameObject);
                Object.DestroyImmediate(level);
            }
        }

        /// <summary>Verifies ScenarioFixture asset exists and passes validation independent of campaign order.</summary>
        [Test]
        public void ScenarioFixtureIsValid()
        {
            var fixture = AssetDatabase.LoadAssetAtPath<LevelAsset>("Assets/_PlushParade/Data/Fixtures/ScenarioLevel3.asset");
            Assert.IsNotNull(fixture);
            Assert.IsEmpty(LevelChecks.Level(fixture).Errors);
        }
    }
}
