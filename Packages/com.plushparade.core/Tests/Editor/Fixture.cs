using System;
using System.Linq;
using NUnit.Framework;
using static PlushParade.Core.Species;

namespace PlushParade.Core.Tests
{
    public abstract class Fixture
    {
        protected static Group G(Species species, int count, bool stitch = false) => new Group(species, count, stitch);
        protected static BoxDefinition Box(int port, params Group[] groups) => new BoxDefinition(port.ToString(), port, groups);
        protected static LevelDefinition Level(int slots, params BoxDefinition[] boxes) =>
            new LevelDefinition(slots, TimeSpan.FromMilliseconds(200), boxes);

        protected static LevelDefinition Endgame() => Level(8, Box(0, G(Bunny, 2)), Box(2, G(Bunny, 6)));
        protected GameSession game;
        protected GameState S => game.State;
        private Species[] inventory;

        protected void Start(LevelDefinition level)
        {
            inventory = level.Boxes.SelectMany(b => b.Groups).SelectMany(g => Enumerable.Repeat(g.Species, g.Count)).ToArray();
            game = new GameSession(level);
            Check();
        }

        protected ReleaseResult Tap(int port, Rejection reason = Rejection.None)
        {
            var preview = S.Preview(port.ToString());
            var result = game.TryRelease(port.ToString());
            Assert.AreEqual(preview, result);
            Assert.AreEqual(reason, result.Reason);
            Check();
            return result;
        }

        protected void Step(int ticks = 1)
        {
            for (int i = 0; i < ticks; i++)
            {
                game.Advance(S.Interval);
                Check();
            }
        }

        protected void Check()
        {
            var pending = S.Boxes.SelectMany(b => b.Departures).ToArray();
            var transit = pending.Concat(S.Slots.Where(t => t.HasValue).Select(t => t.Value)).ToArray();
            Assert.AreEqual(pending.Length, S.Pending);
            Assert.AreEqual(transit.Length, S.Occupancy);
            Assert.LessOrEqual(S.Occupancy, S.Capacity);
            CollectionAssert.AllItemsAreUnique(transit.Select(t => t.Id));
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
