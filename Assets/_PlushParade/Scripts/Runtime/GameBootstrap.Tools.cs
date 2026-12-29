using System;
using System.Collections.Generic;
using System.Linq;
using PlushParade.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Tool = PlushParade.Core.Tool;

namespace PlushParade
{
    // Partial file: Button Garland tray layout, tool targeting, hint/preview overlays, and dev scenario menu.
    public sealed partial class GameBootstrap
    {
        /// <summary>Power-up catalog asset defining tool visuals, unlock stages, charges, and Hint budget.</summary>
        [Tooltip("Tool icons, sounds, unlock levels and uses per attempt. See PowerUps/Catalog.")]
        public PowerUpCatalog catalog;

        /// <summary>Runtime tray root and optional development tools drawer/trigger.</summary>
        RectTransform toolsRoot, debugPanel, debugButton;

        /// <summary>Label elements for the five tool buttons and twelve dev menu options.</summary>
        readonly Text[] buttons = new Text[5];
        readonly Text[] debugRows = new Text[12];

        /// <summary>Pooled floating badges used by Spyglass predictions and the Stopper skip marker.</summary>
        readonly List<Text> markers = new();

        /// <summary>Pooled pulsing target halo graphics placed over eligible toys.</summary>
        readonly List<TapGuide> halos = new();

        /// <summary>Animated pointing hand marking the box suggested by Hint.</summary>
        TapGuide hintHand;

        /// <summary>Eligible target box IDs for the currently armed board-change tool.</summary>
        readonly HashSet<string> targets = new();

        /// <summary>Transient status toast shown directly above the garland tray.</summary>
        Text notice;

        /// <summary>Currently armed tool waiting for a box tap, if any.</summary>
        Tool? selectedTool;

        /// <summary>Active Spyglass lap preview frames being replayed on screen.</summary>
        ToolResult preview;

        /// <summary>Cached Hint recommendation and board snapshot used to expire stale advice.</summary>
        string advice;
        int adviceCount, adviceOccupancy;

        /// <summary>Developer menu flags toggling unlocks, infinite charges, experimental tools, and paused scenarios.</summary>
        bool unlock, infinite, experiments, scenarioHold;

        /// <summary>Tool or dev-row index currently held down for pointer-up confirmation (-1 when none).</summary>
        int heldTool=-1;

        /// <summary>Unscaled timestamps controlling flourish pause end, toast expiry, and Spyglass playback.</summary>
        float resumeAt, noticeUntil, previewStart;

        /// <summary>Convenience predicates describing developer tool availability and simulation freeze conditions.</summary>
        bool DebugTools => debugButton != null;
        bool DebugOpen => debugPanel && debugPanel.gameObject.activeSelf;
        bool Busy => resumeAt>0 || preview!=null;
        bool Frozen => DebugOpen || scenarioHold || selectedTool.HasValue || Busy;

        /// <summary>Looks up a tool definition from <see cref="catalog"/> if assigned.</summary>
        PowerUpDefinition Definition(Tool t) => catalog ? catalog.Find(t) : null;

        /// <summary>Returns the configured fallback button label for <paramref name="t"/>, or its enum name.</summary>
        string Caption(Tool t) => Definition(t) is { } d && !string.IsNullOrEmpty(d.caption) ? d.caption : t.ToString();

        /// <summary>Creates a sliced pill UI object with a centered best-fit caption label.</summary>
        Text Chip(RectTransform parent,string caption,float x,float y,float width,float height,int size,bool bottom=true)
        {
            var rect=new GameObject(caption,typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,bottom ? 0 : .5f);
            rect.sizeDelta=new Vector2(width,height);
            rect.anchoredPosition=new Vector2(x,y);
            var image=rect.GetComponent<Image>();
            image.sprite=hud.groove.sprite;
            image.type=Image.Type.Sliced;
            image.pixelsPerUnitMultiplier=192/height;
            image.color=new Color32(85,59,116,250);
            image.raycastTarget=false;
            var label=new GameObject("Caption",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(rect,false);
            label.rectTransform.sizeDelta=new Vector2(width-10,height-4);
            label.font=hud.meter.font;
            label.fontSize=size;
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=21;
            label.resizeTextMaxSize=size;
            label.alignment=TextAnchor.MiddleCenter;
            label.raycastTarget=false;
            label.text=caption;
            return label;
        }

        /// <summary>Returns the pill background RectTransform owning a <see cref="Chip"/> label.</summary>
        static RectTransform Face(Text t) => (RectTransform)t.transform.parent;

        /// <summary>Changes the background Image color of a <see cref="Chip"/>.</summary>
        static void Tint(Text t,Color color) => Face(t).GetComponent<Image>().color=color;

        /// <summary>Creates a full-stretch child RectTransform container under <paramref name="parent"/>.</summary>
        static RectTransform Layer(RectTransform parent,string name)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin=Vector2.zero;
            r.anchorMax=Vector2.one;
            r.sizeDelta=Vector2.zero;
            return r;
        }

        /// <summary>Builds the garland tray container, toast notice, and optional development tools drawer.</summary>
        void BuildTools()
        {
            toolsRoot=Layer(hud.safe,"Button Garland");
            var guide=Face(hud.hint);
            guide.anchoredPosition=new Vector2(0,241);
            guide.sizeDelta=new Vector2(1000,72);
            hud.hint.rectTransform.sizeDelta=new Vector2(960,68);
            hud.hint.resizeTextForBestFit=true;
            hud.hint.resizeTextMinSize=24;
            hud.hint.resizeTextMaxSize=36;
            MakeGarland();
            notice=Chip(toolsRoot,"Advice",0,241,986,72,36);
            Face(notice).gameObject.SetActive(false);
            if (!DevelopmentHud.Available) return;
            debugButton=Face(Chip(toolsRoot,"Tools",441,116,150,126,35));
            debugPanel=Layer(toolsRoot,"Development tools");
            Chip(debugPanel,"",0,0,940,1550,32,false);
            for(int i=0;i<debugRows.Length;i++)
                debugRows[i]=Chip(debugPanel,"Option "+i,0,684-i*114,860,101,41,false);
            foreach(var label in debugRows) Tint(label,new Color32(114,82,150,255));
            debugPanel.gameObject.SetActive(false);
        }

        /// <summary>Resets tool state and charges for a newly loaded level (or enters a paused dev scenario).</summary>
        void ResetTools(int scenario)
        {
            toolsRoot.gameObject.SetActive(true);
            testBoard=scenario>=0;
            scenarioHold=false;
            DismissTools();
            RefillTools();
            if (scenario>=0) PrepareScenario(scenario);
            RefreshTools();
        }

        /// <summary>Restores Core category locks and applies configured starting charges from <see cref="catalog"/>.</summary>
        void RefillTools()
        {
            session.Refill(catalog ? catalog.hintBranches : 32);
            for(int i=0;i<5;i++)
                if (Definition((Tool)i) is { } d) session.SetCharges((Tool)i,d.charges);
        }

        /// <summary>Determines whether <paramref name="t"/> should appear on the ribbon (main 3 tools or dev experiments).</summary>
        bool Visible(Tool t) => ((int)t<3 && !(Definition(t)?.experimental??false)) || (DebugTools && experiments);

        /// <summary>Checks whether <paramref name="t"/> has passed its unlock stage (or dev unlock override).</summary>
        bool Unlocked(Tool t)
        {
            if (!Visible(t)) return false;
            if (DebugTools && unlock) return true;
            // A tool can be unlocked even if the board has no valid target yet.
            return Number >= (Definition(t)?.stage ?? 2);
        }

        /// <summary>Lays out visible buttons along the ribbon and refreshes each button's enabled/locked/selected look.</summary>
        void RefreshTools()
        {
            bool showTray=Number>=2 || (DebugTools && unlock);
            ribbon.gameObject.SetActive(showTray);
            int visible=0;
            for(int i=0;i<buttons.Length;i++) if(Visible((Tool)i)) visible++;
            float step=Mathf.Min(258,(DebugTools?858:1030)/Mathf.Max(1,visible));
            float size=Mathf.Min(Number==2 && visible==3 ? 170:185,step-5);
            float center=DebugTools?-84:0;
            float y=Number==2 && visible==3?96:105;
            ribbon.sizeDelta=new Vector2((visible-1)*step+size*.65f,78);
            ribbon.anchoredPosition=new Vector2(center,y-8);
            ribbon.GetChild(1).GetComponent<RectTransform>().sizeDelta=new Vector2(ribbon.sizeDelta.x-12,60);

            // Position each visible button evenly centered over the ribbon and compute live availability.
            int index=0;
            for(int i=0;i<5;i++)
            {
                Tool t=(Tool)i;
                var label=buttons[i];
                var face=Face(label);
                face.gameObject.SetActive(showTray && Visible(t));
                if (!face.gameObject.activeSelf) continue;
                face.sizeDelta=Vector2.one*size;
                face.anchoredPosition=new Vector2((index++-(visible-1)*.5f)*step+center,y);
                bool locked=!Unlocked(t)||session.Locked(t);
                bool available=!locked && session.Charges(t)>0 && (t==Tool.Hint || t==Tool.Scissors ||
                    (t==Tool.Spyglass && State.Occupancy>0) ||
                    (t==Tool.Stopper && State.Occupancy>0 && session.StoppedBox==null) ||
                    (t==Tool.Thimble && State.Boxes.Any(b=>session.Eligible(t,b))));
                StyleButton(i,size,available,selectedTool==t,locked);
            }
        }

        /// <summary>Displays a status message above the tray for <paramref name="duration"/> unscaled seconds.</summary>
        void Say(string message,float duration=2.5f)
        {
            notice.text=message;
            noticeUntil=Time.unscaledTime+duration;
            Face(notice).gameObject.SetActive(true);
        }

        /// <summary>Clears any active Hint hand, target halos, toast message, and prediction badges.</summary>
        void ClearAdvice()
        {
            HideGuides(0);
            if(hintHand) hintHand.gameObject.SetActive(false);
            advice=null;
            noticeUntil=0;
            Face(notice).gameObject.SetActive(false);
            HideMarkers();
        }

        // Never teach a tool on level entry. A hint belongs to the current
        // front group and becomes stale once the conveyor or group changes.
        /// <summary>Expires stale Hint pointers when the board changes and refreshes button states after events.</summary>
        void SyncTools()
        {
            if (advice!=null && (State.Occupancy!=adviceOccupancy || State.Preview(advice).Count!=adviceCount))
                ClearAdvice();
            if(State.Result!=Status.Playing) { CloseTools(Panel.Lost); return; }
            RefreshTools();
        }

        /// <summary>Dismisses active tool state and hides the tray whenever a modal dialog covers the board.</summary>
        void CloseTools(Panel panel)
        {
            DismissTools();
            toolsRoot.gameObject.SetActive(panel==Panel.None);
        }

        /// <summary>Cancels selection, dev menu, flourish, preview, and pauses, returning true if anything was active.</summary>
        bool DismissTools()
        {
            if (!toolsRoot) return false;
            EndFlourish();
            bool active=Frozen || heldTool!=-1;
            if (debugPanel) debugPanel.gameObject.SetActive(false);
            selectedTool=null;
            targets.Clear();
            preview=null;
            heldTool=-1;
            resumeAt=0;
            scenarioHold=false;
            ClearAdvice();
            if (session!=null) RefreshTools();
            if (Dialog==Panel.None && !suspended) presentation?.Pause(false);
            return active;
        }

        // Input is captured through pointer-up so a cancelled press cannot release a box.
        /// <summary>Hit-tests the dev menu rows, dev trigger button, or the five garland buttons.</summary>
        int HitTool(Vector2 p)
        {
            bool Hit(RectTransform r)=>r && r.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(r,p);
            if(DebugOpen)
            {
                for(int i=0;i<debugRows.Length;i++) if(Hit(Face(debugRows[i]))) return i+10;
                return 9;
            }
            if(DebugTools && Hit(debugButton)) return 5;
            for(int i=0;i<5;i++) if(Hit(Face(buttons[i]))) return i;
            return -1;
        }

        /// <summary>Intercepts pointer events meant for tool buttons, armed targets, or the dev menu before box tapping.</summary>
        bool ToolInput(Pointer pointer,Vector2 point)
        {
            if (Busy) return true;
            if (pointer is Touchscreen touch && touch.primaryTouch.phase.ReadValue()==UnityEngine.InputSystem.TouchPhase.Canceled)
            { DismissTools(); hud.Cancel(); return true; }
            if(pointer.press.wasPressedThisFrame)
            {
                heldTool=HitTool(point);
                if(heldTool<0 && selectedTool.HasValue)
                {
                    string id=PickToolTarget(point);
                    if(id==null) DismissTools();
                    else if(!targets.Contains(id)) { feedback.Reject(); Say("Tap a glowing circle!"); }
                    else Activate(selectedTool.Value,id);
                    return true;
                }
                if (heldTool<0 && scenarioHold) { DismissTools(); return true; }
            }
            if (heldTool<0) return DebugOpen;
            if (pointer.press.wasReleasedThisFrame)
            {
                int index=heldTool;
                heldTool=-1;
                if(index!=HitTool(point)) return true;
                if(index>=5) DebugAction(index);
                else SelectTool((Tool)index);
            }
            return true;
        }

        // A ring can extend past a box collider. Count a touch anywhere on
        // the ring, while still allowing a tap on the rest of the box.
        /// <summary>Checks pulsing target ring proximity first, falling back to standard 3D box raycasting.</summary>
        string PickToolTarget(Vector2 point)
        {
            float radius=82*hud.GetComponent<Canvas>().scaleFactor;
            foreach(var id in targets)
            {
                Vector2 center=view.WorldToScreenPoint(presentation.GuideTarget(id,1));
                if((point-center).sqrMagnitude<=radius*radius) return id;
            }
            return presentation.Pick(view.ScreenPointToRay(point));
        }

        /// <summary>Toggles, immediately invokes (for Hint/Spyglass), or enters target-selection mode for <paramref name="t"/>.</summary>
        void SelectTool(Tool t)
        {
            if(selectedTool==t) { DismissTools(); return; }
            ClearAdvice();
            if(!Unlocked(t)) { Say("Opens on Level 2!"); return; }
            if(session.Locked(t) || session.Charges(t)==0)
            { Say(GameSession.Information(t) ? "You used your hint!" : "You already used a tool!"); return; }
            targets.Clear();
            selectedTool=null;

            // Information tools act immediately without picking a box.
            if(GameSession.Information(t)) { Activate(t,null); return; }

            // Collect eligible target boxes for targeted board-change tools.
            if(t==Tool.Stopper && session.StoppedBox==null) targets.UnionWith(session.PredictedCatches());
            else foreach(var b in State.Boxes) if(session.Eligible(t,b)) targets.Add(b.Id);
            if(targets.Count==0)
            {
                Say(t==Tool.Thimble ? "Find two matching toys at the front." :
                    t==Tool.Scissors ? "Scissors cut thread. No thread here yet!" : "No catch this time.");
                if(!Frozen) presentation.Pause(false);
                RefreshTools();
                return;
            }
            selectedTool=t;
            presentation.Pause(true);
            feedback.Click();
            Say(t==Tool.Thimble ? "Tap a circle to send just ONE toy!" :
                t==Tool.Scissors ? "Tap a circle to cut the thread!" : "Tap a circle to skip a catch.",
                float.PositiveInfinity);
            RefreshTools();
        }

        /// <summary>Applies <paramref name="t"/> through Core <see cref="GameSession.Use"/>, shows feedback, pauses briefly, and plays the flourish.</summary>
        void Activate(Tool t,string id)
        {
            var result=session.Use(t,id);
            if(!result.Accepted)
            {
                Say(t==Tool.Hint ? "Wait a bit, then try again!" : "Try another toy!");
                if(!Frozen) presentation.Pause(false);
                RefreshTools();
                return;
            }
            selectedTool=null;
            targets.Clear();
            scenarioHold=false;
            if (infinite && DebugTools) RefillTools();
            Deliver(t==Tool.Thimble);

            // Show tool-specific feedback and capture Hint/Spyglass tracking data.
            if(t==Tool.Hint)
            {
                advice=result.Target;
                adviceCount=State.Preview(advice).Count;
                adviceOccupancy=State.Occupancy;
                Say("Tap where the hand points!",float.PositiveInfinity);
            }
            else if(t==Tool.Thimble) Say("One toy goes. Friends stay!");
            else if(t==Tool.Scissors) Say("Snip! Now tap the toys.");
            else if(t==Tool.Spyglass) { preview=result; previewStart=Time.unscaledTime; Say(result.Message,5); }
            else Say(result.Message);

            // Briefly pause the conveyor while the 3D tool prop animates to the target.
            presentation.Pause(true);
            float duration=Definition(t)?.duration??.55f;
            resumeAt=Time.unscaledTime+duration;
            PlayTool(t,result.Target,duration);
        }

        /// <summary>Hides pooled floating marker pills starting at index <paramref name="from"/>.</summary>
        void HideMarkers(int from=0)
        {
            for(int i=from;i<markers.Count;i++) Face(markers[i]).gameObject.SetActive(false);
        }

        // Keep the internal dock IDs in the rules layer. The player sees the
        // actual first toy for a single release or the group for a suggested tap.
        /// <summary>Instantiates a reusable pointing-hand or pulsing-halo <see cref="TapGuide"/> on the tray layer.</summary>
        TapGuide CreateGuide(bool ring)
        {
            var obj=new GameObject(ring ? "Toy halo" : "Hint hand",
                typeof(RectTransform),typeof(CanvasRenderer));
            var guide=obj.AddComponent<TapGuide>();
            guide.ringOnly=ring;
            guide.raycastTarget=false;
            guide.rectTransform.SetParent(toolsRoot,false);
            guide.rectTransform.sizeDelta=Vector2.one*270;
            return guide;
        }

        /// <summary>Deactivates unused pooled target halo objects starting at index <paramref name="used"/>.</summary>
        void HideGuides(int used)
        {
            for(int i=used;i<halos.Count;i++)
                if(halos[i].gameObject.activeSelf) halos[i].gameObject.SetActive(false);
        }

        /// <summary>Positions the Hint pointing hand and pulsing circles over eligible target toys in screen space.</summary>
        void DrawToolGuides()
        {
            bool pointing=advice!=null && !Busy && !DebugOpen;
            int used=0;
            if(pointing)
            {
                if(!hintHand) hintHand=CreateGuide(false);
                hintHand.gameObject.SetActive(true);
                var group=presentation.GuideTarget(advice,adviceCount);
                hintHand.rectTransform.position=view.WorldToScreenPoint(group);
            }
            else if(hintHand && hintHand.gameObject.activeSelf) hintHand.gameObject.SetActive(false);

            // Reuse guide graphics when the player changes tools or cancels.
            if(!DebugOpen && selectedTool.HasValue)
            {
                foreach(var id in targets)
                {
                    if(used==halos.Count) halos.Add(CreateGuide(true));
                    var halo=halos[used++];
                    halo.accent=selectedTool==Tool.Scissors ? new Color32(255,211,63,255) : new Color32(85,255,207,255);
                    halo.gameObject.SetActive(true);
                    halo.rectTransform.position=view.WorldToScreenPoint(presentation.GuideTarget(id,1));
                }
            }
            HideGuides(used);
        }

        /// <summary>Updates toast expiry, room prop visibility, Spyglass preview badges, Stopper tags, and target halos.</summary>
        void LateUpdate()
        {
            if(session==null || !toolsRoot || !toolsRoot.gameObject.activeInHierarchy) return;
            if(Time.unscaledTime>=noticeUntil) Face(notice).gameObject.SetActive(false);
            bool lower=!hud.hint.transform.parent.gameObject.activeSelf && !Face(notice).gameObject.activeSelf &&
                !experiments && !DebugOpen;
            room.ShowLower(lower);

            // Local helper reuses or allocates a floating screen-space marker pill.
            int used=0;
            void Mark(Vector3 world,string value,Color color)
            {
                if(used==markers.Count) markers.Add(Chip(toolsRoot,"Target",0,0,114,77,38,false));
                var label=markers[used++];
                var rect=Face(label);
                rect.gameObject.SetActive(true);
                rect.position=view.WorldToScreenPoint(world);
                label.text=value;
                Tint(label,color);
            }

            var green=new Color(.05f,.53f,.44f);
            // Replay predicted Spyglass frames with moving species pills and +gain badges.
            if(preview!=null)
            {
                float tick=(Time.unscaledTime-previewStart)/.16f;
                int n=Mathf.Min((int)tick,preview.Frames.Count-1);
                var frame=preview.Frames[n];
                for(int i=0;i<frame.Capacity;i++)
                    if(frame.Slots[i] is Toy toy)
                        Mark(presentation.Layout.Point(i,n==preview.Frames.Count-1 ? 0 : tick-n)+Vector3.up*.6f,
                             toy.Species.ToString(),new Color(.12f,.45f,.62f,.72f));
                for(int i=0;i<frame.Boxes.Count;i++)
                {
                    var box=frame.Boxes[i];
                    int gain=box.Count-State.Boxes[i].Count;
                    if(gain>0) Mark(presentation.GuideTarget(box.Id,1),"+"+gain,green);
                }
                if(tick>=preview.Frames.Count) preview=null;
            }
            else if(!DebugOpen)
            {
                if(session.StoppedBox!=null) Mark(presentation.GuideTarget(session.StoppedBox,1),"Skip",new Color(.5f,.2f,.65f));
            }
            DrawToolGuides();
            HideMarkers(used);
        }

        /// <summary>Returns true while tool pauses, selection, previews, or dev overlays freeze simulation stepping.</summary>
        bool ToolsFrozen()
        {
            if(resumeAt>0 && Time.unscaledTime>=resumeAt && preview==null)
            {
                resumeAt=0;
                if(!Frozen) presentation.Pause(false);
                return true;
            }
            return Frozen;
        }

        /// <summary>Handles clicks on the developer Tools button and options drawer rows.</summary>
        void DebugAction(int index)
        {
            if(!DebugTools || !DevelopmentHud.Available) return;
            if(index==5)
            {
                DismissTools();
                debugPanel.gameObject.SetActive(true);
                presentation.Pause(true);
            }
            else if(index==10) unlock=!unlock;
            else if(index==11)
            {
                infinite=!infinite;
                if(infinite) RefillTools();
            }
            else if(index==12) experiments=!experiments;
            else if(index==13) { RefillTools(); DismissTools(); return; }
            else if(index>=14 && index<=20)
            {
                unlock=experiments=true;
                Load(3,false,index-14);
                return;
            }
            else { DismissTools(); return; }

            // Refresh toggle captions inside the open drawer.
            string[] labels={ "Unlock all · "+unlock,"Unlimited uses · "+infinite,
                "Experimental tools · "+experiments,"Refill charges","Test · Blocked stitch",
                "Test · Almost full","Test · Full belt","Test · Hint","Test · Thimble",
                "Test · Stopper","Test · Spyglass","Close" };
            for(int i=0;i<labels.Length;i++) debugRows[i].text=labels[i];
            RefreshTools();
        }

        // All fixtures start from the original stage-three recipe, independent of campaign seed.
        /// <summary>Sets up a reproducible paused board configuration for testing each power-up scenario.</summary>
        void PrepareScenario(int scenario)
        {
            void Tap(string box) { session.TryRelease(box); Deliver(); }
            if(scenario<=2)
            {
                foreach(var id in new[]{"A","B","C","D","E","F"}) Tap(id);
                for(int tick=0;tick<2;tick++) { session.Advance(State.Interval); Deliver(); }
                Tap("B");
                Tap("C");
                if(scenario==2) Tap("D");
                if(scenario==0) Tap("A");
            }
            else if(scenario>=5) { Tap("A"); Tap("B"); }
            presentation.Draw(State);
            scenarioHold=true;
            presentation.Pause(true);
            Say("Test paused · choose a tool or tap the board to resume.",float.PositiveInfinity);
        }
    }
}
