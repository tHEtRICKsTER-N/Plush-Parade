using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace PlushParade
{
    // Partial file: startup loading coroutine, page navigation, save/replay decisions, and screen transitions.
    public sealed partial class GameBootstrap
    {
        /// <summary>Active high-level front-end or modal screen state.</summary>
        enum Page { Loading, Menu, Board, Pause, Settings, Restart, Quit }

        /// <summary>Current screen state and the parent page to return to from Settings.</summary>
        Page page, settingsParent;

        /// <summary>Flags preventing overlapping screen transitions and duplicate campaign win writes.</summary>
        bool changing, winRecorded;

        /// <summary>Optional one-shot level override queued by the Level Dashboard's Play button.</summary>
        int dashboardLevelOverride;

        /// <summary>True when a stage override is set in the Inspector or launched from the Dashboard (never writes saves).</summary>
        bool PreviewRun => startLevel > 1 || dashboardLevelOverride > 0;

        /// <summary>True when the saved campaign has been finished and the menu should offer Replay.</summary>
        bool ReplayAvailable => !PreviewRun && CampaignSave.IsFinished(TotalLevels);

        /// <summary>Progress bar target, smoothed display fill (0..1), and unscaled load start timestamp.</summary>
        float loadingTarget, loadProgress, loadingStart;

        /// <summary>Creates the overlay canvas and asynchronously loads the menu backdrop, logo, mascot, and curtain art.</summary>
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

            // Load main artwork textures sequentially while advancing the progress bar target.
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

        /// <summary>Switches to the main menu, updates Play/Replay copy, and starts the menu theme music.</summary>
        void EnterMenu()
        {
            page=Page.Menu;
            hud.gameObject.SetActive(false);
            backdrop.gameObject.SetActive(true);
            Number=0;
            loading.gameObject.SetActive(false);
            menu.gameObject.SetActive(true);
            prompt.text=ReplayAvailable ? "Tap to Replay" : "Tap to Play";
            feedback.PlayMusic(1, campaign ? campaign.GetLevel(1)?.musicOverride : null);
        }

        // Resumes the saved stage or starts a fresh Level 1 replay. Preview runs never overwrite saved progress.
        /// <summary>Resolves the active stage from the Dashboard preview, Inspector startLevel, or saved progress and loads its LevelAsset.</summary>
        void StartRun(bool replay)
        {
#if UNITY_EDITOR
            int queued = UnityEditor.EditorPrefs.GetInt("Parade.DashboardPlayLevel", 0);
            if (queued > 0)
            {
                UnityEditor.EditorPrefs.DeleteKey("Parade.DashboardPlayLevel");
                dashboardLevelOverride = queued;
            }
#endif
            if (TotalLevels <= 0)
            {
                Debug.LogError("Plush Parade has no levels in the assigned Campaign asset.");
                return;
            }
            bool fresh = !PreviewRun && (replay || CampaignSave.IsFinished(TotalLevels));
            if (fresh) CampaignSave.Begin();
            int requested = dashboardLevelOverride > 0
                ? dashboardLevelOverride
                : startLevel > 1 ? startLevel : CampaignSave.Level(TotalLevels);
            int stage = Mathf.Clamp(requested, 1, TotalLevels);
            backdrop.gameObject.SetActive(false);
            hud.gameObject.SetActive(true);
            page=Page.Board;
            Load(stage,opening:true);
        }

        /// <summary>Transitions with curtains back to the main menu and tears down the live board session.</summary>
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

        /// <summary>Cancels active board drags and tools, pauses the simulation, and opens the Pause modal.</summary>
        void OpenPause()
        {
            hud.Cancel();
            CloseTools(Panel.Pause);
            Dialog=Panel.Pause;
            presentation.Pause(true);
            Popup(Page.Pause);
        }

        /// <summary>Dismisses the Pause modal and returns focus and playback to the live board.</summary>
        void ResumeBoard()
        {
            HidePopup();
            page=Page.Board;
            Show(Panel.None);
        }

        /// <summary>Starts a curtain or fade screen transition if one is not already running.</summary>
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
        /// <summary>Animates closing the cover, invokes <paramref name="swap"/> while hidden, then opens the cover again.</summary>
        IEnumerator Transition(Action swap,bool curtains,bool fast)
        {
            float duration=curtains ? .42f : fast ? .13f : .23f;
            try
            {
                cover.gameObject.SetActive(true);
                // Pass 0 closes the curtains/fade; pass 1 reveals the swapped screen.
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
                        // Give curtain transitions a brief soft bounce at center closure.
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

        /// <summary>Updates loading bar smoothing, backdrop art, Escape navigation, and menu/modal pointer input.</summary>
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
