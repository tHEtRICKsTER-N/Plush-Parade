using System;
using DG.Tweening;
using PlushParade.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Screen = UnityEngine.Device.Screen;

namespace PlushParade
{
    /// <summary>
    /// Scene coordinator wiring the Unity scene, Core <see cref="GameSession"/>, board/HUD presenters,
    /// front-end menu flow, settings modal, Button Garland power-ups, and app lifecycle hooks.
    /// </summary>
    public sealed partial class GameBootstrap : MonoBehaviour
    {
        [Header("Scene connections")]
        /// <summary>Ordered campaign asset defining all playable levels (Level 1 through Level N).</summary>
        [Tooltip("Ordered list of playable LevelAsset ScriptableObjects. Manage levels in the Level Dashboard.")]
        public Campaign campaign;

        /// <summary>Pinned fixture asset used by Development Build test scenarios independent of the live campaign.</summary>
        [Tooltip("Dedicated fixture asset used by Development Build test scenarios so editing the campaign never breaks debug tools.")]
        public LevelAsset scenarioFixture;

        /// <summary>Plays music, toy voices, effects, particle puffs, and haptics for this scene.</summary>
        [Tooltip("Plays music, toy voices, effects and haptics for this scene.")]
        public Feedback feedback;

        /// <summary>Optional catalog resolving toys by numeric ID across gameplay, calls, silhouettes, and the Dashboard.</summary>
        [Tooltip("Ordered ToyCatalog asset. When set, overrides the legacy art.toys and feedback.calls arrays.")]
        public ToyCatalog toyCatalog;

        /// <summary>Shared prefab and material bundle used to construct the route, boxes, and toys.</summary>
        [Tooltip("Prefabs used to assemble the conveyor, toys and boxes at runtime.")]
        public WorkshopArt art;

        /// <summary>Default Maple Workshop prop dressing cycled automatically across levels unless overridden.</summary>
        [Tooltip("Default room decorations cycled automatically across levels unless a level enables Override Room.")]
        public WorkshopRoom room = new();

        /// <summary>Scene transform parenting each generated board layout.</summary>
        [Tooltip("Parent for the current generated route. Rebuilt on retry and level changes.")]
        public Transform board;

        /// <summary>Main orthographic camera used for board framing and tap raycasts.</summary>
        [Tooltip("Orthographic camera used for framing and tap detection.")]
        public Camera view;

        /// <summary>Gameplay HUD prefab instance controlled by <see cref="HudPresenter"/>.</summary>
        [Tooltip("Saved HUD prefab. Menu overlays are created separately at startup.")]
        public HudView hud;

        /// <summary>Starting stage index (1 uses saved campaign; 2..N previews a specific level without saving).</summary>
        [Tooltip("Keep at 1 for the saved campaign. Set 2..N to preview a specific level without changing saves.")]
        [Min(1)] public int startLevel = 1;

        /// <summary>Live Core simulation state, or null before a level loads.</summary>
        public GameState State => session?.State;

        /// <summary>Current 1-based stage number (1..TotalLevels, or 0 while on the menu).</summary>
        public int Number { get; private set; }

        /// <summary>Total number of playable levels in the assigned <see cref="campaign"/>.</summary>
        public int TotalLevels => campaign ? campaign.Count : 0;

        /// <summary>Currently visible modal dialog panel.</summary>
        public Panel Dialog { get; private set; }

        /// <summary>Active 3D board view controller.</summary>
        BoardPresenter presentation;

        /// <summary>Active gameplay HUD presenter.</summary>
        HudPresenter ui;

        /// <summary>Active deterministic Core simulation session.</summary>
        GameSession session;

        /// <summary>Last observed screen safe area and resolution for detecting layout changes.</summary>
        Rect area;
        Vector2 screenSize;

        /// <summary>Tracks OS pause suspension and skips one post-resume frame to avoid huge deltas.</summary>
        bool suspended, skipFrame;

        /// <summary>Delay timer after win/loss so wrap or stall moments read before opening the result card.</summary>
        float finishing;

        // Load the artwork and preferences first. Only a menu tap creates a session.
        /// <summary>Locks portrait orientation, applies FPS policy, loads front-end art, and opens the main menu.</summary>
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

        // Loads an immutable LevelDefinition copy from the LevelAsset; never mutates the asset.
        // Non-negative scenarios load scenarioFixture for developer trials.
        /// <summary>Builds the route, creates an immutable Core session from the configured LevelAsset, and fits the camera/room.</summary>
        void Load(int number,bool opening = false, int scenario = -1)
        {
            var asset = scenario >= 0 && scenarioFixture
                ? scenarioFixture
                : campaign ? campaign.GetLevel(number) : null;
            if (!asset)
            {
                Debug.LogError($"Plush Parade could not load level {number}. Assign a Campaign with valid LevelAsset entries in Parade.unity.");
                EnterMenu();
                return;
            }
            presentation?.Dispose();
            Number = number;
            feedback.ResetBoard();
            feedback.PlayMusic(number, asset.musicOverride);

            // Wire ToyCatalog into art and feedback so IDs resolve cleanly without hardcoded array indices.
            art.toyCatalog = toyCatalog;
            feedback.toyCatalog = toyCatalog;

            // Build a temporary scene route and consume a pure immutable copy of the LevelAsset.
            var layout = RouteBuilder.Build(asset, art.CreateTile);
            session = new GameSession(asset.Convert());
            winRecorded=false;

            // Construct the 3D board and room dressing (auto-cycling defaults unless overridden).
            presentation = new BoardPresenter(layout,board,art,State,feedback);
            room.Build(presentation,number,asset.overrideRoom ? asset.roomOverride : (WorkshopRoom.Dressing?)null);
            Dialog = Panel.None;
            finishing = 0;
            ui.Begin(number,opening && number == 1);
            ResetTools(scenario);
            Fit();
            Deliver();
        }

        /// <summary>Recomputes safe-area scaling and fits HUD, orthographic camera, and Maple Workshop props.</summary>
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

        /// <summary>Drives front-end updates, simulation ticks, win/loss delays, Escape handling, and board pointer input.</summary>
        void Update()
        {
            if (suspended || skipFrame) { skipFrame = false; return; }
            if (FrontEndInput()) return;

            // Refit HUD, camera, and workshop props if the window or safe area changed.
            if (area != Screen.safeArea || screenSize.x != Screen.width || screenSize.y != Screen.height)
            {
                Fit();
                ui.Refresh(State,presentation);
                room.ShowLower(!hud.hint.transform.parent.gameObject.activeSelf);
            }
            if (Dialog == Panel.None)
            {
                // Step the simulation only while playing and not frozen by tools or pauses.
                if (State.Result == Status.Playing && !ToolsFrozen())
                {
                    long tick = State.Tick;
                    session.Advance(TimeSpan.FromSeconds(Time.unscaledDeltaTime));
                    if (tick != State.Tick && State.HasProgress) Deliver();
                    presentation.Draw(State);
                }
                // Record campaign progress once, then wait briefly before presenting the end card.
                if (State.Result != Status.Playing)
                {
                    if (State.Result==Status.Won && !winRecorded)
                    {
                        winRecorded=true;
                        if (!testBoard && !PreviewRun)
                            CampaignSave.Win(Number,TotalLevels);
                    }
                    finishing += Mathf.Min(.05f,Time.unscaledDeltaTime);
                    if (finishing >= (State.Result == Status.Won ? 1.15f : .2f))
                        Show(State.Result == Status.Lost ? Panel.Lost : Number >= TotalLevels ? Panel.Finale : Panel.Won);
                    return;
                }
            }
            if (hud.Locked) return;

            // Handle Back/Escape: dismiss active tools first, otherwise open Pause.
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (DismissTools()) return;
                if (Dialog == Panel.None) OpenPause();
                return;
            }

            // Route pointer events through tool selection first, then HUD and 3D box taps.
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

        /// <summary>Handles pointer-down by checking HUD controls, 3D boxes, and the interactive nutcracker guard.</summary>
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

        /// <summary>Drains all queued Core events into the board presenter, then refreshes HUD, tools, and room visibility.</summary>
        void Deliver(bool accepted = false)
        {
            foreach (var e in session.DrainEvents()) presentation.Apply(e);
            ui.Refresh(State,presentation,accepted);
            SyncTools();
            room.ShowLower(!hud.hint.transform.parent.gameObject.activeSelf);
        }

        /// <summary>Displays a modal result/pause dialog, hides active tools, and pauses board animation.</summary>
        void Show(Panel panel)
        {
            CloseTools(panel);
            if (panel == Panel.Won || panel == Panel.Finale) feedback.Celebrate();
            Dialog = panel;
            presentation.Pause(panel != Panel.None);
            ui.Dialog(panel);
        }

        /// <summary>Executes the confirmed action from a pressed HUD or dialog button (or dev WIN shortcut).</summary>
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
                Show(Number >= TotalLevels ? Panel.Finale : Panel.Won);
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

        /// <summary>Reapplies frame-rate policy on focus gain and cancels active inputs on focus loss.</summary>
        void OnApplicationFocus(bool focused)
        {
            if (focused) FrameRatePolicy.Apply();
            else { ReleaseFrontInput(); if (presentation!=null) { hud.Cancel(); DismissTools(); } }
        }

        /// <summary>Suspends updates and cancels active inputs/animations when the app enters the background.</summary>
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

        /// <summary>Stops tweens and cleans up dynamically created overlay UI and board resources.</summary>
        void OnDestroy()
        {
            DOTween.Kill(this);
            if (overlay) Destroy(overlay.gameObject);
            presentation?.Dispose();
        }
    }
}
