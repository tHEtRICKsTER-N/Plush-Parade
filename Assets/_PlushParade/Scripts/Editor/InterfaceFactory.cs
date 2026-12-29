using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PlushParade.Editor
{
    /// <summary>
    /// Editor factory creating the HUD prefab, procedural 9-sliced pill sprites, thread material,
    /// modal portraits, meter stripes, and confetti templates.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class InterfaceFactory
    {
        /// <summary>Project folder holding generated UI sprites, fonts, and thread material.</summary>
        const string Folder = Workshop.Root + "UI/";

        /// <summary>Cached Fredoka heading font and Nunito body font while building the HUD prefab.</summary>
        static Font heading, body;

        /// <summary>Cached 9-sliced patch and rounded pill sprites.</summary>
        static Sprite patch, round;

        /// <summary>Loads or creates the shared Sprites/Default material used by stitch thread LineRenderers.</summary>
        public static Material Thread()
        {
            const string path = Folder+"Thread.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        /// <summary>
        /// Loads (and procedurally generates when missing) an uncompressed sprite asset from <see cref="Folder"/>,
        /// configuring 9-slice borders for rounded UI panels and capsules.
        /// </summary>
        static Sprite SpriteFor(string name,bool stitch = false)
        {
            var path = Folder+name+".png";
            bool make = name == "Capsule" || name == "Round" || name == "Patch" || name == "Return";
            if (make && !File.Exists(path))
            {
                // Paint signed-distance rounded rectangle, circle, optional stitched border, or return arrow icon.
                var tex = new Texture2D(192,192,TextureFormat.RGBA32,false);
                for (int y=0;y<192;y++)
                for (int x=0;x<192;x++)
                {
                    var p = new Vector2(x-95.5f,y-95.5f);
                    float d = 70-new Vector2(Mathf.Max(0,Mathf.Abs(p.x)-25),
                        Mathf.Max(0,Mathf.Abs(p.y)-25)).magnitude;
                    float dash = Mathf.Repeat(Mathf.Abs(p.x)+Mathf.Abs(p.y),20);
                    float value = stitch && d>12 && d<17 && dash<12 ? .76f : 1;
                    float alpha = Mathf.Clamp01(d);
                    if (name == "Capsule") alpha = Mathf.Clamp01(96-p.magnitude);
                    if (name == "Return")
                    {
                        bool arc = Mathf.Abs(p.magnitude-60)<12 && (p.x>0 || p.y<0 || p.y>45);
                        bool arrow = p.x>=-57 && p.x<0 && Mathf.Abs(p.y-56)<(p.x+57)*.68f;
                        alpha = arc || arrow ? 1 : 0;
                    }
                    tex.SetPixel(x,y,new Color(value,value,value,alpha));
                }
                File.WriteAllBytes(path,tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = make && name != "Return" ? Vector4.one*90 : Vector4.zero;
            if (name == "Capsule") importer.spriteBorder = Vector4.one*95;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Creates an anchored child RectTransform centered horizontally at top or middle.</summary>
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h,bool top=false)
        {
            var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f,top ? 1 : .5f);
            rect.sizeDelta = new Vector2(w,h);
            rect.anchoredPosition = new Vector2(x,y);
            return rect;
        }

        /// <summary>Stretches a RectTransform to fill its parent completely.</summary>
        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>Parses a hex RGB/RGBA string (without leading #) into a Unity Color.</summary>
        static Color ColorOf(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out var color);
            return color;
        }

        /// <summary>Adds a tinted Image component using Sliced mode automatically when the sprite has 9-slice borders.</summary>
        static Image Panel(RectTransform rect,string color,Sprite sprite=null)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = ColorOf(color);
            return image;
        }

        /// <summary>Creates a centered best-fit UI Text element using the heading or body font.</summary>
        static Text Label(Transform parent,int size,float w,float h,float y=0,bool small=false)
        {
            var label = Rect(parent,"Label",0,y,w,h).gameObject.AddComponent<Text>();
            label.font = small ? body : heading;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = ColorOf("3E2347");
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = size*3/4;
            label.resizeTextMaxSize = size;
            return label;
        }

        /// <summary>Builds a three-frame <see cref="CandyButton"/> using Rest, Pressed, and Rebound sprites.</summary>
        static CandyButton Button(Transform parent,string name,float x,float y,int width)
        {
            var frames = new[] {SpriteFor(name+"_Rest"),SpriteFor(name+"_Pressed"),SpriteFor(name+"_Rebound")};
            var rect = Rect(parent,name,x,y,width,168);
            var face = Panel(rect,"FFFFFF",frames[0]);
            var content = Rect(rect,"Content",0,9,width,130);
            return new CandyButton { face=face, frames=frames, content=content };
        }

        /// <summary>Adds modal result portraits, confetti templates, and full-belt diagonal stripes if absent.</summary>
        public static void Decorate(HudView hud)
        {
            if (hud.portrait) return;
            hud.portraits = new[] { SpriteFor("Packed"), SpriteFor("NoRoom"), SpriteFor("Parade") };
            hud.portrait = Panel(Rect(hud.card,"Plush friends",0,438,708,326),"FFFFFF",hud.portraits[0]);
            hud.portrait.transform.SetSiblingIndex(0);

            // Seed 28 confetti template RectTransforms (Feedback expands this pool to 72 at runtime).
            hud.confetti = new RectTransform[28];
            string[] colors = { "FFC451","EF7181","5ED9B8","C9B6E4","FFF8F0" };
            for (int i=0;i<hud.confetti.Length;i++)
            {
                var bit = Rect(hud.safe,"Confetti",0,0,18,36);
                Panel(bit,colors[i%colors.Length]);
                bit.SetSiblingIndex(hud.card.GetSiblingIndex());
                hud.confetti[i] = bit;
                bit.gameObject.SetActive(false);
            }

            // Build masked diagonal stripe pattern shown on the meter when full.
            var mask = Rect(hud.fill.transform,"Full stripes",0,0,354,24);
            mask.gameObject.AddComponent<RectMask2D>();
            hud.stripes = mask.gameObject;
            for (int i=-6;i<=6;i++)
            {
                var stripe = Rect(mask,"Stripe",30*i,0,12,45);
                Panel(stripe,"FFFFFF70");
                stripe.localRotation = Quaternion.Euler(0,0,-30);
            }
            hud.stripes.SetActive(false);
            hud.card.anchoredPosition = Vector2.down*95;
            hud.fill.fillAmount = 0;
            hud.fill.type = Image.Type.Filled;
        }

        /// <summary>Upgrades the meter groove, fill, warning tab, and notch header backing to sliced capsule art.</summary>
        public static void ConfigurePortrait(HudView hud)
        {
            if (hud.header) return;
            var capsule = SpriteFor("Capsule");
            hud.groove = hud.fill.transform.parent.Find("Groove").GetComponent<Image>();
            hud.groove.sprite = hud.fill.sprite = capsule;
            var tab = hud.warning.transform.parent.GetComponent<Image>();
            tab.sprite = capsule;
            tab.type = Image.Type.Sliced;
            tab.pixelsPerUnitMultiplier = capsule.rect.height / tab.rectTransform.rect.height;
            hud.groove.type = hud.fill.type = Image.Type.Sliced;
            hud.groove.pixelsPerUnitMultiplier = capsule.rect.height / hud.groove.rectTransform.rect.height;
            hud.fill.pixelsPerUnitMultiplier = capsule.rect.height / 28;
            var track = hud.fill.rectTransform;
            track.pivot = new Vector2(0,.5f);
            track.anchoredPosition = new Vector2(-183,-41);
            hud.fill.enabled = false;
            hud.fill.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            // Add the lavender backing band extending behind top status bars/cutouts.
            hud.header = Rect(hud.transform,"Header lining",0,0,0,242);
            hud.header.SetAsFirstSibling();
            hud.header.anchorMin = Vector2.up;
            hud.header.anchorMax = Vector2.one;
            hud.header.pivot = new Vector2(.5f,1);
            Panel(hud.header,"E4DCF6");
            var hem = Rect(hud.header,"Hem",0,0,0,7);
            hem.anchorMin = Vector2.zero;
            hem.anchorMax = Vector2.right;
            hem.pivot = new Vector2(.5f,0);
            Panel(hem,"C2B1DE");
        }

        /// <summary>Instantiates the saved Hud prefab if it exists, otherwise constructs and saves a complete new Hud prefab.</summary>
        public static HudView Create()
        {
            const string path = Workshop.Root+"Prefabs/Hud.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab) return ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponent<HudView>();
            heading = AssetDatabase.LoadAssetAtPath<Font>(Folder+"Fredoka.ttf");
            body = AssetDatabase.LoadAssetAtPath<Font>(Folder+"Nunito.ttf");
            round = SpriteFor("Round");
            patch = SpriteFor("Patch",true);

            // Build root overlay canvas with 1080 x 1920 reference scaler (disabled at runtime by HudView.Fit).
            var canvas = new GameObject("Hud",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = canvas.gameObject.AddComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1080,1920);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var hud = canvas.gameObject.AddComponent<HudView>();
            hud.safe = Rect(canvas.transform,"Safe",0,0,0,0);
            Stretch(hud.safe);

            // Assemble top bar: Stage badge, conveyor occupancy meter + warning tab, and Pause/Restart button.
            hud.bar = Rect(hud.safe,"In play",0,-126,1008,168,true);
            var level = Rect(hud.bar,"Level",-363,0,280,168);
            Panel(level,"F4A3B8",patch);
            hud.level = Label(level,56,246,116);
            var track = Rect(hud.bar,"Conveyor",30,0,458,168);
            Panel(track,"FFF8F0",round);
            hud.meter = Label(track,64,410,90,26);
            Panel(Rect(track,"Groove",0,-41,378,39),"354660",round);
            hud.fill = Panel(Rect(track,"Occupancy",0,-41,366,28),"5ED9B8",round);
            hud.fill.type = Image.Type.Filled;
            hud.fill.fillMethod = Image.FillMethod.Horizontal;
            hud.fill.fillAmount = 0;
            var tab = Rect(track,"Warning",0,-122,385,84);
            Panel(tab,"FFF8F0",round);
            hud.warning = Label(tab,45,362,72);
            hud.restart = Button(hud.bar,"HUD",428,0,150);
            Panel(Rect(hud.restart.content,"Return",0,0,95,95),"3E2347",SpriteFor("Return"));

            // Assemble bottom guidance strip, floating stitch badge, dim scrim, and modal dialog card.
            var strip = Rect(hud.safe,"Guide",0,140,956,190);
            strip.anchorMin = strip.anchorMax = new Vector2(.5f,0);
            Panel(strip,"FFF8F0",patch);
            hud.hint = Label(strip,49,875,162,0,true);
            hud.badge = Rect(hud.safe,"Stitch",0,0,118,104);
            Panel(hud.badge,"FFC451",round);
            hud.cost = Label(hud.badge,53,112,90);
            hud.shade = Panel(Rect(hud.safe,"Scrim",0,0,10000,10000),"23153778");
            hud.card = Rect(hud.safe,"Dialog",0,0,948,680);
            Panel(hud.card,"FFF8F0",patch);
            hud.banner = Panel(Rect(hud.card,"Ribbon",0,215,990,200),"F4A3B8",patch);
            hud.title = Label(hud.banner.transform,84,912,160);
            hud.message = Label(hud.card,52,811,207,0,true);
            hud.primary = Button(hud.card,"KeepPlaying",180,-207,456);
            hud.primaryLabel = Label(hud.primary.content,54,412,112);
            hud.secondary = Button(hud.card,"Restart",-246,-207,324);
            hud.secondaryLabel = Label(hud.secondary.content,54,286,112);
            hud.shade.gameObject.SetActive(false);
            hud.card.gameObject.SetActive(false);
            hud.badge.gameObject.SetActive(false);
            Decorate(hud);
            ConfigurePortrait(hud);
            PrefabUtility.SaveAsPrefabAssetAndConnect(canvas.gameObject,path,InteractionMode.AutomatedAction);
            return hud;
        }
    }
}
