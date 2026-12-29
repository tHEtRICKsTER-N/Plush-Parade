using System.Linq;
using PlushParade.Core;
using UnityEngine;

namespace PlushParade
{
    /// <summary>
    /// Presenter translating Core <see cref="GameState"/> into HUD meter colors, warnings,
    /// stitch cues, tutorial glove placement, and result dialog copy.
    /// </summary>
    sealed class HudPresenter
    {
        /// <summary>HUD view receiving formatted text, colors, and dialog commands.</summary>
        readonly HudView hud;

        /// <summary>Main orthographic camera used to project 3D board targets into screen space.</summary>
        readonly Camera camera;

        /// <summary>Animated pointing hand shown during the opening level-1 tutorial.</summary>
        readonly TapGuide guide;

        /// <summary>Flags tracking whether the first-tap tutorial or first stitch explanation should be visible.</summary>
        bool tutorial, explained, showLink;

        /// <summary>Semantic meter and beacon colors for comfortable, warning, and full belt states.</summary>
        static readonly Color Mint = new Color32(94,217,184,255);
        static readonly Color Gold = new Color32(255,196,81,255);
        static readonly Color Coral = new Color32(239,113,129,255);

        /// <summary>Creates the presenter and attaches the hidden tutorial glove graphic under the safe area.</summary>
        public HudPresenter(HudView hud, Camera camera)
        {
            this.hud = hud;
            this.camera = camera;
            guide = new GameObject("Tutorial hand",typeof(RectTransform),typeof(CanvasRenderer)).AddComponent<TapGuide>();
            guide.transform.SetParent(hud.safe,false);
            guide.rectTransform.sizeDelta = new Vector2(300,340);
            guide.raycastTarget = false;
            guide.gameObject.SetActive(false);
        }

        /// <summary>Resets HUD title and tutorial state when entering a stage.</summary>
        public void Begin(int stage,bool fresh)
        {
            if (fresh) explained = false;
            tutorial = fresh;
            showLink = false;
            hud.level.text = $"Level {stage}";
            Dialog(Panel.None);
        }

        /// <summary>
        /// Updates the capacity gauge, warning pill, ready silhouettes, stitch cost badge,
        /// and tutorial hand from the latest <paramref name="state"/>.
        /// </summary>
        public void Refresh(GameState state,BoardPresenter board,bool accepted = false)
        {
            if (accepted) tutorial = showLink = false;

            // Choose status color and alert text based on remaining conveyor space.
            var color = state.Full ? Coral : state.Free<=2 || state.Blocked ? Gold : Mint;
            var alert = state.Full ? "Full · Wait" : state.Blocked ? "No room · Wait" :
                state.Free == 1 ? "1 space left" : state.Free == 2 ? "2 spaces left" : "";
            hud.Gauge($"{state.Occupancy}/{state.Capacity}",(float)state.Occupancy/state.Capacity,color,alert);
            board.Lamps(color);
            board.ClearCue();
            board.RefreshOutlines(state);
            hud.Thread("",Vector3.zero);

            // Position the tutorial hand over the first legal box until the player makes an accepted tap.
            guide.gameObject.SetActive(tutorial && !hud.card.gameObject.activeSelf);
            if (tutorial)
            {
                var first = state.Boxes.FirstOrDefault(b=>state.Preview(b.Id).Accepted);
                if (first != null)
                {
                    var target = board.GuideTarget(first.Id,state.Preview(first.Id).Count);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(hud.safe,
                        camera.WorldToScreenPoint(target),null,out var point);
                    guide.rectTransform.anchoredPosition = point;
                }
            }

            // Highlight any stitched pairs and show the combined cost badge when one sits at the front.
            foreach (var box in state.Boxes)
            {
                int start = 0;
                for (int i=0;i<box.Groups.Count;i++)
                {
                    var group = box.Groups[i];
                    if (group.StitchedToNext)
                    {
                        int count = group.Count + box.Groups[i+1].Count;
                        var point = board.Cue(box.Id,start,count,Gold);
                        if (start == 0)
                        {
                            hud.Thread(count.ToString(),camera.WorldToScreenPoint(point+Vector3.right*1.85f));
                            if (!explained) explained = showLink = true;
                        }
                    }
                    start += group.Count;
                }
            }
            hud.Guide(tutorial ? "Tap a box to send the outlined toys." :
                showLink ? "Stitched groups leave together. Make room for both." : "");
        }

        /// <summary>Populates and opens the requested modal dialog (or hides dialogs for <see cref="Panel.None"/>).</summary>
        public void Dialog(Panel panel)
        {
            guide.gameObject.SetActive(tutorial && panel==Panel.None);
            switch (panel)
            {
                case Panel.Pause:
                    hud.Show(panel,"Restart level?","You’ll lose your progress on this level.","Keep Playing","Restart",Gold);
                    break;
                case Panel.Won:
                    hud.Show(panel,"Level Complete!","All packed and ready to go!","Next Level","Replay",new Color32(244,163,184,255));
                    break;
                case Panel.Finale:
                    hud.Show(panel,"Parade complete!","More Levels Coming Soon!","Replay","Home",Gold);
                    break;
                case Panel.Lost:
                    hud.Show(panel,"Out of Space!","There wasn’t enough room for the next group.","Restart","",new Color32(201,182,228,255));
                    break;
                default:
                    hud.Show(panel,"","","","",Mint);
                    break;
            }
        }
    }
}
