using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Editor
{
    // Partial file: Toys Catalog CRUD tab inside the Level Dashboard (Add, Edit, Duplicate, Reorder, Delete, Bake Silhouettes).
    public sealed partial class LevelStudio
    {
        [SerializeField] ToyCatalog toyCatalog;
        [SerializeField] ToyDefinition selectedToy;
        [SerializeField] string toySearch = "";
        Vector2 toyListScroll;

        // ---------- Public Toy CRUD helpers (covered by Edit Mode tests) ----------

        /// <summary>Creates a standalone <see cref="ToyDefinition"/> asset and appends it to <paramref name="catalog"/>.</summary>
        public static ToyDefinition CreateToyAsset(ToyCatalog catalog, string displayName = null, string folder = "Assets/_PlushParade/Toys")
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_PlushParade")) return null;
                string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
                string leaf = System.IO.Path.GetFileName(folder);
                if (!AssetDatabase.IsValidFolder(parent))
                    AssetDatabase.CreateFolder("Assets/_PlushParade", System.IO.Path.GetFileName(parent));
                AssetDatabase.CreateFolder(parent, leaf);
            }
            int nextId = catalog ? catalog.NextId() : 1;
            string label = string.IsNullOrWhiteSpace(displayName) ? $"Toy {nextId}" : displayName.Trim();
            string safe = string.Concat(label.Where(char.IsLetterOrDigit));
            if (string.IsNullOrEmpty(safe)) safe = "Toy" + nextId;
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{safe}.asset");
            var asset = CreateInstance<ToyDefinition>();
            asset.id = nextId;
            asset.displayName = label;
            asset.active = true;
            asset.swatchColor = Color.HSVToRGB((nextId * 0.17f) % 1f, 0.35f, 0.96f);
            AssetDatabase.CreateAsset(asset, path);
            if (catalog)
            {
                Undo.RecordObject(catalog, "Add Toy");
                catalog.toys.Add(asset);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        /// <summary>Duplicates <paramref name="source"/> with a fresh unique numeric ID and inserts it after <paramref name="source"/>.</summary>
        public static ToyDefinition DuplicateToyAsset(ToyCatalog catalog, ToyDefinition source)
        {
            if (!source) return null;
            string sourcePath = AssetDatabase.GetAssetPath(source);
            string folder = string.IsNullOrEmpty(sourcePath)
                ? "Assets/_PlushParade/Toys"
                : System.IO.Path.GetDirectoryName(sourcePath).Replace('\\', '/');
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{source.name} Copy.asset");
            var copy = Instantiate(source);
            copy.id = catalog ? catalog.NextId() : source.id + 1;
            copy.displayName = source.DisplayLabel + " Copy";
            AssetDatabase.CreateAsset(copy, path);
            if (catalog)
            {
                Undo.RecordObject(catalog, "Duplicate Toy");
                int idx = catalog.toys.IndexOf(source);
                if (idx >= 0) catalog.toys.Insert(idx + 1, copy);
                else catalog.toys.Add(copy);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
            AssetDatabase.SaveAssetIfDirty(copy);
            return copy;
        }

        /// <summary>Reorders a toy inside <paramref name="catalog"/> by <paramref name="delta"/>.</summary>
        public static bool MoveToy(ToyCatalog catalog, int index, int delta)
        {
            if (!catalog || index < 0 || index >= catalog.toys.Count) return false;
            int dest = index + delta;
            if (dest < 0 || dest >= catalog.toys.Count) return false;
            Undo.RecordObject(catalog, "Reorder Toy");
            var item = catalog.toys[index];
            catalog.toys.RemoveAt(index);
            catalog.toys.Insert(dest, item);
            EditorUtility.SetDirty(catalog);
            return true;
        }

        /// <summary>Removes a toy from <paramref name="catalog"/>, optionally deleting its asset file from disk.</summary>
        public static bool RemoveToy(ToyCatalog catalog, int index, bool deleteAssetFile)
        {
            if (!catalog || index < 0 || index >= catalog.toys.Count) return false;
            var asset = catalog.toys[index];
            Undo.RecordObject(catalog, "Remove Toy");
            catalog.toys.RemoveAt(index);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
            if (deleteAssetFile && asset)
            {
                string path = AssetDatabase.GetAssetPath(asset);
                if (!string.IsNullOrEmpty(path)) AssetDatabase.DeleteAsset(path);
            }
            return true;
        }

        // ---------- Toys Dashboard UI ----------

        void DrawToysTab(float w, float h)
        {
            if (!toyCatalog)
            {
                toyCatalog = AssetDatabase.LoadAssetAtPath<ToyCatalog>(ToyCatalog.DefaultPath);
                if (toyCatalog && !selectedToy) selectedToy = toyCatalog.toys.FirstOrDefault(t => t);
            }
            float sidebarW = 266;
            Rect sidebar = new(12, 68, sidebarW, h - 80);
            Rect detail = new(sidebar.xMax + 12, 68, w - sidebarW - 36, h - 80);

            Tile(sidebar, Paper, 14);
            float sx = sidebar.x + 12, sy = sidebar.y + 12, sw = sidebar.width - 24;
            int count = toyCatalog ? toyCatalog.Count : 0;
            Label(new Rect(sx, sy, sw - 96, 26), $"TOYS ({count})", 12, Muted, true);
            if (Button(new Rect(sx + sw - 92, sy - 2, 92, 28), "+ New Toy", Mint, "Create a new ToyDefinition asset"))
            {
                if (!toyCatalog)
                {
                    ShowNotification(new GUIContent("Assign a ToyCatalog asset first"));
                }
                else
                {
                    selectedToy = CreateToyAsset(toyCatalog);
                    InvalidateAllCaches();
                    ShowNotification(new GUIContent("Created " + selectedToy.DisplayLabel));
                    GUIUtility.ExitGUI();
                }
            }
            sy += 32;
            Label(new Rect(sx, sy, 44, 18), "Search", 10, Muted, true);
            toySearch = EditorGUI.TextField(new Rect(sx + 44, sy - 1, sw - 44, 19), toySearch, EditorStyles.toolbarSearchField);
            sy += 28;

            var entries = new List<(int index, ToyDefinition asset)>();
            if (toyCatalog)
            {
                string filter = (toySearch ?? "").Trim().ToLowerInvariant();
                for (int i = 0; i < toyCatalog.toys.Count; i++)
                {
                    var t = toyCatalog.toys[i];
                    if (string.IsNullOrEmpty(filter) ||
                        (t && (t.DisplayLabel.ToLowerInvariant().Contains(filter) || t.name.ToLowerInvariant().Contains(filter) || t.id.ToString() == filter)))
                        entries.Add((i, t));
                }
            }

            float bottomH = 40;
            Rect listView = new(sx, sy, sw, sidebar.yMax - sy - bottomH - 12);
            float cardH = 54;
            toyListScroll = GUI.BeginScrollView(listView, toyListScroll, new Rect(0, 0, sw - 16, Math.Max(listView.height, entries.Count * (cardH + 6))));
            for (int r = 0; r < entries.Count; r++)
            {
                var (idx, toy) = entries[r];
                Rect card = new(0, r * (cardH + 6), sw - 16, cardH);
                bool active = toy && toy == selectedToy;
                Tile(card, active ? "E7D9FF" : Sand, 9);

                Rect thumb = new(card.x + 8, card.y + 7, 40, 40);
                if (toy && toy.portrait) GUI.DrawTexture(thumb, toy.portrait, ScaleMode.ScaleToFit);
                else if (toy) { Tile(thumb, ColorUtility.ToHtmlStringRGB(toy.swatchColor), 8); Label(thumb, toy.DisplayLabel.Substring(0, 1).ToUpperInvariant(), 16, Ink, true, true); }

                if (!toy)
                {
                    Label(new Rect(card.x + 56, card.y + 16, card.width - 64, 20), "Missing asset", 12, ErrDot, true);
                }
                else
                {
                    Tile(new Rect(card.xMax - 18, card.y + 10, 10, 10), toy.active && toy.prefab ? OKDot : toy.active ? WarnDot : Muted, 5);
                    Label(new Rect(card.x + 56, card.y + 7, card.width - 80, 20), toy.DisplayLabel, 12, Ink, true);
                    string callTag = toy.callClip ? "Call ✓" : "Silent";
                    string modelTag = toy.prefab ? "3D ✓" : "No prefab";
                    Label(new Rect(card.x + 56, card.y + 28, card.width - 64, 18), $"ID {toy.id} · {modelTag} · {callTag}", 10, Muted, true);
                }
                EditorGUIUtility.AddCursorRect(card, MouseCursor.Link);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none) && toy) selectedToy = toy;
            }
            GUI.EndScrollView();

            int selIdx = toyCatalog && selectedToy ? toyCatalog.toys.IndexOf(selectedToy) : -1;
            float by = sidebar.yMax - bottomH;
            float bw = (sw - 18) / 4f;
            if (Button(new Rect(sx, by, bw, 30), "↑", Sand, "Move earlier (changes silhouette tile order)", selIdx > 0))
            {
                MoveToy(toyCatalog, selIdx, -1);
                GUIUtility.ExitGUI();
            }
            if (Button(new Rect(sx + bw + 6, by, bw, 30), "↓", Sand, "Move later (changes silhouette tile order)", selIdx >= 0 && selIdx < count - 1))
            {
                MoveToy(toyCatalog, selIdx, 1);
                GUIUtility.ExitGUI();
            }
            if (Button(new Rect(sx + (bw + 6) * 2, by, bw, 30), "Dup", Paper, "Duplicate with a new numeric ID", selectedToy != null))
            {
                selectedToy = DuplicateToyAsset(toyCatalog, selectedToy);
                InvalidateAllCaches();
                GUIUtility.ExitGUI();
            }
            if (Button(new Rect(sx + (bw + 6) * 3, by, bw, 30), "Del", Danger, "Remove or delete selected toy", selIdx >= 0))
            {
                int choice = EditorUtility.DisplayDialogComplex(
                    $"Remove Toy '{selectedToy.DisplayLabel}' (ID {selectedToy.id})",
                    "Removing a toy used inside existing levels will flag validation errors on those levels.\n\nChoose whether to only remove it from ToyCatalog or also delete its .asset file.",
                    "Remove from Catalog", "Cancel", "Remove & Delete File");
                if (choice != 1)
                {
                    RemoveToy(toyCatalog, selIdx, choice == 2);
                    selectedToy = toyCatalog.Count > 0 ? toyCatalog.toys[Mathf.Clamp(selIdx, 0, toyCatalog.Count - 1)] : null;
                    InvalidateAllCaches();
                }
                GUIUtility.ExitGUI();
            }

            // Right detail pane
            Tile(detail, Paper, 14);
            float dx = detail.x + 22, dy = detail.y + 18, dw = detail.width - 44;

            Label(new Rect(dx, dy, 120, 22), "ToyCatalog Asset", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            var nextCat = (ToyCatalog)EditorGUI.ObjectField(new Rect(dx + 122, dy, Math.Min(300, dw - 320), 20), toyCatalog, typeof(ToyCatalog), false);
            if (EditorGUI.EndChangeCheck())
            {
                toyCatalog = nextCat;
                selectedToy = toyCatalog && toyCatalog.Count > 0 ? toyCatalog.toys.FirstOrDefault(t => t) : null;
                InvalidateAllCaches();
            }
            if (Button(new Rect(detail.xMax - 190, dy - 4, 168, 28), "Bake Silhouettes", Gold,
                "Rebuild the dynamic 4×N silhouette atlas texture and update Silhouette.mat", toyCatalog && toyCatalog.Count > 0))
            {
                AssetDatabase.SaveAssets();
                SilhouetteBaker.Bake();
                ShowNotification(new GUIContent($"Baked {toyCatalog.Count} toy silhouettes ({ToyCatalog.AtlasColumns}×{toyCatalog.AtlasRows} grid)"));
            }
            dy += 36;

            if (!selectedToy)
            {
                Label(new Rect(dx, dy + 40, dw, 32), "Select a toy on the left or click + New Toy to create one.", 15, Muted, true);
                return;
            }

            // Live preview card
            Tile(new Rect(dx, dy, dw, 108), Sky, 12);
            Rect bigThumb = new(dx + 18, dy + 14, 80, 80);
            if (selectedToy.portrait) GUI.DrawTexture(bigThumb, selectedToy.portrait, ScaleMode.ScaleToFit);
            else { Tile(bigThumb, ColorUtility.ToHtmlStringRGB(selectedToy.swatchColor), 12); Label(bigThumb, selectedToy.DisplayLabel.Substring(0, 1).ToUpperInvariant(), 34, Ink, true, true); }
            Label(new Rect(dx + 114, dy + 22, dw - 134, 30), selectedToy.DisplayLabel, 22, Ink, true);
            int tileIdx = toyCatalog ? toyCatalog.TileIndex(selectedToy.Species) : -1;
            Label(new Rect(dx + 114, dy + 56, dw - 134, 24),
                $"Numeric ID: {selectedToy.id}   ·   Atlas Tile: {(tileIdx >= 0 ? tileIdx.ToString() : "—")}   ·   Atlas Grid: {ToyCatalog.AtlasColumns}×{(toyCatalog ? toyCatalog.AtlasRows : 1)}",
                12, Muted, true);
            dy += 126;

            void EditToy(string label, Action action)
            {
                Undo.RecordObject(selectedToy, label);
                action();
                EditorUtility.SetDirty(selectedToy);
                InvalidateAllCaches();
            }

            float fieldX = dx + 150, fieldW = Math.Min(420, dw - 156);
            Label(new Rect(dx, dy, 140, 22), "Display Name", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            string dName = EditorGUI.DelayedTextField(new Rect(fieldX, dy, fieldW, 20), selectedToy.displayName ?? "");
            if (EditorGUI.EndChangeCheck()) EditToy("Rename Toy", () => selectedToy.displayName = dName);
            dy += 30;

            Label(new Rect(dx, dy, 140, 22), "Active in Palette", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            bool act = EditorGUI.Toggle(new Rect(fieldX, dy + 2, 24, 18), selectedToy.active);
            if (EditorGUI.EndChangeCheck()) EditToy("Toggle Toy Active", () => selectedToy.active = act);
            dy += 30;

            Label(new Rect(dx, dy, 140, 22), "3D Prefab", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            var pref = (GameObject)EditorGUI.ObjectField(new Rect(fieldX, dy, fieldW, 20), selectedToy.prefab, typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck()) EditToy("Assign Toy Prefab", () => selectedToy.prefab = pref);
            dy += 30;

            Label(new Rect(dx, dy, 140, 22), "Voice Call WAV", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            var clip = (AudioClip)EditorGUI.ObjectField(new Rect(fieldX, dy, fieldW, 20), selectedToy.callClip, typeof(AudioClip), false);
            if (EditorGUI.EndChangeCheck()) EditToy("Assign Toy Call", () => selectedToy.callClip = clip);
            dy += 30;

            Label(new Rect(dx, dy + 16, 140, 22), "Portrait Texture", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            var port = (Texture2D)EditorGUI.ObjectField(new Rect(fieldX, dy, 56, 56), selectedToy.portrait, typeof(Texture2D), false);
            if (EditorGUI.EndChangeCheck()) EditToy("Assign Toy Portrait", () => selectedToy.portrait = port);
            Label(new Rect(fieldX + 66, dy + 18, fieldW - 66, 20), selectedToy.portrait ? selectedToy.portrait.name : "None (uses Swatch Color)", 11, Muted, true);
            dy += 66;

            Label(new Rect(dx, dy, 140, 22), "Fallback Swatch", 12, Muted, true);
            EditorGUI.BeginChangeCheck();
            var swc = EditorGUI.ColorField(new Rect(fieldX, dy, 140, 20), selectedToy.swatchColor);
            if (EditorGUI.EndChangeCheck()) EditToy("Set Toy Swatch", () => selectedToy.swatchColor = swc);
            dy += 44;

            Tile(new Rect(dx, dy, dw, 74), "DBF7ED", 10);
            Label(new Rect(dx + 14, dy + 10, dw - 28, 22), "Adding or replacing a toy requires no code changes", 13, Ink, true);
            Label(new Rect(dx + 14, dy + 34, dw - 28, 30),
                "Click Bake Silhouettes after changing a 3D prefab, adding Toy #9+, or reordering the catalog. Switch to the Levels tab to place it in boxes.",
                11, Muted);
        }
    }
}
