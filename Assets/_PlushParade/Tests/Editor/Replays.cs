using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PlushParade.Core;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Tests
{
    /// <summary>
    /// Edit Mode regression tests replaying recorded JSON tap sequences against the saved campaign LevelAssets.
    /// </summary>
    public class Replays
    {
        const string Folder = "Assets/_PlushParade/";

        /// <summary>Loads the saved <see cref="Campaign"/> asset.</summary>
        public static Campaign Data => AssetDatabase.LoadAssetAtPath<Campaign>(Folder + "Data/Campaign.asset");

        [Serializable]
        public struct Tap
        {
            [Tooltip("Simulation tick at which to release this box.")]
            public int tick;

            [Tooltip("Box ID released on the specified tick.")]
            public string box;
        }

        [Serializable]
        public struct Replay
        {
            [Tooltip("Campaign stage number (1..N).")]
            public int level;

            [Tooltip("Maximum simulation ticks allowed for this replay to win.")]
            public int bound;

            [Tooltip("Ordered box tap commands.")]
            public Tap[] taps;
        }

        [TestCase("Opening")]
        [TestCase("Recovery")]
        [TestCase("Prepared")]
        [TestCase("Early")]
        public void Win(string name)
        {
            var replay = JsonUtility.FromJson<Replay>(File.ReadAllText(Folder + "Tests/Editor/" + name + ".json"));
            var asset = Data.GetLevel(replay.level);
            var game = new GameSession(asset.Convert());
            var state = game.State;
            if (asset.expectedTaps.y > 0 && (replay.taps.Length < asset.expectedTaps.x || replay.taps.Length > asset.expectedTaps.y))
                Debug.LogWarning($"{name} outside expected tap range {asset.expectedTaps}.");

            int next = 0, forced = 0, maxForced = 0;
            long maxWait = 0;
            bool full = false, recovered = false, stitched = false;
            var reserved = new Dictionary<long, long>();
            for (int tick = 0; tick <= replay.bound; tick++)
            {
                if (tick > 0) game.Advance(state.Interval);
                while (next < replay.taps.Length && replay.taps[next].tick == tick)
                {
                    var tap = replay.taps[next++];
                    var result = game.TryRelease(tap.box);
                    Assert.That(result.Accepted, Is.True, $"{tick} {tap.box} {result.Reason}");
                }
                foreach (var e in game.DrainEvents())
                {
                    if (e.Kind == EventKind.ReleaseAccepted)
                    {
                        stitched |= e.StitchBroken;
                        foreach (var toy in e.Batch) reserved.Add(toy.Id, e.Tick);
                    }
                    if (e.Kind == EventKind.ToyEnteredBelt)
                    {
                        long wait = e.Tick - reserved[e.Toy.Value.Id];
                        maxWait = Math.Max(maxWait, wait);
                    }
                }
                full |= state.Full;
                recovered |= full && !state.Full;
                if (state.Result != Status.Playing) break;
                forced = state.Boxes.Any(b => state.Preview(b.Id).Accepted) ? 0 : forced + 1;
                maxForced = Math.Max(maxForced, forced);
            }
            Assert.That(next, Is.EqualTo(replay.taps.Length));
            Assert.That(state.Result, Is.EqualTo(Status.Won));
            Assert.That(state.Occupancy, Is.Zero);
            Assert.That(stitched, Is.EqualTo(asset.stitchPolicy == StitchPolicy.Required));
            if (replay.level == 2) Assert.That(recovered, Is.True);
            var ms = state.Interval.TotalMilliseconds;
            Debug.Log($"{name} · {next} taps · won {state.Tick} · longest reservation {maxWait * ms} ms · no tap {maxForced * ms} ms");
        }

        [TestCase("A")]
        [TestCase("B")]
        [TestCase("C")]
        public void OpeningMatches(string id)
        {
            var game = new GameSession(Data.GetLevel(1).Convert());
            Assert.That(game.TryRelease(id).Accepted);
            for (int i = 0; i < game.State.Capacity + 4; i++) game.Advance(game.State.Interval);
            Assert.That(game.DrainEvents().Any(e => e.Kind == EventKind.ToyCollected && e.BoxId != id));
        }

        static void TapAll(GameSession game, string ids)
        {
            foreach (char id in ids) Assert.That(game.TryRelease(id.ToString()).Accepted);
        }

        [Test]
        public void BlockedLapStartsAfterLastDeparture()
        {
            var game = new GameSession(Data.GetLevel(2).Convert());
            var state = game.State;
            TapAll(game, "ABCDE");
            game.Advance(state.Interval * 2);
            TapAll(game, "D");
            Assert.That(state.Full);
            for (int i = 0; i < 50 && state.Pending > 0; i++)
            {
                game.Advance(state.Interval);
                Assert.That(state.BlockedTicks, Is.Zero);
            }
            Assert.That(state.Pending, Is.Zero);
            game.Advance(state.Interval * (state.Capacity - 1));
            Assert.That(state.Result, Is.EqualTo(Status.Playing));
            game.Advance(state.Interval);
            Assert.That(state.Result, Is.EqualTo(Status.Lost));
        }

        [Test]
        public void ShortOnRoomPreservesStitch()
        {
            var game = new GameSession(Data.GetLevel(3).Convert());
            var state = game.State;
            TapAll(game, "ABCDEF");
            game.Advance(state.Interval * 2);
            TapAll(game, "BF");
            game.DrainEvents();
            var before = state.Snapshot();
            var result = game.TryRelease("A");
            Assert.That(result.Reason, Is.EqualTo(Rejection.InsufficientStitchSpace));
            Assert.That(result.Free, Is.EqualTo(2));
            Assert.That(result.Required, Is.EqualTo(4));
            Assert.That(game.DrainEvents(), Is.Empty);
            CollectionAssert.AreEqual(before.Slots, state.Slots);
            Assert.That(state.Occupancy, Is.EqualTo(before.Occupancy));
            Assert.That(state.Pending, Is.EqualTo(before.Pending));
            for (int i = 0; i < before.Boxes.Count; i++)
            {
                CollectionAssert.AreEqual(before.Boxes[i].Groups, state.Boxes[i].Groups);
                CollectionAssert.AreEqual(before.Boxes[i].Departures, state.Boxes[i].Departures);
            }
        }
    }
}
