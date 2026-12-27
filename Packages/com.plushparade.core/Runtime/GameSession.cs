using System;
using System.Collections.Generic;
using System.Linq;

namespace PlushParade.Core
{
    internal static class BlockedLap
    {
        // The last insertion starts observation at zero. Collection always wins on the expiry tick.
        internal static int Next(int previous, bool hadPending, bool collected, bool hasMove) =>
            hadPending || collected || hasMove ? 0 : previous + 1;

        internal static bool Expired(int ticks, int capacity) => ticks >= capacity;
    }

    public sealed class GameSession
    {
        private readonly List<GameEvent> events = new List<GameEvent>();
        private readonly List<BoxState> completions = new List<BoxState>();
        private long lastId;
        public GameState State { get; }

        public GameSession(LevelDefinition definition)
        {
            var errors = LevelValidator.Validate(definition);
            if (errors.Count > 0) throw new ArgumentException(string.Join(Environment.NewLine, errors), nameof(definition));
            var boxes = definition.Boxes.OrderBy(b => b.Port)
                .Select(b => new BoxState(b.Id, b.Port, b.Groups, Array.Empty<Toy>())).ToArray();
            State = new GameState(definition.Interval, new Toy?[definition.Capacity], boxes);
            if (AllSealed()) Finish(Status.Won);
        }

        private bool AllSealed()
        {
            foreach (var box in State.Boxes)
                if (box.Count != 0 && !box.Sealed) return false;
            return true;
        }

        public IReadOnlyList<GameEvent> DrainEvents()
        {
            var batch = events.ToArray();
            events.Clear();
            return batch;
        }

        public ReleaseResult TryRelease(string boxId)
        {
            var source = State.Boxes.FirstOrDefault(b => b.Id == boxId);
            var result = State.Evaluate(source);
            if (!result.Accepted) return result;

            bool stitched = source.StitchCost > 0;
            var batch = source.Reserve(result.Count, ref lastId);
            State.Occupancy += result.Count;
            State.Pending += result.Count;
            State.HasProgress = true;
            State.BlockedTicks = 0;
            events.Add(new GameEvent(EventKind.ReleaseAccepted, State.Tick, source, batch: batch, stitchBroken: stitched));
            return result;
        }

        public void Advance(TimeSpan elapsed)
        {
            if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
            if (State.Result != Status.Playing) return;
            // Subtract time to the boundary before adding fractions to avoid TimeSpan overflow.
            while (elapsed >= State.Interval - State.Remainder)
            {
                elapsed -= State.Interval - State.Remainder;
                State.Remainder = TimeSpan.Zero;
                Step();
                if (State.Result != Status.Playing) return;
            }
            State.Remainder += elapsed;
        }

        private void Step()
        {
            State.Tick++;
            var belt = State.Belt;
            var last = belt[belt.Length - 1];
            Array.Copy(belt, 0, belt, 1, belt.Length - 1);
            belt[0] = last;

            bool collected = false;
            foreach (var box in State.Boxes)
            {
                if (!(belt[box.Port] is Toy toy) || !box.Collect(toy)) continue;
                collected = true;
                belt[box.Port] = null;
                State.Occupancy--;
                events.Add(new GameEvent(EventKind.ToyCollected, State.Tick, box, toy));
                if (box.Sealed) completions.Add(box);
            }
            foreach (var box in completions)
                events.Add(new GameEvent(EventKind.BoxCompleted, State.Tick, box));
            completions.Clear();

            bool hadPending = State.Pending > 0;
            foreach (var box in State.Boxes)
            {
                if (box.Departures.Count == 0 || belt[box.Port].HasValue) continue;
                var toy = box.Insert();
                belt[box.Port] = toy;
                State.Pending--;
                events.Add(new GameEvent(EventKind.ToyEnteredBelt, State.Tick, box, toy));
            }

            if (State.Occupancy == 0 && AllSealed())
            {
                Finish(Status.Won);
                return;
            }
            State.BlockedTicks = BlockedLap.Next(State.BlockedTicks, hadPending, collected, State.HasMove);
            if (BlockedLap.Expired(State.BlockedTicks, State.Capacity)) Finish(Status.Lost);
        }

        private void Finish(Status status)
        {
            State.Result = status;
            State.BlockedTicks = 0;
            events.Add(new GameEvent(status == Status.Won ? EventKind.LevelWon : EventKind.LevelLost, State.Tick));
        }
    }
}
