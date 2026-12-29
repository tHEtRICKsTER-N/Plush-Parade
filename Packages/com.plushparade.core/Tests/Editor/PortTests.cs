using System.Linq;
using NUnit.Framework;
using static PlushParade.Core.Species;
using static PlushParade.Core.EventKind;

namespace PlushParade.Core.Tests
{
    /// <summary>
    /// Tests belt port collection/insertion order, empty boxes, sealing precedence, and one-lap re-entry rules.
    /// </summary>
    public class PortTests : Fixture
    {
        /// <summary>Verifies the full ordered event sequence for a simple four-tick endgame win.</summary>
        [Test]
        public void FourTickEndgameRetiresIdsAndEmitsOneWin()
        {
            Start(Endgame());
            Tap(0);
            Step();
            Assert.AreEqual(1, S.Pending);
            Assert.AreEqual(1, S.Slots[0].Value.Id);
            Step();
            Tap(0, Rejection.Empty);
            Assert.AreEqual(2, S.Occupancy);
            Step();
            Assert.AreEqual(7, S.Boxes[1].Count);
            Step();
            Assert.IsTrue(S.Boxes[1].Sealed);
            Assert.AreEqual(Status.Won, S.Result);
            var events = game.DrainEvents();
            CollectionAssert.AreEqual(new[] { ReleaseAccepted, ToyEnteredBelt, ToyEnteredBelt, ToyCollected,
                ToyCollected, BoxCompleted, LevelWon }, events.Select(e => e.Kind));
            CollectionAssert.AreEqual(new long[] { 1, 2 }, events.Where(e => e.Kind == ToyCollected).Select(e => e.Toy.Value.Id));
            Assert.IsEmpty(game.DrainEvents());
        }

        /// <summary>Verifies a newly emptied box collects any passing toy before a later matching box.</summary>
        [Test]
        public void EmptyBeforeMatchWinsAndNewlyOpenedPortCanCollect()
        {
            Start(Level(8, Box(0, G(Bunny, 1)), Box(1, G(Bear, 8)), Box(2, G(Frog, 1)),
                Box(3, G(Bunny, 7)), Box(4, G(Frog, 7))));
            Tap(1, Rejection.Sealed);
            Tap(0);
            Step(2);
            Tap(2);
            Step();
            Assert.AreEqual(Bunny, S.Boxes[2].Groups.Single().Species);
            Assert.AreEqual(7, S.Boxes[3].Count);
            Assert.AreEqual(Frog, S.Slots[2].Value.Species);
        }

        /// <summary>Verifies a busy box collects a matching arrival and immediately reuses the freed port slot to insert.</summary>
        [Test]
        public void BusyMixedSourceCollectsAndReusesFreedSlot()
        {
            Start(Level(8, Box(0, G(Bunny, 1)), Box(1, G(Bear, 2), G(Bunny, 2), G(Frog, 1)),
                Box(2, G(Bunny, 5)), Box(3, G(Frog, 7)), Box(4, G(Bear, 6))));
            Tap(0);
            Tap(1);
            Step();
            game.DrainEvents();
            Step();
            Assert.AreEqual(3, S.Boxes[1].Groups[0].Count);
            Assert.AreEqual(Bear, S.Slots[1].Value.Species);
            CollectionAssert.AreEqual(new[] { ToyCollected, ToyEnteredBelt }, game.DrainEvents().Select(e => e.Kind));
        }

        /// <summary>Verifies a box sealing on collection still emits its already-reserved departure on the same tick.</summary>
        [Test]
        public void SealingDoesNotCancelAnAlreadyReservedDeparture()
        {
            Start(Level(8, Box(0, G(Bunny, 1)), Box(1, G(Bear, 1), G(Bunny, 7)), Box(2, G(Bear, 7))));
            Tap(0);
            Step();
            Tap(1);
            game.DrainEvents();
            Step();
            Assert.IsTrue(S.Boxes[1].Sealed);
            Assert.AreEqual(Bear, S.Slots[1].Value.Species);
            CollectionAssert.AreEqual(new[] { ToyCollected, BoxCompleted, ToyEnteredBelt }, game.DrainEvents().Select(e => e.Kind));
        }

        /// <summary>Verifies same-tick collections run in ascending port order before emitting BoxCompleted events.</summary>
        [Test]
        public void SameTickArrivalsUsePortOrderBeforeEitherSeal()
        {
            Start(Level(8, Box(5, G(Bunny, 7)), Box(4, G(Bunny, 1)), Box(1, G(Frog, 7)), Box(0, G(Frog, 1)),
                Box(6, G(Bunny, 8))));
            Tap(4);
            Tap(0);
            Step();
            game.DrainEvents();
            Step();
            var events = game.DrainEvents();
            CollectionAssert.AreEqual(new[] { ToyCollected, ToyCollected, BoxCompleted, BoxCompleted, LevelWon },
                events.Select(e => e.Kind));
            CollectionAssert.AreEqual(new[] { "1", "5", "1", "5" }, events.Take(4).Select(e => e.BoxId));
        }

        /// <summary>Verifies an empty source re-collects its own released toy exactly one full lap after insertion.</summary>
        [Test]
        public void SourceIsEligibleExactlyOneLapAfterInsertion()
        {
            Start(Level(4, Box(0, G(Bunny, 1)), Box(1, G(Bear, 1), G(Bunny, 7)), Box(3, G(Bear, 7))));
            Tap(0);
            Step(4);
            Assert.AreEqual(0, S.Boxes[0].Count);
            Step();
            Assert.AreEqual(1, S.Boxes[0].Count);
            Assert.AreEqual(5, game.DrainEvents().Last().Tick);
        }
    }
}
