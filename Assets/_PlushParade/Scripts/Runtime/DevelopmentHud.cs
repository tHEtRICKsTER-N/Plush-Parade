using UnityEngine;
using UnityEngine.UI;

namespace PlushParade
{
    // Built at runtime so release players need neither assets nor prefab overrides.
    /// <summary>
    /// Adds an FPS counter and instant-WIN debug button to the HUD when running in development builds.
    /// </summary>
    internal sealed class DevelopmentHud : MonoBehaviour
    {
        /// <summary>True when Editor development builds or runtime debug builds are enabled.</summary>
        public static bool Available
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorUserBuildSettings.development;
#else
                return Debug.isDebugBuild;
#endif
            }
        }

        /// <summary>Interactive WIN shortcut button exposed to <see cref="HudView"/> hit testing.</summary>
        public CandyButton Win { get; private set; }

        /// <summary>Text label showing sampled frames per second.</summary>
        Text fps;

        /// <summary>Frame count accumulated since the last FPS display refresh.</summary>
        int frames;

        /// <summary>Unscaled timestamp when the current sampling window began.</summary>
        double since;

        /// <summary>Shifts existing header elements slightly and builds the runtime FPS pill and WIN button.</summary>
        public void Setup(HudView hud)
        {
            // Compress and shift the Level badge and meter so the extra dev widgets fit neatly in the top bar.
            var level = (RectTransform)hud.level.transform.parent;
            level.anchoredPosition = new Vector2(-397,0);
            level.localScale = Vector3.one*.8f;
            var track = (RectTransform)hud.meter.transform.parent;
            track.anchoredPosition = new Vector2(136,0);
            track.localScale = Vector3.one*.82f;

            // Keep the counter above modal shading, but the cheat under it.
            var counter = Rect(hud.safe,"Frame rate",190,68);
            counter.anchorMin = counter.anchorMax = new Vector2(.5f,1);
            counter.anchoredPosition = new Vector2(-162,-65);
            var pill = counter.gameObject.AddComponent<Image>();
            pill.sprite = hud.groove.sprite;
            pill.type = Image.Type.Sliced;
            pill.pixelsPerUnitMultiplier = 192f/68f;
            pill.raycastTarget = false;
            pill.color = new Color32(49,39,70,255);
            fps = Label(counter,hud.meter.font,"– FPS",38,Color.white);

            // Reuse the primary candy button artwork for the instant WIN button.
            var button = Rect(hud.bar,"Win level",184,112);
            button.anchoredPosition = new Vector2(-162,-39);
            var face = button.gameObject.AddComponent<Image>();
            face.sprite = hud.primary.frames[0];
            face.raycastTarget = false;
            var content = Rect(button,"Content",180,92);
            Win = new CandyButton { face=face, frames=hud.primary.frames, content=content };
            Label(content,hud.meter.font,"WIN",48,hud.meter.color);
            Win.Pose(0);
        }

        /// <summary>Creates a sized child RectTransform under <paramref name="parent"/>.</summary>
        static RectTransform Rect(Transform parent,string name,float width,float height)
        {
            var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.sizeDelta = new Vector2(width,height);
            return rect;
        }

        /// <summary>Creates a non-raycastable centered best-fit UI text label.</summary>
        static Text Label(RectTransform parent,Font font,string value,int size,Color color)
        {
            var text = Rect(parent,"Label",parent.sizeDelta.x-12,parent.sizeDelta.y).gameObject.AddComponent<Text>();
            text.raycastTarget = false;
            text.font = font;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 24;
            text.resizeTextMaxSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.text = value;
            return text;
        }

        /// <summary>Resets the FPS sampling window whenever the component becomes active.</summary>
        void OnEnable() => ResetSample();

        /// <summary>Resets sampling across background pauses so suspend time does not skew the FPS reading.</summary>
        void OnApplicationPause(bool paused) => ResetSample();

        /// <summary>Clears the frame counter and records the start time of a new half-second window.</summary>
        void ResetSample()
        {
            frames = 0;
            since = Time.realtimeSinceStartupAsDouble;
        }

        /// <summary>Accumulates rendered frames and updates the FPS label every 0.5 seconds of real time.</summary>
        void Update()
        {
            frames++;
            double elapsed = Time.realtimeSinceStartupAsDouble-since;
            if (elapsed<.5) return;
            fps.text = Mathf.RoundToInt((float)(frames/elapsed))+" FPS";
            ResetSample();
        }
    }
}
