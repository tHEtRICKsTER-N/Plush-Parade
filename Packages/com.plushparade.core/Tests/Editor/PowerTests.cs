using System.Linq;
using NUnit.Framework;
using static PlushParade.Core.Species;

namespace PlushParade.Core.Tests
{
    /// <summary>
    /// Tests Core power-up rules: shared category locks, stitch cutting, Spyglass forecasts, Stopper, and Hint.
    /// </summary>
    public class PowerTests : Fixture
    {
        /// <summary>Verifies using Thimble reserves one toy, locks other board-change tools, and leaves information unlocked.</summary>
        [Test]
        public void OneReservationConsumesExactlyOneBoardAction()
        {
            Start(Endgame());
            game.Refill();
            Assert.False(game.Use(Tool.Thimble,"?").Accepted);
            Assert.True(game.Use(Tool.Thimble,"0").Accepted);
            Assert.False(game.Use(Tool.Thimble,"0").Accepted);
            Assert.AreEqual(1,S.Occupancy);
            Assert.AreEqual(1,S.Pending);
            Assert.AreEqual(1,game.DrainEvents().Single().Batch.Count);
            Assert.True(game.Locked(Tool.Scissors));
            Assert.AreEqual(1,game.Charges(Tool.Scissors));
            Assert.False(game.Locked(Tool.Hint));
            Step(1);
            Assert.AreEqual(1,S.Preview("0").Count);
            game.Refill();
            Assert.False(game.Use(Tool.Thimble,"0").Accepted);
            Check();
        }

        /// <summary>Verifies Scissors can unlink a stitched pair even on a full belt without emitting any release events.</summary>
        [Test]
        public void FullStitchCanBeCutWithoutReleasing()
        {
            Start(Level(4,Box(0,G(Bear,2,true),G(Frog,2)),Box(1,G(Frog,4),G(Bear,4)),
                Box(2,G(Bear,2),G(Frog,2))));
            game.Refill();
            Assert.False(game.Use(Tool.Thimble,"0").Accepted);
            Tap(1);
            Tap(0,Rejection.Full);
            Assert.True(game.StitchBlocked);
            game.DrainEvents();
            Assert.True(game.Use(Tool.Scissors,"0").Accepted);
            Assert.Zero(S.Boxes[0].StitchCost);
            Assert.AreEqual(4,S.Pending);
            Assert.True(S.Full);
            Assert.IsEmpty(game.DrainEvents());
            Assert.False(game.Use(Tool.Scissors,"0").Accepted);
            Check();
        }

        /// <summary>Verifies Spyglass previews the win on a fork without advancing the live tick or draining live events.</summary>
        [Test]
        public void PreviewPreservesTheLiveQueueAndPredictsWin()
        {
            Start(Endgame());
            game.Refill();
            Tap(0);
            var r=game.Use(Tool.Spyglass);
            Assert.True(r.Accepted);
            Assert.AreEqual(Status.Won,r.Frames.Last().Result);
            Assert.Zero(S.Tick);
            Assert.AreEqual(2,S.Pending);
            Assert.AreEqual(1,game.DrainEvents().Count);
            Assert.False(game.Use(Tool.Hint).Accepted);
            Assert.False(game.Locked(Tool.Thimble));
            game.Advance(System.TimeSpan.FromSeconds(3));
            Assert.AreEqual(r.Frames.Last().Tick,S.Tick);
            Assert.AreEqual(Status.Won,S.Result);
            Assert.False(game.Use(Tool.Thimble,"2").Accepted);
        }

        /// <summary>Verifies Stopper skips exactly one compatible catch at the target box and then clears itself.</summary>
        [Test]
        public void StopperSkipsOneCatchThenClears()
        {
            Start(Endgame());
            game.Refill();
            Assert.False(game.Use(Tool.Stopper,"2").Accepted);
            Tap(0);
            Assert.True(game.Use(Tool.Stopper,"2").Accepted);
            Step(3);
            Assert.IsNull(game.StoppedBox);
            Assert.AreEqual(6,S.Boxes[1].Count);
            Step(1);
            Assert.AreEqual(7,S.Boxes[1].Count);
            Check();
        }

        /// <summary>Verifies Hint advising the player to wait does not spend its charge or lock Spyglass.</summary>
        [Test]
        public void AdviceToWaitIsFree()
        {
            Start(Endgame());
            game.Refill();
            Tap(0);
            var hint=game.Use(Tool.Hint);
            Assert.False(hint.Accepted);
            StringAssert.Contains("Wait",hint.Message);
            Assert.AreEqual(1,game.Charges(Tool.Hint));
            Assert.False(game.Locked(Tool.Spyglass));
            Assert.Zero(S.Tick);
        }

        /// <summary>Verifies Hint runs on an isolated fork, leaving live toy IDs and event queues completely untouched.</summary>
        [Test]
        public void HintLeavesIdsAndQueuesUntouched()
        {
            Start(Endgame());
            game.Refill();
            var hint=game.Use(Tool.Hint);
            Assert.True(hint.Accepted);
            Assert.True(S.Preview(hint.Target).Accepted);
            Assert.IsEmpty(game.DrainEvents());
            Assert.False(game.Use(Tool.Spyglass).Accepted);
            Tap(0);
            Assert.AreEqual(1,game.DrainEvents().Single().Batch[0].Id);
            CollectionAssert.AreEqual(new Tool?[]{Tool.Hint,null},game.Actions.Select(a=>a.tool));
        }
    }
}
