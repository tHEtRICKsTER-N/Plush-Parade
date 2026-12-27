using System;
using PlushParade.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PlushParade
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        public Campaign campaign;
        public WorkshopArt art;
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
        bool suspended, skipFrame;
        float finishing;

        void Start()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            var report = LevelChecks.Campaign(campaign);
            if (report.Errors.Count > 0)
            {
                Debug.LogError(string.Join("\n",report.Errors),campaign);
                enabled = false;
                return;
            }
            ui = new HudPresenter(hud,view);
            Load(startLevel,true);
        }

        void Load(int number,bool fresh = false)
        {
            presentation?.Dispose();
            Number = number;
            var level = campaign.Stages[number-1].level;
            session = new GameSession(level.Convert());
            presentation = new BoardPresenter(level.layout,board,art,State);
            Dialog = Panel.None;
            finishing = 0;
            ui.Begin(number,fresh && number == 1);
            Fit();
            Deliver();
        }

        void Fit()
        {
            area = Screen.safeArea;
            hud.Fit(area);
            var size = presentation.Layout.size;
            float pixels = Mathf.Min(area.width/360,area.height/640);
            float usableHeight = area.height - 172*pixels;
            float unitsPerPixel = Mathf.Max(size.x/area.width,(size.y*.9f+1)/usableHeight);
            view.orthographicSize = Screen.height*unitsPerPixel*.5f;
            var offset = area.center - new Vector2(Screen.width,Screen.height)*.5f;
            view.transform.position = -view.transform.forward*40 -
                (view.transform.right*offset.x + view.transform.up*(offset.y-6*pixels))*unitsPerPixel;
        }

        void Update()
        {
            if (suspended || skipFrame) { skipFrame = false; return; }
            if (area != Screen.safeArea)
            {
                Fit();
                ui.Refresh(State,presentation);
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
            if (pointer.press.wasPressedThisFrame && hud.Down(p,Dialog) == Key.None && Dialog == Panel.None)
            {
                string id = presentation.Pick(view.ScreenPointToRay(p));
                if (id != null)
                {
                    var result = session.TryRelease(id);
                    if (result.Accepted) Deliver(true);
                    else
                    {
                        presentation.Reject(id);
                        if (result.Reason == Rejection.InsufficientStitchSpace)
                            hud.Flash($"{result.Required}/{result.Free}");
                    }
                }
            }
            if (pointer is Touchscreen screen &&
                screen.primaryTouch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                hud.Cancel();
                return;
            }
            if (pointer.press.isPressed) hud.Drag(p);
            if (pointer.press.wasReleasedThisFrame) hud.Up(p,Submit);
        }

        void Deliver(bool accepted = false)
        {
            foreach (var e in session.DrainEvents()) presentation.Apply(e);
            ui.Refresh(State,presentation,accepted);
        }

        void Show(Panel panel)
        {
            Dialog = panel;
            presentation.Pause(panel != Panel.None);
            ui.Dialog(panel);
        }

        void Submit(Key key)
        {
            if (Dialog == Panel.None && State.Result != Status.Playing) return;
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
