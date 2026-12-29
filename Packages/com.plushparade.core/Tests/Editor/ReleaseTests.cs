using System.Linq;
using NUnit.Framework;
using static PlushParade.Core.Species;

namespace PlushParade.Core.Tests
{
    /// <summary>
    /// Tests partial releases, reservation ordering, buried stitches, growing stitch costs, and exact-fit waiting.
    /// </summary>
    public class ReleaseTests : Fixture
    {
        /// <summary>Verifies an ordinary group splits to fit remaining belt slots and rejects busy/full/unknown follow-ups.</summary>
        [TestCase(false, 6, 4)]
        [TestCase(true, 4, 1)]
        public void ReservesOnlyAvailableSlots(bool extra, int requested, int accepted)
        {
            // Fill 14 or 17 slots using independent ordinary sources.
            Start(Level(18, Box(0, G(Bear, 7)), Box(1, G(Frog, 7)), Box(2, G(Bunny, requested)),
                Box(3, G(Chick, 3)), Box(4, G(Chick, 5)), Box(5, G(Bear, 1), G(Frog, 1), G(Bunny, 8-requested))));
            Tap(0);
            Tap(1);
            if (extra) Tap(3);
            Assert.AreEqual(accepted, Tap(2).Count);
            Assert.IsTrue(S.Full);
            Assert.AreEqual(requested-accepted, S.Boxes[2].Groups[0].Count);
            game.DrainEvents();
            Tap(2, Rejection.Busy);
            Tap(5, Rejection.Full);
            Tap(99, Rejection.UnknownBox);
            Assert.IsEmpty(game.DrainEvents());
        }

        /// <summary>Verifies rapid sequential taps allocate monotonically increasing IDs across all reserved toys.</summary>
        [Test]
        public void RapidTapsReserveInOrderAndPreserveRemainingGroup()
        {
            Start(Level(18, Box(0, G(Bear, 6)), Box(1, G(Frog, 6)), Box(2, G(Bunny, 4)),
                Box(3, G(Bunny, 4)), Box(4, G(Bear, 2), G(Frog, 2))));
            Tap(0);
            Tap(1);
            Assert.AreEqual(4, Tap(2).Count);
            Assert.AreEqual(2, Tap(3).Count);
            Tap(3, Rejection.Busy);
            Assert.AreEqual(18, S.Pending);
            CollectionAssert.AreEqual(Enumerable.Range(1,18).Select(i => (long)i),
                game.DrainEvents().SelectMany(e => e.Batch).Select(t => t.Id));
        }

        /// <summary>Verifies a buried stitch activates only after the front group leaves and rejects when one slot short.</summary>
        [Test]
        public void BuriedStitchAppearsAfterOrdinaryReleaseAndRejectsOneShort()
        {
            Start(Level(5, Box(0, G(Bear, 2), G(Bunny, 2, true), G(Frog, 2)),
                Box(3, G(Bear, 6)), Box(2, G(Bunny, 6)), Box(1, G(Frog, 6))));
            Assert.AreEqual(0, S.Boxes[0].StitchCost);
            Assert.AreEqual(2, Tap(0).Count);
            Tap(0, Rejection.Busy);
            Step(2);
            var result = Tap(0, Rejection.InsufficientStitchSpace);
            Assert.AreEqual(4, result.Required);
            Assert.AreEqual(3, result.Free);
            Assert.AreEqual(4, S.Boxes[0].StitchCost);
        }

        /// <summary>Verifies leftover toys require a second tap and a full box skips matching passing toys.</summary>
        [Test]
        public void RemainderNeedsAnotherTapAndFullBoxSkipsMatchingArrival()
        {
            Start(Level(4, Box(0, G(Bunny, 6)), Box(1, G(Bunny, 2), G(Bear, 6)), Box(2, G(Bear, 2)), Box(3)));
            Assert.AreEqual(4, Tap(0).Count);
            Step(4);
            Assert.AreEqual(2, S.Boxes[0].Count);
            Assert.AreEqual(8, S.Boxes[1].Count);
            Assert.AreEqual(1, S.Boxes[3].Count);
            Assert.AreEqual(0, S.Pending);
            Assert.AreEqual(1, Tap(0).Count);
            Assert.AreEqual(1, S.Boxes[0].Count);
        }

        /// <summary>Verifies a matching arrival increases both the front stitch cost and available free belt space together.</summary>
        [Test]
        public void MatchingArrivalIncreasesCostAndSpaceTogether()
        {
            Start(Level(10, Box(0, G(Bunny, 6)), Box(1, G(Bunny, 2, true), G(Bear, 2)), Box(2, G(Bear, 6))));
            Tap(0);
            Assert.AreEqual(4, S.Free);
            Step(2);
            Assert.AreEqual(5, S.Free);
            Assert.AreEqual(5, S.Boxes[1].StitchCost);
            Assert.AreEqual(5, Tap(1).Count);
            Assert.IsTrue(S.Full);
            var accepted = game.DrainEvents().Last();
            Assert.IsTrue(accepted.StitchBroken);
            CollectionAssert.AreEqual(new[] { Bunny, Bunny, Bunny, Bear, Bear }, accepted.Batch.Select(t => t.Species));
        }

        /// <summary>Verifies an exact-fit stitched departure waits cleanly for passing free slots without reordering toys.</summary>
        [Test]
        public void ExactFitStitchWaitsForScatteredSlotsWithoutLosingOrder()
        {
            Start(Level(6, Box(0, G(Bear, 2), G(Frog, 2)), Box(1, G(Bunny, 2, true), G(Chick, 2), G(Frog, 2)),
                Box(2, G(Frog, 3), G(Bear, 4)), Box(3, G(Chick, 6), G(Bear, 2)), Box(4, G(Frog, 1), G(Bunny, 6))));
            Tap(0);
            Tap(1);
            Step(3);
            Assert.AreEqual(3, S.Pending);
            Tap(1, Rejection.Busy);
            Step(2);
            Assert.AreEqual(0, S.BlockedTicks);
            Step();
            Assert.IsTrue(S.Full);
            Assert.AreEqual(0, S.BlockedTicks);
            var entries = game.DrainEvents().Where(e => e.Kind == EventKind.ToyEnteredBelt && e.BoxId == "1").ToArray();
            CollectionAssert.AreEqual(new long[] { 1, 4, 5, 6 }, entries.Select(e => e.Tick));
            CollectionAssert.AreEqual(new long[] { 3, 4, 5, 6 }, entries.Select(e => e.Toy.Value.Id));
            Assert.AreEqual(0, S.Pending);
        }
    }
}
