using System;
using System.Linq;
using NUnit.Framework;
using static PlushParade.Core.Species;

namespace PlushParade.Core.Tests
{
    /// <summary>
    /// Tests level validation, campaign stitch rules, already-solved initial states, and snapshot immutability.
    /// </summary>
    public class DefinitionTests : Fixture
    {
        /// <summary>Verifies LevelValidator reports each independent structural error and blocks GameSession creation.</summary>
        [Test]
        public void ReportsIndependentErrorsAndRefusesInvalidSession()
        {
            var invalid = new LevelDefinition(3, TimeSpan.Zero,
                Box(0, G(Bunny, 9), G(Bunny, 1)), Box(0, G((Species)99, -2)),
                new BoxDefinition("", 3, G(Bear, 0)), null);
            var knownSpecies = (Species[])Enum.GetValues(typeof(Species));
            var errors = LevelValidator.Validate(invalid, knownSpecies);
            CollectionAssert.IsSubsetOf(new[] { "Interval", "Id", "Port", "Count", "Adjacent", "Size",
                "Species", "MissingBox", "Total" }, errors.Select(e => e.Code));
            Assert.IsTrue(errors.Any(e => e.Code == "Size" && e.BoxId == "0" && e.Message.Length > 0));
            Assert.Throws<ArgumentException>(() => new GameSession(invalid));
            CollectionAssert.Contains(LevelValidator.Validate(Level(0)).Select(e => e.Code), "Capacity");
            CollectionAssert.Contains(LevelValidator.Validate(Level(2, Box(0))).Select(e => e.Code), "Empty");
        }

        /// <summary>Verifies dangling, repeated, and over-capacity stitch errors are detected together.</summary>
        [Test]
        public void RejectsDanglingOverlappingRepeatedAndTooExpensiveStitches()
        {
            var level = Level(3, Box(0, G(Bunny, 4, true), G(Bear, 2, true), G(Bunny, 2)),
                Box(1, G(Bear, 6), G(Bunny, 2, true)));
            CollectionAssert.IsSubsetOf(new[] { "Dangling", "RepeatedStitch", "StitchCost" },
                LevelValidator.Validate(level).Select(e => e.Code));
        }

        /// <summary>Verifies CampaignValidator enforces per-level StitchPolicy independent of level position or count.</summary>
        [Test]
        public void CampaignAddsPlacementRulesToGeneralValidation()
        {
            var exposed = Level(8, Box(0, G(Bunny, 4, true), G(Bear, 4)), Box(1, G(Bear, 4), G(Bunny, 4)));
            var buried = Level(8, Box(0, G(Bunny, 2), G(Bear, 4, true), G(Bunny, 2)), Box(1, G(Bear, 4), G(Bunny, 4)));
            Assert.IsEmpty(LevelValidator.Validate(exposed));
            Assert.IsNotEmpty(CampaignValidator.Validate(exposed, StitchPolicy.Required));
            Assert.IsNotEmpty(CampaignValidator.Validate(exposed, StitchPolicy.Optional));
            Assert.IsNotEmpty(CampaignValidator.Validate(Endgame(), StitchPolicy.Required));
            Assert.IsEmpty(CampaignValidator.Validate(Endgame(), StitchPolicy.Optional));
            Assert.IsEmpty(CampaignValidator.Validate(Endgame(), StitchPolicy.None));
            Assert.IsNotEmpty(CampaignValidator.Validate(buried, StitchPolicy.None));
            Assert.IsEmpty(CampaignValidator.Validate(buried, StitchPolicy.Optional));
            Assert.IsEmpty(CampaignValidator.Validate(buried, StitchPolicy.Required));
        }

        /// <summary>Verifies an already-sealed start board wins immediately and emits LevelWon exactly once.</summary>
        [Test]
        public void InitialVictoryEmitsOnlyOnceForRepeatedSetsAndSpare()
        {
            Start(Level(4, Box(0, G(Bunny, 8)), Box(1), Box(2, G(Bunny, 8))));
            Assert.AreEqual(Status.Won, S.Result);
            Assert.AreEqual(EventKind.LevelWon, game.DrainEvents().Single().Kind);
            Tap(0, Rejection.Terminal);
            Step();
            Assert.AreEqual(0, S.Tick);
            Assert.IsEmpty(game.DrainEvents());
        }

        /// <summary>Verifies mutating source arrays or stepping one session never leaks into snapshots or sibling sessions.</summary>
        [Test]
        public void DefinitionAndSnapshotsStayIndependentAcrossSessions()
        {
            var groups = new[] { G(Bunny, 2, true), G(Bear, 2) };
            var boxes = new[] { Box(0, groups), Box(1, G(Bunny, 6)), Box(2, G(Bear, 6)) };
            var level = Level(4, boxes);
            groups[0] = default;
            boxes[0] = null;
            Start(level);
            var live = S;
            var fresh = new GameSession(level);
            Tap(0);
            var history = S.Snapshot();
            Step();
            Assert.AreEqual(3, live.Pending);
            Assert.AreEqual(4, history.Pending);
            Assert.IsNull(history.Slots[0]);
            Assert.AreEqual(4, fresh.State.Boxes[0].StitchCost);
            Assert.AreEqual(0, fresh.State.Occupancy);
            Assert.AreEqual(0, fresh.State.Tick);
            Assert.IsEmpty(fresh.DrainEvents());
            Assert.IsTrue(level.Boxes[0].Groups[0].StitchedToNext);
        }
    }
}
