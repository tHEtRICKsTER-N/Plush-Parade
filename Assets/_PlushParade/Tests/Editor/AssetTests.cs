using System.Linq;
using NUnit.Framework;
using PlushParade.Core;
using PlushParade.Editor;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Tests
{
    /// <summary>
    /// Edit Mode tests validating the data-driven campaign asset, immutable conversion,
    /// RouteSpec preset parity, StitchPolicy checks, and Level Dashboard CRUD helpers.
    /// </summary>
    public class AssetTests
    {
        /// <summary>Verifies the saved Campaign asset passes validation with zero errors or warnings.</summary>
        [Test]
        public void CataloguePasses()
        {
            var report = LevelChecks.Campaign(Replays.Data);
            Assert.That(report.Errors, Is.Empty, string.Join("\n", report.Errors));
            Assert.That(report.Warnings, Is.Empty, string.Join("\n", report.Warnings));
        }

        /// <summary>Verifies LevelAsset.Convert deep-copies groups and resolves dock ports without mutating the source asset.</summary>
        [Test]
        public void ConversionCopiesValues()
        {
            var level = Object.Instantiate(Replays.Data.GetLevel(1));
            try
            {
                string json = JsonUtility.ToJson(level);
                var copy = level.Convert();
                Assert.That(JsonUtility.ToJson(level), Is.EqualTo(json));
                level.boxes[0].groups.Clear();
                Assert.That(copy.Boxes[0].Groups.Count, Is.EqualTo(2));
                Assert.That(copy.Boxes[0].Port, Is.EqualTo(level.route.SlotIndexForDock(level.boxes[0].id)));
            }
            finally { Object.DestroyImmediate(level); }
        }

        /// <summary>Verifies LevelChecks reports multiple independent layout and data problems together.</summary>
        [Test]
        public void ReportsIndependentProblems()
        {
            var level = Object.Instantiate(Replays.Data.GetLevel(1));
            var prefab = AssetDatabase.LoadAssetAtPath<BoardLayout>("Assets/_PlushParade/Prefabs/Layouts/Route1.prefab");
            var route = Object.Instantiate(prefab);
            try
            {
                level.customLayoutPrefab = route;
                route.slots[0] = route.slots[1];
                route.docks[0].port = route.docks[1].port;
                level.boxes[0].groups[0] = new Row { count = -1 };
                level.milliseconds = 0;
                var errors = LevelChecks.Level(level).Errors;
                foreach (string field in new[] { "Interval", "Count", "Species", "port", "clearance" })
                    Assert.That(errors.Any(e => e.Contains(field)), Is.True, field);
                level.customLayoutPrefab = null;
                level.route = null;
                Assert.That(LevelChecks.Level(level).Errors.Any(e => e.Contains("Missing route spec")));
            }
            finally
            {
                Object.DestroyImmediate(route.gameObject);
                Object.DestroyImmediate(level);
            }
        }

        /// <summary>Verifies each level's own StitchPolicy controls validation regardless of campaign position.</summary>
        [Test]
        public void StitchPolicyControlsStitch()
        {
            var l1 = Object.Instantiate(Replays.Data.GetLevel(1));
            var l3 = Object.Instantiate(Replays.Data.GetLevel(3));
            try
            {
                l1.stitchPolicy = StitchPolicy.Required;
                Assert.That(LevelChecks.Level(l1).Errors.Any(e => e.Contains("MissingStitch")));
                l3.stitchPolicy = StitchPolicy.None;
                Assert.That(LevelChecks.Level(l3).Errors.Any(e => e.Contains("Placement")));
                l3.stitchPolicy = StitchPolicy.Optional;
                Assert.That(LevelChecks.Level(l3).Errors, Is.Empty);
                // Reordering levels in a campaign does not break stitch checks.
                var campaign = ScriptableObject.CreateInstance<Campaign>();
                try
                {
                    l1.stitchPolicy = StitchPolicy.None;
                    l3.stitchPolicy = StitchPolicy.Required;
                    campaign.levels.Add(l3);
                    campaign.levels.Add(l1);
                    Assert.That(LevelChecks.Campaign(campaign).Errors, Is.Empty);
                }
                finally { Object.DestroyImmediate(campaign); }
            }
            finally
            {
                Object.DestroyImmediate(l1);
                Object.DestroyImmediate(l3);
            }
        }

        /// <summary>Verifies RouteSpec presets match the original Route1–3 prefabs exactly.</summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RoutePresetsMatchOriginalPrefabs(int preset)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<BoardLayout>($"Assets/_PlushParade/Prefabs/Layouts/Route{preset}.prefab");
            var spec = RouteSpec.Preset(preset);
            Assert.AreEqual(prefab.slots.Length, spec.SlotCount);
            Assert.AreEqual(prefab.size.x, spec.BoardSize.x, .001f);
            Assert.AreEqual(prefab.size.y, spec.BoardSize.y, .001f);
            Assert.AreEqual(prefab.docks.Length, spec.docks.Count);
            foreach (var dock in prefab.docks)
                Assert.AreEqual(prefab.Index(dock), spec.SlotIndexForDock(dock.id), dock.id);
        }

        /// <summary>Verifies Dashboard CRUD helpers create, duplicate, reorder, toggle docks, and delete standalone assets cleanly.</summary>
        [Test]
        public void DashboardCrudWorksWithoutCodeChanges()
        {
            const string folder = "Assets/_PlushParade/Data/CrudTestTemp";
            AssetDatabase.CreateFolder("Assets/_PlushParade/Data", "CrudTestTemp");
            var campaign = ScriptableObject.CreateInstance<Campaign>();
            try
            {
                var l1 = LevelStudio.CreateLevelAsset(campaign, 1, folder);
                var l2 = LevelStudio.CreateLevelAsset(campaign, 2, folder);
                var l3 = LevelStudio.CreateLevelAsset(campaign, 3, folder);
                var l4 = LevelStudio.CreateLevelAsset(campaign, 0, folder);
                Assert.AreEqual(4, campaign.Count);
                Assert.That(LevelChecks.Campaign(campaign).Errors, Is.Empty);

                var dup = LevelStudio.DuplicateLevelAsset(campaign, l4);
                Assert.AreEqual(5, campaign.Count);
                Assert.AreSame(dup, campaign.GetLevel(5));

                Assert.IsTrue(LevelStudio.MoveLevel(campaign, 4, -1));
                Assert.AreSame(dup, campaign.GetLevel(4));

                // Side 1 cycles Off -> Outer -> Inner -> Off
                int side1Offset = l4.route.StraightOffsets(1)[0];
                int before = l4.route.docks.Count;
                LevelStudio.ToggleDock(l4, 1, side1Offset);
                Assert.AreEqual(before + 1, l4.route.docks.Count);
                Assert.IsFalse(l4.route.docks.Last().inner);
                LevelStudio.ToggleDock(l4, 1, side1Offset);
                Assert.IsTrue(l4.route.docks.Last().inner);
                LevelStudio.ToggleDock(l4, 1, side1Offset);
                Assert.AreEqual(before, l4.route.docks.Count);

                // Remove keeping asset vs removing & deleting file
                string dupPath = AssetDatabase.GetAssetPath(dup);
                Assert.IsTrue(LevelStudio.RemoveLevel(campaign, 3, deleteAssetFile: true));
                Assert.AreEqual(4, campaign.Count);
                Assert.IsFalse(AssetDatabase.LoadAssetAtPath<LevelAsset>(dupPath));

                string l4Path = AssetDatabase.GetAssetPath(l4);
                Assert.IsTrue(LevelStudio.RemoveLevel(campaign, 3, deleteAssetFile: false));
                Assert.AreEqual(3, campaign.Count);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<LevelAsset>(l4Path));
            }
            finally
            {
                Object.DestroyImmediate(campaign);
                AssetDatabase.DeleteAsset(folder);
            }
        }

        /// <summary>Verifies the pure-C# SolvabilitySolver finds verified winning sequences for Levels 1–3.</summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SolverProvesCampaignLevelsSolvable(int stage)
        {
            var asset = Replays.Data.GetLevel(stage);
            Assert.IsNotNull(asset);
            var result = SolvabilitySolver.Solve(asset.Convert(), maxNodes: 25000, timeBudgetMs: 3000);
            Assert.IsTrue(result.Solvable, $"Level {stage}: {result.Summary}");
            Assert.Greater(result.Moves.Count, 0);
            Debug.Log($"Level {stage} -> {result.Summary}");
        }

        /// <summary>Verifies SolvabilitySolver detects a deadlocked unsolvable board cleanly without false positives.</summary>
        [Test]
        public void SolverDetectsUnsolvableBoard()
        {
            // Tiny 2-slot loop where A (4 bunnies + 4 chicks) and B (4 chicks + 4 bunnies) cannot clear a full cycle without deadlocking.
            var def = new LevelDefinition(2, System.TimeSpan.FromMilliseconds(180),
                new BoxDefinition("A", 0, new Group(Species.Bunny, 2), new Group(Species.Chick, 2), new Group(Species.Bunny, 2), new Group(Species.Chick, 2)),
                new BoxDefinition("B", 1, new Group(Species.Chick, 2), new Group(Species.Bunny, 2), new Group(Species.Chick, 2), new Group(Species.Bunny, 2)));
            var result = SolvabilitySolver.Solve(def, maxNodes: 5000, timeBudgetMs: 1000);
            Assert.IsFalse(result.Solvable);
        }

        /// <summary>Verifies ToyCatalog CRUD creates Toy #8+ with zero code changes and passes Core validation.</summary>
        [Test]
        public void ToyCatalogCrudSupportsCustomToyIds()
        {
            const string folder = "Assets/_PlushParade/Toys/CrudTestTemp";
            if (!AssetDatabase.IsValidFolder("Assets/_PlushParade/Toys"))
                AssetDatabase.CreateFolder("Assets/_PlushParade", "Toys");
            AssetDatabase.CreateFolder("Assets/_PlushParade/Toys", "CrudTestTemp");
            var catalog = ScriptableObject.CreateInstance<ToyCatalog>();
            try
            {
                var penguin = LevelStudio.CreateToyAsset(catalog, "Penguin", folder);
                Assert.AreEqual(1, penguin.id);
                penguin.id = 8; // custom ID beyond the original 7-value Species enum
                var custom = new LevelDefinition(8, System.TimeSpan.FromMilliseconds(180),
                    new BoxDefinition("A", 0, new Group((Species)8, 4)),
                    new BoxDefinition("B", 4, new Group((Species)8, 4)));
                Assert.IsEmpty(LevelValidator.Validate(custom, catalog.ValidSpecies()));
                Assert.IsEmpty(LevelValidator.Validate(custom));
                Assert.AreEqual("Penguin", catalog.DisplayName((Species)8));

                var dup = LevelStudio.DuplicateToyAsset(catalog, penguin);
                Assert.AreEqual(9, dup.id);
                Assert.AreEqual(2, catalog.Count);
                Assert.IsTrue(LevelStudio.MoveToy(catalog, 1, -1));
                Assert.AreSame(dup, catalog.toys[0]);
                Assert.AreEqual(0, catalog.TileIndex((Species)9));
                Assert.IsTrue(LevelStudio.RemoveToy(catalog, 0, deleteAssetFile: true));
                Assert.AreEqual(1, catalog.Count);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                AssetDatabase.DeleteAsset(folder);
            }
        }

        /// <summary>Verifies PowerUpCatalog CRUD supports reordering, duplication, Level 4+ unlocks, and deletion.</summary>
        [Test]
        public void PowerUpCatalogCrudSupportsDynamicEntries()
        {
            const string folder = "Assets/_PlushParade/PowerUps/CrudTestTemp";
            AssetDatabase.CreateFolder("Assets/_PlushParade/PowerUps", "CrudTestTemp");
            var catalog = ScriptableObject.CreateInstance<PowerUpCatalog>();
            try
            {
                var a = LevelStudio.CreatePowerUpAsset(catalog, Core.Tool.Hint, folder);
                a.stage = 5; // beyond the old [Range(1,3)] limit
                Assert.AreEqual(5, a.stage);
                var b = LevelStudio.DuplicatePowerUpAsset(catalog, a);
                Assert.AreEqual(2, catalog.Count);
                Assert.IsTrue(LevelStudio.MovePowerUp(catalog, 1, -1));
                Assert.AreSame(b, catalog.tools[0]);
                Assert.IsTrue(LevelStudio.RemovePowerUp(catalog, 0, deleteAssetFile: true));
                Assert.AreEqual(1, catalog.Count);
                Assert.IsTrue(LevelStudio.RemovePowerUp(catalog, 0, deleteAssetFile: true));
                Assert.AreEqual(0, catalog.Count);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                AssetDatabase.DeleteAsset(folder);
            }
        }
    }
}
