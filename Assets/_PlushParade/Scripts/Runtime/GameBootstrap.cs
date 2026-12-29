using System;
using DG.Tweening;
using PlushParade.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Screen = UnityEngine.Device.Screen;

namespace PlushParade
{
    public sealed partial class GameBootstrap : MonoBehaviour
    {
        [Header("Scene connections")]
        [Tooltip("Plays music, toy voices, effects and haptics for this scene.")]
        public Feedback feedback;
        [Tooltip("Zero resumes the saved campaign. A nonzero seed reproduces the Level Editor preview.")]
        public int fixedSeed;
        public int Seed { get; private set; }
        [Tooltip("Prefabs used to assemble the conveyor, toys and boxes at runtime.")]
        public WorkshopArt art;
        [Tooltip("Decorations for each stage. Keep entries in level order.")]
        public WorkshopRoom room = new();
        [Tooltip("Parent for the current generated route. Rebuilt on retry and level changes.")]
        public Transform board;
        [Tooltip("Orthographic camera used for framing and tap detection.")]
        public Camera view;
        [Tooltip("Saved HUD prefab. Menu overlays are created separately at startup.")]
        public HudView hud;
        [Tooltip("Keep at 1 for the saved campaign. Choose 2 or 3 to preview without changing saves.")]
        [Range(1,3)] public int startLevel = 1;
        public GameState State => session?.State;
        public int Number { get; private set; }
        public Panel Dialog { get; private set; }
        BoardPresenter presentation;
        HudPresenter ui;
        GameSession session;
        Rect area;
        Vector2 screenSize;
        bool suspended, skipFrame;
        float finishing;

        // Load the artwork and preferences first. Only a menu tap creates a session.
        System.Collections.IEnumerator Start()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            FrameRatePolicy.Apply();
            yield return CreateFrontEnd();
            feedback.Setup(view,hud);
            RestoreMix();
            ui = new HudPresenter(hud,view);
            loadingTarget=.76f;
            yield return null;
            BuildTools();
            hud.gameObject.SetActive(false);
            loadingTarget=1;
            while (loadProgress<1) yield return null;
            ChangeScreen(EnterMenu,true);
        }

        // Reuse the campaign seed on retry. Non-negative scenarios are developer trials.
        void Load(int number,bool opening = false, int scenario = -1)
        {
            presentation?.Dispose();
            Number = number;
            feedback.ResetBoard();
            feedback.PlayMusic(number);
            var level = ScriptableObject.CreateInstance<LevelAsset>();
            level.layout = RouteBuilder.Build(number,art.CreateTile);
            PuzzleGenerator.Generate(level,number,Seed);
            if (scenario>=0) PuzzleGenerator.FillOriginal(level,number);
            session = new GameSession(level.Convert());
            winRecorded=false;
            presentation = new BoardPresenter(level.layout,board,art,State,feedback);
            room.Build(presentation,number);
            Destroy(level);
            Dialog = Panel.None;
            finishing = 0;
            ui.Begin(number,opening && number == 1);
            ResetTools(scenario);
            Fit();
            Deliver();
        }

        void Fit()
        {
            feedback.StopShake();
            area = Screen.safeArea;
            screenSize = new Vector2(Screen.width,Screen.height);
            if (screenSize.x <= 0 || screenSize.y <= 0) return;
            var frame = new PortraitFrame(screenSize,area);
            hud.Fit(frame);
            frame.FitCamera(view,presentation.Layout.size);
            room.Fit(frame,view,presentation.Layout.size);
        }

        void Update()
        {
            if (suspended || skipFrame) { skipFrame = false; return; }
            if (FrontEndInput()) return;
            if (area != Screen.safeArea || screenSize.x != Screen.width || screenSize.y != Screen.height)
            {
                Fit();
                ui.Refresh(State,presentation);
                room.ShowLower(!hud.hint.transform.parent.gameObject.activeSelf);
            }
            if (Dialog == Panel.None)
            {
                if (State.Result == Status.Playing && !ToolsFrozen())
                {
                    long tick = State.Tick;
                    session.Advance(TimeSpan.FromSeconds(Time.unscaledDeltaTime));
                    if (tick != State.Tick && State.HasProgress) Deliver();
                    presentation.Draw(State);
                }
                if (State.Result != Status.Playing)
                {
                    if (State.Result==Status.Won && !winRecorded)
                    {
                        winRecorded=true;
                        if (!testBoard && !PreviewRun)
                            CampaignSave.Win(Number,Seed);
                    }
                    finishing += Mathf.Min(.05f,Time.unscaledDeltaTime);
                    if (finishing >= (State.Result == Status.Won ? 1.15f : .2f))
                        Show(State.Result == Status.Lost ? Panel.Lost : Number == 3 ? Panel.Finale : Panel.Won);
                    return;
                }
            }
            if (hud.Locked) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (DismissTools()) return;
                if (Dialog == Panel.None) OpenPause();
                return;
            }
            var pointer = Pointer.current;
            if (pointer == null) return;
            Vector2 p = pointer.position.ReadValue();
            if (Dialog==Panel.None && ToolInput(pointer,p)) return;
            if (pointer.press.wasPressedThisFrame) Press(p);
            if (pointer is Touchscreen screen &&
                screen.primaryTouch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                hud.Cancel();
                return;
            }
            if (pointer.press.isPressed) hud.Drag(p);
            if (pointer.press.wasReleasedThisFrame) hud.Up(p,Submit);
        }

        void Press(Vector2 p)
        {
            if (hud.Down(p,Dialog) == Key.None && Dialog == Panel.None)
            {
                string id = presentation.Pick(view.ScreenPointToRay(p));
                if (id != null)
                {
                    var result = session.TryRelease(id);
                    ClearAdvice();
                    RefreshTools();
                    if (result.Accepted) Deliver(true);
                    else
                    {
                        presentation.Reject(id);
                        feedback.Reject();
                        if (result.Reason == Rejection.InsufficientStitchSpace)
                            hud.Flash($"{result.Required}/{result.Free}");
                    }
                }
                else if (State.Result == Status.Playing && !hud.CoversDecoration(p) && room.TrySalute(p))
                    return;
            }
            feedback.Tap(p);
        }

        void Deliver(bool accepted = false)
        {
            foreach (var e in session.DrainEvents()) presentation.Apply(e);
            ui.Refresh(State,presentation,accepted);
            SyncTools();
            room.ShowLower(!hud.hint.transform.parent.gameObject.activeSelf);
        }

        void Show(Panel panel)
        {
            CloseTools(panel);
            if (panel == Panel.Won || panel == Panel.Finale) feedback.Celebrate();
            Dialog = panel;
            presentation.Pause(panel != Panel.None);
            ui.Dialog(panel);
        }

        void Submit(Key key)
        {
            if (Dialog == Panel.None && State.Result != Status.Playing) return;
            feedback.Click();
            // Jump straight to the normal completion flow without forging a solved Core state.
            if (key == Key.Win)
            {
                if (!DevelopmentHud.Available || Dialog != Panel.None || State.Result != Status.Playing) return;
                hud.Guide("");
                hud.Thread("",Vector3.zero);
                Show(Number == 3 ? Panel.Finale : Panel.Won);
                return;
            }
            if (key == Key.Restart)
            {
                OpenPause();
            }
            else if (Dialog==Panel.Finale && key==Key.Secondary) GoHome();
            else if (key == Key.Secondary || (key == Key.Primary && Dialog == Panel.Lost))
                ChangeScreen(()=>Load(Number),false,true);
            else if (key == Key.Primary && Dialog == Panel.Won)
                ChangeScreen(()=>Load(Number+1),false);
            else if (key == Key.Primary && Dialog == Panel.Finale)
                ChangeScreen(()=>StartRun(true),false);
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) FrameRatePolicy.Apply();
            else { ReleaseFrontInput(); if (presentation!=null) { hud.Cancel(); DismissTools(); } }
        }

        void OnApplicationPause(bool pause)
        {
            suspended = pause;
            if (pause)
            {
                ReleaseFrontInput();
                if (presentation!=null) DismissTools();
            }
            else FrameRatePolicy.Apply();
            skipFrame = true;
            if (hud) hud.Cancel();
            presentation?.Pause(pause || Dialog != Panel.None || changing);
        }

        void OnDestroy()
        {
            DOTween.Kill(this);
            if (overlay) Destroy(overlay.gameObject);
            presentation?.Dispose();
        }
    }
}
