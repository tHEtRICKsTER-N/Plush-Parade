using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace PlushParade
{
    /// <summary>Identifies which modal dialog card is currently open over the board.</summary>
    public enum Panel { None, Pause, Won, Lost, Finale }

    /// <summary>Logical HUD button action returned from pointer-down and pointer-up tracking.</summary>
    public enum Key
    {
        None, Restart, Primary, Secondary, Outside, Win
    }

    /// <summary>
    /// Three-frame sprite button wrapper (rest, pressed, rebound) with vertical content offset animation.
    /// </summary>
    [Serializable]
    public class CandyButton
    {
        /// <summary>Button background Image swapped across rest/pressed/rebound sprites.</summary>
        [Tooltip("Image component displaying the rest, pressed, and rebound button sprites.")]
        public Image face;

        /// <summary>Inner content container shifted slightly down/up to match each sprite pose.</summary>
        [Tooltip("Child transform shifted vertically during pressed and rebound frames.")]
        public RectTransform content;

        /// <summary>Three sprite frames: [0] rest, [1] pressed, [2] rebound.</summary>
        [Tooltip("Three button sprites in order: Rest, Pressed, Rebound.")]
        public Sprite[] frames;

        /// <summary>Returns true if the button is visible and <paramref name="p"/> lies inside its screen rectangle.</summary>
        public bool Contains(Vector2 p) => face.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(face.rectTransform,p);

        /// <summary>Applies sprite frame 0 (rest), 1 (pressed), or 2 (rebound) and shifts the inner content.</summary>
        public void Pose(int frame)
        {
            face.sprite = frames[frame];
            content.anchoredPosition = Vector2.up*(frame == 1 ? -9 : frame == 2 ? 12 : 9);
        }
    }

    /// <summary>
    /// Owns all gameplay HUD prefab references, portrait safe-area layout, occupancy meter tweening,
    /// modal dialog animations, confetti bursts, and button press/release sequencing.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [Header("Portrait layout")]
        /// <summary>Safe-area root constraining all gameplay HUD widgets inside screen cutouts.</summary>
        [Tooltip("The safe frame contains the HUD. Its children follow the device cutout and aspect ratio.")]
        public RectTransform safe;

        /// <summary>Top in-play header bar containing level pill, occupancy meter, and pause button.</summary>
        [Tooltip("Top bar containing the level badge, meter, and pause/restart button.")]
        public RectTransform bar;

        /// <summary>Centered modal dialog card shown on win, loss, finale, or pause.</summary>
        [Tooltip("Modal dialog card container for results and prompts.")]
        public RectTransform card;

        /// <summary>Floating stitch-cost badge positioned beside the front stitched group.</summary>
        [Tooltip("Floating badge showing the required slots for an exposed stitched pair.")]
        public RectTransform badge;

        /// <summary>Background header band extending behind the top safe-area notch/cutout.</summary>
        [Tooltip("Colored header strip stretching behind top device cutouts.")]
        public RectTransform header;

        /// <summary>Sliced pill sprite reused by the progress meter and runtime buttons.</summary>
        [Tooltip("Sliced pill sprite shared by the progress meter and runtime controls.")]
        public Image groove;

        /// <summary>Gameplay and dialog text labels.</summary>
        [Tooltip("Top bar stage label (e.g., Level 1).")]
        public Text level;
        [Tooltip("Conveyor occupancy text readout (e.g., 4/20).")]
        public Text meter;
        [Tooltip("Short status alert shown beneath the meter when nearly full or blocked.")]
        public Text warning;
        [Tooltip("Bottom guidance text strip for tutorial and stitch cues.")]
        public Text hint;
        [Tooltip("Number displayed inside the floating stitch cost badge.")]
        public Text cost;
        [Tooltip("Modal dialog heading text.")]
        public Text title;
        [Tooltip("Modal dialog descriptive body text.")]
        public Text message;
        [Tooltip("Label inside the primary modal button.")]
        public Text primaryLabel;
        [Tooltip("Label inside the secondary modal button.")]
        public Text secondaryLabel;

        /// <summary>Meter fill, modal dim scrim, dialog ribbon banner, and result portrait images.</summary>
        [Tooltip("Sliced fill bar inside the conveyor occupancy groove.")]
        public Image fill;
        [Tooltip("Darkened background scrim behind open modal dialogs.")]
        public Image shade;
        [Tooltip("Colored header ribbon across the top of the modal dialog.")]
        public Image banner;
        [Tooltip("Illustration displayed above the modal card on win, loss, and finale.")]
        public Image portrait;

        /// <summary>Illustration sprites for win, loss, and campaign finale dialogs.</summary>
        [Tooltip("Result portraits in order of win, loss and campaign completion.")]
        public Sprite[] portraits;

        /// <summary>Confetti RectTransforms animated across the screen on victory.</summary>
        [Tooltip("Reusable pieces for the win animation. Feedback expands the pool at startup.")]
        public RectTransform[] confetti;

        /// <summary>Diagonal stripe overlay enabled when the conveyor meter reaches 100%.</summary>
        [Tooltip("Animated stripe mask shown inside the meter when the belt is full.")]
        public GameObject stripes;

        /// <summary>Active dialog reveal sequence and meter/badge pulse tween.</summary>
        Sequence reveal;
        Tween pulse;

        [Header("Input")]
        /// <summary>Top-right Pause/Restart button.</summary>
        [Tooltip("Restart opens Pause. Primary and secondary follow the visible result dialog.")]
        public CandyButton restart;
        /// <summary>Primary action button on modal dialogs (e.g. Next Level, Restart, Replay).</summary>
        [Tooltip("Primary modal action button.")]
        public CandyButton primary;
        /// <summary>Secondary action button on modal dialogs (e.g. Replay, Home).</summary>
        [Tooltip("Secondary modal action button.")]
        public CandyButton secondary;

        /// <summary>True briefly while a button rebound animation plays before dispatching its action.</summary>
        public bool Locked { get; private set; }

        /// <summary>Currently held button control and corresponding logical key.</summary>
        CandyButton held;
        Key key;

        /// <summary>Active meter fill tween and cached target ratio to prevent redundant restarts.</summary>
        Tween gauge;
        float target = -1;

        /// <summary>Optional runtime FPS/WIN widget helper present only in development builds.</summary>
        DevelopmentHud development;

        /// <summary>Attaches runtime <see cref="DevelopmentHud"/> controls when running a development build.</summary>
        void Awake()
        {
            if (!DevelopmentHud.Available) return;
            development = gameObject.AddComponent<DevelopmentHud>();
            development.Setup(this);
        }

        /// <summary>Current animated occupancy fill ratio (0..1).</summary>
        float progress;

        /// <summary>Disables automatic CanvasScaler and applies the shared <see cref="PortraitFrame"/> scale and safe-area anchors.</summary>
        public void Fit(PortraitFrame frame)
        {
            // Controls and board share a scale even on asymmetric cutouts.
            GetComponent<CanvasScaler>().enabled = false;
            GetComponent<Canvas>().scaleFactor = frame.Scale;
            safe.anchorMin = frame.Safe.min / frame.ScreenSize;
            safe.anchorMax = frame.Safe.max / frame.ScreenSize;
            float inset = frame.ScreenSize.y - frame.Safe.yMax;
            header.sizeDelta = new Vector2(0, 242 + inset / frame.Scale);
        }

        /// <summary>Resizes the sliced occupancy fill capsule to represent <paramref name="value"/> (0..1).</summary>
        void SetProgress(float value)
        {
            progress = Mathf.Clamp01(value);
            fill.enabled = progress > 0;
            float width = (groove.rectTransform.rect.width - 12) * progress;
            // A single occupied slot may be narrower than a full-height cap.
            float diameter = Mathf.Min(28,width);
            fill.rectTransform.sizeDelta = new Vector2(width,diameter);
            if (diameter > 0) fill.pixelsPerUnitMultiplier = fill.sprite.rect.height / diameter;
            stripes.SetActive(progress >= 1);
        }

        /// <summary>Updates occupancy text, bar tint, warning alert pill, and smoothly tweens the bar fill.</summary>
        public void Gauge(string value,float ratio,Color tint,string alert)
        {
            meter.text = value;
            fill.color = tint;

            if (ratio == 0)
            {
                gauge?.Kill();
                target = 0;
                SetProgress(0);
            }
            if (target != ratio)
            {
                target = ratio;
                gauge?.Kill();
                gauge = DOTween.To(()=>progress,SetProgress,ratio,.15f).SetId(this);
            }
            warning.transform.parent.gameObject.SetActive(alert.Length>0);
            warning.text = alert;
        }

        /// <summary>Shows or hides the bottom hint strip with the supplied message.</summary>
        public void Guide(string text)
        {
            hint.transform.parent.gameObject.SetActive(text.Length>0);
            hint.text = text;
        }

        /// <summary>Shows or hides the floating stitch-cost badge at screen position <paramref name="screen"/>.</summary>
        public void Thread(string label,Vector3 screen)
        {
            badge.gameObject.SetActive(label.Length>0);
            badge.position = screen;
            cost.text = label;
        }

        /// <summary>Pulses the capacity meter and stitch badge to emphasize an unaffordable stitched tap.</summary>
        public void Flash(string text)
        {
            cost.text = text;
            pulse?.Kill();
            meter.transform.localScale = Vector3.one;
            pulse = meter.transform.DOPunchScale(Vector3.one*.18f,.35f,3).SetId(this);
            badge.DOKill();
            badge.localScale = Vector3.one;
            badge.DOPunchScale(Vector3.one*.3f,.35f,3).SetId(this);
        }

        /// <summary>Opens or hides the modal result/pause dialog, animating scrim fade, portrait pop, card scale, and win confetti.</summary>
        public void Show(Panel panel,string heading,string body,string yes,string no,Color color)
        {
            Cancel();
            bool open = panel != Panel.None;
            bar.gameObject.SetActive(!open || panel == Panel.Pause);
            header.gameObject.SetActive(bar.gameObject.activeSelf);
            if (development) development.Win.face.gameObject.SetActive(!open);
            shade.gameObject.SetActive(open);
            card.gameObject.SetActive(open);
            reveal?.Kill();
            foreach (var bit in confetti) bit.gameObject.SetActive(false);
            if (!open) return;

            // Show the matching illustration above non-pause dialogs and fade in the dim scrim.
            portrait.gameObject.SetActive(panel != Panel.Pause);
            portrait.sprite = portraits[panel == Panel.Lost ? 1 : panel == Panel.Finale ? 2 : 0];
            reveal = DOTween.Sequence().SetId(this).SetUpdate(true);
            var dim = shade.color;
            dim.a = 0;
            shade.color = dim;
            reveal.Insert(0,DOTween.To(()=>shade.color.a,a=>{ dim.a=a; shade.color=dim; },.47f,.16f));
            if (panel != Panel.Pause)
            {
                portrait.transform.localScale = Vector3.zero;
                reveal.Insert(.15f,portrait.transform.DOScale(1,.31f).SetEase(Ease.OutBack));
            }

            // Launch staggered parabolic confetti arcs from both screen sides on victory/finale.
            if (panel == Panel.Won || panel == Panel.Finale)
            {
                float width = safe.rect.width, height = safe.rect.height;
                for (int i=0;i<confetti.Length;i++)
                {
                    var bit = confetti[i];
                    bit.gameObject.SetActive(true);
                    float side = i%2==0 ? -1 : 1;
                    float travel = .17f + (i*37%61)*.01f;
                    float rise = .31f + (i*53%36)*.01f;
                    bit.localPosition = new Vector3(side*width*.53f,-height*.14f);
                    reveal.Insert(.023f*(i%11),DOVirtual.Float(0,1,1.32f+.09f*(i%7),t =>
                    {
                        float x = side*(.53f-travel*t*(2-t));
                        float y = -.14f + rise*4*t*(1-t) - .49f*t*t;
                        bit.localPosition = new Vector3(x*width+12*Mathf.Sin(t*16),y*height);
                        bit.localRotation = Quaternion.Euler(0,720*t,side*(travel*180+540*t));
                    }).SetEase(Ease.Linear));
                }
            }

            // Populate text and center the primary button when no secondary button is shown.
            title.text = heading;
            banner.color = color;
            message.text = body;
            primaryLabel.text = yes;
            secondaryLabel.text = no;
            secondary.face.gameObject.SetActive(no.Length>0);
            primary.face.rectTransform.anchoredPosition = new Vector2(no.Length>0 ? 180 : 0,-207);
            card.localScale = Vector3.one*.85f;
            reveal.Insert(0,card.DOScale(1,.26f).SetEase(Ease.OutBack));
        }

        /// <summary>Returns true if screen point <paramref name="point"/> overlaps HUD panels so background props ignore the tap.</summary>
        public bool CoversDecoration(Vector2 point)
        {
            bool Hit(RectTransform rect) => rect.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(rect,point);
            return Hit(header) || Hit(badge) || Hit((RectTransform)hint.transform.parent)
                || Hit((RectTransform)warning.transform.parent);
        }

        /// <summary>Tests HUD buttons on pointer-down, switches the hit button to its pressed pose, and returns its <see cref="Key"/>.</summary>
        public Key Down(Vector2 p,Panel panel)
        {
            if (Locked) return Key.None;
            if (panel != Panel.None)
            {
                if (primary.Contains(p)) key = Key.Primary;
                else if (secondary.Contains(p)) key = Key.Secondary;
                else if (!RectTransformUtility.RectangleContainsScreenPoint(card,p)) key = Key.Outside;
            }
            else if (restart.Contains(p)) key = Key.Restart;
            else if (development && development.Win.Contains(p)) key = Key.Win;
            held = key == Key.Primary ? primary : key == Key.Secondary ? secondary :
                key == Key.Win ? development.Win :
                key == Key.Restart ? restart : null;
            held?.Pose(1);
            return key;
        }

        /// <summary>Cancels a pressed button if the pointer drifts off its hit area.</summary>
        public void Drag(Vector2 p)
        {
            if (held != null && !held.Contains(p)) Cancel();
        }

        /// <summary>Plays the brief press-rebound animation before invoking <paramref name="submit"/> with the confirmed <see cref="Key"/>.</summary>
        public void Up(Vector2 p,Action<Key> submit)
        {
            Drag(p);
            var action = key;
            var button = held;
            held = null;
            key = Key.None;
            if (button == null)
            {
                if (action == Key.Outside && !RectTransformUtility.RectangleContainsScreenPoint(card,p)) submit(action);
                return;
            }
            Locked = true;
            DOTween.Sequence().SetUpdate(true).SetId(this)
                .AppendInterval(.04f).AppendCallback(()=>button.Pose(2))
                .AppendInterval(.105f).AppendCallback(() =>
                {
                    button.Pose(0);
                    Locked = false;
                    submit(action);
                });
        }

        /// <summary>Releases any held button back to its rest pose without firing an action.</summary>
        public void Cancel()
        {
            held?.Pose(0);
            held = null;
            key = Key.None;
        }

        /// <summary>Kills all DOTween animations targeting this HUD view.</summary>
        void OnDestroy() => DOTween.Kill(this);
    }
}
