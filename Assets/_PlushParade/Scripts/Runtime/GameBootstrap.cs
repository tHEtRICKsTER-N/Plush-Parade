using System;
using PlushParade.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Screen = UnityEngine.Device.Screen;

namespace PlushParade
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        public Feedback feedback;
        [Tooltip("Zero rolls a fresh campaign. A nonzero seed reproduces the Level Editor preview.")]
        public int fixedSeed;
        public int Seed { get; private set; }
        public WorkshopArt art;
        public WorkshopRoom room = new();
        public Transform board;
        public Camera view;
        public HudView hud;
        [Range(1,3)] public int startLevel = 1;
        public GameState State => session.State;
        public int Number { get; private set; }
        public Panel Dialog { get; private set; }
        BoardPresenter presentation;
        HudPresenter ui;
        GameSession session;
        Rect area;
        Vector2 screenSize;
        bool suspended, skipFrame;
        float finishing;

        void Start()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            feedback.Setup(view,hud);
            ui = new HudPresenter(hud,view);
            Load(startLevel,true);
        }

        void Load(int number,bool fresh = false)
        {
            presentation?.Dispose();
            Number = number;
            if (fresh) Seed = fixedSeed != 0 ? fixedSeed : UnityEngine.Random.Range(1,int.MaxValue);
            feedback.ResetBoard();
            feedback.PlayMusic(number);
            var level = ScriptableObject.CreateInstance<LevelAsset>();
            level.layout = RouteBuilder.Build(number,art.CreateTile);
            PuzzleGenerator.Generate(level,number,Seed);
            session = new GameSession(level.Convert());
            presentation = new BoardPresenter(level.layout,board,art,State,feedback);
            room.Build(presentation,number);
            Destroy(level);
            Dialog = Panel.None;
            finishing = 0;
            ui.Begin(number,fresh && number == 1);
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
            if (area != Screen.safeArea || screenSize.x != Screen.width || screenSize.y != Screen.height)
            {
                Fit();
                ui.Refresh(State,presentation);
                room.ShowLower(!hud.hint.transform.parent.gameObject.activeSelf);
            }
            if (Dialog == Panel.None)
            {
                if (State.Result == Status.Playing)
                {
                    long tick = State.Tick;
                    session.Advance(TimeSpan.FromSeconds(Time.unscaledDeltaTime));
                    if (tick != State.Tick && State.HasProgress) Deliver();
                    presentation.Draw(State);
                }
                if (State.Result != Status.Playing)
                {
                    finishing += Mathf.Min(.05f,Time.unscaledDeltaTime);
                    if (finishing >= (State.Result == Status.Won ? 1.15f : .2f))
                        Show(State.Result == Status.Lost ? Panel.Lost : Number == 3 ? Panel.Finale : Panel.Won);
                    return;
                }
            }
            if (hud.Locked) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (Dialog == Panel.Pause) Show(Panel.None);
                else if (Dialog == Panel.None) Show(Panel.Pause);
                return;
            }
            var pointer = Pointer.current;
            if (pointer == null) return;
            Vector2 p = pointer.position.ReadValue();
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
            room.ShowLower(!hud.hint.transform.parent.gameObject.activeSelf);
        }

        void Show(Panel panel)
        {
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
                if (State.HasProgress) Show(Panel.Pause);
                else Load(Number);
            }
            else if (Dialog == Panel.Pause && key != Key.Secondary) Show(Panel.None);
            else if (key == Key.Secondary || (key == Key.Primary && Dialog == Panel.Lost)) Load(Number);
            else if (key == Key.Primary && Dialog == Panel.Won) Load(Number+1);
            else if (key == Key.Primary && Dialog == Panel.Finale) Load(1,true);
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && hud) hud.Cancel();
        }

        void OnApplicationPause(bool pause)
        {
            suspended = pause;
            skipFrame = true;
            if (hud) hud.Cancel();
            presentation?.Pause(pause || Dialog != Panel.None);
        }

        void OnDestroy() => presentation?.Dispose();
    }
}
