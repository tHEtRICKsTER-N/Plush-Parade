using UnityEngine;
using UnityEngine.UI;

namespace PlushParade
{
    // Partial file: front-end loading screen, menu artwork, ambient motion, curtains, and fades.
    public sealed partial class GameBootstrap
    {
        /// <summary>Top-level overlay canvas hosting loading art, main menu, modals, and curtains.</summary>
        Canvas overlay;

        /// <summary>Key layout containers for the front-end UI layers.</summary>
        RectTransform front,backdrop,loading,menu,progressFill,cover;

        /// <summary>Layered artwork textures and curtain/fade transition images.</summary>
        RawImage background,brand,mascot,leftDrape,rightDrape,fadeSheet;

        /// <summary>Menu action labels (Play/Replay, Settings, Quit).</summary>
        Text prompt,settingsKey,quitKey;

        /// <summary>Floating golden star motes drifting across the menu backdrop.</summary>
        readonly RectTransform[] motes=new RectTransform[14];

        /// <summary>Cached screen size and safe area used to detect resize/orientation changes.</summary>
        Vector2 lastFrontSize;
        Rect lastSafe;

        /// <summary>Overlay dimensions in canvas units after applying safe-area scaleFactor.</summary>
        float layoutWidth,layoutHeight;

        /// <summary>Shared front-end palette colors.</summary>
        static readonly Color Plum=new Color32(64,34,74,255);
        static readonly Color Ivory=new Color32(255,248,230,255);
        static readonly Color Lagoon=new Color32(12,123,134,255);
        static readonly Color Berry=new Color32(190,49,100,255);

        /// <summary>Creates a hidden non-raycastable RawImage placeholder under <paramref name="parent"/>.</summary>
        RawImage Picture(RectTransform parent,string title)
        {
            var pic=new GameObject(title,typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            pic.rectTransform.SetParent(parent,false);
            pic.raycastTarget=false;
            pic.enabled=false;
            return pic;
        }

        /// <summary>Builds a styled pill button/label chip tinted with <paramref name="bg"/> and contrasting text.</summary>
        Text Badge(RectTransform parent,string title,float x,float y,float w,float h,int size,Color bg)
        {
            var label=Chip(parent,title,x,y,w,h,size,false);
            Tint(label,bg);
            if(h>200) Face(label).GetComponent<Image>().pixelsPerUnitMultiplier=1.2f;
            label.color=bg==Ivory ? Plum : Color.white;
            return label;
        }

        /// <summary>Constructs the startup loading progress bar and caption.</summary>
        void MakeLoading()
        {
            loading=Layer(backdrop,"Loading");
            var track=Face(Badge(loading,"Loading",0,0,790,94,32,Plum));
            track.GetComponentInChildren<Text>().text="";
            var inset=Layer(track,"Track");
            inset.sizeDelta=new Vector2(-24,-24);
            progressFill=Layer(inset,"Progress");
            progressFill.anchorMax=Vector2.up;
            var fill=progressFill.gameObject.AddComponent<Image>();
            fill.sprite=hud.groove.sprite;
            fill.type=Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier=3;
            fill.color=new Color32(89,233,203,255);
            Badge(loading,"Getting ready...",0,112,476,86,41,Ivory);
            ResizeFront();
        }

        /// <summary>Creates floating backdrop motes and the main menu action chips (initially hidden).</summary>
        void MakeMenu()
        {
            for(int i=0;i<motes.Length;i++)
            {
                var star=Badge(backdrop,"",0,0,15+i%4*4,15+i%4*4,24,Ivory);
                motes[i]=Face(star);
                Tint(star,new Color(1,.96f,.62f,.72f));
            }
            menu=Layer(backdrop,"Menu");
            prompt=Badge(menu,"Tap to Play",0,0,630,154,74,Berry);
            settingsKey=Badge(menu,"Settings",0,0,264,108,49,Ivory);
            quitKey=Badge(menu,"Quit",0,0,183,108,49,Ivory);
            menu.gameObject.SetActive(false);
            ResizeFront();
        }

        /// <summary>Rescales and repositions front-end art, menu controls, and modals to fit the active safe area.</summary>
        void ResizeFront()
        {
            lastFrontSize=new Vector2(Screen.width,Screen.height);
            lastSafe=FrontSafeArea;
            var safe=lastSafe.width>0 && lastSafe.height>0 ? lastSafe : new Rect(Vector2.zero,lastFrontSize);
            overlay.scaleFactor=Mathf.Max(.01f,Mathf.Min(safe.width/1080f,safe.height/1700f));
            var scale=overlay.scaleFactor;
            layoutWidth=lastFrontSize.x/scale;
            layoutHeight=lastFrontSize.y/scale;
            var center=(safe.center-lastFrontSize*.5f)/scale;
            float height=safe.height/scale;

            // Cover the entire screen with the workshop illustration using a small bleed margin for parallax sway.
            float ratio=background.texture ? (float)background.texture.width/background.texture.height : .53f;
            float full=Mathf.Max(layoutWidth/ratio,layoutHeight)*1.06f;
            background.rectTransform.sizeDelta=new Vector2(full*ratio,full);
            float width=Mathf.Min(945,height*.47f);
            brand.rectTransform.sizeDelta=new Vector2(width,width/1.5f);
            brand.rectTransform.anchoredPosition=center+Vector2.up*(height*.255f);
            mascot.rectTransform.sizeDelta=Vector2.one*Mathf.Min(630,height*.32f);
            mascot.rectTransform.anchoredPosition=center-Vector2.up*(height*.088f);
            if(loading) loading.anchoredPosition=center-Vector2.up*(height*.377f);
            if(menu)
            {
                menu.anchoredPosition=center;
                Face(prompt).anchoredPosition=Vector2.down*(height*.365f);
                Face(settingsKey).anchoredPosition=new Vector2(-378,height*.5f-87);
                Face(quitKey).anchoredPosition=new Vector2(419,height*.5f-87);
            }
            if(cardRoot) cardRoot.anchoredPosition=center;
        }

        // Device Simulator may report a different size from the actual overlay
        // while a Game view is hidden. Keep hit testing in canvas pixels.
        /// <summary>Returns Device Simulator safe area when its resolution matches the real overlay, otherwise Screen.safeArea.</summary>
        static Rect FrontSafeArea =>
            UnityEngine.Device.Screen.width==Screen.width && UnityEngine.Device.Screen.height==Screen.height
                ? UnityEngine.Device.Screen.safeArea : Screen.safeArea;

        /// <summary>Drives gentle sway, mascot hops, button breathing, and rising golden motes on the menu screen.</summary>
        void AnimateArt()
        {
            float time=Time.unscaledTime;
            float drift=Mathf.Sin(time*.63f);
            background.rectTransform.anchoredPosition=new Vector2(-19*drift,9*Mathf.Cos(time*.8f));
            brand.rectTransform.localRotation=Quaternion.Euler(0,0,1.7f*drift);
            mascot.rectTransform.localRotation=Quaternion.Euler(0,0,-3*drift);
            float hop=Mathf.Max(0,Mathf.Sin(time*2)-.78f);
            mascot.rectTransform.localScale=Vector3.one*(1+.12f*hop);
            if(!prompt) return;
            Face(prompt).localScale=Vector3.one*(1+.035f*Mathf.Sin(time*3));
            for(int i=0;i<motes.Length;i++)
            {
                float y=Mathf.Repeat(i*.317f+time*(.045f+.009f*(i%4)),1);
                motes[i].anchoredPosition=new Vector2((i%2==0 ? -1 : 1)*(300+190*Mathf.Sin(i*33+time*.38f)),(y-.5f)*layoutHeight);
                motes[i].localScale=Vector3.one*Mathf.Sin(y*Mathf.PI);
            }
        }

        /// <summary>Creates the full-screen fade sheet and mirrored left/right curtain panels for transitions.</summary>
        void MakeTransition(Texture2D cloth)
        {
            cover=Layer(front,"Transition");
            fadeSheet=Picture(cover,"Plum fade");
            leftDrape=Picture(cover,"Left");
            rightDrape=Picture(cover,"Right");
            foreach(var pic in new[]{leftDrape,rightDrape,fadeSheet})
            {
                var rect=pic.rectTransform;
                rect.anchorMin=Vector2.zero;
                rect.anchorMax=Vector2.one;
                rect.sizeDelta=Vector2.zero;
                if(pic!=fadeSheet) pic.texture=cloth;
            }
            // Mirror the right drape horizontally so both curtains meet cleanly down the center.
            rightDrape.uvRect=new Rect(1,0,-1,1);
            cover.gameObject.SetActive(false);
        }

        /// <summary>Positions the mirrored curtains or adjusts the plum fade opacity for progress <paramref name="amount"/> (0..1).</summary>
        void Cover(bool curtains,float amount)
        {
            fadeSheet.enabled=!curtains;
            fadeSheet.color=new Color(Plum.r,Plum.g,Plum.b,amount);
            leftDrape.enabled=rightDrape.enabled=curtains;
            if(!curtains) return;
            float end=.501f*amount;
            leftDrape.rectTransform.anchorMin=new Vector2(end-.51f,0);
            leftDrape.rectTransform.anchorMax=new Vector2(end,1);
            rightDrape.rectTransform.anchorMin=new Vector2(1-end,0);
            rightDrape.rectTransform.anchorMax=new Vector2(1.51f-end,1);
        }
    }
}
