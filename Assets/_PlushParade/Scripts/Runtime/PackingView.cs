using System.Collections.Generic;
using DG.Tweening;
using PlushParade.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlushParade
{
    sealed class PackingView
    {
        readonly Dock dock;
        readonly BoardPresenter owner;
        readonly Transform shell, parcel;
        readonly List<Transform> seated = new(), waiting = new();
        readonly LineRenderer seam;
        readonly float step;
        readonly LineRenderer edging;


        public PackingView(Dock dock, WorkshopArt art, BoxState state, BoardPresenter owner)
        {
            this.dock = dock;
            this.owner = owner;
            step = owner.Interval;

            shell = Object.Instantiate(art.packing,dock.box).transform;
            parcel = Object.Instantiate(art.parcel,dock.box).transform;
            parcel.gameObject.SetActive(state.Sealed);
            shell.gameObject.SetActive(!state.Sealed);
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
            foreach (var group in state.Groups)
                for (int i=0;i<group.Count;i++)
                {
                    var toy = Object.Instantiate(art.toys[(int)group.Species-1],dock.box);
                    toy.transform.rotation = Quaternion.identity;
                    owner.Register(toy.transform,group.Species);
                    seated.Add(toy.transform);
                }
            for (int i=0;i<seated.Count;i++) seated[i].position = Seat(i);
        }

        // Pack from the rear. A new arrival occupies the nearest open seat.
        Vector3 Seat(int index)
        {
            int cell = 8-seated.Count+index;
            return dock.box.TransformPoint(cell%2 == 0 ? -.475f : .475f,.14f,cell/2*1.026f-1.539f);
        }

        public void OutlineFront(int count)
        {
            for (int i=0;i<seated.Count;i++) owner.Outline(seated[i],i<count);
        }

        public Vector3 Center(int count) => (Seat(0)+Seat(count-1))*.5f+Vector3.up*.75f;

        public Transform Take()
        {
            var piece = seated[0];
            owner.Outline(piece,false);
            seated.RemoveAt(0);
            waiting.Add(piece);
            return piece;
        }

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

        public void Launch(Transform piece)
        {
            waiting.Remove(piece);
            piece.DOKill();
            piece.localScale = Vector3.one;

            LineUp();
        }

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

        public void Wrap()
        {
            var wrap = DOTween.Sequence().SetId(owner);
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
            parcel.localScale = new Vector3(1,.45f,1);
            wrap.InsertCallback(.6f,() =>
            {
                shell.gameObject.SetActive(false);
                foreach (var toy in seated) toy.gameObject.SetActive(false);
                parcel.gameObject.SetActive(true);
            });
            wrap.Insert(.6f,parcel.DOScale(1,.28f).SetEase(Ease.OutBack));
            foreach (Transform trim in parcel)
            {
                if (!trim.name.Contains("Bow") && !trim.name.Contains("Ribbon") && !trim.name.Contains("Knot")) continue;
                var size = trim.localScale;
                trim.localScale = Vector3.zero;
                wrap.Insert(trim.name.Contains("Ribbon") ? .62f : .79f,
                    trim.DOScale(size,.25f).SetEase(Ease.OutBack));
            }
        }

        public void Shake()
        {
            if (!DOTween.IsTweening(shell)) shell.DOShakePosition(.2f,dock.box.right*.17f,8).SetId(owner);
        }

        public Vector3 Highlight(int start,int count,Color color)
        {
            seam.enabled = edging.enabled = true;
            seam.startColor = seam.endColor = color;
            float front = dock.box.InverseTransformPoint(Seat(start)).z-.5f;
            float rear = dock.box.InverseTransformPoint(Seat(start+count-1)).z+.5f;
            seam.positionCount = edging.positionCount = 8;
            void Pin(int i,float x,float z)
            {
                var p = dock.box.TransformPoint(x,1.37f,z) - Vector3.forward*.32f;
                seam.SetPosition(i,p);
                edging.SetPosition(i,p);
            }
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
        public void HideCue() => seam.enabled = edging.enabled = false;
    }
}
