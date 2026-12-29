using System;
using System.Collections.Generic;
using System.Linq;

namespace PlushParade.Core
{
    /// <summary>
    /// Controls whether a level allows or requires a buried Stitched Together pair.
    /// </summary>
    public enum StitchPolicy
    {
        /// <summary>No stitches allowed anywhere in the level.</summary>
        None = 0,
        /// <summary>Zero or one buried stitch (not in the front group) is allowed.</summary>
        Optional = 1,
        /// <summary>Exactly one buried stitch (not in the front group) is required.</summary>
        Required = 2
    }

    /// <summary>
    /// Immutable contiguous run of same-species plush toys inside a box, optionally stitched to the following group.
    /// </summary>
    public readonly struct Group
    {
        /// <summary>Animal species for every toy in this group.</summary>
        public Species Species { get; }

        /// <summary>Number of toys in this group.</summary>
        public int Count { get; }

        /// <summary>When true, this group must release together with the immediately following group.</summary>
        public bool StitchedToNext { get; }

        public Group(Species species, int count, bool stitchedToNext = false)
        {
            Species = species;
            Count = count;
            StitchedToNext = stitchedToNext;
        }

        internal Group WithCount(int count) => new Group(Species, count, StitchedToNext);
    }

    /// <summary>
    /// Immutable definition of one packing box, its conveyor port index, and its front-to-back toy groups.
    /// </summary>
    public sealed class BoxDefinition
    {
        /// <summary>Maximum number of toys held by one packing box.</summary>
        public const int Size = 8;

        /// <summary>Unique identifier matching the box dock on the route.</summary>
        public string Id { get; }

        /// <summary>Zero-based conveyor slot index where toys leave and arrive.</summary>
        public int Port { get; }

        /// <summary>Read-only list of groups ordered from front (release end) to back.</summary>
        public IReadOnlyList<Group> Groups { get; }

        public BoxDefinition(string id, int port, params Group[] groups)
        {
            Id = id;
            Port = port;
            Groups = Array.AsReadOnly(groups.ToArray());
        }
    }

    /// <summary>
    /// Immutable definition of a playable board: belt capacity, step interval, and all packing boxes.
    /// </summary>
    public sealed class LevelDefinition
    {
        /// <summary>Total number of slots around the conveyor loop.</summary>
        public int Capacity { get; }

        /// <summary>Fixed simulation duration per discrete belt tick.</summary>
        public TimeSpan Interval { get; }

        /// <summary>Read-only collection of box definitions around the belt.</summary>
        public IReadOnlyList<BoxDefinition> Boxes { get; }

        public LevelDefinition(int capacity, TimeSpan interval, params BoxDefinition[] boxes)
        {
            Capacity = capacity;
            Interval = interval;
            Boxes = Array.AsReadOnly(boxes.ToArray());
        }
    }

    /// <summary>
    /// Structured validation issue produced by <see cref="LevelValidator"/> or <see cref="CampaignValidator"/>.
    /// </summary>
    public sealed class ValidationError
    {
        /// <summary>Stable machine-readable error code.</summary>
        public string Code { get; }

        /// <summary>Optional box ID associated with the issue, or null for level-wide issues.</summary>
        public string BoxId { get; }

        /// <summary>Human-readable description explaining what needs to be fixed.</summary>
        public string Message { get; }

        internal ValidationError(string code, string message, string boxId = null)
        {
            Code = code;
            Message = message;
            BoxId = boxId;
        }

        public override string ToString() => $"{Code} {BoxId}: {Message}";
    }

    /// <summary>
    /// Validates structural rules shared by all boards regardless of stitch policy or campaign position.
    /// </summary>
    public static class LevelValidator
    {
        /// <summary>
        /// Returns every structural validation error found in <paramref name="level"/>.
        /// When <paramref name="validSpecies"/> is supplied, checks membership; otherwise accepts any positive ID so custom toys work without Core edits.
        /// </summary>
        public static IReadOnlyList<ValidationError> Validate(LevelDefinition level, IReadOnlyCollection<Species> validSpecies = null)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            var errors = new List<ValidationError>();
            var ids = new HashSet<string>();
            var ports = new HashSet<int>();
            var totals = new Dictionary<Species, long>();
            int stitches = 0;
            if (level.Capacity <= 0) errors.Add(new ValidationError("Capacity", "Provide at least one slot."));
            if (level.Interval <= TimeSpan.Zero) errors.Add(new ValidationError("Interval", "Use a positive interval."));

            foreach (var box in level.Boxes)
            {
                if (box == null)
                {
                    errors.Add(new ValidationError("MissingBox", "A box definition is missing."));
                    continue;
                }
                void Error(string code, string message) => errors.Add(new ValidationError(code, message, box.Id));
                if (string.IsNullOrWhiteSpace(box.Id) || !ids.Add(box.Id))
                    Error("Id", "Provide a unique, nonempty ID.");
                if (box.Port < 0 || box.Port >= level.Capacity || !ports.Add(box.Port))
                    Error("Port", $"Port {box.Port} must be unique and within the belt.");

                long size = 0;
                for (int i = 0; i < box.Groups.Count; i++)
                {
                    var group = box.Groups[i];
                    if (group.Count <= 0) Error("Count", $"Group {i} needs a positive count.");
                    bool validId = validSpecies != null
                        ? validSpecies.Contains(group.Species)
                        : (int)group.Species > 0;
                    if (!validId)
                        Error("Species", $"Unknown species in group {i}.");
                    if (group.Count > 0)
                    {
                        size += group.Count;
                        totals.TryGetValue(group.Species, out long previous);
                        totals[group.Species] = previous + group.Count;
                    }
                    if (i > 0 && box.Groups[i - 1].Species == group.Species)
                        Error("Adjacent", $"Merge adjacent groups at {i}.");
                    if (!group.StitchedToNext) continue;
                    if (++stitches > 1) Error("RepeatedStitch", "Only one stitch is allowed.");
                    if (i + 1 == box.Groups.Count) Error("Dangling", "A stitch needs a following group.");
                    else if ((long)group.Count + box.Groups[i + 1].Count > level.Capacity)
                        Error("StitchCost", "The initial pair must fit on the belt.");
                }
                if (size > BoxDefinition.Size) Error("Size", "A box holds at most eight toys.");
            }
            if (totals.Count == 0) errors.Add(new ValidationError("Empty", "Provide toys to sort."));
            foreach (var pair in totals)
                if (pair.Value % BoxDefinition.Size != 0)
                    errors.Add(new ValidationError("Total", $"{pair.Key} total {pair.Value} must be divisible by eight."));
            return errors.AsReadOnly();
        }
    }

    /// <summary>
    /// Extends <see cref="LevelValidator"/> with per-level stitch placement rules (independent of campaign length).
    /// </summary>
    public static class CampaignValidator
    {
        /// <summary>Validates structural rules plus the level's configured <see cref="StitchPolicy"/>.</summary>
        public static IReadOnlyList<ValidationError> Validate(LevelDefinition level, StitchPolicy policy, IReadOnlyCollection<Species> validSpecies = null)
        {
            var errors = LevelValidator.Validate(level, validSpecies).ToList();
            bool found = false;
            foreach (var box in level.Boxes)
            {
                if (box == null) continue;
                for (int i = 0; i < box.Groups.Count; i++)
                {
                    if (!box.Groups[i].StitchedToNext) continue;
                    found = true;
                    if (policy == StitchPolicy.None)
                        errors.Add(new ValidationError("Placement", "This level's stitch policy is None.", box.Id));
                    else if (i == 0)
                        errors.Add(new ValidationError("Placement", "Stitches must be buried behind a front group.", box.Id));
                }
            }
            if (policy == StitchPolicy.Required && !found)
                errors.Add(new ValidationError("MissingStitch", "This level requires a buried stitch."));
            return errors.AsReadOnly();
        }
    }
}
