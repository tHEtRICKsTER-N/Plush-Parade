using System;
using System.Linq;
using NUnit.Framework;
using static PlushParade.Core.Species;

namespace PlushParade.Core.Tests
{
    /// <summary>
    /// Shared test base class providing compact level builders, tap helpers, and invariant assertions.
    /// </summary>
    public abstract class Fixture
    {
        /// <summary>Builds a toy group definition with optional stitch linking to the following group.</summary>
        protected static Group G(Species species, int count, bool stitch = false) => new Group(species, count, stitch);

        /// <summary>Builds a box definition whose ID matches its conveyor port number.</summary>
        protected static BoxDefinition Box(int port, params Group[] groups) => new BoxDefinition(port.ToString(), port, groups);

        /// <summary>Builds a level definition using a fixed 200 ms belt step interval.</summary>
        protected static LevelDefinition Level(int slots, params BoxDefinition[] boxes) =>
            new LevelDefinition(slots, TimeSpan.FromMilliseconds(200), boxes);

        /// <summary>Returns a minimal two-box endgame setup one tap away from winning.</summary>
        protected static LevelDefinition Endgame() => Level(8, Box(0, G(Bunny, 2)), Box(2, G(Bunny, 6)));

        /// <summary>Active simulation session under test.</summary>
        protected GameSession game;

        /// <summary>Shortcut to the active session's mutable state.</summary>
        protected GameState S => game.State;

        /// <summary>Multiset of all starting toys used by <see cref="Check"/> to verify toy conservation.</summary>
        private Species[] inventory;

        /// <summary>Snapshots total toy inventory, starts a fresh session, and validates initial invariants.</summary>
        protected void Start(LevelDefinition level)
        {
            inventory = level.Boxes.SelectMany(b => b.Groups).SelectMany(g => Enumerable.Repeat(g.Species, g.Count)).ToArray();
            game = new GameSession(level);
            Check();
        }

        /// <summary>Asserts that Preview matches TryRelease for <paramref name="port"/> and checks invariants afterward.</summary>
        protected ReleaseResult Tap(int port, Rejection reason = Rejection.None)
        {
            var preview = S.Preview(port.ToString());
            var result = game.TryRelease(port.ToString());
            Assert.AreEqual(preview, result);
            Assert.AreEqual(reason, result.Reason);
            Check();
            return result;
        }

        /// <summary>Advances the simulation by <paramref name="ticks"/> whole intervals, checking invariants after each step.</summary>
        protected void Step(int ticks = 1)
        {
            for (int i = 0; i < ticks; i++)
            {
                game.Advance(S.Interval);
                Check();
            }
        }

        /// <summary>Verifies pending/occupancy counts, belt capacity, unique IDs, toy conservation, and box size bounds.</summary>
        protected void Check()
        {
            // Collect all toys currently waiting in queues or riding on the belt.
            var pending = S.Boxes.SelectMany(b => b.Departures).ToArray();
            var transit = pending.Concat(S.Slots.Where(t => t.HasValue).Select(t => t.Value)).ToArray();
            Assert.AreEqual(pending.Length, S.Pending);
            Assert.AreEqual(transit.Length, S.Occupancy);
            Assert.LessOrEqual(S.Occupancy, S.Capacity);
            CollectionAssert.AllItemsAreUnique(transit.Select(t => t.Id));

            // Confirm total toys across boxes and transit match the starting inventory exactly.
            var contents = S.Boxes.SelectMany(b => b.Groups).SelectMany(g => Enumerable.Repeat(g.Species, g.Count));
            CollectionAssert.AreEquivalent(inventory, contents.Concat(transit.Select(t => t.Species)));
            foreach (var box in S.Boxes)
            {
                Assert.AreEqual(box.Count, box.Groups.Sum(g => g.Count));
                Assert.LessOrEqual(box.Count, 8);
            }
        }
    }
}
