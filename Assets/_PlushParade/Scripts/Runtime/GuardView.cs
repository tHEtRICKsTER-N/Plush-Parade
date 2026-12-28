using DG.Tweening;
using UnityEngine;

namespace PlushParade
{
    // The imported shoulder pivots independently of the baked contact shadow.
    internal sealed class GuardView
    {
        readonly BoardPresenter owner;
        readonly Transform root, body, arm;
        readonly Transform[] stars = new Transform[3];
        readonly Quaternion rest;
        readonly Vector3 origin;
        Sequence salute;
        Rect area;
        public Renderer Body { get; }

        public GuardView(BoardPresenter owner, Transform root, GameObject glint)
        {
            this.owner = owner;
            this.root = root;
            body = root.Find("GuardRig/GuardBody");
            if (!body) return;
            Body = body.GetComponent<Renderer>();
            arm = body.Find("SaluteArm");
            if (!arm) return;
            origin = body.localPosition;
            rest = arm.localRotation;
            if (!glint) return;
            for (int i=0;i<stars.Length;i++)
            {
                stars[i] = Object.Instantiate(glint,root,false).transform;
                stars[i].gameObject.SetActive(false);
            }
        }

        public void Reset()
        {
            salute?.Kill();
            salute = null;
            if (!arm) return;
            body.localPosition = origin;
            arm.localRotation = rest;
            foreach (var star in stars)
                if (star) star.gameObject.SetActive(false);
        }

        public void Fit(Rect slot, Camera camera, PortraitFrame frame)
        {
            if (!Body) return;
            var bounds = Body.bounds;
            Vector2 center = Vector2.Scale(camera.WorldToViewportPoint(bounds.center),frame.ScreenSize);
            float scale = frame.Scale;
            float pixels = frame.ScreenSize.y/(2*camera.orthographicSize);
            var up = camera.transform.up;
            float h = pixels*(bounds.size.z*up.z+bounds.size.y*up.y);
            var target = new Vector2(Mathf.Max(120*scale,pixels*bounds.size.x+24*scale),h);
            area = WorkshopRoom.ClipTarget(center,target,slot);
        }

        public bool TrySalute(Vector2 point)
        {
            if (!arm || !root.gameObject.activeInHierarchy || !area.Contains(point)) return false;
            if (salute != null && salute.IsActive()) return true;

            // Work in the FBX parent's coordinates, including its import scale.
            Vector3 lift = body.parent.InverseTransformVector(root.TransformVector(new Vector3(0,.14f,.21f)));
            var raised = rest * Quaternion.Euler(-34,-163,0);
            salute = DOTween.Sequence().SetId(owner);
            salute.Append(arm.DOLocalRotateQuaternion(raised,.19f).SetEase(Ease.OutQuad))
                .Join(body.DOLocalMove(origin+lift,.13f).SetEase(Ease.OutQuad))
                .Insert(.13f,body.DOLocalMove(origin,.17f).SetEase(Ease.InQuad))
                .InsertCallback(.16f,owner.Effects.GuardClack)
                .Insert(.49f,arm.DOLocalRotateQuaternion(rest,.24f).SetEase(Ease.InOutSine));

            for (int i=0;i<stars.Length;i++)
            {
                var star = stars[i];
                if (!star) continue;
                float side = i==1 ? 1 : -1;
                float y = i==2 ? 1.45f : 2.75f;
                var start = new Vector3(side*.82f,y,.46f);
                var end = start + new Vector3(side*(i==2 ? .62f : .96f),.38f,.44f);
                float delay = .11f+i*.045f;
                star.localPosition = start;
                star.localRotation = Quaternion.Euler(64,0,0);
                star.localScale = Vector3.zero;
                star.gameObject.SetActive(true);
                salute.Insert(delay,star.DOLocalMove(end,.4f).SetEase(Ease.OutSine))
                    .Insert(delay,star.DOScale(i==2 ? .44f : .66f,.11f).SetEase(Ease.OutBack))
                    .Insert(delay+.11f,star.DOScale(0,.29f).SetEase(Ease.InQuad));
            }
            salute.OnComplete(() =>
            {
                foreach (var star in stars)
                    if (star) star.gameObject.SetActive(false);
                salute = null;
            });
            return true;
        }
    }
}

