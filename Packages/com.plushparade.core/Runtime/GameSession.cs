using System;
using System.Collections.Generic;
using System.Linq;

namespace PlushParade.Core
{
    /// <summary>
    /// Tracks how many consecutive ticks the board has been completely deadlocked before triggering a loss.
    /// </summary>
    internal static class BlockedLap
    {
        // The last insertion starts observation at zero. Collection always wins on the expiry tick.
        /// <summary>Advances or resets the blocked-tick counter based on whether anything happened this tick.</summary>
        internal static int Next(int previous, bool hadPending, bool collected, bool hasMove) =>
            hadPending || collected || hasMove ? 0 : previous + 1;

        /// <summary>Returns true once the board has stayed blocked for a full belt lap.</summary>
        internal static bool Expired(int ticks, int capacity) => ticks >= capacity;
    }

    /// <summary>
    /// Deterministic, Unity-free simulation engine that owns the clock, belt steps, releases, events, and tools.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>Pending simulation events waiting to be drained by a presenter or test.</summary>
        private readonly List<GameEvent> events = new List<GameEvent>();

        /// <summary>Reusable buffer ensuring BoxCompleted events emit after all same-tick collections.</summary>
        private readonly List<BoxState> completions = new List<BoxState>();

        /// <summary>Monotonic counter used to assign unique IDs to every released toy.</summary>
        private long lastId;

        /// <summary>Current mutable simulation state for this session.</summary>
        public GameState State { get; }

        /// <summary>Validates <paramref name="definition"/>, orders boxes by port, and starts a new session.</summary>
        public GameSession(LevelDefinition definition)
        {
            var errors = LevelValidator.Validate(definition);
            if (errors.Count > 0) throw new ArgumentException(string.Join(Environment.NewLine, errors), nameof(definition));

            // Sort boxes by belt port so same-tick collections and insertions happen in deterministic order.
            var boxes = definition.Boxes.OrderBy(b => b.Port)
                .Select(b => new BoxState(b.Id, b.Port, b.Groups, Array.Empty<Toy>())).ToArray();
            State = new GameState(definition.Interval, new Toy?[definition.Capacity], boxes);

            // Handle degenerate levels that start already solved.
            if (AllSealed()) Finish(Status.Won);
        }

        /// <summary>Returns true when every non-empty box has been filled with eight matching toys.</summary>
        private bool AllSealed()
        {
            foreach (var box in State.Boxes)
                if (box.Count != 0 && !box.Sealed) return false;
            return true;
        }

        /// <summary>Returns all queued events since the last drain and clears the internal queue.</summary>
        public IReadOnlyList<GameEvent> DrainEvents()
        {
            var batch = events.ToArray();
            events.Clear();
            return batch;
        }

        /// <summary>
        /// Attempts to reserve the front group (or stitched pair) of <paramref name="boxId"/> for belt departure.
        /// </summary>
        public ReleaseResult TryRelease(string boxId)
        {
            var source = State.Boxes.FirstOrDefault(b => b.Id == boxId);
            var result = State.Evaluate(source);
            if (!result.Accepted)
            {
                // Flag when a stitched pair was blocked by belt space so UI or analytics can notice.
                if (source?.StitchCost > 0 && (result.Reason == Rejection.Full ||
                    result.Reason == Rejection.InsufficientStitchSpace)) StitchBlocked = true;
                return result;
            }
            Reserve(source, result.Count);
            Record(null, boxId);
            return result;
        }

        /// <summary>Moves <paramref name="count"/> toys from the box into its departure queue and emits ReleaseAccepted.</summary>
        void Reserve(BoxState source, int count)
        {
            bool stitched = source.StitchCost > 0;
            var batch = source.Reserve(count, ref lastId);
            State.Occupancy += count;
            State.Pending += count;
            State.HasProgress = true;
            State.BlockedTicks = 0;
            events.Add(new GameEvent(EventKind.ReleaseAccepted, State.Tick, source, batch: batch, stitchBroken: stitched));
        }

        /// <summary>
        /// Advances the simulation clock by <paramref name="elapsed"/>, executing whole belt ticks deterministically.
        /// </summary>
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

        /// <summary>Executes one discrete belt tick: rotate, collect, emit completions, insert departures, check end state.</summary>
        private void Step()
        {
            // 1. Rotate the circular conveyor forward by one slot.
            State.Tick++;
            var belt = State.Belt;
            var last = belt[belt.Length - 1];
            Array.Copy(belt, 0, belt, 1, belt.Length - 1);
            belt[0] = last;

            // 2. Collect matching toys passing each box's port (respecting a one-catch Stopper if active).
            bool collected = false;
            foreach (var box in State.Boxes)
            {
                if (!(belt[box.Port] is Toy toy)) continue;
                if (StoppedBox == box.Id && box.CanCollect(toy))
                {
                    StoppedBox = null;
                    continue;
                }
                if (!box.Collect(toy)) continue;
                collected = true;
                belt[box.Port] = null;
                State.Occupancy--;
                events.Add(new GameEvent(EventKind.ToyCollected, State.Tick, box, toy));
                if (box.Sealed) completions.Add(box);
            }
            if (State.Tick >= stopUntil) StoppedBox = null;

            // 3. Emit BoxCompleted events after all same-tick collections so ordering stays deterministic.
            foreach (var box in completions)
                events.Add(new GameEvent(EventKind.BoxCompleted, State.Tick, box));
            completions.Clear();

            // 4. Insert up to one queued departure per box whose port slot is now empty.
            bool hadPending = State.Pending > 0;
            foreach (var box in State.Boxes)
            {
                if (box.Departures.Count == 0 || belt[box.Port].HasValue) continue;
                var toy = box.Insert();
                belt[box.Port] = toy;
                State.Pending--;
                events.Add(new GameEvent(EventKind.ToyEnteredBelt, State.Tick, box, toy));
            }

            // 5. Evaluate victory or blocked-lap defeat.
            if (State.Occupancy == 0 && AllSealed())
            {
                Finish(Status.Won);
                return;
            }
            State.BlockedTicks = BlockedLap.Next(State.BlockedTicks, hadPending, collected, State.HasMove);
            if (BlockedLap.Expired(State.BlockedTicks, State.Capacity)) Finish(Status.Lost);
        }

        /// <summary>Transitions the session into a terminal win or loss state and emits the matching event.</summary>
        private void Finish(Status status)
        {
            State.Result = status;
            State.BlockedTicks = 0;
            events.Add(new GameEvent(status == Status.Won ? EventKind.LevelWon : EventKind.LevelLost, State.Tick));
        }
    }
}
