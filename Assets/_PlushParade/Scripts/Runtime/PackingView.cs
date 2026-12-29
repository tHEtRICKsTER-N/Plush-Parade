using System.Collections.Generic;
using DG.Tweening;
using PlushParade.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlushParade
{
    /// <summary>
    /// Visual controller for one packing box: seated toy grid, departure queue lineup,
    /// stitch thread cue, landing jumps, rejection shake, and parcel gift-wrap finale.
    /// </summary>
    sealed class PackingView
    {
        /// <summary>Layout anchor binding this box transform and its belt port.</summary>
        readonly Dock dock;

        /// <summary>Owning board presenter used for tween IDs, outline registration, and impact effects.</summary>
        readonly BoardPresenter owner;

        /// <summary>Open packing crate mesh and sealed gift-wrapped parcel mesh.</summary>
        readonly Transform shell, parcel;

        /// <summary>Seated toy transforms ordered front-to-back and reserved toys waiting at the opening.</summary>
        readonly List<Transform> seated = new(), waiting = new();

        /// <summary>Foreground stitch thread line and darker shadow backing line.</summary>
        readonly LineRenderer seam;
        readonly LineRenderer edging;

        /// <summary>One belt tick duration in seconds, capping departure lineup slide speed.</summary>
        readonly float step;

        /// <summary>Spawns the crate/parcel prefabs, stitch renderers, and initial seated toys for <paramref name="state"/>.</summary>
        public PackingView(Dock dock, WorkshopArt art, BoxState state, BoardPresenter owner)
        {
            this.dock = dock;
            this.owner = owner;
            step = owner.Interval;

            shell = Object.Instantiate(art.packing,dock.box).transform;
            parcel = Object.Instantiate(art.parcel,dock.box).transform;
            parcel.gameObject.SetActive(state.Sealed);
            shell.gameObject.SetActive(!state.Sealed);

            // Create primary thread LineRenderer and a wider plum shadow underneath for contrast.
            seam = dock.box.gameObject.AddComponent<LineRenderer>();
            seam.sharedMaterial = art.thread;
            seam.loop = true;
            seam.widthMultiplier = .105f;
            seam.numCornerVertices = 5;
            seam.numCapVertices = 3;
            seam.enabled = false;
            edging = new GameObject("Thread shadow").AddComponent<LineRenderer>();
            edging.transform.SetParent(dock.box,false);
            edging.sharedMaterial = art.thread;
            edging.startColor = edging.endColor = new Color32(94,50,72,255);
            edging.widthMultiplier = .18f;
            edging.loop = true;
            edging.numCornerVertices = 5;
            edging.enabled = false;
            seam.sortingOrder = 1;
            if (state.Sealed) return;

            // Spawn each initial toy and register its ready-to-leave silhouette quad.
            foreach (var group in state.Groups)
                for (int i=0;i<group.Count;i++)
                {
                    var prefab = owner.ResolveToyPrefab(group.Species);
                    if (!prefab) continue;
                    var toy = Object.Instantiate(prefab,dock.box);
                    toy.transform.rotation = Quaternion.identity;
                    owner.Register(toy.transform,group.Species);
                    seated.Add(toy.transform);
                }
            for (int i=0;i<seated.Count;i++) seated[i].position = Seat(i);
        }

        // Pack from the rear. A new arrival occupies the nearest open seat.
        /// <summary>Computes the world position of seat slot <paramref name="index"/> inside the 2x4 box grid.</summary>
        Vector3 Seat(int index)
        {
            int cell = 8-seated.Count+index;
            return dock.box.TransformPoint(cell%2 == 0 ? -.475f : .475f,.14f,cell/2*1.026f-1.539f);
        }

        /// <summary>Enables the ready silhouette outline on the first <paramref name="count"/> seated toys.</summary>
        public void OutlineFront(int count)
        {
            for (int i=0;i<seated.Count;i++) owner.Outline(seated[i],i<count);
        }

        /// <summary>Returns the world midpoint above the front <paramref name="count"/> toys for hand/halo cues.</summary>
        public Vector3 Center(int count) => (Seat(0)+Seat(count-1))*.5f+Vector3.up*.75f;

        /// <summary>Removes the frontmost seated toy, clears its outline, and moves it to the waiting queue.</summary>
        public Transform Take()
        {
            var piece = seated[0];
            owner.Outline(piece,false);
            seated.RemoveAt(0);
            waiting.Add(piece);
            return piece;
        }

        /// <summary>Punches the crate if a stitch broke, pops the released batch, and queues them at the opening.</summary>
        public void Dispatch(IEnumerable<Transform> batch, bool cut)
        {
            if (cut) shell.DOPunchScale(Vector3.one*.1f,.24f,2).SetId(owner);
            foreach (var piece in batch)
            {
                piece.DOKill();
                piece.localScale = Vector3.one*1.12f;
            }
            LineUp();
        }

        /// <summary>Arranges waiting departure toys in neat staggered rows between the opening and belt port.</summary>
        void LineUp()
        {
            for (int i=0;i<waiting.Count;i++)
            {
                var piece = waiting[i];
                var target = Vector3.Lerp(dock.port.position,dock.box.position,.32f)
                    + Vector3.up*(.42f + .08f*i) + dock.box.right*(i%2==0 ? -.39f : .39f)
                    + dock.box.forward*(i/2*.84f);
                piece.DOKill(true);
                piece.DOScale(.82f,.1f).SetId(owner);
                piece.DOMove(target,Mathf.Min(.14f,step)).SetEase(Ease.OutQuad).SetId(owner);
            }
        }

        /// <summary>Removes a departing toy from the waiting queue, restores full scale, and slides remaining toys forward.</summary>
        public void Launch(Transform piece)
        {
            waiting.Remove(piece);
            piece.DOKill();
            piece.localScale = Vector3.one;

            LineUp();
        }

        /// <summary>Arcs an incoming belt toy into the front open seat and triggers puffs/audio/haptic on landing.</summary>
        public void Receive(Transform piece)
        {
            piece.DOKill();
            piece.SetParent(dock.box);
            piece.localScale = Vector3.one;
            seated.Insert(0,piece);
            var target = Seat(0);
            piece.DOJump(target,.86f,1,.26f).SetEase(Ease.OutQuad).SetId(owner)
                .OnComplete(() => owner.Effects.Land(target));
        }

        /// <summary>Shrinks toys, folds crate flaps closed, swaps to the parcel prefab, and pops its ribbon and bow.</summary>
        public void Wrap()
        {
            var wrap = DOTween.Sequence().SetId(owner);
            // Shrink seated toys slightly before the flaps fold inward.
            foreach (var toy in seated)
                wrap.Insert(.26f,toy.DOScale(.25f,.2f).SetEase(Ease.InBack));
            foreach (Transform flap in shell)
            {
                if (!flap.name.Contains("Flap")) continue;
                var axis = flap.name.Contains("Left") ? Vector3.back :
                    flap.name.Contains("Right") ? Vector3.forward :
                    flap.name.Contains("Front") ? Vector3.right : Vector3.left;
                wrap.Insert(.37f,flap.DORotateQuaternion(Quaternion.AngleAxis(100, dock.box.TransformDirection(axis))*flap.rotation,.24f));
            }
            // Swap the open crate for the springing parcel gift box.
            parcel.localScale = new Vector3(1,.45f,1);
            wrap.InsertCallback(.6f,() =>
            {
                shell.gameObject.SetActive(false);
                foreach (var toy in seated) toy.gameObject.SetActive(false);
                parcel.gameObject.SetActive(true);
            });
            wrap.Insert(.6f,parcel.DOScale(1,.28f).SetEase(Ease.OutBack));
            // Pop ribbon bands first, followed by the bow and knot.
            foreach (Transform trim in parcel)
            {
                if (!trim.name.Contains("Bow") && !trim.name.Contains("Ribbon") && !trim.name.Contains("Knot")) continue;
                var size = trim.localScale;
                trim.localScale = Vector3.zero;
                wrap.Insert(trim.name.Contains("Ribbon") ? .62f : .79f,
                    trim.DOScale(size,.25f).SetEase(Ease.OutBack));
            }
        }

        /// <summary>Gives the crate shell a brief lateral shake when a tap is rejected.</summary>
        public void Shake()
        {
            if (!DOTween.IsTweening(shell)) shell.DOShakePosition(.2f,dock.box.right*.17f,8).SetId(owner);
        }

        /// <summary>Draws a crossed stitch rectangle around toys [<paramref name="start"/>, <paramref name="start"/> + <paramref name="count"/>).</summary>
        public Vector3 Highlight(int start,int count,Color color)
        {
            seam.enabled = edging.enabled = true;
            seam.startColor = seam.endColor = color;
            float front = dock.box.InverseTransformPoint(Seat(start)).z-.5f;
            float rear = dock.box.InverseTransformPoint(Seat(start+count-1)).z+.5f;
            seam.positionCount = edging.positionCount = 8;

            // Local helper plots a vertex in world space above the stitched group.
            void Pin(int i,float x,float z)
            {
                var p = dock.box.TransformPoint(x,1.37f,z) - Vector3.forward*.32f;
                seam.SetPosition(i,p);
                edging.SetPosition(i,p);
            }
            // Vertices 0-3 outline the rectangle; 4-7 draw the crossing thread ties in the middle.
            Pin(0,-1,front);
            Pin(1,1,front);
            Pin(2,1,rear);
            Pin(3,-1,rear);
            float middle = (front+rear)*.5f;
            Pin(4,-1,middle-.12f);
            Pin(5,1,middle+.12f);
            Pin(6,1,middle-.12f);
            Pin(7,-1,middle+.12f);
            return dock.box.TransformPoint(0,1.35f,(front+rear)*.5f);
        }

        /// <summary>Hides both the stitch thread line and its shadow backing.</summary>
        public void HideCue() => seam.enabled = edging.enabled = false;
    }
}
