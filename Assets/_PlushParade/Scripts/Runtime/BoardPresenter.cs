using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using PlushParade.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlushParade
{
    /// <summary>
    /// Bundles the prefabs and materials needed to build the conveyor board, toys, outlines, and dock indicators.
    /// </summary>
    [Serializable]
    public class WorkshopArt
    {
        /// <summary>Open packing crate prefab spawned at each dock.</summary>
        [Tooltip("Open packing crate prefab spawned at each dock.")]
        public GameObject packing;

        /// <summary>Sealed gift-wrapped parcel prefab shown when a box reaches eight matching toys.</summary>
        [Tooltip("Sealed parcel prefab shown after a box completes.")]
        public GameObject parcel;

        /// <summary>Small status beacon lamp placed beside each dock port.</summary>
        [Tooltip("Indicator lamp prefab placed beside each conveyor port.")]
        public GameObject lamp;

        /// <summary>Optional catalog resolving toy prefabs, voice clips, and atlas tile indices by ID.</summary>
        [Tooltip("Optional ToyCatalog asset resolving prefabs, calls, and silhouettes by numeric ID.")]
        public ToyCatalog toyCatalog;

        /// <summary>Toy model prefabs ordered by <see cref="Species"/> value minus one (fallback when no ToyCatalog is set).</summary>
        [Tooltip("Fallback toy prefabs indexed by the Core species order.")]
        public GameObject[] toys;

        /// <summary>Material rendered on the stitched-group loop lines.</summary>
        [Tooltip("Material used for the stitch thread lines over linked groups.")]
        public Material thread;

        /// <summary>Material drawing ready-to-leave silhouette rims from the baked atlas.</summary>
        [Tooltip("Material for outlines on toys ready to leave.")]
        public Material silhouette;

        /// <summary>Base tabletop platform mesh underneath the conveyor route.</summary>
        [Tooltip("Base platform prefab under the conveyor route.")]
        public GameObject platform;

        /// <summary>Straight rail tile mesh prefab (readable for static rail batching).</summary>
        [Tooltip("Straight conveyor tile. Needs a readable mesh for rail batching.")]
        public GameObject straight;

        /// <summary>Dock rail tile mesh prefab with an opening toward the packing box.</summary>
        [Tooltip("Dock conveyor tile. Needs a readable mesh for rail batching.")]
        public GameObject dock;

        /// <summary>Curved 90-degree corner rail tile prefab.</summary>
        [Tooltip("Corner conveyor tile. Needs a readable mesh for rail batching.")]
        public GameObject corner;

        /// <summary>Short bridge connecting a packing box opening to its conveyor port.</summary>
        [Tooltip("Bridge tile connecting each box opening to the conveyor.")]
        public GameObject bridge;

        /// <summary>Instantiates the route piece prefab matching <paramref name="code"/> (<c>S01</c>, <c>C01_Straight</c>, <c>C01_Dock</c>, <c>C02</c>, or <c>C03</c>).</summary>
        public GameObject CreateTile(string code) => Object.Instantiate(code switch
        {
            "S01" => platform, "C01_Straight" => straight, "C01_Dock" => dock,
            "C02" => corner, "C03" => bridge, _ => throw new ArgumentException(code)
        });
    }

    /// <summary>
    /// Coordinates the live 3D board: raycast picking, toy movement along the dynamic conveyor belt,
    /// ready silhouette outlines, status beacon lamps, and event-driven crate animations.
    /// </summary>
    public sealed class BoardPresenter : IDisposable
    {
        /// <summary>View controllers keyed by logical box ID.</summary>
        readonly Dictionary<string, PackingView> crates = new();

        /// <summary>Tracks toys currently arcing from a box onto their assigned conveyor slot.</summary>
        readonly Dictionary<long, (long tick, Vector3 from)> launches = new();

        /// <summary>Active toy transforms currently reserved in departure queues or riding on the belt.</summary>
        readonly Dictionary<long, Transform> moving = new();

        /// <summary>Maps each dock's box collider to its logical box ID for tap raycasting.</summary>
        readonly Dictionary<Collider, string> targets = new();

        /// <summary>All renderer components instantiated inside dock indicator lamps.</summary>
        readonly List<Renderer> lamps = new();

        /// <summary>Reusable property block updating beacon lamp base and emission colors.</summary>
        readonly MaterialPropertyBlock tint = new();

        /// <summary>Current board layout transform containing slots, docks, and static rails.</summary>
        public readonly BoardLayout Layout;

        /// <summary>Duration of one discrete belt tick in seconds.</summary>
        public readonly float Interval;

        /// <summary>Scene feedback helper playing sounds, puffs, shakes, and toy calls.</summary>
        internal readonly Feedback Effects;

        /// <summary>Dynamic moving conveyor tread mesh synced to the simulation tick fraction.</summary>
        readonly MovingBelt belt;

        /// <summary>Meshes created by <see cref="BatchRails"/> so they can be explicitly destroyed on dispose.</summary>
        readonly HashSet<Mesh> combinedRails = new();

        // Combine only the fixed track. Lamps, packing flaps and trays move.
        /// <summary>Statically batches readable rail tiles to reduce draw calls while leaving moving parts separate.</summary>
        void BatchRails(WorkshopArt art)
        {
            var originals = new HashSet<Mesh>();
            foreach (var prefab in new[]{art.straight,art.dock,art.corner})
                foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>())
                    if(filter.sharedMesh && filter.sharedMesh.isReadable)
                        originals.Add(filter.sharedMesh);

            var rails = Layout.GetComponentsInChildren<MeshFilter>()
                .Where(f=>originals.Contains(f.sharedMesh) && f.GetComponent<MeshRenderer>())
                .ToArray();
            if (rails.Length<2) return;
            StaticBatchingUtility.Combine(rails.Select(f=>f.gameObject).ToArray(), Layout.gameObject);
            foreach(var rail in rails)
                if(rail.GetComponent<MeshRenderer>().isPartOfStaticBatch &&
                   !originals.Contains(rail.sharedMesh))
                    combinedRails.Add(rail.sharedMesh);
        }

        /// <summary>Filters events so each released species run voices once upon entering the belt.</summary>
        readonly DepartureCalls calls = new();

        /// <summary>Shared silhouette outline material stamped onto ready-to-leave toys.</summary>
        readonly Material silhouette;

        /// <summary>Maps each toy transform to its child ready-silhouette quad renderer.</summary>
        readonly Dictionary<Transform,Renderer> rims = new();

        /// <summary>Reusable property block setting the atlas <c>_Tile</c> index per toy species.</summary>
        readonly MaterialPropertyBlock tile = new();

        /// <summary>Optional ToyCatalog used for ID-based prefab and silhouette resolution.</summary>
        readonly ToyCatalog toyCatalog;

        /// <summary>Resolves the 3D prefab for <paramref name="species"/> by ID from <see cref="toyCatalog"/> (or array fallback).</summary>
        internal GameObject ResolveToyPrefab(Species species)
        {
            if (toyCatalog && toyCatalog.Prefab(species) is { } prefab) return prefab;
            int idx = (int)species - 1;
            return idx >= 0 && toysFallback != null && idx < toysFallback.Length ? toysFallback[idx] : null;
        }

        readonly GameObject[] toysFallback;

        /// <summary>Attaches a hidden ready-silhouette quad scaled for the baked species atlas onto <paramref name="toy"/>.</summary>
        internal void Register(Transform toy,Species species)
        {
            if (!silhouette) return;
            var rim = new GameObject("Ready silhouette",typeof(MeshFilter),typeof(MeshRenderer));
            rim.transform.SetParent(toy,false);
            rim.transform.localPosition=Vector3.up*.5f;
            rim.transform.localRotation=Quaternion.Euler(64,0,0);
            rim.transform.localScale=Vector3.one*1.5f;
            rim.GetComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var renderer=rim.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=silhouette;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            // Resolve tile index from ToyCatalog order so reordering/adding toys never breaks silhouettes.
            int tileIndex = toyCatalog ? toyCatalog.TileIndex(species) : (int)species - 1;
            if (tileIndex < 0) tileIndex = (int)species - 1;
            tile.SetFloat("_Tile", tileIndex);
            if (toyCatalog)
            {
                int cols = ToyCatalog.AtlasColumns;
                int rows = toyCatalog.AtlasRows;
                tile.SetFloat("_Cols", cols);
                tile.SetFloat("_Rows", rows);
                tile.SetFloat("_AtlasWidth", cols * 128);
            }
            renderer.SetPropertyBlock(tile);
            renderer.enabled=false;
            rims.Add(toy,renderer);
        }

        /// <summary>Shows or hides the ready-to-leave silhouette outline on a registered toy.</summary>
        internal void Outline(Transform toy,bool on)
        {
            if (rims.TryGetValue(toy,out var rim)) rim.enabled=on;
        }

        /// <summary>Queries the Core preview for every box and outlines the exact front toys each next tap can send.</summary>
        public void RefreshOutlines(GameState state)
        {
            foreach (var box in state.Boxes)
                crates[box.Id].OutlineFront(state.Preview(box.Id).Count);
        }

        /// <summary>Returns the world-space midpoint above the first <paramref name="count"/> toys in box <paramref name="id"/>.</summary>
        public Vector3 GuideTarget(string id,int count) => crates[id].Center(count);

        /// <summary>Builds the moving belt, batches static rails, creates dock crates, hit colliders, and status lamps.</summary>
        internal BoardPresenter(BoardLayout layout, Transform parent, WorkshopArt art, GameState state, Feedback effects)
        {
            Interval = (float)state.Interval.TotalSeconds;
            Effects = effects;
            Layout = layout;
            Layout.transform.SetParent(parent,false);
#if UNITY_EDITOR || PARADE_BATCH_RAILS
            BatchRails(art);
#else
            if (Debug.isDebugBuild) BatchRails(art);
#endif
            silhouette=art.silhouette;
            toyCatalog=art.toyCatalog;
            toysFallback=art.toys;
            var cotton=art.straight.GetComponentInChildren<Renderer>().sharedMaterial;
            belt = new MovingBelt(Layout,cotton);

            // Wire each dock to its PackingView, invisible tap collider, and conveyor beacon lamp.
            foreach (var dock in Layout.docks)
            {
                var box = state.Boxes.First(b => b.Id == dock.id);
                var crate = new PackingView(dock, art, box, this);
                crates.Add(box.Id, crate);
                var hit = dock.box.gameObject.AddComponent<BoxCollider>();
                hit.size = new Vector3(2.65f,1.4f,4.7f);
                hit.center = Vector3.up*.65f;
                targets.Add(hit, box.Id);
                var lamp = Object.Instantiate(art.lamp, dock.port.position + dock.box.right*.87f
                    + dock.box.forward*.69f + Vector3.up*.32f, Quaternion.identity, Layout.transform);
                lamps.AddRange(lamp.GetComponentsInChildren<Renderer>());
            }
            // Ensure newly added box colliders are immediately visible to raycasts on the same frame.
            Physics.SyncTransforms();
        }

        /// <summary>Raycasts <paramref name="ray"/> against dock colliders and returns the hit box ID, or null.</summary>
        public string Pick(Ray ray) => Physics.Raycast(ray,out var hit) &&
            targets.TryGetValue(hit.collider,out var id) ? id : null;

        /// <summary>Translates a single Core <see cref="GameEvent"/> into crate movements, toy launches, collections, wrapping, and voice calls.</summary>
        public void Apply(GameEvent e)
        {
            if (e.BoxId == null) return;
            var crate = crates[e.BoxId];
            if (calls.Consume(e) is Species species) Effects.Call(species);
            switch (e.Kind)
            {
                case EventKind.ReleaseAccepted:
                    // Pull reserved toys out of the box grid and queue them by the opening.
                    foreach (var toy in e.Batch) moving.Add(toy.Id,crate.Take());
                    crate.Dispatch(e.Batch.Select(t => moving[t.Id]),e.StitchBroken);
                    break;
                case EventKind.ToyEnteredBelt:
                    // Record launch tick and origin so Draw blends the toy smoothly into the moving slot.
                    var toyId = e.Toy.Value.Id;
                    var piece = moving[toyId];
                    crate.Launch(piece);
                    launches.Add(toyId,(e.Tick,piece.position));
                    break;
                case EventKind.ToyCollected:
                    // Return the riding toy into its destination crate and clear transit tracking.
                    var id = e.Toy.Value.Id;
                    crate.Receive(moving[id]);
                    launches.Remove(id);
                    moving.Remove(id);
                    break;
                case EventKind.BoxCompleted:
                    crate.Wrap();
                    break;
            }
        }

        /// <summary>Updates the conveyor mesh and smoothly positions every toy riding on the belt (with launch arcs on entry ticks).</summary>
        public void Draw(GameState state)
        {
            belt.Draw((float)state.Fraction);
            for (int i=0;i<state.Capacity;i++)
            {
                if (!(state.Slots[i] is Toy toy)) continue;
                var piece = moving[toy.Id];
                float t = (float)state.Fraction;
                var position = belt.Seat(i,t);
                if (launches.TryGetValue(toy.Id,out var launch))
                {
                    // Blend onto the moving slot, even after a frame spans several ticks.
                    if (state.Tick == launch.tick)
                    {
                        float u = Mathf.Clamp01(t/.82f);
                        position = Vector3.Lerp(launch.from,position,Mathf.SmoothStep(0,1,u))
                            + Vector3.up*(2.1f*u*(1-u));
                    }
                    else launches.Remove(toy.Id);
                }
                piece.position = position;
            }
        }

        /// <summary>Updates the base and emissive tint on every dock beacon mesh.</summary>
        public void Lamps(Color color)
        {
            tint.SetColor("_BaseColor",color);
            tint.SetColor("_EmissionColor",color);
            foreach (var lamp in lamps)
                if (lamp.name.Contains("Beacon")) lamp.SetPropertyBlock(tint);
        }

        /// <summary>Shakes box <paramref name="id"/> to show a rejected tap.</summary>
        public void Reject(string id) => crates[id].Shake();

        /// <summary>Draws the stitch thread cue around a linked group span inside box <paramref name="id"/>.</summary>
        public Vector3 Cue(string id, int start, int count, Color color)
            => crates[id].Highlight(start,count,color);

        /// <summary>Hides stitch thread cues on every box.</summary>
        public void ClearCue()
        {
            foreach (var crate in crates.Values) crate.HideCue();
        }

        /// <summary>Pauses or resumes active toy calls and all DOTween animations owned by this board.</summary>
        public void Pause(bool pause)
        {
            Effects.PauseCalls(pause);
            if (pause) DOTween.Pause(this);
            else DOTween.Play(this);
        }

        /// <summary>Kills board tweens and destroys the moving belt, route hierarchy, and static-batched rail meshes.</summary>
        public void Dispose()
        {
            DOTween.Kill(this);
            belt.Dispose();
            if (!Layout) return;
            Layout.gameObject.SetActive(false);
            Object.Destroy(Layout.gameObject);
            foreach(var mesh in combinedRails) if(mesh) Object.Destroy(mesh);
            combinedRails.Clear();
        }
    }
}
