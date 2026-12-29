using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace PlushParade
{
    public sealed partial class GameBootstrap
    {
        enum Page { Loading, Menu, Board, Pause, Settings, Restart, Quit }
        Page page, settingsParent;
        bool changing, winRecorded;
        bool PreviewRun => fixedSeed!=0 || startLevel!=1;
        bool ReplayAvailable => !PreviewRun && CampaignSave.Finished;
        float loadingTarget, loadProgress, loadingStart;

        IEnumerator CreateFrontEnd()
        {
            overlay=new GameObject("Parade front end",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            overlay.renderMode=RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder=300;
            front=(RectTransform)overlay.transform;
            backdrop=Layer(front,"Workshop");
            backdrop.gameObject.AddComponent<Image>().color=Plum;
            background=Picture(backdrop,"Workshop");
            brand=Picture(backdrop,"Logo");
            mascot=Picture(backdrop,"Bear");
            ResizeFront();
            MakeLoading();
            loadingStart=Time.unscaledTime;
            var images=new[]{background,brand,mascot};
            for(int i=0;i<images.Length;i++)
            {
                var request=Resources.LoadAsync<Texture2D>("ParadeUI/"+images[i].name);
                while (!request.isDone)
                {
                    loadingTarget=(i+request.progress)*.18f;
                    yield return null;
                }
                images[i].texture=(Texture2D)request.asset;
                images[i].enabled=true;
                ResizeFront();
                loadingTarget=(i+1)*.18f;
            }
            MakeMenu();
            var cloth=Resources.LoadAsync<Texture2D>("ParadeUI/Curtain");
            yield return cloth;
            MakeTransition((Texture2D)cloth.asset);
            loadingTarget=.65f;
        }

        void EnterMenu()
        {
            page=Page.Menu;
            hud.gameObject.SetActive(false);
            backdrop.gameObject.SetActive(true);
            Number=0;
            loading.gameObject.SetActive(false);
            menu.gameObject.SetActive(true);
            prompt.text=ReplayAvailable ? "Tap to Replay" : "Tap to Play";
            feedback.PlayMusic(1);
        }

        // A resume regenerates the same puzzle. Only a replay replaces the
        // campaign seed, and preview runs never overwrite the player's save.
        void StartRun(bool replay)
        {
            bool fresh=PreviewRun || replay || CampaignSave.Seed<=0;
            Seed=PreviewRun && fixedSeed!=0 ? fixedSeed :
                fresh ? UnityEngine.Random.Range(1,int.MaxValue) : CampaignSave.Seed;
            if (fresh && !PreviewRun) CampaignSave.Begin(Seed);
            int stage=PreviewRun ? startLevel : CampaignSave.Level;
            backdrop.gameObject.SetActive(false);
            hud.gameObject.SetActive(true);
            page=Page.Board;
            Load(stage,opening:true);
        }

        void GoHome()
        {
            ChangeScreen(()=>{
                Show(Panel.None);
                presentation.Dispose();
                presentation=null;
                session=null;
                feedback.ResetBoard();
                EnterMenu();
            },true);
        }

        void OpenPause()
        {
            hud.Cancel();
            CloseTools(Panel.Pause);
            Dialog=Panel.Pause;
            presentation.Pause(true);
            Popup(Page.Pause);
        }

        void ResumeBoard()
        {
            HidePopup();
            page=Page.Board;
            Show(Panel.None);
        }

        void ChangeScreen(Action swap,bool curtains,bool fast=false)
        {
            if(changing) return;
            changing=true;
            ReleaseFrontInput();
            presentation?.Pause(true);
            StartCoroutine(Transition(swap,curtains,fast));
        }

        // Swap exactly once while covered. Unscaled time keeps transitions
        // running while the board is paused.
        IEnumerator Transition(Action swap,bool curtains,bool fast)
        {
            float duration=curtains ? .42f : fast ? .13f : .23f;
            try
            {
                cover.gameObject.SetActive(true);
                for(int pass=0;pass<2;pass++)
                {
                    for(float t=0;t<1;t+=Mathf.Min(.05f,Time.unscaledDeltaTime)/duration)
                    {
                        Cover(curtains,Mathf.SmoothStep(0,1,pass==0?t:1-t));
                        yield return null;
                    }
                    if(pass==0)
                    {
                        Cover(curtains,1);
                        yield return null;
                        HidePopup();
                        page=Page.Board;
                        swap();
                        presentation?.Pause(true);
                        yield return null;
                        if(curtains)
                        {
                            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.14f)
                            {
                                Cover(true,1+.035f*Mathf.Sin(t*Mathf.PI));
                                yield return null;
                            }
                        }
                    }
                }
            }
            finally
            {
                if(cover) cover.gameObject.SetActive(false);
                changing=false;
                skipFrame=true;
                if(this && page==Page.Board) presentation?.Pause(suspended || Dialog!=Panel.None);
            }
        }

        bool FrontEndInput()
        {
            if(!overlay) return true;
            if(lastFrontSize!=new Vector2(Screen.width,Screen.height) || lastSafe!=FrontSafeArea)
                ResizeFront();
            if(backdrop.gameObject.activeSelf) AnimateArt();
            if(changing) return true;
            if(page==Page.Loading)
            {
                float allowed=Mathf.Min(loadingTarget,(Time.unscaledTime-loadingStart)/2.5f);
                loadProgress=Mathf.MoveTowards(loadProgress,allowed,Time.unscaledDeltaTime*1.5f);
                progressFill.anchorMax=new Vector2(loadProgress,1);
                return true;
            }
            if(page==Page.Board) return false;
            AnimatePopup();
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true)
            {
                if(page==Page.Menu) Popup(Page.Quit);
                else if(page==Page.Pause) ResumeBoard();
                else BackFromPopup();
                return true;
            }
            HandleFrontPointer(Pointer.current);
            return true;
        }
    }
}
