using System;
using System.Collections.Generic;
using System.Linq;
using PlushParade.Core;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Editor
{
    // Partial file: Power-Ups Catalog CRUD tab inside the Level Dashboard.
    public sealed partial class LevelStudio
    {
        [SerializeField] PowerUpCatalog powerUpCatalog;
        [SerializeField] PowerUpDefinition selectedPowerUp;
        [SerializeField] string powerSearch = "";
        Vector2 powerListScroll, powerDetailScroll;

        // ---------- Public Power-Up CRUD helpers (covered by Edit Mode tests) ----------

        /// <summary>Creates a standalone <see cref="PowerUpDefinition"/> asset and appends it to <paramref name="catalog"/>.</summary>
        public static PowerUpDefinition CreatePowerUpAsset(PowerUpCatalog catalog, Core.Tool tool = Core.Tool.Hint, string folder = "Assets/_PlushParade/PowerUps")
        {
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/_PlushParade", "PowerUps");
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{tool}.asset");
            var asset = CreateInstance<PowerUpDefinition>();
            asset.tool = tool;
            asset.caption = tool.ToString();
            asset.stage = 2;
            asset.charges = 1;
            asset.enabled = true;
            asset.duration = .55f;
            asset.modelScale = tool == Core.Tool.Thimble ? 1.05f : 1.28f;
            AssetDatabase.CreateAsset(asset, path);
            if (catalog)
            {
                Undo.RecordObject(catalog, "Add Power-Up");
                catalog.tools.Add(asset);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        /// <summary>Duplicates <paramref name="source"/> into a new standalone asset inserted right after <paramref name="source"/>.</summary>
        public static PowerUpDefinition DuplicatePowerUpAsset(PowerUpCatalog catalog, PowerUpDefinition source)
        {
            if (!source) return null;
            string sourcePath = AssetDatabase.GetAssetPath(source);
            string folder = string.IsNullOrEmpty(sourcePath)
                ? "Assets/_PlushParade/PowerUps"
                : System.IO.Path.GetDirectoryName(sourcePath).Replace('\\', '/');
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{source.name} Copy.asset");
            var copy = Instantiate(source);
            copy.caption = (string.IsNullOrWhiteSpace(source.caption) ? source.name : source.caption) + " Copy";
            AssetDatabase.CreateAsset(copy, path);
            if (catalog)
            {
                Undo.RecordObject(catalog, "Duplicate Power-Up");
                int idx = catalog.tools.IndexOf(source);
                if (idx >= 0) catalog.tools.Insert(idx + 1, copy);
                else catalog.tools.Add(copy);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
            AssetDatabase.SaveAssetIfDirty(copy);
            return copy;
        }

        /// <summary>Reorders a power-up inside <paramref name="catalog"/> by <paramref name="delta"/>.</summary>
        public static bool MovePowerUp(PowerUpCatalog catalog, int index, int delta)
        {
            if (!catalog || index < 0 || index >= catalog.tools.Count) return false;
            int dest = index + delta;
            if (dest < 0 || dest >= catalog.tools.Count) return false;
            Undo.RecordObject(catalog, "Reorder Power-Up");
            var item = catalog.tools[index];
            catalog.tools.RemoveAt(index);
            catalog.tools.Insert(dest, item);
            EditorUtility.SetDirty(catalog);
            return true;
        }

        /// <summary>Removes a power-up from <paramref name="catalog"/>, optionally deleting its asset file.</summary>
        public static bool RemovePowerUp(PowerUpCatalog catalog, int index, bool deleteAssetFile)
        {
            if (!catalog || index < 0 || index >= catalog.tools.Count) return false;
            var asset = catalog.tools[index];
            Undo.RecordObject(catalog, "Remove Power-Up");
            catalog.tools.RemoveAt(index);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
            if (deleteAssetFile && asset)
            {
                string path = AssetDatabase.GetAssetPath(asset);
                if (!string.IsNullOrEmpty(path)) AssetDatabase.DeleteAsset(path);
            }
            return true;
        }

        // ---------- Power-Ups Dashboard UI ----------

        void DrawPowerUpsTab(float w, float h)
        {
            if (!powerUpCatalog)
            {
                powerUpCatalog = AssetDatabase.LoadAssetAtPath<PowerUpCatalog>(PowerUpCatalog.DefaultPath);
                if (powerUpCatalog && !selectedPowerUp) selectedPowerUp = powerUpCatalog.tools.FirstOrDefault(p => p);
            }
            float sidebarW = 266;
            Rect sidebar = new(12, 68, sidebarW, h - 80);
            Rect detail = new(sidebar.xMax + 12, 68, w - sidebarW - 36, h - 80);

            Tile(sidebar, Paper, 14);
            float sx = sidebar.x + 12, sy = sidebar.y + 12, sw = sidebar.width - 24;
            int count = powerUpCatalog ? powerUpCatalog.Count : 0;
            Label(new Rect(sx, sy, sw - 114, 26), $"POWER-UPS ({count})", 12, Muted, true);
            if (Button(new Rect(sx + sw - 110, sy - 2, 110, 28), "+ New Tool ▾", Mint, "Create a new PowerUpDefinition bound to a Core rule"))
            {
                if (!powerUpCatalog) ShowNotification(new GUIContent("Assign a PowerUpCatalog first"));
                else
                {
                    var menu = new GenericMenu();
                    foreach (Core.Tool tool in Enum.GetValues(typeof(Core.Tool)))
                    {
                        var captured = tool;
                        menu.AddItem(new GUIContent(captured.ToString()), false, () =>
                        {
                            selectedPowerUp = CreatePowerUpAsset(powerUpCatalog, captured);
                            ShowNotification(new GUIContent("Created " + selectedPowerUp.caption));
                            Repaint();
                        });
                    }
                    menu.ShowAsContext();
                }
            }
            sy += 32;
            Label(new Rect(sx, sy, 44, 18), "Search", 10, Muted, true);
            powerSearch = EditorGUI.TextField(new Rect(sx + 44, sy - 1, sw - 44, 19), powerSearch, EditorStyles.toolbarSearchField);
            sy += 28;

            var entries = new List<(int index, PowerUpDefinition asset)>();
            if (powerUpCatalog)
            {
                string filter = (powerSearch ?? "").Trim().ToLowerInvariant();
                for (int i = 0; i < powerUpCatalog.tools.Count; i++)
                {
                    var p = powerUpCatalog.tools[i];
                    if (string.IsNullOrEmpty(filter) ||
                        (p && ((p.caption ?? "").ToLowerInvariant().Contains(filter) || p.name.ToLowerInvariant().Contains(filter) || p.tool.ToString().ToLowerInvariant().Contains(filter))))
                        entries.Add((i, p));
                }
            }

            float bottomH = 40;
            Rect listView = new(sx, sy, sw, sidebar.yMax - sy - bottomH - 12);
            float cardH = 54;
            powerListScroll = GUI.BeginScrollView(listView, powerListScroll, new Rect(0, 0, sw - 16, Math.Max(listView.height, entries.Count * (cardH + 6))));
            for (int r = 0; r < entries.Count; r++)
            {
                var (idx, def) = entries[r];
                Rect card = new(0, r * (cardH + 6), sw - 16, cardH);
                bool active = def && def == selectedPowerUp;
                Tile(card, active ? "E7D9FF" : Sand, 9);

                Rect swatch = new(card.x + 8, card.y + 7, 40, 40);
                if (def)
                {
                    Tile(swatch, ColorUtility.ToHtmlStringRGB(def.buttonEdge), 20);
                    Tile(new Rect(swatch.x + 3, swatch.y + 3, 34, 34), ColorUtility.ToHtmlStringRGB(def.buttonFill), 17);
                    if (def.icon && def.icon.texture) GUI.DrawTexture(new Rect(swatch.x + 7, swatch.y + 7, 26, 26), def.icon.texture, ScaleMode.ScaleToFit);
                }

                if (!def)
                {
                    Label(new Rect(card.x + 56, card.y + 16, card.width - 64, 20), "Missing asset", 12, ErrDot, true);
                }
                else
                {
                    Tile(new Rect(card.xMax - 18, card.y + 10, 10, 10), !def.enabled ? Muted : def.experimental ? WarnDot : OKDot, 5);
                    Label(new Rect(card.x + 56, card.y + 7, card.width - 80, 20), string.IsNullOrWhiteSpace(def.caption) ? def.name : def.caption, 12, Ink, true);
                    string exp = def.experimental ? " · Exp" : "";
                    string off = def.enabled ? "" : " · Off";
                    Label(new Rect(card.x + 56, card.y + 28, card.width - 64, 18), $"L{def.stage}+ · ×{def.charges} · {def.tool}{exp}{off}", 10, Muted, true);
                }
                EditorGUIUtility.AddCursorRect(card, MouseCursor.Link);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none) && def) selectedPowerUp = def;
            }
            GUI.EndScrollView();

            int selIdx = powerUpCatalog && selectedPowerUp ? powerUpCatalog.tools.IndexOf(selectedPowerUp) : -1;
            float by = sidebar.yMax - bottomH;
            float bw = (sw - 18) / 4f;
            if (Button(new Rect(sx, by, bw, 30), "↑", Sand, "Move earlier on the Button Garland ribbon", selIdx > 0))
            {
                MovePowerUp(powerUpCatalog, selIdx, -1);
                GUIUtility.ExitGUI();
            }
            if (Button(new Rect(sx + bw + 6, by, bw, 30), "↓", Sand, "Move later on the Button Garland ribbon", selIdx >= 0 && selIdx < count - 1))
            {
                MovePowerUp(powerUpCatalog, selIdx, 1);
                GUIUtility.ExitGUI();
            }
            if (Button(new Rect(sx + (bw + 6) * 2, by, bw, 30), "Dup", Paper, "Duplicate into a new PowerUpDefinition", selectedPowerUp != null))
            {
                selectedPowerUp = DuplicatePowerUpAsset(powerUpCatalog, selectedPowerUp);
                GUIUtility.ExitGUI();
            }
            if (Button(new Rect(sx + (bw + 6) * 3, by, bw, 30), "Del", Danger, "Remove or delete selected power-up", selIdx >= 0))
            {
                int choice = EditorUtility.DisplayDialogComplex(
                    $"Remove Power-Up '{selectedPowerUp.caption}'",
                    "Choose whether to only remove it from PowerUpCatalog or also delete its .asset file from disk.",
                    "Remove from Catalog", "Cancel", "Remove & Delete File");
                if (choice != 1)
                {
                    RemovePowerUp(powerUpCatalog, selIdx, choice == 2);
                    selectedPowerUp = powerUpCatalog.Count > 0 ? powerUpCatalog.tools[Mathf.Clamp(selIdx, 0, powerUpCatalog.Count - 1)] : null;
                }
                GUIUtility.ExitGUI();
            }

            // Right detail pane
            Tile(detail, Paper, 14);
            float dx = detail.x + 22, dy = detail.y + 18, dw = detail.width - 44;

            Label(new Rect(dx, dy, 128, 22), "PowerUpCatalog", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            var nextCat = (PowerUpCatalog)EditorGUI.ObjectField(new Rect(dx + 128, dy, Math.Min(260, dw - 340), 20), powerUpCatalog, typeof(PowerUpCatalog), false);
            if (EditorGUI.EndChangeCheck())
            {
                powerUpCatalog = nextCat;
                selectedPowerUp = powerUpCatalog && powerUpCatalog.Count > 0 ? powerUpCatalog.tools.FirstOrDefault(p => p) : null;
            }
            if (powerUpCatalog)
            {
                Label(new Rect(detail.xMax - 196, dy, 92, 22), "Hint branches", 11, Muted, true);
                EditorGUI.BeginChangeCheck();
                int branches = EditorGUI.IntSlider(new Rect(detail.xMax - 108, dy + 2, 86, 18), powerUpCatalog.hintBranches, 6, 64);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(powerUpCatalog, "Hint Branches");
                    powerUpCatalog.hintBranches = branches;
                    EditorUtility.SetDirty(powerUpCatalog);
                }
            }
            dy += 34;

            if (!selectedPowerUp)
            {
                Label(new Rect(dx, dy + 40, dw, 32), "Select a power-up on the left or click + New Tool ▾ to create one.", 15, Muted, true);
                return;
            }

            Rect scrollView = new(dx, dy, dw, detail.yMax - dy - 16);
            powerDetailScroll = GUI.BeginScrollView(scrollView, powerDetailScroll, new Rect(0, 0, dw - 18, 650));
            float y = 0, fw = Math.Min(420, dw - 190), fx = 158;

            // Live stitched button preview
            Tile(new Rect(0, y, dw - 18, 92), Sky, 12);
            Rect outer = new(18, y + 12, 68, 68);
            Tile(outer, ColorUtility.ToHtmlStringRGB(selectedPowerUp.buttonEdge), 34);
            Tile(new Rect(outer.x + 5, outer.y + 5, 58, 58), ColorUtility.ToHtmlStringRGB(selectedPowerUp.buttonFill), 29);
            if (selectedPowerUp.icon && selectedPowerUp.icon.texture)
                GUI.DrawTexture(new Rect(outer.x + 12, outer.y + 12, 44, 44), selectedPowerUp.icon.texture, ScaleMode.ScaleToFit);
            Label(new Rect(102, y + 18, dw - 134, 28), string.IsNullOrWhiteSpace(selectedPowerUp.caption) ? selectedPowerUp.name : selectedPowerUp.caption, 20, Ink, true);
            Label(new Rect(102, y + 48, dw - 134, 22), $"Rule: {selectedPowerUp.tool}   ·   Unlock: Level {selectedPowerUp.stage}+   ·   Charges: {selectedPowerUp.charges}", 12, Muted, true);
            y += 108;

            void EditP(string action, Action edit)
            {
                Undo.RecordObject(selectedPowerUp, action);
                edit();
                EditorUtility.SetDirty(selectedPowerUp);
            }

            Label(new Rect(0, y, 150, 20), "Caption", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            string cap = EditorGUI.DelayedTextField(new Rect(fx, y, fw, 20), selectedPowerUp.caption ?? "");
            if (EditorGUI.EndChangeCheck()) EditP("Caption", () => selectedPowerUp.caption = cap);
            y += 28;

            Label(new Rect(0, y, 150, 20), "Core Rule", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            var rule = (Core.Tool)EditorGUI.EnumPopup(new Rect(fx, y, fw, 20), selectedPowerUp.tool);
            if (EditorGUI.EndChangeCheck()) EditP("Tool Rule", () => selectedPowerUp.tool = rule);
            y += 28;

            Label(new Rect(0, y, 150, 20), "Enabled / Exp.", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            bool en = EditorGUI.Toggle(new Rect(fx, y + 1, 20, 18), selectedPowerUp.enabled);
            Label(new Rect(fx + 22, y, 76, 20), "Enabled", 12, Ink, true);
            bool ex = EditorGUI.Toggle(new Rect(fx + 108, y + 1, 20, 18), selectedPowerUp.experimental);
            Label(new Rect(fx + 130, y, 110, 20), "Experimental", 12, Ink, true);
            if (EditorGUI.EndChangeCheck()) EditP("Toggle Power-Up", () => { selectedPowerUp.enabled = en; selectedPowerUp.experimental = ex; });
            y += 28;

            Label(new Rect(0, y, 150, 20), "Unlock Level (1..N)", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            int st = Math.Max(1, EditorGUI.IntField(new Rect(fx, y, 90, 20), selectedPowerUp.stage));
            if (EditorGUI.EndChangeCheck()) EditP("Unlock Level", () => selectedPowerUp.stage = st);
            y += 28;

            Label(new Rect(0, y, 150, 20), "Charges per Attempt", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            int ch = EditorGUI.IntSlider(new Rect(fx, y, fw, 18), selectedPowerUp.charges, 0, 5);
            if (EditorGUI.EndChangeCheck()) EditP("Charges", () => selectedPowerUp.charges = ch);
            y += 28;

            Label(new Rect(0, y, 150, 20), "Duration (s) / Scale", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            float dur = EditorGUI.Slider(new Rect(fx, y, fw * .48f, 18), selectedPowerUp.duration, .2f, 1.5f);
            float scl = EditorGUI.Slider(new Rect(fx + fw * .52f, y, fw * .48f, 18), selectedPowerUp.modelScale, .5f, 2f);
            if (EditorGUI.EndChangeCheck()) EditP("Timing & Scale", () => { selectedPowerUp.duration = dur; selectedPowerUp.modelScale = scl; });
            y += 28;

            Label(new Rect(0, y, 150, 20), "Fill / Rim Colors", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            Color fill = EditorGUI.ColorField(new Rect(fx, y, 120, 20), selectedPowerUp.buttonFill);
            Color edge = EditorGUI.ColorField(new Rect(fx + 132, y, 120, 20), selectedPowerUp.buttonEdge);
            if (EditorGUI.EndChangeCheck()) EditP("Button Colors", () => { selectedPowerUp.buttonFill = fill; selectedPowerUp.buttonEdge = edge; });
            y += 28;

            Label(new Rect(0, y + 16, 150, 20), "Icon Sprite", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            var ic = (Sprite)EditorGUI.ObjectField(new Rect(fx, y, 56, 56), selectedPowerUp.icon, typeof(Sprite), false);
            if (EditorGUI.EndChangeCheck()) EditP("Icon", () => selectedPowerUp.icon = ic);
            Label(new Rect(fx + 66, y + 16, fw - 66, 20), selectedPowerUp.icon ? selectedPowerUp.icon.name : "None (uses Caption text)", 11, Muted, true);
            y += 64;

            Label(new Rect(0, y, 150, 20), "3D Model Prefab", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            var md = (GameObject)EditorGUI.ObjectField(new Rect(fx, y, fw, 20), selectedPowerUp.model, typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck()) EditP("Model", () => selectedPowerUp.model = md);
            y += 28;

            Label(new Rect(0, y, 150, 20), "Activation Sound", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            var snd = (AudioClip)EditorGUI.ObjectField(new Rect(fx, y, fw, 20), selectedPowerUp.sound, typeof(AudioClip), false);
            if (EditorGUI.EndChangeCheck()) EditP("Sound", () => selectedPowerUp.sound = snd);
            y += 28;

            Label(new Rect(0, y, 150, 20), "Description", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            string desc = EditorGUI.DelayedTextField(new Rect(fx, y, fw, 20), selectedPowerUp.description ?? "");
            if (EditorGUI.EndChangeCheck()) EditP("Description", () => selectedPowerUp.description = desc);
            y += 28;

            Label(new Rect(0, y, 150, 20), "Activate Hint", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            string ah = EditorGUI.DelayedTextField(new Rect(fx, y, fw, 20), selectedPowerUp.activateHint ?? "");
            if (EditorGUI.EndChangeCheck()) EditP("Activate Hint", () => selectedPowerUp.activateHint = ah);
            y += 28;

            Label(new Rect(0, y, 150, 20), "No-Target Hint", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            string eh = EditorGUI.DelayedTextField(new Rect(fx, y, fw, 20), selectedPowerUp.emptyHint ?? "");
            if (EditorGUI.EndChangeCheck()) EditP("Empty Hint", () => selectedPowerUp.emptyHint = eh);
            y += 38;

            Tile(new Rect(0, y, dw - 18, 60), "FFF0C8", 10);
            Label(new Rect(14, y + 8, dw - 44, 20), "Note on adding new mechanics", 12, Ink, true);
            Label(new Rect(14, y + 29, dw - 44, 24), "Tuning, reordering, disabling, reskinning, colors, copy & unlocks (Level 4+) require zero code. A brand-new gameplay rule needs one Core Tool handler.", 11, Muted);

            GUI.EndScrollView();
        }
    }
}
