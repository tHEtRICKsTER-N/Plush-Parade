using DG.Tweening;
using UnityEngine;

namespace PlushParade
{
    // The imported shoulder pivots independently of the baked contact shadow.
    /// <summary>
    /// Controls the decorative nutcracker guard's screen-space tap hitbox and salute animation.
    /// </summary>
    internal sealed class GuardView
    {
        /// <summary>Owning board presenter used for tween ID scoping and audio playback.</summary>
        readonly BoardPresenter owner;

        /// <summary>Root prop, body mesh, and pivoting salute arm transforms.</summary>
        readonly Transform root, body, arm;

        /// <summary>Pooled decorative glint star transforms spawned around the guard during a salute.</summary>
        readonly Transform[] stars = new Transform[3];

        /// <summary>Resting local rotation of the salute arm.</summary>
        readonly Quaternion rest;

        /// <summary>Resting local position of the guard body.</summary>
        readonly Vector3 origin;

        /// <summary>Currently running salute DOTween sequence, or null when idle.</summary>
        Sequence salute;

        /// <summary>Clipped screen-space rectangle where taps trigger the salute.</summary>
        Rect area;

        /// <summary>Renderer for the solid guard body (excludes the wider contact-shadow plane).</summary>
        public Renderer Body { get; }

        /// <summary>Finds the guard rig bones and pre-instantiates three reusable glint stars.</summary>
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
            // Pre-instantiate hidden glint stars so salutes allocate nothing at tap time.
            if (!glint) return;
            for (int i=0;i<stars.Length;i++)
            {
                stars[i] = Object.Instantiate(glint,root,false).transform;
                stars[i].gameObject.SetActive(false);
            }
        }

        /// <summary>Cancels any active salute tween, restores resting transforms, and hides all glint stars.</summary>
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

        /// <summary>Projects the guard body bounds into screen pixels and clips the tap target to <paramref name="slot"/>.</summary>
        public void Fit(Rect slot, Camera camera, PortraitFrame frame)
        {
            if (!Body) return;
            var bounds = Body.bounds;
            Vector2 center = Vector2.Scale(camera.WorldToViewportPoint(bounds.center),frame.ScreenSize);
            float scale = frame.Scale;
            float pixels = frame.ScreenSize.y/(2*camera.orthographicSize);
            var up = camera.transform.up;
            // Project 3D depth and height onto the camera's vertical axis for an accurate screen height.
            float h = pixels*(bounds.size.z*up.z+bounds.size.y*up.y);
            var target = new Vector2(Mathf.Max(120*scale,pixels*bounds.size.x+24*scale),h);
            area = WorkshopRoom.ClipTarget(center,target,slot);
        }

        /// <summary>
        /// Plays the hop, arm salute, wooden clack sound, and glint burst if <paramref name="point"/> hits the guard's tap rect.
        /// Returns true when the tap was consumed (including while a salute is already playing).
        /// </summary>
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

            // Stagger three glint stars popping out around the raised shoulder and hat.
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
            // Hide stars and clear handle once the sequence finishes.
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

