using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PlushParade
{
    public sealed partial class GameBootstrap
    {
        readonly string[] categories={"Music","Sound Effects","Voice"};
        readonly float[] levels=new float[3];
        readonly Text[] readings=new Text[3];
        readonly RectTransform[] tracks=new RectTransform[3], knobs=new RectTransform[3];
        readonly List<(RectTransform rect,Action action)> actions=new();
        RectTransform modal,cardRoot;
        CanvasGroup popupAlpha;
        float popupStart;
        int pressed=-1,dragging=-1;

        string VolumeKey(int i) => "Parade.Volume."+categories[i];

        // Migrate the old master switch once, preserving muted installations.
        void RestoreMix()
        {
            float legacy=PlayerPrefs.GetInt("Parade.Sound",1)==0 ? 0 : 1;
            for(int i=0;i<levels.Length;i++)
            {
                levels[i]=Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey(i),legacy));
                PlayerPrefs.SetFloat(VolumeKey(i),levels[i]);
            }
            feedback.SetMix(levels[0],levels[1],levels[2]);
        }

        void ReleaseFrontInput()
        {
            pressed=dragging=-1;
            PlayerPrefs.Save();
        }

        void HidePopup()
        {
            ReleaseFrontInput();
            actions.Clear();
            if(!modal) return;
            modal.gameObject.SetActive(false);
            Destroy(modal.gameObject);
            modal=cardRoot=null;
        }

        Text Choice(string text,float y,Action action,Color color,float x=0,float width=680)
        {
            var label=Badge(cardRoot,text,x,y,width,128,54,color);
            actions.Add((Face(label),action));
            return label;
        }

        void Popup(Page next)
        {
            if(next==Page.Settings && page!=Page.Settings) settingsParent=page;
            HidePopup();
            page=next;
            modal=Layer(front,next.ToString());
            cover.SetAsLastSibling();
            popupAlpha=modal.gameObject.AddComponent<CanvasGroup>();
            modal.gameObject.AddComponent<Image>().color=new Color(.13f,.055f,.19f,.68f);
            cardRoot=Layer(modal,"Panel");
            ResizeFront();
            float height=next==Page.Settings ? 1380 : next==Page.Pause ? 960 : 710;
            Badge(cardRoot,"",0,-15,950,height,24,Plum);
            Badge(cardRoot,"",0,0,950,height,24,Ivory);
            var title=next==Page.Settings ? "Settings" : next==Page.Pause ? "Paused" :
                next==Page.Quit ? "Quit the game?" : "Restart level?";
            Badge(cardRoot,title,0,height*.5f-113,780,145,77,Ivory);
            switch(next)
            {
                case Page.Pause:
                    Choice("Resume",142,ResumeBoard,Lagoon);
                    Choice("Restart",-19,()=>Popup(Page.Restart),Plum);
                    Choice("Settings",-180,()=>Popup(Page.Settings),Plum);
                    Choice("Main Menu",-341,GoHome,Berry);
                    break;
                case Page.Settings:
                    BuildSettingsPanel();
                    break;
                case Page.Quit:
                    Choice("Keep Playing",12,BackFromPopup,Lagoon);
                    Choice("Quit",-157,()=>{ PlayerPrefs.Save(); Application.Quit(); },Berry);
                    break;
                case Page.Restart:
                    Badge(cardRoot,"Your moves will be lost.",0,103,814,76,42,Ivory);
                    Choice("Cancel",-52,BackFromPopup,Lagoon);
                    Choice("Restart",-207,()=>ChangeScreen(()=>Load(Number),false,true),Berry);
                    break;
            }
            popupStart=Time.unscaledTime;
            AnimatePopup();
        }

        void AnimatePopup()
        {
            if(!modal) return;
            float t=Mathf.Clamp01((Time.unscaledTime-popupStart)/.17f);
            popupAlpha.alpha=t;
            cardRoot.localScale=Vector3.one*Mathf.SmoothStep(.88f,1,t);
        }

        void BackFromPopup()
        {
            if(page==Page.Restart || (page==Page.Settings && settingsParent==Page.Pause))
                Popup(Page.Pause);
            else
            {
                HidePopup();
                page=Page.Menu;
            }
        }

        void BuildSettingsPanel()
        {
            for(int i=0;i<3;i++)
            {
                float y=441-169*i;
                Badge(cardRoot,categories[i],-191,y,397,65,46,Ivory).alignment=TextAnchor.MiddleLeft;
                readings[i]=Badge(cardRoot,"",299,y,170,65,45,Ivory);
                var track=Face(Badge(cardRoot,"",0,y-68,730,33,26,Plum));
                tracks[i]=track;
                knobs[i]=Face(Badge(track,"",0,0,75,75,30,Berry));
                ShowVolume(i);
            }
            Choice(Feedback.VibrationOn ? "Vibration   On" : "Vibration   Off",-127,()=>{
                PlayerPrefs.SetInt("Parade.Vibration",Feedback.VibrationOn?0:1);
                feedback.Impact();
                Popup(Page.Settings);
            },Feedback.VibrationOn ? Lagoon : Plum,0,774);
            int hz=FrameRatePolicy.Refresh;
            int selected=FrameRatePolicy.Resolve(hz,PlayerPrefs.GetInt("Parade.FPS",60));
            Badge(cardRoot,"Frame rate   "+selected+" FPS",0,-273,790,78,46,Ivory);
            var options=Array.FindAll(FrameRatePolicy.Targets,f=>FrameRatePolicy.Supports(hz,f));
            if(options.Length==0)
                Badge(cardRoot,"Display fallback",0,-389,730,92,40,Plum);
            for(int i=0;i<options.Length;i++)
            {
                int fps=options[i];
                Choice(fps.ToString(),-389,()=>{
                    PlayerPrefs.SetInt("Parade.FPS",fps);
                    FrameRatePolicy.Apply();
                    Popup(Page.Settings);
                },selected==fps ? Lagoon : Plum,(i-(options.Length-1)*.5f)*197,176);
            }
            Choice("Done",-562,BackFromPopup,Berry);
        }

        void ShowVolume(int i)
        {
            knobs[i].anchoredPosition=new Vector2((levels[i]-.5f)*tracks[i].rect.width,0);
            readings[i].text=Mathf.RoundToInt(levels[i]*100)+"%";
        }

        int FrontHit(Vector2 point)
        {
            bool Hit(RectTransform rect)=>RectTransformUtility.RectangleContainsScreenPoint(rect,point);
            if(page==Page.Menu)
            {
                if(Hit(Face(settingsKey))) return 0;
                if(Hit(Face(quitKey))) return 1;
                return 2;
            }
            for(int i=0;i<actions.Count;i++) if(Hit(actions[i].rect)) return i;
            return -1;
        }

        void HandleFrontPointer(Pointer pointer)
        {
            if(pointer==null) return;
            Vector2 point=pointer.position.ReadValue();
            if(pointer is Touchscreen ts && ts.primaryTouch.phase.ReadValue()==UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                ReleaseFrontInput();
                return;
            }
            if(pointer.press.wasPressedThisFrame)
            {
                pressed=FrontHit(point);
                if(page==Page.Settings)
                    for(int i=0;i<tracks.Length;i++)
                    {
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(tracks[i],point,null,out var p);
                        if(Mathf.Abs(p.y)<53 && Mathf.Abs(p.x)<410) dragging=i;
                    }
            }
            if(dragging>=0)
            {
                var track=tracks[dragging];
                RectTransformUtility.ScreenPointToLocalPointInRectangle(track,point,null,out var p);
                levels[dragging]=Mathf.Clamp01(p.x/track.rect.width+.5f);
                PlayerPrefs.SetFloat(VolumeKey(dragging),levels[dragging]);
                feedback.SetMix(levels[0],levels[1],levels[2]);
                ShowVolume(dragging);
                if(!pointer.press.isPressed) ReleaseFrontInput();
                return;
            }
            if(!pointer.press.wasReleasedThisFrame) return;
            int hit=pressed;
            pressed=-1;
            if(hit<0 || hit!=FrontHit(point)) return;
            feedback.Click();
            if(page!=Page.Menu) actions[hit].action();
            else if(hit==0) Popup(Page.Settings);
            else if(hit==1) Popup(Page.Quit);
            else ChangeScreen(()=>StartRun(ReplayAvailable),true);
        }
    }
}
