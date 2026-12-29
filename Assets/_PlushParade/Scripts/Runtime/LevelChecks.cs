using System;
using System.Collections.Generic;
using System.Linq;
using PlushParade.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlushParade
{
    /// <summary>
    /// Validates <see cref="LevelAsset"/> data, <see cref="RouteSpec"/> geometry, optional custom <see cref="BoardLayout"/>
    /// prefabs, and ordered <see cref="Campaign"/> playlists.
    /// </summary>
    public sealed class LevelChecks
    {
        public readonly List<string> Errors = new();
        public readonly List<string> Warnings = new();
        string prefix;
        void Error(string message) => Errors.Add(prefix + message);
        void Warn(string message) => Warnings.Add(prefix + message);

        /// <summary>Validates every entry in <paramref name="catalogue"/> using each level's own <see cref="StitchPolicy"/>.</summary>
        public static LevelChecks Campaign(Campaign catalogue, ToyCatalog toys = null)
        {
            var report = new LevelChecks();
            if (!catalogue)
            {
                report.Error("Missing campaign.");
                return report;
            }
            if (catalogue.levels == null || catalogue.levels.Count == 0)
            {
                report.Error("Campaign has no levels. Add one in the Level Dashboard.");
                return report;
            }
            var seen = new HashSet<LevelAsset>();
            var layoutKeys = new HashSet<string>();
            for (int i = 0; i < catalogue.levels.Count; i++)
            {
                var level = catalogue.levels[i];
                report.prefix = $"Level {i + 1} · ";
                if (!level)
                {
                    report.Error("Missing level reference.");
                    continue;
                }
                if (!seen.Add(level))
                    report.Error($"{level.DisplayLabel} is listed more than once.");
                layoutKeys.Add(LayoutSignature(level));
                report.Check(level, enforcePolicy: true, toys);
            }
            if (catalogue.levels.Count >= 2 && layoutKeys.Count < 2)
                report.Warnings.Add("All levels share the same layout. Consider adding layout variety.");
            return report;
        }

        /// <summary>Validates a single <see cref="LevelAsset"/> including geometry, box contents, and stitch policy.</summary>
        public static LevelChecks Level(LevelAsset level, bool enforceStitchPolicy = true, ToyCatalog toys = null)
        {
            var report = new LevelChecks { prefix = (level ? level.DisplayLabel : "Level") + " · " };
            if (!level)
            {
                report.Error("Missing level asset.");
                return report;
            }
            report.Check(level, enforceStitchPolicy, toys);
            return report;
        }

        static string LayoutSignature(LevelAsset level)
        {
            if (level.customLayoutPrefab) return "prefab:" + level.customLayoutPrefab.GetEntityId();
            var r = level.route;
            if (r == null) return "none";
            var docks = string.Join(",", r.docks.OrderBy(d => d.side).ThenBy(d => d.offset)
                .Select(d => $"{d.side}:{d.offset}:{(d.inner ? 1 : 0)}"));
            return $"spec:{r.halfWidth}x{r.halfHeight}:c{r.cornerSlots}:s{(r.compactSideCorners ? 1 : 0)}:{docks}";
        }

        void Check(LevelAsset level, bool enforcePolicy, ToyCatalog toys)
        {
            if (level.customLayoutPrefab)
            {
                CheckRoute(level.customLayoutPrefab);
                foreach (var dock in level.customLayoutPrefab.docks)
                    if (dock != null && !level.boxes.Any(b => b?.id == dock.id))
                        Error($"{dock.id} missing contents. Sync Boxes.");
            }
            else if (level.route == null)
            {
                Error("Missing route spec and custom layout prefab.");
            }
            else
            {
                CheckRouteSpec(level.route);
                foreach (var dock in level.route.docks)
                    if (!level.boxes.Any(b => b?.id == dock.id))
                        Error($"{dock.id} missing contents. Sync Boxes.");
            }

            if (level.boxes.Any(b => b?.groups == null))
            {
                Error("Missing box or groups.");
                return;
            }

            var validSpecies = toys && toys.Count > 0 ? toys.ValidSpecies(activeOnly: false) : null;
            var def = level.Convert();
            var issues = enforcePolicy
                ? CampaignValidator.Validate(def, level.stitchPolicy, validSpecies)
                : LevelValidator.Validate(def, validSpecies);
            foreach (var issue in issues) Error(issue.ToString());
            foreach (var box in def.Boxes)
            {
                if (box.Port < 0) Error($"{box.Id} has no matching layout port.");
                if (box.Groups.Any(g => g.Count % 2 != 0)) Warn($"{box.Id} contains an incomplete pair.");
            }
            if (issues.Count == 0 && new GameSession(def).State.Result == Status.Won)
                Error("Board is already solved.");
            var totals = def.Boxes.SelectMany(b => b.Groups).GroupBy(g => g.Species);
            foreach (var group in totals)
            {
                string label = toys ? toys.DisplayName(group.Key) : group.Key.ToString();
                if (group.Sum(g => (long)g.Count) != 8) Warn($"Expected eight {label} toys.");
            }
        }

        /// <summary>Validates a <see cref="RouteSpec"/> geometry by checking dimensions, docks, and clearances.</summary>
        public void CheckRouteSpec(RouteSpec spec)
        {
            if (spec.halfWidth < 4 || spec.halfWidth > 8)
                Error("Loop halfWidth should be between 4 and 8 for portrait framing.");
            if (spec.halfHeight < 3 || spec.halfHeight > 6)
                Error("Loop halfHeight should be between 3 and 6 for portrait framing.");
            if (spec.docks == null || spec.docks.Count == 0)
            {
                Error("Add at least one box dock to the loop.");
                return;
            }
            var seenIds = new HashSet<string>();
            var seenSpots = new HashSet<(int, int)>();
            foreach (var dock in spec.docks)
            {
                if (string.IsNullOrWhiteSpace(dock.id) || !seenIds.Add(dock.id))
                    Error($"Invalid or duplicate dock ID '{dock.id}'.");
                if (dock.side < 0 || dock.side > 3)
                {
                    Error($"{dock.id} side {dock.side} must be 0..3.");
                    continue;
                }
                if (!seenSpots.Add((dock.side, dock.offset)))
                    Error($"{dock.id} shares a slot with another dock.");
                if (!spec.StraightOffsets(dock.side).Contains(dock.offset))
                    Error($"{dock.id} offset {dock.offset} is not valid for side {dock.side}.");
                if (dock.inner && dock.side % 2 == 0)
                    Error($"{dock.id} inner docks are only supported on left/right sides (1 or 3).");
            }
            // Run full geometric overlap & spacing check on a temporary hierarchy and immediately destroy it.
            BoardLayout temp = null;
            try
            {
                temp = RouteBuilder.Build(spec, code => new GameObject(code), "ValidationPreview");
                temp.gameObject.hideFlags = HideFlags.HideAndDontSave;
                CheckRoute(temp);
            }
            finally
            {
                if (temp)
                {
                    if (Application.isPlaying) Object.Destroy(temp.gameObject);
                    else Object.DestroyImmediate(temp.gameObject);
                }
            }
        }

        static Vector2 Flat(Vector3 p) => new(p.x, p.z);
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        static bool Intersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d) =>
            Cross(b - a, c - a) * Cross(b - a, d - a) < 0 && Cross(d - c, a - c) * Cross(d - c, b - c) < 0;

        public static Vector3 Footprint => new(2.648f, 1.35f, 4.783f);

        static bool Overlap(Transform a, Transform b)
        {
            float Radius(Transform t, Vector3 axis) => .5f * (Footprint.x * Mathf.Abs(Vector3.Dot(t.right, axis)) +
                Footprint.z * Mathf.Abs(Vector3.Dot(t.forward, axis)));
            foreach (var axis in new[] { a.right, a.forward, b.right, b.forward })
                if (Mathf.Abs(Vector3.Dot(a.position - b.position, axis)) >= Radius(a, axis) + Radius(b, axis)) return false;
            return true;
        }

        public void CheckRoute(BoardLayout route)
        {
            if (route.size.x <= 0 || route.size.y <= 0) Error("Board dimensions must be positive.");
            int n = route.slots.Length;
            var ids = new HashSet<string>();
            var ports = new HashSet<Transform>();
            var valid = new List<Dock>();
            foreach (var dock in route.docks)
            {
                if (dock == null) { Error("Null dock."); continue; }
                if (string.IsNullOrWhiteSpace(dock.id) || !ids.Add(dock.id)) Error($"Invalid dock ID '{dock.id}'.");
                if (!dock.box || !dock.box.IsChildOf(route.transform)) { Error($"{dock.id} missing box anchor."); continue; }
                if (dock.box.lossyScale != Vector3.one) Error($"{dock.id} box must use unit scale.");
                if (!dock.port || route.Index(dock) < 0 || !ports.Add(dock.port))
                    Error($"{dock.id} invalid or shared port.");
                else
                {
                    var gap = dock.box.InverseTransformPoint(dock.port.position);
                    if (gap.z > -3.25f || gap.z < -6 || Mathf.Abs(gap.x) > .25f)
                        Error($"{dock.id} port must face the opening.");
                }
                foreach (var other in valid)
                    if (Overlap(dock.box, other.box)) Error($"{dock.id} overlaps {other.id}.");
                valid.Add(dock);
            }
            if (n < 4 || route.slots.Any(s => !s || !s.IsChildOf(route.transform)))
            {
                Error("Route needs at least four local slot references with no gaps.");
                return;
            }
            Vector2 At(int i) => Flat(route.slots[i % n].position);
            var distances = new float[n];
            float area = 0;
            for (int i = 0; i < n; i++)
            {
                if (Mathf.Abs(route.slots[i].localPosition.y) > .01f) Error($"Slot {i} must be at belt base height.");
                var a = At(i);
                var b = At(i + 1);
                area += Cross(a, b);
                distances[i] = (b - a).magnitude;
                if (distances[i] > 3.2f) Error($"Gap after slot {i} exceeds one bend.");
                for (int j = i + 1; j < n; j++)
                {
                    if (Vector2.Distance(a, At(j)) < 1.05f) Error($"Slots {i} and {j} lack clearance.");
                    if (Intersect(a, b, At(j), At(j + 1))) Error($"Route crosses at {i} and {j}.");
                }
                foreach (var dock in valid)
                for (int k = 0; k < 8; k++)
                {
                    var local = dock.box.InverseTransformPoint(route.Point(i, k / 8f));
                    if (Mathf.Abs(local.x) < Footprint.x / 2 + .79f && Mathf.Abs(local.z) < Footprint.z / 2 + .79f)
                    {
                        Error($"{dock.id} overlaps belt near slot {i}.");
                        break;
                    }
                }
            }
            if (area >= 0) Error("Use clockwise slot order.");
            float mean = distances.Average();
            for (int i = 0; i < n; i++)
                if (Mathf.Abs(distances[i] - mean) > .15f * mean)
                    Warn($"Slot {i} spacing {distances[i]:F2} differs from mean {mean:F2} by over 15%.");
        }
    }
}
