using System;
using System.Collections.Generic;
using System.Linq;

namespace PlushParade.Core
{
    public readonly struct Group
    {
        public Species Species { get; }
        public int Count { get; }
        public bool StitchedToNext { get; }

        public Group(Species species, int count, bool stitchedToNext = false)
        {
            Species = species;
            Count = count;
            StitchedToNext = stitchedToNext;
        }

        internal Group WithCount(int count) => new Group(Species, count, StitchedToNext);
    }

    public sealed class BoxDefinition
    {
        public const int Size = 8;
        public string Id { get; }
        public int Port { get; }
        public IReadOnlyList<Group> Groups { get; }

        public BoxDefinition(string id, int port, params Group[] groups)
        {
            Id = id;
            Port = port;
            Groups = Array.AsReadOnly(groups.ToArray());
        }
    }

    public sealed class LevelDefinition
    {
        public int Capacity { get; }
        public TimeSpan Interval { get; }
        public IReadOnlyList<BoxDefinition> Boxes { get; }

        public LevelDefinition(int capacity, TimeSpan interval, params BoxDefinition[] boxes)
        {
            Capacity = capacity;
            Interval = interval;
            Boxes = Array.AsReadOnly(boxes.ToArray());
        }
    }

    public sealed class ValidationError
    {
        public string Code { get; }
        public string BoxId { get; }
        public string Message { get; }

        internal ValidationError(string code, string message, string boxId = null)
        {
            Code = code;
            Message = message;
            BoxId = boxId;
        }

        public override string ToString() => $"{Code} {BoxId}: {Message}";
    }

    public static class LevelValidator
    {
        public static IReadOnlyList<ValidationError> Validate(LevelDefinition level)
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
                    if (!Enum.IsDefined(typeof(Species), group.Species))
                        Error("Species", $"Unknown species in group {i}.");
                    if (group.Count > 0)
                    {
                        size += group.Count;
                        totals.TryGetValue(group.Species, out long previous);
                        totals[group.Species] = previous + group.Count;
                    }
                    if (i > 0 && box.Groups[i-1].Species == group.Species)
                        Error("Adjacent", $"Merge adjacent groups at {i}.");
                    if (!group.StitchedToNext) continue;
                    if (++stitches > 1) Error("RepeatedStitch", "Only one stitch is allowed.");
                    if (i + 1 == box.Groups.Count) Error("Dangling", "A stitch needs a following group.");
                    else if ((long)group.Count + box.Groups[i+1].Count > level.Capacity)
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

    public static class CampaignValidator
    {
        public static IReadOnlyList<ValidationError> Validate(LevelDefinition level, int number)
        {
            var errors = LevelValidator.Validate(level).ToList();
            if (number < 1 || number > 3)
                errors.Add(new ValidationError("Level", "Choose level 1, 2 or 3."));
            bool found = false;
            foreach (var box in level.Boxes)
            {
                if (box == null) continue;
                for (int i = 0; i < box.Groups.Count; i++)
                {
                    if (!box.Groups[i].StitchedToNext) continue;
                    found = true;
                    if (number != 3 || i == 0)
                        errors.Add(new ValidationError("Placement", "Only level 3 allows a buried stitch.", box.Id));
                }
            }
            if (number == 3 && !found) errors.Add(new ValidationError("MissingStitch", "Level 3 needs a stitch."));
            return errors.AsReadOnly();
        }
    }
}
