using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace PlushParade
{
    public enum Panel { None, Pause, Won, Lost, Finale }
    public enum Key
    {
        None, Restart, Primary, Secondary, Outside, Win
    }

    [Serializable]
    public class CandyButton
    {
        public Image face;
        public RectTransform content;
        public Sprite[] frames;
        public bool Contains(Vector2 p) => face.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(face.rectTransform,p);
        public void Pose(int frame)
        {
            face.sprite = frames[frame];
            content.anchoredPosition = Vector2.up*(frame == 1 ? -9 : frame == 2 ? 12 : 9);
        }
    }

    public sealed class HudView : MonoBehaviour
    {
        [Header("Portrait layout")]
        [Tooltip("The safe frame contains the HUD. Its children follow the device cutout and aspect ratio.")]
        public RectTransform safe, bar, card, badge, header;
        [Tooltip("Sliced pill sprite shared by the progress meter and runtime controls.")]
        public Image groove;
        public Text level, meter, warning, hint, cost, title, message, primaryLabel, secondaryLabel;
        public Image fill, shade, banner, portrait;
        [Tooltip("Result portraits in order of win, loss and campaign completion.")]
        public Sprite[] portraits;
        [Tooltip("Reusable pieces for the win animation. Feedback expands the pool at startup.")]
        public RectTransform[] confetti;
        public GameObject stripes;
        Sequence reveal;
        Tween pulse;
        [Header("Input")]
        [Tooltip("Restart opens Pause. Primary and secondary follow the visible result dialog.")]
        public CandyButton restart, primary, secondary;
        public bool Locked { get; private set; }
        CandyButton held;
        Key key;
        Tween gauge;
        float target = -1;

        DevelopmentHud development;

        void Awake()
        {
            if (!DevelopmentHud.Available) return;
            development = gameObject.AddComponent<DevelopmentHud>();
            development.Setup(this);
        }

        float progress;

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

        public void Guide(string text)
        {
            hint.transform.parent.gameObject.SetActive(text.Length>0);
            hint.text = text;
        }

        public void Thread(string label,Vector3 screen)
        {
            badge.gameObject.SetActive(label.Length>0);
            badge.position = screen;
            cost.text = label;
        }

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

        public bool CoversDecoration(Vector2 point)
        {
            bool Hit(RectTransform rect) => rect.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(rect,point);
            return Hit(header) || Hit(badge) || Hit((RectTransform)hint.transform.parent)
                || Hit((RectTransform)warning.transform.parent);
        }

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

        public void Drag(Vector2 p)
        {
            if (held != null && !held.Contains(p)) Cancel();
        }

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

        public void Cancel()
        {
            held?.Pose(0);
            held = null;
            key = Key.None;
        }

        void OnDestroy() => DOTween.Kill(this);
    }
}
