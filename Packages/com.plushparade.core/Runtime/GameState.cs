using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("PlushParade.Core.Tests")]

namespace PlushParade.Core
{
    public enum Status { Playing, Won, Lost }
    public enum Rejection { None, Terminal, UnknownBox, Sealed, Busy, Empty, Full, InsufficientStitchSpace }
    public enum EventKind { ReleaseAccepted, ToyEnteredBelt, ToyCollected, BoxCompleted, LevelWon, LevelLost }

    public readonly struct Toy
    {
        public long Id { get; }
        public Species Species { get; }

        internal Toy(long id, Species species)
        {
            Id = id;
            Species = species;
        }
    }

    public readonly struct ReleaseResult
    {
        public Rejection Reason { get; }
        public int Count { get; }
        public int Required { get; }
        public int Free { get; }
        public bool Accepted => Reason == Rejection.None;

        internal ReleaseResult(Rejection reason, int free, int required = 0, int count = 0)
        {
            Reason = reason;
            Free = free;
            Required = required;
            Count = count;
        }
    }

    public sealed class GameEvent
    {
        public EventKind Kind { get; }
        public long Tick { get; }
        public string BoxId { get; }
        public int? Slot { get; }
        public Toy? Toy { get; }
        public IReadOnlyList<Toy> Batch { get; }
        public bool StitchBroken { get; }

        internal GameEvent(EventKind kind, long tick, BoxState box = null, Toy? toy = null,
            Toy[] batch = null, bool stitchBroken = false)
        {
            Kind = kind;
            Tick = tick;
            BoxId = box?.Id;
            Slot = box?.Port;
            Toy = toy;
            Batch = batch == null ? Array.Empty<Toy>() : Array.AsReadOnly(batch);
            StitchBroken = stitchBroken;
        }
    }

    public sealed class BoxState
    {
        private readonly List<Group> groups;
        private readonly List<Toy> queue;
        public string Id { get; }
        public int Port { get; }
        public IReadOnlyList<Group> Groups { get; }
        public IReadOnlyList<Toy> Departures { get; }
        public int Count { get; private set; }
        public bool Sealed => groups.Count == 1 && Count == BoxDefinition.Size;
        public int StitchCost => groups.Count > 0 && groups[0].StitchedToNext
            ? groups[0].Count + groups[1].Count : 0;

        internal BoxState(string id, int port, IEnumerable<Group> contents, IEnumerable<Toy> pending)
        {
            Id = id;
            Port = port;
            groups = contents.ToList();
            queue = pending.ToList();
            Groups = groups.AsReadOnly();
            Departures = queue.AsReadOnly();
            Count = groups.Sum(g => g.Count);
        }

        internal Toy[] Reserve(int count, ref long lastId)
        {
            Count -= count;
            while (count > 0)
            {
                var front = groups[0];
                int take = Math.Min(count, front.Count);
                for (int i = 0; i < take; i++) queue.Add(new Toy(++lastId, front.Species));
                if (take == front.Count) groups.RemoveAt(0);
                else groups[0] = front.WithCount(front.Count - take);
                count -= take;
            }
            return queue.ToArray();
        }

        internal void Unlink()
        {
            var front = groups[0];
            groups[0] = new Group(front.Species, front.Count);
        }

        internal bool CanCollect(Toy toy) => Count < BoxDefinition.Size &&
            (Count == 0 || groups[0].Species == toy.Species);

        internal bool Collect(Toy toy)
        {
            if (Count == BoxDefinition.Size) return false;
            if (Count == 0) groups.Add(new Group(toy.Species, 1));
            else if (groups[0].Species == toy.Species) groups[0] = groups[0].WithCount(groups[0].Count + 1);
            else return false;
            Count++;
            return true;
        }

        internal Toy Insert()
        {
            var toy = queue[0];
            queue.RemoveAt(0);
            return toy;
        }
    }

    public sealed class GameState
    {
        internal readonly Toy?[] Belt;
        public IReadOnlyList<Toy?> Slots { get; }
        public IReadOnlyList<BoxState> Boxes { get; }
        public TimeSpan Interval { get; }
        public TimeSpan Remainder { get; internal set; }
        public double Fraction => (double)Remainder.Ticks / Interval.Ticks;
        public long Tick { get; internal set; }
        public int Capacity => Belt.Length;
        public int Occupancy { get; internal set; }
        public int Pending { get; internal set; }
        public int Free => Capacity - Occupancy;
        public bool Full => Free == 0;
        public int BlockedTicks { get; internal set; }
        public bool HasProgress { get; internal set; }
        public Status Result { get; internal set; }
        public bool Blocked => Result == Status.Playing && Pending == 0 && !HasMove;
        internal bool HasMove
        {
            get
            {
                for (int i = 0; i < Boxes.Count; i++)
                    if (Evaluate(Boxes[i]).Accepted) return true;
                return false;
            }
        }

        internal GameState(TimeSpan interval, Toy?[] slots, BoxState[] boxes)
        {
            Interval = interval;
            Belt = slots;
            Slots = Array.AsReadOnly(slots);
            Boxes = Array.AsReadOnly(boxes);
        }

        public GameState Snapshot() => new GameState(Interval, (Toy?[])Belt.Clone(),
            Boxes.Select(b => new BoxState(b.Id, b.Port, b.Groups, b.Departures)).ToArray())
        {
            Remainder = Remainder, Tick = Tick, Occupancy = Occupancy, Pending = Pending,
            BlockedTicks = BlockedTicks, HasProgress = HasProgress, Result = Result
        };

        public ReleaseResult Preview(string boxId) => Evaluate(Boxes.FirstOrDefault(b => b.Id == boxId));

        internal ReleaseResult Evaluate(BoxState box)
        {
            if (Result != Status.Playing) return new ReleaseResult(Rejection.Terminal, Free);
            if (box == null) return new ReleaseResult(Rejection.UnknownBox, Free);
            if (box.Sealed) return new ReleaseResult(Rejection.Sealed, Free);
            if (box.Departures.Count > 0) return new ReleaseResult(Rejection.Busy, Free);
            if (box.Count == 0) return new ReleaseResult(Rejection.Empty, Free);
            int cost = box.StitchCost;
            int required = Math.Max(1, cost);
            if (Full) return new ReleaseResult(Rejection.Full, Free, required);
            if (Free < cost) return new ReleaseResult(Rejection.InsufficientStitchSpace, Free, cost);
            return new ReleaseResult(Rejection.None, Free, required,
                cost > 0 ? cost : Math.Min(Free, box.Groups[0].Count));
        }
    }
}
