using System;
using DG.Tweening;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlushParade
{
    /// <summary>
    /// Spawns and screen-fits decorative Maple Workshop scenery props around the active board
    /// without colliding with gameplay or altering the orthographic camera.
    /// </summary>
    [Serializable]
    public sealed class WorkshopRoom
    {
        /// <summary>Per-stage decorative prop assignment and placement tuning.</summary>
        [Serializable]
        public struct Dressing
        {
            /// <summary>Prop placed in the upper-left corner around the board.</summary>
            [Tooltip("Prop placed in the upper-left margin (or side margin on tablets).")]
            public GameObject upperLeft;

            /// <summary>Prop placed in the lower-left margin (hidden when bottom hints show).</summary>
            [Tooltip("Prop placed in the lower-left margin; hides when bottom notices appear.")]
            public GameObject lowerLeft;

            /// <summary>Secondary prop sharing the right side opposite the nutcracker guard.</summary>
            [Tooltip("Companion prop placed in the slot opposite the nutcracker guard.")]
            public GameObject companion;

            /// <summary>Uniform scale factor applied to this stage's decorative props.</summary>
            [Tooltip("Scale multiplier applied to decorative props on this stage.")]
            [Range(.4f,1.2f)] public float scale;

            /// <summary>Yaw rotation in degrees applied to the left-side props (mirrored on lower-left).</summary>
            [Tooltip("Horizontal rotation (degrees) applied to left-side props.")]
            [Range(-15,15)] public float yaw;

            /// <summary>When enabled, gives the upper-left prop a gentle periodic hop.</summary>
            [Tooltip("Enable a gentle repeating hop animation on the upper-left prop.")]
            public bool idleMotion;

            /// <summary>When enabled and vertical space allows, moves the nutcracker guard to the lower-right slot.</summary>
            [Tooltip("Place the nutcracker guard in the lower-right slot when tall enough.")]
            public bool guardBelow;
        }

        /// <summary>Shared workshop floor backdrop prefab.</summary>
        [Tooltip("Shared room floor prefab. Its instance belongs to the current route and is discarded with it.")]
        public GameObject floor;

        /// <summary>Interactive nutcracker guard prop prefab.</summary>
        [Tooltip("Decorative nutcracker guard prefab that salutes when tapped.")]
        public GameObject guard;

        /// <summary>Baked contact-shadow plane placed under every packing box.</summary>
        [Tooltip("Static contact shadow prefab placed under each packing box.")]
        public GameObject packingShade;

        /// <summary>Glint star prefab burst around the nutcracker guard during salutes.</summary>
        [Tooltip("Star glint prefab spawned around the nutcracker guard on salute.")]
        public GameObject glint;

        /// <summary>Active nutcracker guard animation and tap controller.</summary>
        GuardView sentry;

        /// <summary>Per-level decorative prop presets (element 0 = Level 1).</summary>
        [Tooltip("One set per level. Element 0 decorates Level 1.")]
        public Dressing[] stages = Array.Empty<Dressing>();

        /// <summary>Spawned room prop instances destroyed automatically with the board layout.</summary>
        Transform ground, upper, lower, soldier, companion;

        /// <summary>Active stage dressing preset.</summary>
        Dressing preset;

        /// <summary>Flags recording which props fit in the current viewport and whether the guard sits in the lower slot.</summary>
        bool lowerFits, guardFits, companionFits, guardInLowerSlot;

        /// <summary>World Y height of the workshop floor beneath the conveyor bench.</summary>
        const float FloorY = -.66f;

        /// <summary>Instantiates the floor, dock contact shadows, stage props, nutcracker guard, and optional idle hop tween.</summary>
        public void Build(BoardPresenter owner,int stage,Dressing? overrideDressing = null)
        {
            sentry = null;
            ground = upper = lower = soldier = companion = null;
            if (!floor) return;
            if (overrideDressing.HasValue)
            {
                preset = overrideDressing.Value;
            }
            else if (stages != null && stages.Length > 0)
            {
                int index = Mathf.Abs(Mathf.Max(1, stage) - 1) % stages.Length;
                preset = stages[index];
            }
            else
            {
                preset = new Dressing { scale = 1 };
            }

            // Local helper spawns a visual-only prop parented to the route with all colliders disabled.
            Transform Spawn(GameObject model)
            {
                if (!model) return null;
                var instance = Object.Instantiate(model,owner.Layout.transform,false);
                foreach (var hit in instance.GetComponentsInChildren<Collider>(true))
                    hit.enabled = false;
                return instance.transform;
            }
            ground = Spawn(floor);
            // Shadows stay on the bench even when a rejected box shakes.
            if (packingShade)
            {
                foreach (var dock in owner.Layout.docks)
                {
                    var shade = Spawn(packingShade);
                    shade.SetPositionAndRotation(dock.box.position,dock.box.rotation);
                }
            }
            upper = Spawn(preset.upperLeft);
            lower = Spawn(preset.lowerLeft);
            soldier = Spawn(guard);
            if (soldier) sentry = new GuardView(owner,soldier,glint);
            companion = Spawn(preset.companion);
            if (upper && preset.idleMotion)
            {
                // The board already pauses and kills tweens with this ID.
                DOTween.Sequence().SetId(owner).AppendInterval(7 + stage)
                    .Append(upper.DOLocalMoveY(FloorY+.055f,.48f).SetEase(Ease.InOutSine).SetLoops(2,LoopType.Yoyo))
                    .SetLoops(-1);
            }
        }

        /// <summary>Forwards a screen-space tap to the nutcracker guard, returning true if the salute handled it.</summary>
        public bool TrySalute(Vector2 point) => sentry != null && sentry.TrySalute(point);

        /// <summary>Clamps a target rectangle centered at <paramref name="center"/> inside <paramref name="slot"/>.</summary>
        public static Rect ClipTarget(Vector2 center,Vector2 size,Rect slot)
        {
            Vector2 lo = Vector2.Max(slot.min,center-size*.5f);
            Vector2 hi = Vector2.Min(slot.max,center+size*.5f);
            return new Rect(lo,Vector2.Max(Vector2.zero,hi-lo));
        }

        /// <summary>Shows or hides lower-slot scenery props so they never overlap bottom hints or trays.</summary>
        public void ShowLower(bool visible)
        {
            if (companion && !guardInLowerSlot && companion.gameObject.activeSelf != (visible && companionFits))
                companion.gameObject.SetActive(visible && companionFits);
            if (soldier && guardInLowerSlot && soldier.gameObject.activeSelf != (visible && guardFits))
            {
                if (!visible) sentry.Reset();
                soldier.gameObject.SetActive(visible && guardFits);
            }
            if (lower && lower.gameObject.activeSelf != (visible && lowerFits))
                lower.gameObject.SetActive(visible && lowerFits);
        }

        // Work in screen pixels so a new safe area never changes the puzzle camera.
        /// <summary>Scales the floor plane and places each prop into available screen margins around the fitted board.</summary>
        public void Fit(PortraitFrame frame, Camera camera, Vector2 size)
        {
            if (!ground) return;
            sentry?.Reset();
            var screen = frame.ScreenSize;
            float unit = 2*camera.orthographicSize / screen.y;
            float tilt = camera.transform.eulerAngles.x * Mathf.Deg2Rad;
            float depth = Mathf.Sin(tilt);
            float rise = Mathf.Cos(tilt);
            var center = frame.Board.center;

            // Local helper projects a screen pixel coordinate down onto the flat FloorY plane.
            Vector3 OnFloor(Vector2 p) => new((p.x-center.x)*unit,FloorY,
                ((p.y-center.y)*unit-FloorY*rise)/depth);
            ground.position = OnFloor(screen*.5f);
            ground.localScale = new Vector3(screen.x*unit+2,1,screen.y*unit/depth+2);

            // Compute top and bottom screen margin rectangles left around the fitted board.
            var safe = frame.Safe;
            float s = frame.Scale;
            float halfHeight = size.y*depth*.5f/unit;
            float top = center.y+halfHeight+5*s;
            float bottom = center.y-halfHeight+FloorY*rise/unit-8*s;
            float left = safe.xMin+24*s, right = safe.xMax-24*s;
            float ceiling = safe.yMax-247*s;
            float middle = safe.center.x;
            float gap = 75*s;
            Rect Slot(float x1,float y1,float x2,float y2) => Rect.MinMaxRect(x1,y1,x2,y2);
            var a = Slot(left,top,middle-gap,ceiling);
            var b = Slot(middle+gap,top,right,ceiling);
            var c = Slot(left,safe.yMin+195*s,middle-gap,bottom);
            // Taller routes on tablets leave useful strips beside the workbench.
            float edge = size.x*.5f/unit+14*s;
            var side = Slot(center.x+edge,center.y-175*s,right,center.y+175*s);
            if (side.width>125*s && b.height<195*s)
            {
                b = side;
                a = Slot(left,center.y-175*s,center.x-edge,center.y+175*s);
            }

            // Local helper uniformly scales and anchors a prop inside a margin slot, hiding it if too small.
            bool Place(Transform prop,Rect slot,float angle,float maxWidth,float maxHeight,bool alignRight)
            {
                if (!prop) return false;
                prop.rotation = Quaternion.Euler(0,angle,0);
                prop.localScale = Vector3.one;
                prop.position = Vector3.zero;
                // The contact plane is a child of the opaque mesh and may extend past its edge.
                var renderer = prop == soldier && sentry.Body
                    ? sentry.Body : prop.GetComponentInChildren<Renderer>(true);
                if (!renderer)
                {
                    prop.gameObject.SetActive(false);
                    return false;
                }
                prop.gameObject.SetActive(true);
                var bounds = renderer.bounds;
                float w = bounds.size.x, h = bounds.size.z*depth+bounds.size.y*rise;
                float scale = unit*Mathf.Min(Mathf.Min(slot.width,maxWidth*s*preset.scale)/w,
                    Mathf.Min(slot.height,maxHeight*s*preset.scale)/h);
                bool fits = scale*h >= 82*s*unit && scale*w >= 44*s*unit;
                prop.gameObject.SetActive(fits);
                if (!fits) return false;
                prop.localScale = Vector3.one*scale;
                float inset = (slot.width-w*scale/unit)*.15f;
                float x = alignRight ? slot.xMax-inset-w*scale/unit*.5f : slot.xMin+inset+w*scale/unit*.5f;
                var target = OnFloor(new Vector2(x,slot.center.y));
                target.x -= bounds.center.x*scale;
                target.z -= (bounds.center.z+bounds.center.y*rise/depth)*scale;
                prop.position = target;
                return true;
            }

            // Place all four decorative slots and update the guard's clipped tap hitbox.
            var d = Slot(middle+gap,safe.yMin+195*s,right,bottom);
            Place(upper,a,preset.yaw,420,305,false);
            guardInLowerSlot=preset.guardBelow && d.height>=112*s;
            var guardSlot = guardInLowerSlot ? d : b;
            guardFits = Place(soldier,guardSlot,-3,210,360,true);
            if (guardFits) sentry.Fit(guardSlot,camera,frame);
            companionFits = Place(companion,guardInLowerSlot ? b : d,7,420,280,true);
            lowerFits = Place(lower,c,-preset.yaw,390,275,false);
        }
    }
}
