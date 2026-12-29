using System;
using System.Linq;
using NUnit.Framework;
using static PlushParade.Core.Species;

namespace PlushParade.Core.Tests
{
    /// <summary>
    /// Tests fixed-timestep clock slicing, win/loss tick boundaries, and blocked-lap recovery rules.
    /// </summary>
    public class ClockTests : Fixture
    {
        /// <summary>Verifies that advancing 450 ms in 1, 3, or 9 chunks yields identical state and event order.</summary>
        [TestCase(450, 1)]
        [TestCase(150, 3)]
        [TestCase(50, 9)]
        public void EquivalentDurationsProduceTheSameStateAndOrderedEvents(int ms, int calls)
        {
            Start(Endgame());
            Tap(0);
            for (int i = 0; i < calls; i++)
            {
                game.Advance(TimeSpan.FromMilliseconds(ms));
                Check();
            }
            var snapshot = S.Snapshot();
            Assert.AreEqual(2, snapshot.Tick);
            Assert.AreEqual(TimeSpan.FromMilliseconds(50), snapshot.Remainder);
            Assert.AreEqual(0.25, snapshot.Fraction);
            Assert.AreEqual(0, snapshot.Pending);
            Assert.AreEqual(2, snapshot.Occupancy);
            CollectionAssert.AreEqual(new long?[] { 2, 1, null, null, null, null, null, null },
                snapshot.Slots.Select(t => t?.Id));
            CollectionAssert.AreEqual(new[] { 0, 6 }, snapshot.Boxes.Select(b => b.Count));
            CollectionAssert.AreEqual(new[] { "0:ReleaseAccepted:", "1:ToyEnteredBelt:1", "2:ToyEnteredBelt:2" },
                game.DrainEvents().Select(e => $"{e.Tick}:{e.Kind}:{e.Toy?.Id}"));
        }

        /// <summary>Verifies winning halts the clock exactly on the boundary tick with zero remainder whether split or not.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void WinFreezesExactlyAtBoundary(bool split)
        {
            Start(Level(8, Box(0, G(Bunny, 1)), Box(2, G(Bunny, 7))));
            Tap(0);
            if (split)
            {
                Step(3);
                game.Advance(TimeSpan.FromMilliseconds(350));
            }
            else game.Advance(TimeSpan.FromMilliseconds(950));
            Check();
            Assert.AreEqual(Status.Won, S.Result);
            Assert.AreEqual(3, S.Tick);
            Assert.AreEqual(TimeSpan.Zero, S.Remainder);
            Assert.AreEqual(EventKind.LevelWon, game.DrainEvents().Last().Kind);
            Tap(2, Rejection.Terminal);
            Assert.IsEmpty(game.DrainEvents());
        }

        /// <summary>Verifies zero time preserves remainder, negative durations throw, and idle waiting never loses.</summary>
        [Test]
        public void ZeroAndNegativeTimePreserveFractionAndWaitingIsLegal()
        {
            Start(Endgame());
            game.Advance(TimeSpan.FromMilliseconds(99));
            game.Advance(TimeSpan.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Advance(TimeSpan.FromTicks(-1)));
            Assert.AreEqual(TimeSpan.FromMilliseconds(99), S.Remainder);
            Step(20);
            Assert.IsFalse(S.Blocked);
            Assert.AreEqual(0, S.BlockedTicks);
            Assert.AreEqual(Status.Playing, S.Result);
        }

        /// <summary>Verifies blocked ticks only start counting after the last pending toy inserts, and loss fires once.</summary>
        [Test]
        public void NoCountingUntilLastInsertionThenOneUninterruptedLapLosesOnce()
        {
            var level = Level(4, Box(0, G(Bear, 4), G(Frog, 4)), Box(1, G(Frog, 4), G(Bear, 4)));
            Start(level);
            Tap(0);
            Assert.IsTrue(S.Full);
            Assert.IsFalse(S.Blocked);
            Step(4);
            Assert.IsTrue(S.Blocked);
            Assert.AreEqual(0, S.BlockedTicks);
            Step(3);
            Assert.AreEqual(3, S.BlockedTicks);
            Assert.AreEqual(Status.Playing, S.Result);

            // Confirm a fresh session built from the same LevelDefinition starts clean.
            var restarted = new GameSession(level);
            Assert.IsFalse(restarted.State.HasProgress);
            Assert.AreEqual(0, restarted.State.BlockedTicks);
            Assert.IsEmpty(restarted.DrainEvents());

            // Advance well past expiry and ensure tick freezes on loss and LevelLost emits exactly once.
            game.Advance(TimeSpan.FromSeconds(20));
            Check();
            Assert.AreEqual(Status.Lost, S.Result);
            Assert.AreEqual(8, S.Tick);
            Assert.AreEqual(TimeSpan.Zero, S.Remainder);
            Step(2);
            Tap(0, Rejection.Terminal);
            Assert.AreEqual(1, game.DrainEvents().Count(e => e.Kind == EventKind.LevelLost));
        }

        /// <summary>Verifies a collection arriving right on the expiry tick recovers the board and resets the lap timer.</summary>
        [Test]
        public void FinalCrossingRecoversBeforeExpiryAndRetapStartsNewLap()
        {
            Start(Level(4, Box(0, G(Bear, 3), G(Frog, 4)), Box(1, G(Frog, 2), G(Bear, 5)),
                Box(2, G(Frog, 2), G(Bunny, 6)), Box(3, G(Bunny, 2))));
            Tap(0);
            Step(2);
            Assert.AreEqual(1, Tap(3).Count);
            Step();
            Assert.IsTrue(S.Blocked);
            Step(3);
            Assert.AreEqual(3, S.BlockedTicks);
            Step();
            Assert.AreEqual(Status.Playing, S.Result);
            Assert.AreEqual(0, S.BlockedTicks);
            Assert.AreEqual(1, S.Free);
            Assert.AreEqual(1, Tap(3).Count);
            Step(4);
            Assert.IsTrue(S.Blocked);
            Assert.AreEqual(0, S.BlockedTicks);
        }

        /// <summary>Verifies an empty source catching a passing toy clears a partial blocked state.</summary>
        [Test]
        public void PartialBlockRecoversWhenEmptySourceCollects()
        {
            Start(Level(10, Box(0, G(Bear, 4), G(Bunny, 4)), Box(9, G(Bunny, 4, true), G(Bear, 4))));
            Tap(0);
            Step(4);
            Tap(0);
            Step(4);
            Assert.AreEqual(2, S.Free);
            Assert.IsTrue(S.Blocked);
            Step(2);
            Assert.AreEqual(2, S.BlockedTicks);
            Step();
            Assert.IsFalse(S.Blocked);
            Assert.AreEqual(0, S.BlockedTicks);
            Assert.IsTrue(S.Preview("0").Accepted);
        }

        /// <summary>Verifies a collection resets BlockedTicks even while a stitched release still lacks enough space.</summary>
        [Test]
        public void CollectionCanResetLapWhileStitchIsStillUnaffordable()
        {
            // Two empty sources flank a growing pair. The first bunny reaches it after both queues drain.
            Start(Level(14, Box(0, G(Bunny, 5)), Box(6, G(Bunny, 3, true), G(Bear, 3)), Box(7, G(Bear, 5))));
            Tap(0);
            Tap(7);
            Step(5);
            Assert.IsTrue(S.Blocked);
            Step();
            Assert.AreEqual(1, S.BlockedTicks);
            Step();
            Assert.AreEqual(0, S.BlockedTicks);
            Assert.IsTrue(S.Blocked);
            Assert.AreEqual(Rejection.InsufficientStitchSpace, S.Preview("6").Reason);
            Assert.AreEqual(7, S.Preview("6").Required);
            Assert.AreEqual(5, S.Free);
            Step();
            Assert.IsFalse(S.Blocked);
        }

        /// <summary>Exercises <see cref="BlockedLap"/> directly to verify reset and expiry boundaries.</summary>
        [Test]
        public void HypotheticalPartialBlockExpiresOnlyWithoutRecovery()
        {
            // With a single stitch, legal sessions must cross an empty box. Exercise the shared rule in isolation.
            const int capacity = 10;
            int ticks = 0;
            for (int i = 1; i < capacity; i++)
            {
                ticks = BlockedLap.Next(ticks, false, false, false);
                Assert.IsFalse(BlockedLap.Expired(ticks, capacity));
            }
            Assert.AreEqual(0, BlockedLap.Next(ticks, false, true, false));
            Assert.AreEqual(0, BlockedLap.Next(ticks, false, false, true));
            Assert.AreEqual(0, BlockedLap.Next(ticks, true, false, false));
            Assert.IsTrue(BlockedLap.Expired(BlockedLap.Next(ticks, false, false, false), capacity));
        }
    }
}
