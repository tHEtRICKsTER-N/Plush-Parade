using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlushParade
{
    /// <summary>
    /// Builds modular conveyor routes, docks, and evenly spaced slot transforms from a <see cref="RouteSpec"/>
    /// or clones an optional handcrafted <see cref="BoardLayout"/> prefab.
    /// </summary>
    public static class RouteBuilder
    {
        /// <summary>Builds a temporary <see cref="BoardLayout"/> for <paramref name="asset"/> using either its custom prefab or <see cref="RouteSpec"/>.</summary>
        public static BoardLayout Build(LevelAsset asset, Func<string, GameObject> create)
        {
            if (!asset) throw new ArgumentNullException(nameof(asset));
            if (asset.customLayoutPrefab)
            {
                var copy = Object.Instantiate(asset.customLayoutPrefab);
                copy.name = asset.customLayoutPrefab.name;
                return copy;
            }
            return Build(asset.route ?? RouteSpec.Preset(1), create, asset.name);
        }

        /// <summary>Builds a preset route matching the original 14-slot (1), 22-slot (2), or 20-slot (3) loop.</summary>
        public static BoardLayout Build(int preset, Func<string, GameObject> create) =>
            Build(RouteSpec.Preset(preset), create, "Route" + preset);

        /// <summary>Constructs the platform, rails, docks, bridges, and evenly distributed slots for <paramref name="spec"/>.</summary>
        public static BoardLayout Build(RouteSpec spec, Func<string, GameObject> create, string objectName = "Route")
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            var root = new GameObject(objectName).AddComponent<BoardLayout>();
            var slots = new List<Transform>();
            var docks = new List<Dock>();
            int w = Mathf.Max(4, spec.halfWidth);
            int h = Mathf.Max(3, spec.halfHeight);
            root.size = new Vector2(2 * w + 2.6f, 2 * h + 14.2f);

            Transform Place(string code, Vector3 pos, float yaw = 0)
            {
                var go = create(code);
                go.transform.SetParent(root.transform);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                return go.transform;
            }

            Transform Slot(Vector3 pos)
            {
                var anchor = new GameObject($"Slot {slots.Count:00}").transform;
                anchor.SetParent(root.transform);
                anchor.position = pos;
                slots.Add(anchor);
                return anchor;
            }

            var platform = Place("S01", Vector3.zero);
            platform.localScale = new Vector3(root.size.x / 16.6f, 1, root.size.y / 16.6f);

            for (int side = 0; side < 4; side++)
            {
                int width = side % 2 == 0 ? w : h;
                int depth = side % 2 == 0 ? h : w;
                var rotation = Quaternion.Euler(0, 90 * side, 0);
                for (int x = 3 - width; x <= width - 3; x += 2)
                {
                    var pos = rotation * new Vector3(x, 0, depth);
                    var port = Slot(pos);
                    int matchIndex = spec.docks.FindIndex(d => d.side == side && d.offset == x);
                    bool hasBox = matchIndex >= 0;
                    var tile = Place(hasBox ? "C01_Dock" : "C01_Straight", pos, side * 90);
                    if (!hasBox) continue;

                    var dockSpec = spec.docks[matchIndex];
                    bool inner = dockSpec.inner;
                    // Reflect the rail gap across the travel axis, retaining the chevron.
                    if (inner) tile.localScale = new Vector3(1, 1, -1);
                    float yaw = side * 90 + (inner ? 180 : 0);
                    Vector3 outward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    var bridge = Place("C03", pos + outward * 1.13f, yaw);
                    if (inner) bridge.localScale = new Vector3(1, 1, .68f);

                    string id = string.IsNullOrWhiteSpace(dockSpec.id)
                        ? ((char)('A' + docks.Count)).ToString()
                        : dockSpec.id;
                    var box = new GameObject("Box " + id).transform;
                    box.SetParent(root.transform);
                    box.SetPositionAndRotation(pos + outward * (inner ? 3.9f : 4.35f), Quaternion.Euler(0, yaw, 0));
                    docks.Add(new Dock { id = id, box = box, port = port });
                }

                var center = rotation * new Vector3(width - 2, 0, depth - 2);
                Place("C02", center, side * 90);
                int count = spec.CornerCountAfterSide(side);
                for (int i = 0; i < count; i++)
                    Slot(center + Quaternion.Euler(0, 90 * side + 90f * (i + .5f) / count, 0) * Vector3.forward * 2);
            }

            root.slots = slots.ToArray();
            root.docks = docks.ToArray();
            if (docks.Count > 1) Distribute(root);
            return root;
        }

        // Resample each port-to-port span separately so changing spacing cannot move a crossing.
        public static void Distribute(BoardLayout layout)
        {
            var slots = layout.slots;
            var positions = slots.Select(s => s.position).ToArray();
            var ports = layout.docks.Select(layout.Index).Where(i => i >= 0).OrderBy(i => i).Distinct().ToArray();
            if (ports.Length == 0) return;
            for (int i = 0; i < ports.Length; i++)
            {
                int start = ports[i];
                int end = i + 1 == ports.Length ? ports[0] + slots.Length : ports[i + 1];
                var samples = new List<Vector3> { positions[start] };
                var distances = new List<float> { 0 };
                for (int s = start; s < end; s++)
                for (int k = 1; k <= 32; k++)
                {
                    var pos = layout.Point(s % slots.Length, k / 32f);
                    distances.Add(distances.Last() + Vector3.Distance(samples.Last(), pos));
                    samples.Add(pos);
                }
                for (int s = start + 1; s < end; s++)
                {
                    float length = distances.Last() * (s - start) / (end - start);
                    int j = distances.FindIndex(d => d >= length);
                    positions[s % slots.Length] = Vector3.Lerp(samples[j - 1], samples[j],
                        Mathf.InverseLerp(distances[j - 1], distances[j], length));
                }
            }
            for (int i = 0; i < slots.Length; i++) slots[i].position = positions[i];
        }
    }
}
