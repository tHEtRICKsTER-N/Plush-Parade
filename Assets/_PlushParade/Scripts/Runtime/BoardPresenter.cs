using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using PlushParade.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlushParade
{
    [Serializable]
    public class WorkshopArt
    {
        [Tooltip("Box, outgoing package and indicator prefabs used at each dock.")]
        public GameObject packing, parcel, lamp;
        [Tooltip("Toy prefabs indexed by the Core species order.")]
        public GameObject[] toys;
        [Tooltip("Materials for stitches and outlines on toys ready to leave.")]
        public Material thread, silhouette;
        [Tooltip("Fixed route pieces. Straight, dock and corner models need readable meshes for rail batching.")]
        public GameObject platform, straight, dock, corner, bridge;

        public GameObject CreateTile(string code) => Object.Instantiate(code switch
        {
            "S01" => platform, "C01_Straight" => straight, "C01_Dock" => dock,
            "C02" => corner, "C03" => bridge, _ => throw new ArgumentException(code)
        });
    }

    public sealed class BoardPresenter : IDisposable
    {
        readonly Dictionary<string, PackingView> crates = new();
        readonly Dictionary<long, (long tick, Vector3 from)> launches = new();
        readonly Dictionary<long, Transform> moving = new();
        readonly Dictionary<Collider, string> targets = new();
        readonly List<Renderer> lamps = new();
        readonly MaterialPropertyBlock tint = new();
        public readonly BoardLayout Layout;
        public readonly float Interval;

        internal readonly Feedback Effects;
        readonly MovingBelt belt;
        readonly HashSet<Mesh> combinedRails = new();

        // Combine only the fixed track. Lamps, packing flaps and trays move.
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
        readonly DepartureCalls calls = new();
        readonly Material silhouette;
        readonly Dictionary<Transform,Renderer> rims = new();
        readonly MaterialPropertyBlock tile = new();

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
            tile.SetFloat("_Tile",(int)species-1);
            renderer.SetPropertyBlock(tile);
            renderer.enabled=false;
            rims.Add(toy,renderer);
        }

        internal void Outline(Transform toy,bool on)
        {
            if (rims.TryGetValue(toy,out var rim)) rim.enabled=on;
        }

        public void RefreshOutlines(GameState state)
        {
            foreach (var box in state.Boxes)
                crates[box.Id].OutlineFront(state.Preview(box.Id).Count);
        }

        public Vector3 GuideTarget(string id,int count) => crates[id].Center(count);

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
            var cotton=art.straight.GetComponentInChildren<Renderer>().sharedMaterial;
            belt = new MovingBelt(Layout,cotton);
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
            Physics.SyncTransforms();
        }

        public string Pick(Ray ray) => Physics.Raycast(ray,out var hit) &&
            targets.TryGetValue(hit.collider,out var id) ? id : null;

        public void Apply(GameEvent e)
        {
            if (e.BoxId == null) return;
            var crate = crates[e.BoxId];
            if (calls.Consume(e) is Species species) Effects.Call(species);
            switch (e.Kind)
            {
                case EventKind.ReleaseAccepted:
                    foreach (var toy in e.Batch) moving.Add(toy.Id,crate.Take());
                    crate.Dispatch(e.Batch.Select(t => moving[t.Id]),e.StitchBroken);
                    break;
                case EventKind.ToyEnteredBelt:
                    var toyId = e.Toy.Value.Id;
                    var piece = moving[toyId];
                    crate.Launch(piece);
                    launches.Add(toyId,(e.Tick,piece.position));
                    break;
                case EventKind.ToyCollected:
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

        public void Lamps(Color color)
        {
            tint.SetColor("_BaseColor",color);
            tint.SetColor("_EmissionColor",color);
            foreach (var lamp in lamps)
                if (lamp.name.Contains("Beacon")) lamp.SetPropertyBlock(tint);
        }

        public void Reject(string id) => crates[id].Shake();
        public Vector3 Cue(string id, int start, int count, Color color)
            => crates[id].Highlight(start,count,color);
        public void ClearCue()
        {
            foreach (var crate in crates.Values) crate.HideCue();
        }
        public void Pause(bool pause)
        {
            Effects.PauseCalls(pause);
            if (pause) DOTween.Pause(this);
            else DOTween.Play(this);
        }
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
