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
        public GameObject packing, parcel, lamp;
        public GameObject[] toys;
        public Material thread;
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

        public BoardPresenter(BoardLayout layout, Transform parent, WorkshopArt art, GameState state)
        {
            Interval = (float)state.Interval.TotalSeconds;
            Layout = Object.Instantiate(layout, parent);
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
            for (int i=0;i<state.Capacity;i++)
            {
                if (!(state.Slots[i] is Toy toy)) continue;
                var piece = moving[toy.Id];
                float t = (float)state.Fraction;
                var position = Layout.Point(i,t) + Vector3.up*.23f;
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
            if (pause) DOTween.Pause(this);
            else DOTween.Play(this);
        }
        public void Dispose()
        {
            DOTween.Kill(this);
            if (!Layout) return;
            Layout.gameObject.SetActive(false);
            Object.Destroy(Layout.gameObject);
        }
    }
}
