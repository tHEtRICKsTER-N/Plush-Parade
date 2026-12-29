using System;
using System.Collections.Generic;
using System.Linq;
using PlushParade.Core;
using UnityEngine;

namespace PlushParade
{
    /// <summary>
    /// One contiguous group of same-species toys inside a serialized box.
    /// </summary>
    [Serializable]
    public struct Row
    {
        /// <summary>Animal species for every toy in this row.</summary>
        [Tooltip("Animal species for every toy in this group.")]
        public Species species;

        /// <summary>Number of toys in this row.</summary>
        [Tooltip("Number of toys in this group.")]
        public int count;

        /// <summary>When true, this group is stitched to the immediately following group.</summary>
        [Tooltip("Links this group to the next group so they must leave together.")]
        public bool link;
    }

    /// <summary>
    /// Serialized packing box ID and its front-to-back toy groups.
    /// </summary>
    [Serializable]
    public class Contents
    {
        /// <summary>Unique box identifier matching a dock on the route.</summary>
        [Tooltip("Unique box ID matching a dock on the route (e.g. A, B, C).")]
        public string id;

        /// <summary>Toy groups ordered from the release end (front) toward the back.</summary>
        [Tooltip("Toy groups ordered from front (leaves first) to back.")]
        public List<Row> groups = new();
    }

    /// <summary>
    /// Serialized placement of one packing box dock along a rectangular <see cref="RouteSpec"/> loop.
    /// </summary>
    [Serializable]
    public struct DockSpec
    {
        /// <summary>Unique box ID matching <see cref="Contents.id"/>.</summary>
        [Tooltip("Unique box identifier matching its box contents entry.")]
        public string id;

        /// <summary>Loop edge: 0 = top (+Z), 1 = right (+X), 2 = bottom (-Z), 3 = left (-X).</summary>
        [Tooltip("Loop side: 0=top, 1=right, 2=bottom, 3=left.")]
        public int side;

        /// <summary>Straight-section offset matching RouteBuilder step coordinates (step 2).</summary>
        [Tooltip("Position along the straight edge in world units (step of 2).")]
        public int offset;

        /// <summary>Places the box inside the conveyor loop facing inward (supported on sides 1 and 3).</summary>
        [Tooltip("Places the box inside the conveyor loop facing inward.")]
        public bool inner;
    }

    /// <summary>
    /// Pure data description of a rectangular rounded-corner conveyor loop and its box docks.
    /// Builds identical geometry at edit time and runtime without requiring a prefab asset.
    /// </summary>
    [Serializable]
    public sealed class RouteSpec
    {
        /// <summary>Half-width of the conveyor rectangle before margin (size.x = 2 * halfWidth + 2.6).</summary>
        [Tooltip("Half-width of the loop (4..8). Board width = 2 * halfWidth + 2.6.")]
        public int halfWidth = 5;

        /// <summary>Half-height of the conveyor rectangle before margin (size.y = 2 * halfHeight + 14.2).</summary>
        [Tooltip("Half-height of the loop (3..6). Board height = 2 * halfHeight + 14.2.")]
        public int halfHeight = 3;

        /// <summary>Number of conveyor slots placed around each of the four quarter bends (1 or 2).</summary>
        [Tooltip("Slots per rounded corner bend (1 or 2).")]
        public int cornerSlots = 2;

        /// <summary>When true, left and right bends use 1 slot each while top/bottom bends keep <see cref="cornerSlots"/> (matches compact Level 1).</summary>
        [Tooltip("Use 1 corner slot on the left/right quarter bends (compact 14-slot starter loop).")]
        public bool compactSideCorners;

        /// <summary>Box docks attached to straight slots around the loop.</summary>
        [Tooltip("Packing box docks attached to straight edges of the loop.")]
        public List<DockSpec> docks = new();

        /// <summary>Board bounding dimensions used by MovingBelt and PortraitFrame.</summary>
        public Vector2 BoardSize => new(2 * halfWidth + 2.6f, 2 * halfHeight + 14.2f);

        /// <summary>Returns the straight-track slot offsets along the given loop side (0..3).</summary>
        public int[] StraightOffsets(int side)
        {
            int width = side % 2 == 0 ? halfWidth : halfHeight;
            var list = new List<int>();
            for (int x = 3 - width; x <= width - 3; x += 2) list.Add(x);
            return list.ToArray();
        }

        /// <summary>Returns the corner slot count appended after the given side (0..3).</summary>
        public int CornerCountAfterSide(int side) =>
            compactSideCorners && side % 2 == 1 ? 1 : Mathf.Clamp(cornerSlots, 1, 2);

        /// <summary>Total conveyor slot count derived directly from this spec.</summary>
        public int SlotCount
        {
            get
            {
                int total = 0;
                for (int side = 0; side < 4; side++)
                    total += StraightOffsets(side).Length + CornerCountAfterSide(side);
                return total;
            }
        }

        /// <summary>Returns the zero-based conveyor slot index for <paramref name="boxId"/>, or -1 if missing.</summary>
        public int SlotIndexForDock(string boxId)
        {
            if (string.IsNullOrEmpty(boxId)) return -1;
            int slot = 0;
            for (int side = 0; side < 4; side++)
            {
                foreach (int x in StraightOffsets(side))
                {
                    if (docks.Any(d => d.side == side && d.offset == x && d.id == boxId))
                        return slot;
                    slot++;
                }
                slot += CornerCountAfterSide(side);
            }
            return -1;
        }

        /// <summary>Creates a deep copy of this route specification.</summary>
        public RouteSpec Clone() => new()
        {
            halfWidth = halfWidth,
            halfHeight = halfHeight,
            cornerSlots = cornerSlots,
            compactSideCorners = compactSideCorners,
            docks = new List<DockSpec>(docks)
        };

        /// <summary>Returns the built-in layout template matching the original 14-, 22-, or 20-slot loop.</summary>
        public static RouteSpec Preset(int template)
        {
            switch (template)
            {
                case 1:
                    return new RouteSpec
                    {
                        halfWidth = 5,
                        halfHeight = 3,
                        cornerSlots = 2,
                        compactSideCorners = true,
                        docks = new List<DockSpec>
                        {
                            new() { id = "A", side = 0, offset = 0, inner = false },
                            new() { id = "B", side = 2, offset = -2, inner = false },
                            new() { id = "C", side = 2, offset = 2, inner = false },
                        }
                    };
                case 2:
                    return new RouteSpec
                    {
                        halfWidth = 7,
                        halfHeight = 4,
                        cornerSlots = 2,
                        compactSideCorners = false,
                        docks = new List<DockSpec>
                        {
                            new() { id = "A", side = 0, offset = -2, inner = false },
                            new() { id = "B", side = 0, offset = 2, inner = false },
                            new() { id = "C", side = 2, offset = -4, inner = false },
                            new() { id = "D", side = 2, offset = 0, inner = false },
                            new() { id = "E", side = 2, offset = 4, inner = false },
                        }
                    };
                case 3:
                default:
                    return new RouteSpec
                    {
                        halfWidth = 5,
                        halfHeight = 5,
                        cornerSlots = 2,
                        compactSideCorners = false,
                        docks = new List<DockSpec>
                        {
                            new() { id = "A", side = 0, offset = -2, inner = false },
                            new() { id = "B", side = 0, offset = 2, inner = false },
                            new() { id = "C", side = 1, offset = -2, inner = true },
                            new() { id = "D", side = 2, offset = -2, inner = false },
                            new() { id = "E", side = 2, offset = 2, inner = false },
                            new() { id = "F", side = 3, offset = -2, inner = true },
                        }
                    };
            }
        }
    }

    /// <summary>
    /// Complete data-driven definition of one playable level stored as a standalone ScriptableObject asset.
    /// Runtime always consumes an immutable copy via <see cref="Convert"/> and never mutates this asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Plush Parade/Level")]
    public sealed class LevelAsset : ScriptableObject
    {
        [Header("Metadata")]
        [Tooltip("Optional friendly title shown in the Level Dashboard. Falls back to the asset name.")]
        public string displayName;

        [TextArea(1, 3)]
        [Tooltip("Optional designer notes describing intent, pacing, or obstacle introduction.")]
        public string notes;

        [Header("Layout")]
        [Tooltip("Conveyor loop dimensions and box docks edited directly inside the Level Dashboard.")]
        public RouteSpec route = new();

        [Tooltip("Optional handcrafted BoardLayout prefab overriding the dashboard RouteSpec.")]
        public BoardLayout customLayoutPrefab;

        [Header("Gameplay")]
        [Tooltip("Milliseconds per belt step, independent of rendering frame rate.")]
        public int milliseconds = 180;

        [Tooltip("Whether this level forbids, allows, or requires a buried Stitched Together pair.")]
        public StitchPolicy stitchPolicy = StitchPolicy.None;

        [Tooltip("Initial toy groups, ordered from the release end (front) of each box.")]
        public List<Contents> boxes = new();

        [Header("Presentation Overrides (optional)")]
        [Tooltip("Optional music track for this level. When unset, default tracks cycle automatically.")]
        public AudioClip musicOverride;

        [Tooltip("Enable to override the cycling workshop prop set with the dressing below.")]
        public bool overrideRoom;

        [Tooltip("Custom workshop room decoration used when Override Room is enabled.")]
        public WorkshopRoom.Dressing roomOverride = new() { scale = 1 };

        [Header("Editor Reference")]
        [Tooltip("Optional expected min/max tap count range shown as a reference note.")]
        public Vector2Int expectedTaps;

        /// <summary>Friendly title for UI lists, falling back to the asset filename.</summary>
        public string DisplayLabel => string.IsNullOrWhiteSpace(displayName) ? name : displayName;

        /// <summary>Total conveyor slot count from the optional custom prefab or embedded <see cref="route"/>.</summary>
        public int SlotCount => customLayoutPrefab
            ? customLayoutPrefab.slots.Length
            : route != null ? route.SlotCount : 0;

        /// <summary>Board bounding footprint in world units used for camera fitting and previews.</summary>
        public Vector2 BoardSize => customLayoutPrefab
            ? customLayoutPrefab.size
            : route != null ? route.BoardSize : Vector2.zero;

        /// <summary>Returns an independent, immutable pure-C# <see cref="LevelDefinition"/> copy for Core simulation.</summary>
        public LevelDefinition Convert()
        {
            var definitions = boxes.Select(box =>
            {
                int port = -1;
                if (customLayoutPrefab)
                {
                    var dock = Array.Find(customLayoutPrefab.docks, d => d?.id == box.id);
                    port = dock?.port ? customLayoutPrefab.Index(dock) : -1;
                }
                else if (route != null)
                {
                    port = route.SlotIndexForDock(box.id);
                }
                return new BoxDefinition(box.id, port,
                    (box.groups ?? new List<Row>()).Select(r => new Group(r.species, r.count, r.link)).ToArray());
            });
            return new LevelDefinition(SlotCount, TimeSpan.FromMilliseconds(milliseconds), definitions.ToArray());
        }
    }
}
