using System.Collections.Generic;
using DG.Tweening;
using PlushParade.Core;
using UnityEngine;
using UnityEngine.UI;
using Tool = PlushParade.Core.Tool;

namespace PlushParade
{
    // Partial file: dynamic Button Garland ribbon construction, styling, and 3D tool activation flourishes.
    public sealed partial class GameBootstrap
    {
        /// <summary>Dynamic per-entry UI and prop lists sized directly from <see cref="PowerUpCatalog.tools"/>.</summary>
        readonly List<PowerUpDefinition> toolEntries = new();
        readonly List<Image> icons = new();
        readonly List<GarlandButton> cloth = new();
        readonly List<Transform> pieces = new();
        readonly Text[] stars = new Text[6];

        /// <summary>Ribbon backdrop behind the circular tool buttons.</summary>
        RectTransform ribbon;

        /// <summary>Active DOTween sequence animating the flying tool model and glint burst.</summary>
        Sequence flourish;

        /// <summary>True while running a developer test scenario (suppresses campaign win saving).</summary>
        bool testBoard;

        /// <summary>Creates the purple ribbon, dynamic stitched buttons from <see cref="catalog"/>, hidden 3D props, and six pooled burst stars.</summary>
        void MakeGarland()
        {
            toolEntries.Clear();
            buttons.Clear();
            icons.Clear();
            cloth.Clear();
            pieces.Clear();

            var band = Chip(toolsRoot, "", 0, 103, 750, 78, 26);
            ribbon = Face(band);
            Tint(band, new Color32(169, 135, 202, 255));
            var seam = Chip(ribbon, "", 0, 5, 740, 60, 26, false);
            Tint(seam, new Color32(208, 186, 234, 255));

            if (catalog && catalog.tools != null && catalog.tools.Count > 0)
            {
                foreach (var entry in catalog.tools)
                    if (entry) toolEntries.Add(entry);
            }

            for (int i = 0; i < toolEntries.Count; i++)
            {
                var def = toolEntries[i];
                var label = Chip(toolsRoot, Caption(def), 0, 116, 206, 206, 44);
                buttons.Add(label);
                var face = Face(label);
                face.GetComponent<Image>().enabled = false;
                var circle = Layer(face, "Stitched button");
                var gb = circle.gameObject.AddComponent<GarlandButton>();
                gb.raycastTarget = false;
                cloth.Add(gb);
                var image = Layer(face, "Enamel").gameObject.AddComponent<Image>();
                icons.Add(image);
                image.raycastTarget = false;
                image.preserveAspect = true;
                image.sprite = def.icon;
                image.enabled = image.sprite;
                label.rectTransform.SetAsLastSibling();

                Transform spawned = null;
                if (def.model)
                {
                    var model = Instantiate(def.model, transform);
                    model.SetActive(false);
                    spawned = model.transform;
                }
                pieces.Add(spawned);
            }

            for (int i = 0; i < stars.Length; i++)
            {
                stars[i] = Chip(toolsRoot, "+", 0, 0, 62, 62, 56, false);
                Face(stars[i]).GetComponent<Image>().enabled = false;
                stars[i].color = i % 2 == 0 ? new Color32(255, 234, 125, 255) : Color.white;
                Face(stars[i]).gameObject.SetActive(false);
            }
        }

        /// <summary>Updates one garland button's colors, icon tint, lock/spent state, and charge badge (or fallback caption).</summary>
        void StyleButton(int i, float size, bool enabled, bool chosen, bool locked)
        {
            var def = toolEntries[i];
            var text = buttons[i];
            int charges = session.Charges(def.tool);
            cloth[i].Style(def.buttonFill, def.buttonEdge, enabled, chosen, locked, charges == 0);
            var image = icons[i];
            image.color = enabled ? Color.white : new Color(.7f, .68f, .75f, .72f);
            image.rectTransform.sizeDelta = Vector2.one * (-size * .255f);
            image.rectTransform.anchoredPosition = new Vector2(-.025f, .052f) * size;
            text.rectTransform.sizeDelta = Vector2.one * size * .36f;
            text.rectTransform.anchoredPosition = new Vector2(.34f, -.309f) * size;
            text.text = charges.ToString();
            if (!image.enabled)
            {
                text.text = Caption(def);
                text.rectTransform.anchoredPosition = Vector2.zero;
                text.rectTransform.sizeDelta = new Vector2(size - 14, 78);
            }
        }

        /// <summary>Kills any active tool flourish animation and hides all 3D tool models and star sprites.</summary>
        void EndFlourish()
        {
            flourish?.Kill();
            flourish = null;
            foreach (var model in pieces) if (model) model.gameObject.SetActive(false);
            foreach (var star in stars) if (star) Face(star).gameObject.SetActive(false);
        }

        /// <summary>
        /// Plays the tool audio cue, punches its button icon, flies the 3D prop to the target box
        /// (including articulated blade halves on Scissors), and bursts six UI stars on impact.
        /// </summary>
        void PlayTool(PowerUpDefinition def, string box, float duration)
        {
            EndFlourish();
            int i = toolEntries.IndexOf(def);
            if (i < 0) return;
            Tool t = def.tool;
            feedback.ToolCue(def.sound);
            feedback.StopShake();
            var icon = icons[i].rectTransform;
            icon.DOKill(true);
            icon.DOPunchScale(Vector3.one * .17f, .34f, 2).SetId(this);
            if (string.IsNullOrEmpty(box)) return;

            var target = presentation.GuideTarget(box, t == Tool.Hint ? Mathf.Max(1, adviceCount) : 1);
            Vector3 screen = view.WorldToScreenPoint(target);
            screen.z = 8;
            Vector3 point = view.ScreenToWorldPoint(screen);
            Vector3 start = icon.position;
            start.z = 8;
            var model = pieces[i];
            flourish = DOTween.Sequence().SetId(this);

            if (model)
            {
                model.gameObject.SetActive(true);
                model.position = view.ScreenToWorldPoint(start);
                model.rotation = view.transform.rotation * Quaternion.Euler(0, 180, t == Tool.Scissors ? -42 : 18);
                model.localScale = Vector3.one * .04f;
                if (t == Tool.Scissors)
                {
                    foreach (Transform half in model)
                    {
                        if (half.name == "Pivot") continue;
                        float sign = half.name == "East" ? 1 : -1;
                        half.localRotation = Quaternion.Euler(0, 0, -7 * sign);
                        flourish.Insert(duration * .34f, half.DOLocalRotate(Vector3.forward * (17 * sign), duration * .15f).SetEase(Ease.InQuad));
                        flourish.Insert(duration * .56f, half.DOLocalRotate(Vector3.zero, duration * .21f));
                    }
                }
                float reach = def.modelScale > .1f ? def.modelScale : 1.28f;
                flourish.Insert(0, model.DOMove(point, duration * .43f).SetEase(Ease.OutCubic));
                flourish.Insert(0, model.DOScale(reach, duration * .45f).SetEase(Ease.OutBack));
                flourish.Insert(0, model.DORotateQuaternion(view.transform.rotation * Quaternion.Euler(0, 180, t == Tool.Scissors ? 9 : -8), duration * .54f));
                flourish.Insert(duration * .46f, model.DOPunchPosition(view.transform.up * (t == Tool.Thimble ? .48f : .18f), duration * .27f, 2));
                flourish.Insert(duration * .72f, model.DOScale(.01f, duration * .28f).SetEase(Ease.InBack));
            }

            for (int j = 0; j < stars.Length; j++)
            {
                var star = Face(stars[j]);
                star.gameObject.SetActive(true);
                star.localScale = Vector3.zero;
                star.position = new Vector3(screen.x, screen.y, 0);
                float angle = j * 60 + 15;
                star.localRotation = Quaternion.Euler(0, 0, angle);
                var dir = Quaternion.Euler(0, 0, angle) * Vector3.right;
                flourish.Insert(duration * .39f, star.DOScale(j % 2 == 0 ? 1 : .75f, duration * .22f));
                flourish.Insert(duration * .39f, star.DOMove(star.position + dir * 151 * hud.GetComponent<Canvas>().scaleFactor, duration * .59f).SetEase(Ease.OutQuad));
                flourish.Insert(duration * .72f, star.DOScale(0, duration * .27f));
            }
            flourish.OnComplete(() => { if (model) model.gameObject.SetActive(false); foreach (var star in stars) Face(star).gameObject.SetActive(false); });
        }
    }
}
