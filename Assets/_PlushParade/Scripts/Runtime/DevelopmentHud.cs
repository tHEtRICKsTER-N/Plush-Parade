using UnityEngine;
using UnityEngine.UI;

namespace PlushParade
{
    // Built at runtime so release players need neither assets nor prefab overrides.
    internal sealed class DevelopmentHud : MonoBehaviour
    {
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

        public CandyButton Win { get; private set; }
        Text fps;
        int frames;
        double since;

        public void Setup(HudView hud)
        {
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

        static RectTransform Rect(Transform parent,string name,float width,float height)
        {
            var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.sizeDelta = new Vector2(width,height);
            return rect;
        }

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

        void OnEnable() => ResetSample();
        void OnApplicationPause(bool paused) => ResetSample();

        void ResetSample()
        {
            frames = 0;
            since = Time.realtimeSinceStartupAsDouble;
        }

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
