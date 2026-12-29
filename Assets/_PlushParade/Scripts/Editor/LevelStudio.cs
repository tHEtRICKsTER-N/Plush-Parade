using System;
using System.Collections.Generic;
using System.Linq;
using PlushParade.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlushParade.Editor
{
    /// <summary>
    /// 2-pane Level Dashboard for full ScriptableObject CRUD (Create, Read, Update, Delete, Reorder),
    /// live rectangular loop &amp; dock layout editing, box/group editing, and isolated click-to-test trials.
    /// </summary>
    public sealed partial class LevelStudio : EditorWindow
    {
        enum DashboardTab { Levels, Toys, PowerUps }
        enum WorkspaceMode { Boxes, Layout, Trial }

        [SerializeField] DashboardTab activeTab = DashboardTab.Levels;
        [SerializeField] Campaign campaign;
        [SerializeField] LevelAsset level;
        [SerializeField] int selectedBox;
        [SerializeField] string search = "";
        [SerializeField] WorkspaceMode mode = WorkspaceMode.Boxes;
        [SerializeField] bool showOverrides;

        BoardLayout cachedPreview;
        string cachedSignature;
        readonly Dictionary<LevelAsset, LevelChecks> reportCache = new();
        readonly Dictionary<Species, Texture2D> pictures = new();
        readonly List<Row> clipboard = new();

        GameSession trial;
        Core.Tool? trialTool;
        SolveResult solveResult;
        LevelAsset solveOwner;
        double lastTime;
        bool paused;
        int taps;
        long lastTick;
        string feedback;

        Vector2 listScroll, groupScroll, issuesScroll, windowScroll;

        const string Ink = "352940", Muted = "74677B", Mint = "80E2C0", Pink = "FFB2C5",
            Paper = "FFFDF9", Sand = "F1ECE9", Gold = "FFCE66", Lavender = "ECE7F2",
            Sky = "DEE9FA", Danger = "FFD7DD", OKDot = "2EB885", WarnDot = "E5A000", ErrDot = "D94862";

        [MenuItem("Plush Parade/Level Editor %#l", priority = 1)]
        public static void Open()
        {
            var window = GetWindow<LevelStudio>("Level Dashboard");
            if (Selection.activeObject is LevelAsset asset) window.Bind(asset);
            window.Show();
        }

        /// <summary>Opens the Level Dashboard focused on a specific <see cref="LevelAsset"/>.</summary>
        public static void Edit(LevelAsset asset)
        {
            var window = GetWindow<LevelStudio>("Level Dashboard");
            window.Bind(asset);
            window.Show();
        }

        static void NotifyAssetsChanged()
        {
            foreach (var win in Resources.FindObjectsOfTypeAll<LevelStudio>())
            {
                win.InvalidateAllCaches();
                win.Repaint();
            }
        }

        sealed class DashboardAssetWatcher : AssetPostprocessor
        {
            static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                if (imported.Any(p => p.StartsWith(Workshop.Root)) ||
                    deleted.Any(p => p.StartsWith(Workshop.Root)) ||
                    moved.Any(p => p.StartsWith(Workshop.Root)))
                {
                    NotifyAssetsChanged();
                }
            }
        }

        void OnEnable()
        {
            minSize = new Vector2(1060, 680);
            if (!campaign)
                campaign = AssetDatabase.LoadAssetAtPath<Campaign>(Workshop.Catalogue);
            if (!toyCatalog)
                toyCatalog = AssetDatabase.LoadAssetAtPath<ToyCatalog>(ToyCatalog.DefaultPath);
            if (!selectedToy && toyCatalog && toyCatalog.Count > 0)
                selectedToy = toyCatalog.toys.FirstOrDefault(t => t);
            if (!powerUpCatalog)
                powerUpCatalog = AssetDatabase.LoadAssetAtPath<PowerUpCatalog>(PowerUpCatalog.DefaultPath);
            if (!selectedPowerUp && powerUpCatalog && powerUpCatalog.Count > 0)
                selectedPowerUp = powerUpCatalog.tools.FirstOrDefault(p => p);
            if (!level && campaign && campaign.Count > 0)
                level = campaign.levels.FirstOrDefault(l => l);
            foreach (Species species in Enum.GetValues(typeof(Species)))
                pictures[species] = AssetDatabase.LoadAssetAtPath<Texture2D>(
                    Workshop.Root + "Scripts/Editor/Portraits/" + species + ".png");
            Undo.undoRedoPerformed += OnUndoRedo;
            InvalidateAllCaches();
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            ClearPreview();
        }

        void OnUndoRedo()
        {
            InvalidateAllCaches();
            ResetTrial();
            Repaint();
        }

        void OnInspectorUpdate() => Repaint();

        void ClearPreview()
        {
            if (cachedPreview) DestroyImmediate(cachedPreview.gameObject);
            cachedPreview = null;
            cachedSignature = null;
        }

        void InvalidateAllCaches()
        {
            reportCache.Clear();
            cachedSignature = null;
            solveResult = null;
            solveOwner = null;
        }

        void InvalidateLevel(LevelAsset asset)
        {
            if (asset) reportCache.Remove(asset);
            if (asset == level)
            {
                cachedSignature = null;
                solveResult = null;
                solveOwner = null;
            }
        }

        void Bind(LevelAsset asset)
        {
            GUI.FocusControl(null);
            if (asset != level)
            {
                level = asset;
                selectedBox = 0;
                groupScroll = issuesScroll = Vector2.zero;
                mode = mode == WorkspaceMode.Trial ? WorkspaceMode.Boxes : mode;
                ResetTrial();
                InvalidateLevel(asset);
            }
        }

        void Change(string action, Action edit, bool exitGui = true)
        {
            if (!level) return;
            Undo.RecordObject(level, action);
            edit();
            EditorUtility.SetDirty(level);
            InvalidateLevel(level);
            ResetTrial();
            GUI.FocusControl(null);
            Repaint();
            // GenericMenu callbacks run outside OnGUI's ExitGUI catch handler; skip ExitGUI there.
            if (exitGui) GUIUtility.ExitGUI();
        }

        // ---------- Public CRUD helpers (also covered by Edit Mode tests) ----------

        /// <summary>Creates a new standalone <see cref="LevelAsset"/> inside <c>Assets/_PlushParade/Data/</c> and appends it to <paramref name="target"/>.</summary>
        public static LevelAsset CreateLevelAsset(Campaign target, int preset, string folder = "Assets/_PlushParade/Data")
        {
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/_PlushParade", "Data");
            int nextNumber = (target ? target.Count : 0) + 1;
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Level{nextNumber}.asset");
            var asset = CreateInstance<LevelAsset>();
            if (preset >= 1 && preset <= 3)
            {
                PuzzleGenerator.FillOriginal(asset, preset);
                asset.stitchPolicy = preset == 3 ? StitchPolicy.Optional : StitchPolicy.None;
                asset.displayName = $"Level {nextNumber}";
            }
            else
            {
                asset.route = new RouteSpec
                {
                    halfWidth = 5,
                    halfHeight = 4,
                    cornerSlots = 2,
                    docks = new List<DockSpec>
                    {
                        new() { id = "A", side = 0, offset = 0 },
                        new() { id = "B", side = 2, offset = 0 }
                    }
                };
                asset.displayName = $"Level {nextNumber}";
                asset.boxes = new List<Contents>
                {
                    new() { id = "A", groups = new List<Row> { new() { species = Species.Bunny, count = 4 }, new() { species = Species.Chick, count = 4 } } },
                    new() { id = "B", groups = new List<Row> { new() { species = Species.Bunny, count = 4 }, new() { species = Species.Chick, count = 4 } } }
                };
            }
            AssetDatabase.CreateAsset(asset, path);
            if (target)
            {
                Undo.RecordObject(target, "Add Level");
                target.levels.Add(asset);
                EditorUtility.SetDirty(target);
                AssetDatabase.SaveAssetIfDirty(target);
            }
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        /// <summary>Duplicates <paramref name="source"/> into a new standalone asset and inserts it right after <paramref name="source"/> in <paramref name="target"/>.</summary>
        public static LevelAsset DuplicateLevelAsset(Campaign target, LevelAsset source)
        {
            if (!source) return null;
            string sourcePath = AssetDatabase.GetAssetPath(source);
            string folder = string.IsNullOrEmpty(sourcePath)
                ? "Assets/_PlushParade/Data"
                : System.IO.Path.GetDirectoryName(sourcePath).Replace('\\', '/');
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{source.name} Copy.asset");
            var copy = Instantiate(source);
            copy.name = System.IO.Path.GetFileNameWithoutExtension(path);
            copy.displayName = string.IsNullOrWhiteSpace(source.displayName)
                ? copy.name
                : source.displayName + " Copy";
            AssetDatabase.CreateAsset(copy, path);
            if (target)
            {
                Undo.RecordObject(target, "Duplicate Level");
                int idx = target.levels.IndexOf(source);
                if (idx >= 0) target.levels.Insert(idx + 1, copy);
                else target.levels.Add(copy);
                EditorUtility.SetDirty(target);
                AssetDatabase.SaveAssetIfDirty(target);
            }
            AssetDatabase.SaveAssetIfDirty(copy);
            return copy;
        }

        /// <summary>Moves the level at <paramref name="index"/> up or down by <paramref name="delta"/> inside <paramref name="target"/>.</summary>
        public static bool MoveLevel(Campaign target, int index, int delta)
        {
            if (!target || index < 0 || index >= target.levels.Count) return false;
            int dest = index + delta;
            if (dest < 0 || dest >= target.levels.Count) return false;
            Undo.RecordObject(target, "Reorder Level");
            var item = target.levels[index];
            target.levels.RemoveAt(index);
            target.levels.Insert(dest, item);
            EditorUtility.SetDirty(target);
            return true;
        }

        /// <summary>Removes the level at <paramref name="index"/> from <paramref name="target"/>, optionally deleting its asset file from disk.</summary>
        public static bool RemoveLevel(Campaign target, int index, bool deleteAssetFile)
        {
            if (!target || index < 0 || index >= target.levels.Count) return false;
            var asset = target.levels[index];
            Undo.RecordObject(target, "Remove Level");
            target.levels.RemoveAt(index);
            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssetIfDirty(target);
            if (deleteAssetFile && asset)
            {
                string path = AssetDatabase.GetAssetPath(asset);
                if (!string.IsNullOrEmpty(path)) AssetDatabase.DeleteAsset(path);
            }
            return true;
        }

        /// <summary>Returns the next unused uppercase box ID (A..Z, then B1, B2, ...).</summary>
        public static string NextBoxId(RouteSpec spec)
        {
            var used = new HashSet<string>(spec.docks.Select(d => d.id));
            for (char c = 'A'; c <= 'Z'; c++)
            {
                string id = c.ToString();
                if (!used.Contains(id)) return id;
            }
            int k = 1;
            while (used.Contains("B" + k)) k++;
            return "B" + k;
        }

        /// <summary>Cycles a straight-track slot between Outer, Inner (sides 1 &amp; 3 only), and Off.</summary>
        public static void ToggleDock(LevelAsset target, int side, int offset)
        {
            if (!target || target.route == null) return;
            var docks = target.route.docks;
            int idx = docks.FindIndex(d => d.side == side && d.offset == offset);
            bool allowInner = side % 2 == 1;
            if (idx < 0)
            {
                string id = NextBoxId(target.route);
                docks.Add(new DockSpec { id = id, side = side, offset = offset, inner = false });
                if (!target.boxes.Any(b => b.id == id))
                    target.boxes.Add(new Contents { id = id });
            }
            else if (allowInner && !docks[idx].inner)
            {
                var d = docks[idx];
                d.inner = true;
                docks[idx] = d;
            }
            else
            {
                docks.RemoveAt(idx);
            }
        }

        // ---------- Validation & preview caching ----------

        LevelChecks GetReport(LevelAsset asset)
        {
            if (!asset) return null;
            if (!reportCache.TryGetValue(asset, out var report))
            {
                report = LevelChecks.Level(asset, true, toyCatalog);
                reportCache[asset] = report;
            }
            return report;
        }

        static string BuildSignature(LevelAsset asset)
        {
            if (!asset) return "";
            if (asset.customLayoutPrefab) return "prefab:" + asset.customLayoutPrefab.GetEntityId();
            var r = asset.route;
            if (r == null) return "none";
            var docks = string.Join(",", r.docks.Select(d => $"{d.id}:{d.side}:{d.offset}:{(d.inner ? 1 : 0)}"));
            return $"spec:{r.halfWidth}:{r.halfHeight}:{r.cornerSlots}:{(r.compactSideCorners ? 1 : 0)}:{docks}";
        }

        BoardLayout GetPreviewLayout(LevelAsset asset)
        {
            string sig = BuildSignature(asset);
            if (cachedPreview && cachedSignature == sig) return cachedPreview;
            ClearPreview();
            cachedSignature = sig;
            if (!asset) return null;
            if (asset.customLayoutPrefab)
            {
                cachedPreview = Instantiate(asset.customLayoutPrefab);
                cachedPreview.gameObject.hideFlags = HideFlags.HideAndDontSave;
                return cachedPreview;
            }
            if (asset.route == null) return null;
            cachedPreview = RouteBuilder.Build(asset.route, code => new GameObject(code), "DashboardPreview");
            cachedPreview.gameObject.hideFlags = HideFlags.HideAndDontSave;
            return cachedPreview;
        }

        // ---------- Trial playback ----------

        void ResetTrial()
        {
            trial = null;
            trialTool = null;
            feedback = "";
            if (mode == WorkspaceMode.Trial) mode = WorkspaceMode.Boxes;
            Repaint();
        }

        void StartTrial()
        {
            trial = new GameSession(level.Convert());
            trial.Refill();
            trialTool = null;
            lastTick = 0;
            paused = false;
            feedback = "";
            taps = 0;
            lastTime = EditorApplication.timeSinceStartup;
            mode = WorkspaceMode.Trial;
        }

        void Update()
        {
            if (mode != WorkspaceMode.Trial || trial == null || !level) return;
            if (trial.State.Capacity != level.SlotCount) { ResetTrial(); return; }
            if (paused || trial.State.Result != Status.Playing) return;
            double now = EditorApplication.timeSinceStartup;
            if (trialTool.HasValue) { lastTime = now; return; }
            trial.Advance(TimeSpan.FromSeconds(Math.Clamp(now - lastTime, 0, .15)));
            lastTime = now;
            if (trial.State.Tick == lastTick) return;
            trial.DrainEvents();
            lastTick = trial.State.Tick;
            Repaint();
        }

        // ---------- Drawing helpers ----------

        static Color Tint(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        static void Tile(Rect r, string color, float radius = 8)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Tint(color), 0, radius);
        }

        static void Label(Rect r, string text, int size = 12, string color = Ink, bool bold = false, bool center = false)
        {
            var style = new GUIStyle(EditorStyles.label)
            {
                fontSize = size,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft,
                normal = { textColor = Tint(color) },
                clipping = TextClipping.Clip
            };
            GUI.Label(r, text, style);
        }

        static bool Button(Rect r, string text, string color = Sand, string tip = "", bool enabled = true, int fontSize = 12)
        {
            bool over = enabled && r.Contains(Event.current.mousePosition);
            Tile(r, over ? "C9B8FF" : enabled ? color : "F7F5F3", 7);
            Label(r, text, fontSize, enabled ? Ink : "B9B2BE", true, true);
            if (!enabled) return false;
            EditorGUIUtility.AddCursorRect(r, MouseCursor.Link);
            return GUI.Button(r, new GUIContent("", tip), GUIStyle.none);
        }

        void Toy(Rect r, Species species)
        {
            var entry = toyCatalog ? toyCatalog.Find(species) : null;
            if (entry && entry.portrait)
            {
                GUI.DrawTexture(r, entry.portrait, ScaleMode.ScaleToFit);
                return;
            }
            if (pictures.TryGetValue(species, out var image) && image)
            {
                GUI.DrawTexture(r, image, ScaleMode.ScaleToFit);
                return;
            }
            if (entry)
            {
                Tile(r, ColorUtility.ToHtmlStringRGB(entry.swatchColor), 6);
                string initial = string.IsNullOrWhiteSpace(entry.DisplayLabel) ? "?" : entry.DisplayLabel.Substring(0, 1).ToUpperInvariant();
                Label(r, initial, 12, Ink, true, true);
                return;
            }
            Label(r, "?", 12, Ink, true, true);
        }

        void PlayInParade()
        {
            if (!campaign || !level) return;
            int idx = campaign.IndexOf(level);
            if (idx < 0)
            {
                ShowNotification(new GUIContent("Add this level to the Campaign first"));
                return;
            }
            AssetDatabase.SaveAssets();
            EditorPrefs.SetInt("Parade.DashboardPlayLevel", idx + 1);
            if (!Application.isPlaying)
            {
                if (EditorSceneManager.GetActiveScene().path != Workshop.Scene)
                {
                    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                    EditorSceneManager.OpenScene(Workshop.Scene);
                }
                EditorApplication.isPlaying = true;
            }
            else
            {
                ShowNotification(new GUIContent("Exit Play Mode and click Play in Parade again"));
            }
        }

        // ---------- Main GUI ----------

        void OnGUI()
        {
            float w = Mathf.Max(1060, position.width);
            float h = Mathf.Max(660, position.height);
            windowScroll = GUI.BeginScrollView(new Rect(0, 0, position.width, position.height), windowScroll, new Rect(0, 0, w, h));
            Tile(new Rect(0, 0, w, h), Lavender, 0);

            DrawHeader(w);

            if (activeTab == DashboardTab.Toys)
            {
                DrawToysTab(w, h);
                GUI.EndScrollView();
                return;
            }
            if (activeTab == DashboardTab.PowerUps)
            {
                DrawPowerUpsTab(w, h);
                GUI.EndScrollView();
                return;
            }

            float sidebarW = 246;
            Rect sidebar = new(12, 68, sidebarW, h - 80);
            DrawSidebar(sidebar);

            float rightW = Mathf.Clamp((w - sidebarW - 44) * 0.5f, 410, 520);
            float centerX = sidebar.xMax + 12;
            float centerW = w - centerX - rightW - 24;
            Rect boardRect = new(centerX, 68, centerW, h - 80);
            Rect inspectorRect = new(boardRect.xMax + 12, 68, rightW, h - 80);

            if (level)
            {
                if (level.boxes.Count > 0)
                    selectedBox = Mathf.Clamp(selectedBox, 0, level.boxes.Count - 1);
                var report = GetReport(level);
                DrawBoardPane(boardRect, report.Errors.Count == 0);
                if (mode == WorkspaceMode.Trial && trial != null) DrawTrialPanel(inspectorRect);
                else DrawInspectorPane(inspectorRect, report);
            }
            else
            {
                Tile(new Rect(centerX, 68, w - centerX - 12, h - 80), Paper, 14);
                Label(new Rect(centerX + 24, 110, 480, 32), "Select a level on the left or click + New Level to create one.", 15, Muted, true);
            }

            GUI.EndScrollView();
        }

        void DrawHeader(float w)
        {
            Tile(new Rect(0, 0, w, 56), Ink, 0);
            Label(new Rect(16, 0, 136, 56), "Plush Parade", 17, Paper, true);

            // Top-level Dashboard tabs
            if (Button(new Rect(156, 12, 74, 32), "Levels", activeTab == DashboardTab.Levels ? Pink : Sand))
                activeTab = DashboardTab.Levels;
            if (Button(new Rect(236, 12, 66, 32), "Toys", activeTab == DashboardTab.Toys ? Pink : Sand))
                activeTab = DashboardTab.Toys;
            if (Button(new Rect(308, 12, 92, 32), "Power-Ups", activeTab == DashboardTab.PowerUps ? Pink : Sand))
                activeTab = DashboardTab.PowerUps;

            if (activeTab == DashboardTab.Levels)
            {
                Label(new Rect(416, 14, 62, 28), "Campaign", 11, Paper, true);
                EditorGUI.BeginChangeCheck();
                var nextCampaign = (Campaign)EditorGUI.ObjectField(new Rect(480, 18, Mathf.Min(230, w - 814), 20), campaign, typeof(Campaign), false);
                if (EditorGUI.EndChangeCheck())
                {
                    campaign = nextCampaign;
                    InvalidateAllCaches();
                    if (campaign && campaign.Count > 0) Bind(campaign.levels.FirstOrDefault(l => l));
                }
            }

            if (Button(new Rect(w - 318, 11, 102, 34), "Save All", Mint, "Write Campaign, Toys, Power-Ups and all modified assets to disk"))
            {
                AssetDatabase.SaveAssets();
                ShowNotification(new GUIContent("Saved all assets"));
            }
            bool canPlay = campaign && level && campaign.IndexOf(level) >= 0;
            if (Button(new Rect(w - 208, 11, 194, 34), "Play Level in Parade ▶", Gold,
                "Launch Parade in Play Mode on the selected level (does not touch saved progress)", canPlay))
            {
                PlayInParade();
            }
        }

        void DrawSidebar(Rect area)
        {
            Tile(area, Paper, 14);
            float x = area.x + 12, y = area.y + 12, w = area.width - 24;
            int count = campaign ? campaign.Count : 0;
            Label(new Rect(x, y, w - 108, 26), $"LEVELS ({count})", 12, Muted, true);
            if (Button(new Rect(x + w - 104, y - 2, 104, 28), "+ New Level ▾", Mint, "Create a new standalone LevelAsset"))
            {
                ShowNewLevelMenu();
            }
            y += 32;
            Label(new Rect(x, y, 44, 18), "Search", 10, Muted, true);
            search = EditorGUI.TextField(new Rect(x + 44, y - 1, w - 44, 19), search, EditorStyles.toolbarSearchField);
            y += 28;

            float bottomBarH = 40;
            Rect listView = new(x, y, w, area.yMax - y - bottomBarH - 12);
            var entries = new List<(int index, LevelAsset asset)>();
            if (campaign)
            {
                string filter = (search ?? "").Trim().ToLowerInvariant();
                for (int i = 0; i < campaign.levels.Count; i++)
                {
                    var a = campaign.levels[i];
                    if (string.IsNullOrEmpty(filter) ||
                        (a && (a.DisplayLabel.ToLowerInvariant().Contains(filter) ||
                               a.name.ToLowerInvariant().Contains(filter) ||
                               (a.notes ?? "").ToLowerInvariant().Contains(filter))))
                        entries.Add((i, a));
                }
            }

            float cardH = 56;
            listScroll = GUI.BeginScrollView(listView, listScroll, new Rect(0, 0, w - 16, Math.Max(listView.height, entries.Count * (cardH + 6))));
            for (int row = 0; row < entries.Count; row++)
            {
                var (idx, asset) = entries[row];
                Rect card = new(0, row * (cardH + 6), w - 16, cardH);
                bool active = asset && asset == level;
                Tile(card, active ? "E7D9FF" : Sand, 9);

                Rect numBadge = new(card.x + 8, card.y + 10, 26, 36);
                Tile(numBadge, active ? Pink : Paper, 6);
                Label(numBadge, (idx + 1).ToString(), 13, Ink, true, true);

                if (!asset)
                {
                    Label(new Rect(card.x + 42, card.y + 18, card.width - 52, 20), "Missing asset", 12, ErrDot, true);
                }
                else
                {
                    var rep = GetReport(asset);
                    string dotHex = rep.Errors.Count > 0 ? ErrDot : rep.Warnings.Count > 0 ? WarnDot : OKDot;
                    Tile(new Rect(card.xMax - 18, card.y + 10, 10, 10), dotHex, 5);

                    Label(new Rect(card.x + 42, card.y + 7, card.width - 66, 20), asset.DisplayLabel, 12, Ink, true);
                    string stitchMark = asset.boxes.Any(b => b.groups.Any(g => g.link)) ? " · ✂" : "";
                    string boxWord = asset.boxes.Count == 1 ? "box" : "boxes";
                    string sub = $"{asset.SlotCount} slots · {asset.boxes.Count} {boxWord}{stitchMark}";
                    Label(new Rect(card.x + 42, card.y + 29, card.width - 50, 18), sub, 10, Muted, true);
                }

                EditorGUIUtility.AddCursorRect(card, MouseCursor.Link);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none) && asset)
                    Bind(asset);
            }
            GUI.EndScrollView();

            int selIdx = campaign && level ? campaign.IndexOf(level) : -1;
            float by = area.yMax - bottomBarH;
            float bw = (w - 18) / 4f;
            if (Button(new Rect(x, by, bw, 30), "↑", Sand, "Move level earlier in campaign", selIdx > 0))
            {
                MoveLevel(campaign, selIdx, -1);
                GUIUtility.ExitGUI();
            }
            if (Button(new Rect(x + bw + 6, by, bw, 30), "↓", Sand, "Move level later in campaign", selIdx >= 0 && selIdx < count - 1))
            {
                MoveLevel(campaign, selIdx, 1);
                GUIUtility.ExitGUI();
            }
            if (Button(new Rect(x + (bw + 6) * 2, by, bw, 30), "Dup", Paper, "Duplicate into a new LevelAsset", level != null))
            {
                var copy = DuplicateLevelAsset(campaign, level);
                InvalidateAllCaches();
                Bind(copy);
                ShowNotification(new GUIContent("Created " + copy.DisplayLabel));
                GUIUtility.ExitGUI();
            }
            if (Button(new Rect(x + (bw + 6) * 3, by, bw, 30), "Del", Danger, "Remove or delete selected level", selIdx >= 0))
            {
                ConfirmDelete(selIdx, level);
                GUIUtility.ExitGUI();
            }
        }

        void ShowNewLevelMenu()
        {
            if (!campaign)
            {
                ShowNotification(new GUIContent("Assign a Campaign asset first"));
                return;
            }
            var menu = new GenericMenu();
            void Add(string label, int preset) => menu.AddItem(new GUIContent(label), false, () =>
            {
                var created = CreateLevelAsset(campaign, preset);
                InvalidateAllCaches();
                Bind(created);
                ShowNotification(new GUIContent("Created " + created.DisplayLabel));
            });
            Add("Small Loop (14 slots · 3 boxes)", 1);
            Add("Wide Loop (22 slots · 5 boxes)", 2);
            Add("Inner-Dock Loop (20 slots · 6 boxes)", 3);
            menu.AddSeparator("");
            Add("Blank Custom Loop (2 boxes)", 0);
            menu.ShowAsContext();
        }

        void ConfirmDelete(int index, LevelAsset target)
        {
            if (!target) return;
            int choice = EditorUtility.DisplayDialogComplex(
                $"Remove Level {index + 1} ({target.DisplayLabel})",
                "Choose whether to only remove it from the Campaign list or also delete the .asset file from disk.\n\nIf you keep the file, you can re-add it later.",
                "Remove from Campaign",
                "Cancel",
                "Remove & Delete File");
            if (choice == 1) return;
            bool deleteFile = choice == 2;
            RemoveLevel(campaign, index, deleteFile);
            InvalidateAllCaches();
            var next = campaign.Count > 0 ? campaign.levels[Mathf.Clamp(index, 0, campaign.Count - 1)] : null;
            Bind(next);
            GUIUtility.ExitGUI();
        }

        // ---------- Center Board Canvas ----------

        void DrawBoardPane(Rect area, bool valid)
        {
            Tile(area, Sky, 14);
            float x = area.x + 12, y = area.y + 10, w = area.width - 24;

            // Mode selector tabs
            float tabW = 92;
            if (Button(new Rect(x, y, tabW, 30), "Edit Boxes", mode == WorkspaceMode.Boxes ? Pink : Paper, "Click a box to edit its toy groups"))
            {
                if (mode == WorkspaceMode.Trial) ResetTrial();
                mode = WorkspaceMode.Boxes;
            }
            if (Button(new Rect(x + tabW + 6, y, tabW, 30), "Edit Layout", mode == WorkspaceMode.Layout ? Gold : Paper,
                "Resize conveyor loop and click slots to toggle box docks", !level.customLayoutPrefab))
            {
                if (mode == WorkspaceMode.Trial) ResetTrial();
                mode = WorkspaceMode.Layout;
            }
            bool inTrial = mode == WorkspaceMode.Trial;
            if (Button(new Rect(area.xMax - 238, y, 114, 30), "Check Solvable", Paper,
                "Run bounded pure-C# search to verify a winning tap sequence without power-ups", valid && !inTrial))
            {
                solveOwner = level;
                solveResult = SolvabilitySolver.Solve(level.Convert());
                if (solveResult.Solvable)
                    ShowNotification(new GUIContent($"Solvable in {solveResult.Moves.Count} taps!"));
                else if (solveResult.BudgetExhausted)
                    ShowNotification(new GUIContent("Budget reached — try Test Level"));
                else
                    ShowNotification(new GUIContent("No winning sequence found"));
                Repaint();
            }
            if (Button(new Rect(area.xMax - 118, y, 106, 30), inTrial ? "End Test" : "Test Level ▶",
                inTrial ? Pink : Mint, "Play an isolated copy of this level (does not modify the asset)", valid || inTrial))
            {
                if (inTrial) ResetTrial();
                else StartTrial();
            }

            float toolbarH = mode == WorkspaceMode.Layout ? 66 : 30;
            Rect canvas = new(area.x + 10, area.y + 46, area.width - 20, area.height - 54 - toolbarH);

            var layout = GetPreviewLayout(level);
            if (!layout)
            {
                Label(canvas, "No layout configured.", 14, Muted, true, true);
            }
            else
            {
                DrawRouteCanvas(canvas, layout);
            }

            Rect bottomBar = new(x, area.yMax - toolbarH - 4, w, toolbarH);
            if (mode == WorkspaceMode.Layout && !level.customLayoutPrefab && level.route != null)
            {
                DrawLayoutToolbar(bottomBar);
            }
            else
            {
                string caption = inTrial
                    ? "Click a box to release its front group"
                    : level.customLayoutPrefab
                        ? $"Custom Prefab: {level.customLayoutPrefab.name} · {level.SlotCount} slots"
                        : $"Click a box to edit · {level.SlotCount} slots clockwise";
                Label(bottomBar, caption, 11, Muted, true, true);
            }
        }

        void DrawRouteCanvas(Rect area, BoardLayout layout)
        {
            float scale = Mathf.Min((area.width - 36) / Mathf.Max(1, layout.size.x),
                (area.height - 36) / Mathf.Max(1, layout.size.y));
            Vector2 Map(Vector3 p) => area.center + new Vector2(p.x * scale, -p.z * scale);

            var slots = layout.slots;
            if (slots.Length > 1 && slots.All(s => s))
            {
                if (Event.current.type == EventType.Repaint)
                {
                    var path = new Vector3[slots.Length * 8 + 1];
                    for (int i = 0; i < path.Length; i++) path[i] = Map(layout.Point(i / 8 % slots.Length, i % 8 / 8f));
                    foreach (var dock in layout.docks)
                    {
                        if (!dock.box || !dock.port) continue;
                        var p = Map(dock.port.position);
                        var q = Map(dock.box.position);
                        var delta = q - p;
                        var bridge = new Vector2(Mathf.Max(scale, Mathf.Abs(delta.x)), Mathf.Max(scale, Mathf.Abs(delta.y)));
                        Tile(new Rect((p + q - bridge) * .5f, bridge), "90B9CE");
                    }
                    var prev = Handles.color;
                    Handles.color = Tint("536681");
                    for (int k = 0; k < path.Length - 1; k++)
                    {
                        var normal = Vector3.Cross((path[k + 1] - path[k]).normalized, Vector3.forward) * scale * .68f;
                        Handles.DrawAAConvexPolygon(path[k] + normal, path[k + 1] + normal, path[k + 1] - normal, path[k] - normal);
                        Handles.DrawSolidDisc(path[k], Vector3.forward, scale * .68f);
                    }
                    Handles.color = prev;
                }

                // Build reverse map from straight slot index to (side, offset) when in Edit Layout mode
                Dictionary<int, (int side, int offset)> straightLookup = null;
                if (mode == WorkspaceMode.Layout && !level.customLayoutPrefab && level.route != null)
                {
                    straightLookup = new Dictionary<int, (int, int)>();
                    int cursor = 0;
                    for (int s = 0; s < 4; s++)
                    {
                        foreach (int off in level.route.StraightOffsets(s))
                            straightLookup[cursor++] = (s, off);
                        cursor += level.route.CornerCountAfterSide(s);
                    }
                }

                for (int i = 0; i < slots.Length; i++)
                {
                    var pos = Map(slots[i].position);
                    var r = new Rect(pos.x - 11, pos.y - 11, 22, 22);
                    if (mode == WorkspaceMode.Trial && trial != null && i < trial.State.Capacity && trial.State.Slots[i] is Core.Toy toy)
                        Toy(r, toy.Species);
                    else if (straightLookup != null && straightLookup.TryGetValue(i, out var key))
                    {
                        int dIdx = level.route.docks.FindIndex(d => d.side == key.side && d.offset == key.offset);
                        string c = dIdx < 0 ? Paper : level.route.docks[dIdx].inner ? Gold : Mint;
                        string lbl = dIdx < 0 ? "+" : level.route.docks[dIdx].inner ? "I" : "O";
                        if (Button(r, lbl, c, key.side % 2 == 1 ? "Click to cycle: Outer → Inner → Off" : "Click to toggle box dock", true, 10))
                        {
                            Change("Toggle Dock", () => ToggleDock(level, key.side, key.offset));
                        }
                    }
                    else
                    {
                        Label(r, i.ToString(), 9, Paper, true, true);
                    }
                }
            }

            foreach (var dock in layout.docks)
            {
                if (dock?.box == null) continue;
                int index = level.boxes.FindIndex(b => b.id == dock.id);
                Vector2 center = Map(dock.box.position);
                var f = dock.box.forward;
                var away = new Vector2(f.x, -f.z);
                var right = new Vector2(-away.y, away.x);
                bool vertical = Mathf.Abs(f.z) > .5f;
                float unit = scale * 1.07f;
                Vector2 size = (vertical ? new Vector2(2.55f, 4.45f) : new Vector2(4.45f, 2.55f)) * unit;
                Rect bounds = new(center - size * .5f, size);
                var badge = center + away * (2.14f * unit + 10);
                var tag = new Rect(badge.x - 12, badge.y - 11, 24, 22);
                bool active = selectedBox == index && mode != WorkspaceMode.Trial;
                var outline = active ? "935AD5" : bounds.Contains(Event.current.mousePosition) ? "B498E0" : "DCB78C";
                Tile(bounds, outline);
                Tile(new Rect(bounds.x + 3, bounds.y + 3, bounds.width - 6, bounds.height - 6), "FFF1CE", 6);

                int cell = 0;
                void Paint(Species species, int count, bool link)
                {
                    for (int j = 0; j < count && cell < 8; j++, cell++)
                    {
                        var p = center + right * ((cell % 2 - .5f) * unit) + away * ((cell / 2 - 1.5f) * unit);
                        Toy(new Rect(p.x - unit * .52f, p.y - unit * .52f, unit * 1.04f, unit * 1.04f), species);
                        if (link && j == count - 1)
                        {
                            var knot = p + away * unit * .44f;
                            Tile(new Rect(knot.x - 6, knot.y - 4, 12, 8), "F6A500");
                        }
                    }
                }

                if (mode == WorkspaceMode.Trial && trial != null)
                {
                    var state = trial.State.Boxes.FirstOrDefault(b => b.Id == dock.id);
                    if (state != null)
                    {
                        cell = 8 - state.Count;
                        foreach (var g in state.Groups) Paint(g.Species, g.Count, g.StitchedToNext);
                        if (state.Sealed) Tile(bounds, "80E2C077");
                    }
                }
                else if (index >= 0)
                {
                    var rows = level.boxes[index].groups;
                    cell = (int)Math.Max(0, 8 - rows.Sum(g => (long)Math.Max(0, g.count)));
                    foreach (var row in rows) Paint(row.species, row.count, row.link);
                }

                Tile(tag, active ? Pink : Paper);
                Label(tag, dock.id, 11, Ink, true, true);
                if (index < 0 || mode == WorkspaceMode.Layout) continue;

                EditorGUIUtility.AddCursorRect(bounds, MouseCursor.Link);
                if (GUI.Button(bounds, GUIContent.none, GUIStyle.none) || GUI.Button(tag, GUIContent.none, GUIStyle.none))
                {
                    if (mode == WorkspaceMode.Boxes)
                    {
                        selectedBox = index;
                        groupScroll = Vector2.zero;
                    }
                    else if (trialTool.HasValue)
                    {
                        var outcome = trial.Use(trialTool.Value, dock.id);
                        feedback = outcome.Message;
                        if (outcome.Accepted)
                        {
                            if (trialTool == Core.Tool.Thimble) taps++;
                            trialTool = null;
                            lastTime = EditorApplication.timeSinceStartup;
                        }
                    }
                    else if (!paused)
                    {
                        var result = trial.TryRelease(dock.id);
                        if (result.Accepted) taps++;
                        feedback = result.Accepted ? $"Box {dock.id} released {result.Count}" : result.Reason.ToString();
                    }
                    Repaint();
                }
            }
        }

        void DrawLayoutToolbar(Rect r)
        {
            Tile(r, Paper, 9);
            float x = r.x + 10, y1 = r.y + 7, y2 = r.y + 36;
            var spec = level.route;

            Label(new Rect(x, y1, 46, 20), "Width", 11, Muted, true);
            EditorGUI.BeginChangeCheck();
            int newW = EditorGUI.IntSlider(new Rect(x + 44, y1, 130, 18), spec.halfWidth, 4, 8);
            if (EditorGUI.EndChangeCheck()) Change("Resize Width", () => { spec.halfWidth = newW; PruneOutOfRangeDocks(spec); });

            Label(new Rect(x + 184, y1, 46, 20), "Height", 11, Muted, true);
            EditorGUI.BeginChangeCheck();
            int newH = EditorGUI.IntSlider(new Rect(x + 228, y1, 130, 18), spec.halfHeight, 3, 6);
            if (EditorGUI.EndChangeCheck()) Change("Resize Height", () => { spec.halfHeight = newH; PruneOutOfRangeDocks(spec); });

            Label(new Rect(x, y2, 52, 20), "Corners", 11, Muted, true);
            if (Button(new Rect(x + 54, y2 - 2, 34, 22), "1", spec.cornerSlots == 1 ? Gold : Sand))
                Change("Corner Slots", () => spec.cornerSlots = 1);
            if (Button(new Rect(x + 92, y2 - 2, 34, 22), "2", spec.cornerSlots == 2 ? Gold : Sand))
                Change("Corner Slots", () => spec.cornerSlots = 2);

            EditorGUI.BeginChangeCheck();
            bool compact = EditorGUI.Toggle(new Rect(x + 136, y2 + 1, 18, 18), spec.compactSideCorners);
            Label(new Rect(x + 156, y2, 96, 20), "Compact sides", 11, Ink, true);
            if (EditorGUI.EndChangeCheck()) Change("Toggle Compact Sides", () => spec.compactSideCorners = compact);

            if (Button(new Rect(r.xMax - 196, y2 - 3, 96, 24), "Presets ▾", Sand, "Replace loop geometry with a starter preset"))
            {
                var m = new GenericMenu();
                m.AddItem(new GUIContent("Small (14 slots · 3 boxes)"), false, () => Change("Preset 1", () => { level.route = RouteSpec.Preset(1); LevelInspector.Sync(level); }, exitGui: false));
                m.AddItem(new GUIContent("Wide (22 slots · 5 boxes)"), false, () => Change("Preset 2", () => { level.route = RouteSpec.Preset(2); LevelInspector.Sync(level); }, exitGui: false));
                m.AddItem(new GUIContent("Inner-Dock (20 slots · 6 boxes)"), false, () => Change("Preset 3", () => { level.route = RouteSpec.Preset(3); LevelInspector.Sync(level); }, exitGui: false));
                m.ShowAsContext();
            }
            if (Button(new Rect(r.xMax - 94, y2 - 3, 84, 24), "Sync Boxes", Mint, "Add missing box entries matching the docks"))
                Change("Sync Boxes", () => LevelInspector.Sync(level));
        }

        static void PruneOutOfRangeDocks(RouteSpec spec)
        {
            spec.docks.RemoveAll(d => !spec.StraightOffsets(d.side).Contains(d.offset));
        }

        // ---------- Right Inspector Pane ----------

        void DrawInspectorPane(Rect area, LevelChecks report)
        {
            Tile(area, Paper, 14);
            float x = area.x + 14, y = area.y + 12, w = area.width - 28;

            // Metadata header
            Label(new Rect(x, y, 42, 20), "Name", 11, Muted, true);
            EditorGUI.BeginChangeCheck();
            string nextName = EditorGUI.DelayedTextField(new Rect(x + 42, y, w - 168, 19), level.displayName ?? "");
            if (EditorGUI.EndChangeCheck()) Change("Rename Level", () => level.displayName = nextName);

            Label(new Rect(x + w - 118, y, 58, 20), "ms / slot", 11, Muted, true);
            EditorGUI.BeginChangeCheck();
            int ms = EditorGUI.DelayedIntField(new Rect(x + w - 58, y, 58, 19), level.milliseconds);
            if (EditorGUI.EndChangeCheck()) Change("Change Travel Speed", () => level.milliseconds = Math.Max(1, ms));
            y += 26;

            Label(new Rect(x, y, 42, 20), "Stitch", 11, Muted, true);
            EditorGUI.BeginChangeCheck();
            var nextPolicy = (StitchPolicy)EditorGUI.EnumPopup(new Rect(x + 42, y, 100, 19), level.stitchPolicy);
            if (EditorGUI.EndChangeCheck()) Change("Change Stitch Policy", () => level.stitchPolicy = nextPolicy);

            if (Button(new Rect(x + 150, y - 1, 104, 22), showOverrides ? "Overrides ▲" : "Overrides ▼", Sand, "Optional music, room dressing, notes & custom prefab"))
                showOverrides = !showOverrides;
            if (Button(new Rect(x + w - 112, y - 1, 112, 22), "Shuffle Colors", Gold, "Randomly swap species colors inside this level (Undoable)"))
                Change("Shuffle Colors", () => PuzzleGenerator.ShuffleSpecies(level, toyCatalog));
            y += 28;

            if (showOverrides)
            {
                float ovH = level.overrideRoom ? 114 : 88;
                Tile(new Rect(x, y, w, ovH), Sand, 8);
                float oy = y + 6;
                Label(new Rect(x + 8, oy, 76, 18), "Notes", 11, Muted, true);
                EditorGUI.BeginChangeCheck();
                string nextNotes = EditorGUI.DelayedTextField(new Rect(x + 84, oy, w - 92, 18), level.notes ?? "");
                if (EditorGUI.EndChangeCheck()) Change("Edit Notes", () => level.notes = nextNotes);
                oy += 22;

                Label(new Rect(x + 8, oy, 76, 18), "Music", 11, Muted, true);
                EditorGUI.BeginChangeCheck();
                var nextMusic = (AudioClip)EditorGUI.ObjectField(new Rect(x + 84, oy, w - 92, 18), level.musicOverride, typeof(AudioClip), false);
                if (EditorGUI.EndChangeCheck()) Change("Music Override", () => level.musicOverride = nextMusic);
                oy += 22;

                Label(new Rect(x + 8, oy, 76, 18), "Prefab", 11, Muted, true);
                EditorGUI.BeginChangeCheck();
                var nextPrefab = (BoardLayout)EditorGUI.ObjectField(new Rect(x + 84, oy, w - 92, 18), level.customLayoutPrefab, typeof(BoardLayout), false);
                if (EditorGUI.EndChangeCheck()) Change("Custom Layout Prefab", () =>
                {
                    level.customLayoutPrefab = nextPrefab;
                    if (nextPrefab) LevelInspector.Sync(level);
                });
                oy += 22;

                EditorGUI.BeginChangeCheck();
                bool nextOvRoom = EditorGUI.Toggle(new Rect(x + 8, oy, 18, 18), level.overrideRoom);
                Label(new Rect(x + 28, oy, 108, 18), "Override Room", 11, Ink, true);
                if (EditorGUI.EndChangeCheck()) Change("Toggle Room Override", () => level.overrideRoom = nextOvRoom);
                if (level.overrideRoom)
                {
                    Label(new Rect(x + 140, oy, w - 148, 18), "Edit props in Unity Inspector", 10, Muted);
                    oy += 22;
                    EditorGUI.BeginChangeCheck();
                    float sc = EditorGUI.Slider(new Rect(x + 8, oy, 190, 18), "Scale", level.roomOverride.scale, .4f, 1.2f);
                    float yw = EditorGUI.Slider(new Rect(x + 206, oy, w - 214, 18), "Yaw", level.roomOverride.yaw, -15, 15);
                    if (EditorGUI.EndChangeCheck()) Change("Room Override", () => { level.roomOverride.scale = sc; level.roomOverride.yaw = yw; });
                }
                y += ovH + 8;
            }

            // Box tabs
            float tabWidth = Mathf.Min(52, w / Math.Max(1, level.boxes.Count));
            for (int i = 0; i < level.boxes.Count; i++)
                if (Button(new Rect(x + i * tabWidth, y, tabWidth - 4, 26), level.boxes[i].id, i == selectedBox ? Pink : Sand))
                {
                    selectedBox = i;
                    groupScroll = Vector2.zero;
                }
            y += 34;

            if (level.boxes.Count > 0)
            {
                var box = level.boxes[selectedBox];
                var rows = box.groups;
                long total = rows.Sum(r => (long)r.count);
                Label(new Rect(x, y, w - 150, 24), $"Box {box.id}  ·  {total} / 8", 15, Ink, true);
                if (Button(new Rect(x + w - 144, y - 1, 68, 25), "Copy"))
                {
                    clipboard.Clear();
                    clipboard.AddRange(rows);
                    ShowNotification(new GUIContent("Copied box " + box.id));
                }
                if (Button(new Rect(x + w - 70, y - 1, 70, 25), "Paste", Sand, "Replace groups in this box", clipboard.Count > 0))
                    Change("Paste groups", () => box.groups = new List<Row>(clipboard));
                y += 28;

                Label(new Rect(x, y, w, 18), "FRONT  ·  First group leaves first", 10, Muted, true);
                y += 20;

                var palettePreviewCount = toyCatalog && toyCatalog.Count > 0
                    ? toyCatalog.toys.Count(t => t && t.active)
                    : Enum.GetValues(typeof(Species)).Length;
                int extraPaletteRows = Mathf.Max(0, Mathf.CeilToInt(palettePreviewCount / 8f) - 1);
                float reservedBottom = 216 + extraPaletteRows * 64;
                float listHeight = Mathf.Max(90, area.yMax - y - reservedBottom);
                float line = 34;
                var viewport = new Rect(x, y, w, listHeight);
                groupScroll = GUI.BeginScrollView(viewport, groupScroll, new Rect(0, 0, w - 16, Math.Max(listHeight, rows.Count * line)));
                if (rows.Count == 0) Label(new Rect(0, 0, w, 40), "Choose a toy below to start filling this box.", 12, Muted);
                for (int i = 0; i < rows.Count; i++) GroupLine(rows, i, w - 17, i * line, total);
                GUI.EndScrollView();
                y += listHeight + 6;

                Label(new Rect(x, y, w, 18), total >= 8 ? "Box full · Click a group name to replace toys" :
                    "Add to the back · Shift-click for one toy", 11, Muted, true);
                y += 22;

                var palette = toyCatalog && toyCatalog.Count > 0
                    ? toyCatalog.toys.Where(t => t && t.active).Select(t => (species: t.Species, label: t.DisplayLabel)).ToArray()
                    : ((Species[])Enum.GetValues(typeof(Species))).Select(s => (species: s, label: s.ToString())).ToArray();
                int perRow = Mathf.Clamp(palette.Length, 1, 8);
                float width = w / perRow;
                int paletteRows = Mathf.CeilToInt(palette.Length / (float)perRow);
                for (int idxP = 0; idxP < palette.Length; idxP++)
                {
                    var item = palette[idxP];
                    int col = idxP % perRow, rowP = idxP / perRow;
                    float left = x + col * width;
                    float top = y + rowP * 64;
                    long count = level.boxes.Sum(b => b.groups.Where(g => g.species == item.species).Sum(g => (long)g.count));
                    bool single = Event.current.shift || total == 7;
                    if (Button(new Rect(left, top, width - 3, 60), "", Sand, "Add " + item.label, total < 8))
                        Change("Add " + item.label, () => Append(rows, item.species, single ? 1 : 2));
                    Toy(new Rect(left + width / 2 - 17, top + 2, 32, 32), item.species);
                    Label(new Rect(left - 2, top + 33, width, 13), item.label, 9, Ink, true, true);
                    Label(new Rect(left - 2, top + 45, width, 13), count + "/8", 9, count == 8 ? "157251" : count == 0 ? Muted : "A74B32", true, true);
                }
                y += paletteRows * 64 + 2;

                int unmatchedCount = level.boxes.Count(b => level.customLayoutPrefab
                    ? !level.customLayoutPrefab.docks.Any(d => d?.id == b.id)
                    : level.route == null || !level.route.docks.Any(d => d.id == b.id));
                if (unmatchedCount > 0)
                {
                    if (Button(new Rect(x, y, w, 24), $"Remove {unmatchedCount} unmatched box{(unmatchedCount == 1 ? "" : "es")}", Pink,
                        "Clean up orphaned boxes left after removing docks or resizing the loop"))
                    {
                        Change("Remove unmatched boxes", () =>
                        {
                            level.boxes.RemoveAll(b => level.customLayoutPrefab
                                ? !level.customLayoutPrefab.docks.Any(d => d?.id == b.id)
                                : level.route == null || !level.route.docks.Any(d => d.id == b.id));
                            selectedBox = 0;
                        });
                    }
                }
                else
                {
                    Label(new Rect(x, y, w, 22), "Aim for 8 of each toy used · Undo with Ctrl+Z.", 11, Muted);
                }
                y += 28;
            }

            // Validation + solvability footer
            var lines = report.Errors.Concat(report.Warnings).ToList();
            var sr = solveOwner == level ? solveResult : null;
            string boxBg = report.Errors.Count > 0 ? "FFE1E4"
                : sr != null && !sr.Solvable && !sr.BudgetExhausted ? "FFE1E4"
                : sr != null && sr.BudgetExhausted ? "FFF0C8"
                : lines.Count > 0 ? "FFF0C8" : "DBF7ED";
            string headline = report.Errors.Count > 0 ? $"Fix {report.Errors.Count} issues before testing"
                : sr != null && sr.Solvable ? "Solvable ✓"
                : sr != null && sr.BudgetExhausted ? "Solvability unknown"
                : sr != null ? "Unsolvable ✕"
                : lines.Count > 0 ? "Ready to test · Review notes" : "Ready to test";
            float boxH = Math.Max(74, area.yMax - y - 12);
            Tile(new Rect(x, y, w, boxH), boxBg);
            Label(new Rect(x + 10, y + 5, w - (sr != null && sr.Solvable ? 110 : 20), 22), headline, 13, Ink, true);
            if (sr != null && sr.Solvable && sr.Moves.Count > 0 &&
                Button(new Rect(x + w - 98, y + 4, 88, 22), "Copy Steps", Paper, "Copy tick:box winning sequence to clipboard", true, 10))
            {
                EditorGUIUtility.systemCopyBuffer = string.Join(" ", sr.Moves.Select(m => m.ToString()));
                ShowNotification(new GUIContent("Copied solution steps"));
            }
            if (sr != null)
            {
                lines.Insert(0, sr.Summary);
                if (sr.Solvable && sr.Moves.Count > 0)
                    lines.Insert(1, "Steps: " + string.Join(" → ", sr.Moves.Select(m => m.ToString())));
            }
            else if (lines.Count == 0)
            {
                lines.Add("Layout, groups, stitch policy, and toy totals pass validation. Click Check Solvable to verify a winning line.");
            }
            var style = new GUIStyle(EditorStyles.wordWrappedLabel) { normal = { textColor = Tint(Ink) }, fontSize = 11 };
            var message = new GUIContent(string.Join("\n", lines));
            float textH = style.CalcHeight(message, w - 40);
            issuesScroll = GUI.BeginScrollView(new Rect(x + 10, y + 28, w - 20, boxH - 36), issuesScroll, new Rect(0, 0, w - 40, textH));
            GUI.Label(new Rect(0, 0, w - 40, textH), message, style);
            GUI.EndScrollView();
        }

        static void Append(List<Row> groups, Species species, int count)
        {
            if (groups.Count > 0 && groups.Last().species == species)
            {
                var row = groups.Last();
                row.count += count;
                groups[groups.Count - 1] = row;
            }
            else groups.Add(new Row { species = species, count = count });
        }

        void GroupLine(List<Row> rows, int index, float width, float y, long total)
        {
            var row = rows[index];
            Tile(new Rect(0, y, width, 31), row.link ? "FFF1C7" : "F4F1F6");
            Toy(new Rect(2, y + 1, 28, 28), row.species);
            float x = width - 252;
            var speciesList = toyCatalog && toyCatalog.Count > 0
                ? toyCatalog.toys.Where(t => t).Select(t => (species: t.Species, label: t.DisplayLabel)).ToList()
                : ((Species[])Enum.GetValues(typeof(Species))).Select(s => (species: s, label: s.ToString())).ToList();
            if (!speciesList.Any(s => s.species == row.species))
                speciesList.Insert(0, (row.species, $"#{((int)row.species)} (missing)"));
            int currentIdx = speciesList.FindIndex(s => s.species == row.species);
            EditorGUI.BeginChangeCheck();
            int nextIdx = EditorGUI.Popup(new Rect(32, y + 6, x - 36, 19), Math.Max(0, currentIdx), speciesList.Select(s => s.label).ToArray());
            if (EditorGUI.EndChangeCheck() && nextIdx >= 0 && nextIdx < speciesList.Count)
                Change("Replace group", () => { row.species = speciesList[nextIdx].species; rows[index] = row; });
            Rect At(float dx, float w = 25) => new(x + dx, y + 3, w, 25);
            if (Button(At(0), "−", Paper, "Remove one", row.count > 1))
                Change("Remove toy", () => { row.count--; rows[index] = row; });
            Label(At(25), row.count.ToString(), 12, Ink, true, true);
            if (Button(At(50), "+", Paper, "Add one", total < 8))
                Change("Add toy", () => { row.count++; rows[index] = row; });

            bool canStitch = row.link || (index > 0 && index + 1 < rows.Count
                && level.stitchPolicy != StitchPolicy.None
                && !level.boxes.Any(b => b.groups.Any(g => g.link)));
            if (Button(At(82, 68), row.link ? "Unlink" : "Stitch", row.link ? Gold : Paper,
                "Link to the following group (requires Stitch Policy Optional/Required)", canStitch))
                Change("Toggle stitch", () => { row.link = !row.link; rows[index] = row; });

            void Move(int target) => Change("Move group", () =>
            {
                rows.RemoveAt(index);
                rows.Insert(target, row);
            });
            if (Button(At(158), "↑", Paper, "Move toward front", index > 0)) Move(index - 1);
            if (Button(At(188), "↓", Paper, "Move toward back", index < rows.Count - 1)) Move(index + 1);
            if (Button(At(220), "×", Danger, "Remove group")) Change("Remove group", () => rows.RemoveAt(index));
        }

        void DrawTrialPanel(Rect area)
        {
            Tile(area, Paper, 14);
            var state = trial.State;
            float x = area.x + 22, y = area.y + 22, w = area.width - 44;
            Label(new Rect(x, y, w, 30), state.Result == Status.Playing ? "Try your puzzle" : state.Result.ToString(), 20, Ink, true);
            Label(new Rect(x, y + 36, w, 24), "This isolated session leaves your LevelAsset untouched.", 12, Muted);
            Label(new Rect(x, y + 84, w, 30), $"Belt  {state.Occupancy} / {state.Capacity}   ·   {taps} taps", 16, Ink, true);
            Tile(new Rect(x, y + 122, w, 12), Sand);
            if (state.Occupancy > 0) Tile(new Rect(x, y + 122, w * state.Occupancy / state.Capacity, 12), state.Full ? Pink : Mint);
            Label(new Rect(x, y + 150, w, 26), feedback ?? "", 13, Muted);
            if (Button(new Rect(x, y + 194, 110, 34), paused ? "Resume" : "Pause", Sand, "", state.Result == Status.Playing))
            {
                paused = !paused;
                lastTime = EditorApplication.timeSinceStartup;
            }
            if (Button(new Rect(x + 120, y + 194, 124, 34), "Start over", Mint))
                StartTrial();
            if (Button(new Rect(x, y + 244, w, 34), "Back to editing", Pink)) ResetTrial();
            if (trial == null || state.Result != Status.Playing) return;
            for (int i = 0; i < 5; i++)
            {
                var tool = (Core.Tool)i;
                if (!Button(new Rect(x + i % 2 * w / 2, y + 296 + i / 2 * 40, w / 2 - 4, 34), tool.ToString(),
                    trialTool == tool ? Mint : Sand, "Trial only", !trial.Locked(tool))) continue;
                if (GameSession.Information(tool))
                {
                    var outcome = trial.Use(tool);
                    feedback = outcome.Target == null ? outcome.Message : "Try box " + outcome.Target;
                }
                else trialTool = trialTool == tool ? null : tool;
            }
            if (Button(new Rect(x + w / 2, y + 376, w / 2 - 4, 34), "Refill", Mint)) trial.Refill();
        }
    }
}
