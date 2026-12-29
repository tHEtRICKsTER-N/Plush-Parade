using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("PlushParade.Core.Tests")]

namespace PlushParade.Core
{
    /// <summary>High-level outcome state of a puzzle session.</summary>
    public enum Status { Playing, Won, Lost }

    /// <summary>Explains why a player tap or previewed release was accepted or rejected.</summary>
    public enum Rejection { None, Terminal, UnknownBox, Sealed, Busy, Empty, Full, InsufficientStitchSpace }

    /// <summary>Kinds of deterministic simulation events emitted for presenters and tests.</summary>
    public enum EventKind { ReleaseAccepted, ToyEnteredBelt, ToyCollected, BoxCompleted, LevelWon, LevelLost }

    /// <summary>
    /// Represents an individual toy in transit (either queued for departure or riding on the belt).
    /// </summary>
    public readonly struct Toy
    {
        /// <summary>Unique monotonically increasing identifier assigned when the toy is reserved.</summary>
        public long Id { get; }

        /// <summary>Animal species of this toy.</summary>
        public Species Species { get; }

        /// <summary>Creates a runtime toy instance with a session-unique ID.</summary>
        internal Toy(long id, Species species)
        {
            Id = id;
            Species = species;
        }
    }

    /// <summary>
    /// Result of evaluating or attempting a box release.
    /// </summary>
    public readonly struct ReleaseResult
    {
        /// <summary>Rejection cause, or <see cref="Rejection.None"/> when the release can proceed.</summary>
        public Rejection Reason { get; }

        /// <summary>Number of toys that will be (or were) reserved by this release.</summary>
        public int Count { get; }

        /// <summary>Minimum free belt slots required (1 normally, or combined pair size for a stitch).</summary>
        public int Required { get; }

        /// <summary>Available belt slots at the moment of evaluation.</summary>
        public int Free { get; }

        /// <summary>True when the release is allowed (<see cref="Reason"/> is <see cref="Rejection.None"/>).</summary>
        public bool Accepted => Reason == Rejection.None;

        /// <summary>Creates a release evaluation outcome.</summary>
        internal ReleaseResult(Rejection reason, int free, int required = 0, int count = 0)
        {
            Reason = reason;
            Free = free;
            Required = required;
            Count = count;
        }
    }

    /// <summary>
    /// Immutable record of a single state transition produced by <see cref="GameSession"/>.
    /// Presenters drain and animate these in emission order.
    /// </summary>
    public sealed class GameEvent
    {
        /// <summary>Category of event that occurred.</summary>
        public EventKind Kind { get; }

        /// <summary>Simulation tick at which the event occurred.</summary>
        public long Tick { get; }

        /// <summary>ID of the box involved, or null for level-wide win/loss events.</summary>
        public string BoxId { get; }

        /// <summary>Belt port index of the box involved, if any.</summary>
        public int? Slot { get; }

        /// <summary>Single toy affected by belt entry or collection events.</summary>
        public Toy? Toy { get; }

        /// <summary>Toys reserved together by a <see cref="EventKind.ReleaseAccepted"/> event.</summary>
        public IReadOnlyList<Toy> Batch { get; }

        /// <summary>True if the accepted release broke a stitched pair.</summary>
        public bool StitchBroken { get; }

        /// <summary>Creates a simulation event record.</summary>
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

    /// <summary>
    /// Mutable runtime state of a single packing box, tracking seated groups and pending belt departures.
    /// </summary>
    public sealed class BoxState
    {
        /// <summary>Backing list of seated toy groups, ordered from the front (release end) to the back.</summary>
        private readonly List<Group> groups;

        /// <summary>Toys already reserved for release that are waiting for this box's port slot to open.</summary>
        private readonly List<Toy> queue;

        /// <summary>Unique box identifier matching the layout dock.</summary>
        public string Id { get; }

        /// <summary>Conveyor slot index where this box emits and collects toys.</summary>
        public int Port { get; }

        /// <summary>Read-only view of the seated toy groups inside the box.</summary>
        public IReadOnlyList<Group> Groups { get; }

        /// <summary>Read-only view of reserved toys waiting to enter the belt.</summary>
        public IReadOnlyList<Toy> Departures { get; }

        /// <summary>Total number of toys currently seated inside the box (excluding pending departures).</summary>
        public int Count { get; private set; }

        /// <summary>True when the box is full with eight toys of a single species.</summary>
        public bool Sealed => groups.Count == 1 && Count == BoxDefinition.Size;

        /// <summary>Combined size of the front stitched pair, or 0 if the front group is not stitched.</summary>
        public int StitchCost => groups.Count > 0 && groups[0].StitchedToNext
            ? groups[0].Count + groups[1].Count : 0;

        /// <summary>Creates a box runtime state from its seated groups and any pending departures.</summary>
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

        /// <summary>
        /// Moves <paramref name="count"/> toys from the front of the box into its departure queue,
        /// assigning each toy a fresh unique ID.
        /// </summary>
        internal Toy[] Reserve(int count, ref long lastId)
        {
            Count -= count;
            while (count > 0)
            {
                var front = groups[0];
                int take = Math.Min(count, front.Count);
                for (int i = 0; i < take; i++) queue.Add(new Toy(++lastId, front.Species));
                // Remove exhausted front groups so the next species shifts forward immediately.
                if (take == front.Count) groups.RemoveAt(0);
                else groups[0] = front.WithCount(front.Count - take);
                count -= take;
            }
            return queue.ToArray();
        }

        /// <summary>Removes the stitch link on the front group without releasing any toys (used by Scissors).</summary>
        internal void Unlink()
        {
            var front = groups[0];
            groups[0] = new Group(front.Species, front.Count);
        }

        /// <summary>Returns true if this box has room and matches the incoming toy's species (or is empty).</summary>
        internal bool CanCollect(Toy toy) => Count < BoxDefinition.Size &&
            (Count == 0 || groups[0].Species == toy.Species);

        /// <summary>Attempts to pull a matching toy off the belt into the front of the box.</summary>
        /// <returns>True when the toy was collected; false if the box was full or held a different front species.</returns>
        internal bool Collect(Toy toy)
        {
            if (Count == BoxDefinition.Size) return false;
            if (Count == 0) groups.Add(new Group(toy.Species, 1));
            else if (groups[0].Species == toy.Species) groups[0] = groups[0].WithCount(groups[0].Count + 1);
            else return false;
            Count++;
            return true;
        }

        /// <summary>Dequeues and returns the next reserved toy ready to enter the conveyor slot.</summary>
        internal Toy Insert()
        {
            var toy = queue[0];
            queue.RemoveAt(0);
            return toy;
        }
    }

    /// <summary>
    /// Complete simulation state for a running level, including belt occupancy, tick clock, and box states.
    /// </summary>
    public sealed class GameState
    {
        /// <summary>Backing circular array of belt slots; null means empty.</summary>
        internal readonly Toy?[] Belt;

        /// <summary>Read-only view of the conveyor slots in travel order.</summary>
        public IReadOnlyList<Toy?> Slots { get; }

        /// <summary>Read-only list of all boxes ordered by belt port index.</summary>
        public IReadOnlyList<BoxState> Boxes { get; }

        /// <summary>Duration of a single discrete belt step.</summary>
        public TimeSpan Interval { get; }

        /// <summary>Elapsed fractional time accumulated since the last completed tick.</summary>
        public TimeSpan Remainder { get; internal set; }

        /// <summary>Normalized interpolation progress (0..1) between the previous and next belt tick.</summary>
        public double Fraction => (double)Remainder.Ticks / Interval.Ticks;

        /// <summary>Total number of discrete belt steps completed so far.</summary>
        public long Tick { get; internal set; }

        /// <summary>Total number of slots on the conveyor belt.</summary>
        public int Capacity => Belt.Length;

        /// <summary>Count of toys either riding on the belt or reserved in departure queues.</summary>
        public int Occupancy { get; internal set; }

        /// <summary>Count of reserved toys still waiting in box departure queues to enter the belt.</summary>
        public int Pending { get; internal set; }

        /// <summary>Number of unreserved slots remaining on the belt.</summary>
        public int Free => Capacity - Occupancy;

        /// <summary>True when all belt capacity is occupied or reserved.</summary>
        public bool Full => Free == 0;

        /// <summary>Consecutive belt ticks observed with no pending departures, collections, or legal moves.</summary>
        public int BlockedTicks { get; internal set; }

        /// <summary>True after the player's first accepted release, enabling event delivery and deadlock tracking.</summary>
        public bool HasProgress { get; internal set; }

        /// <summary>Current play status (Playing, Won, or Lost).</summary>
        public Status Result { get; internal set; }

        /// <summary>True when the level is active, nothing is pending, and no box can currently be released.</summary>
        public bool Blocked => Result == Status.Playing && Pending == 0 && !HasMove;

        /// <summary>Returns true if at least one box would accept a release tap right now.</summary>
        internal bool HasMove
        {
            get
            {
                for (int i = 0; i < Boxes.Count; i++)
                    if (Evaluate(Boxes[i]).Accepted) return true;
                return false;
            }
        }

        /// <summary>Constructs a state wrapper around the given belt slots and ordered boxes.</summary>
        internal GameState(TimeSpan interval, Toy?[] slots, BoxState[] boxes)
        {
            Interval = interval;
            Belt = slots;
            Slots = Array.AsReadOnly(slots);
            Boxes = Array.AsReadOnly(boxes);
        }

        /// <summary>Creates an independent deep copy of this state for previews, hints, and test assertions.</summary>
        public GameState Snapshot() => new GameState(Interval, (Toy?[])Belt.Clone(),
            Boxes.Select(b => new BoxState(b.Id, b.Port, b.Groups, b.Departures)).ToArray())
        {
            Remainder = Remainder, Tick = Tick, Occupancy = Occupancy, Pending = Pending,
            BlockedTicks = BlockedTicks, HasProgress = HasProgress, Result = Result
        };

        /// <summary>Checks what would happen if the player tapped the box with <paramref name="boxId"/> without mutating state.</summary>
        public ReleaseResult Preview(string boxId) => Evaluate(Boxes.FirstOrDefault(b => b.Id == boxId));

        /// <summary>Applies all release eligibility rules to a box and calculates how many toys would be reserved.</summary>
        internal ReleaseResult Evaluate(BoxState box)
        {
            if (Result != Status.Playing) return new ReleaseResult(Rejection.Terminal, Free);
            if (box == null) return new ReleaseResult(Rejection.UnknownBox, Free);
            if (box.Sealed) return new ReleaseResult(Rejection.Sealed, Free);
            if (box.Departures.Count > 0) return new ReleaseResult(Rejection.Busy, Free);
            if (box.Count == 0) return new ReleaseResult(Rejection.Empty, Free);

            // Stitched pairs require enough free slots for both groups at once; normal groups send as many as fit.
            int cost = box.StitchCost;
            int required = Math.Max(1, cost);
            if (Full) return new ReleaseResult(Rejection.Full, Free, required);
            if (Free < cost) return new ReleaseResult(Rejection.InsufficientStitchSpace, Free, cost);
            return new ReleaseResult(Rejection.None, Free, required,
                cost > 0 ? cost : Math.Min(Free, box.Groups[0].Count));
        }
    }
}
