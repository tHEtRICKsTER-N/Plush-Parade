using System;
using System.Linq;
using PlushParade.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PlushParade.Editor
{
    /// <summary>
    /// Editor helper that locates models, wires scene defaults, and creates initial campaign/fixture assets if missing.
    /// </summary>
    public static class Workshop
    {
        public const string Root = "Assets/_PlushParade/";
        public const string Scene = Root + "Scenes/Parade.unity";
        public const string Catalogue = Root + "Data/Campaign.asset";
        public const string ScenarioFixturePath = Root + "Data/Fixtures/ScenarioLevel3.asset";

        public static GameObject Model(string code)
        {
            string path = AssetDatabase.FindAssets(code + " t:Model", new[] { Root + "Art/Models" })
                .Select(AssetDatabase.GUIDToAssetPath).Single(p => p.Contains("/" + code));
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        [MenuItem("Plush Parade/Create Missing Campaign Assets")]
        public static void Create()
        {
            foreach (string folder in new[] { "Data", "Data/Fixtures", "Prefabs", "Prefabs/Layouts", "Scenes" })
                if (!AssetDatabase.IsValidFolder(Root + folder))
                {
                    int cut = (Root + folder).LastIndexOf('/');
                    AssetDatabase.CreateFolder((Root + folder).Substring(0, cut), (Root + folder).Substring(cut + 1));
                }

            var campaign = AssetDatabase.LoadAssetAtPath<Campaign>(Catalogue);
            bool fresh = !campaign;
            if (fresh) campaign = ScriptableObject.CreateInstance<Campaign>();
            for (int n = 1; n <= 3; n++)
            {
                string path = Root + $"Data/Level{n}.asset";
                var level = AssetDatabase.LoadAssetAtPath<LevelAsset>(path);
                if (!level)
                {
                    level = ScriptableObject.CreateInstance<LevelAsset>();
                    PuzzleGenerator.FillOriginal(level, n);
                    level.displayName = n == 1 ? "Starter Loop" : n == 2 ? "Wide Loop" : "Stitched Intro";
                    level.expectedTaps = n == 1 ? new(3, 4) : n == 2 ? new(9, 12) : new(13, 16);
                    AssetDatabase.CreateAsset(level, path);
                }
                if (fresh) campaign.levels.Add(level);
            }
            if (!AssetDatabase.LoadAssetAtPath<LevelAsset>(ScenarioFixturePath))
            {
                var fixture = ScriptableObject.CreateInstance<LevelAsset>();
                PuzzleGenerator.FillOriginal(fixture, 3);
                fixture.displayName = "Scenario Fixture (Level 3)";
                fixture.notes = "Pinned fixture for Development Build test scenarios. Independent of Campaign ordering.";
                AssetDatabase.CreateAsset(fixture, ScenarioFixturePath);
            }
            if (fresh) AssetDatabase.CreateAsset(campaign, Catalogue);
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene)) BuildScene(campaign);
            AssetDatabase.SaveAssets();
        }

        public static void Distribute(BoardLayout layout) => RouteBuilder.Distribute(layout);

        public static void Configure(GameBootstrap game)
        {
            game.campaign = AssetDatabase.LoadAssetAtPath<Campaign>(Catalogue);
            game.scenarioFixture = AssetDatabase.LoadAssetAtPath<LevelAsset>(ScenarioFixturePath);
            game.toyCatalog = AssetDatabase.LoadAssetAtPath<ToyCatalog>(ToyCatalog.DefaultPath);
            var art = game.art;
            art.toyCatalog = game.toyCatalog;
            art.platform = Model("S03");
            game.room = new WorkshopRoom
            {
                floor = Model("S02"), guard = Model("S06"), packingShade = Model("S11"), glint = Model("S12"),
                stages = new[]
                {
                    new WorkshopRoom.Dressing { upperLeft = Model("S04"), lowerLeft = Model("S08"), companion = Model("S10"), scale = 1, yaw = -4 },
                    new WorkshopRoom.Dressing { upperLeft = Model("S05"), lowerLeft = Model("S04"), companion = Model("S09"), scale = 1, yaw = 6 },
                    new WorkshopRoom.Dressing { upperLeft = Model("S10"), lowerLeft = Model("S07"), companion = Model("S08"), scale = 1, yaw = 5, idleMotion = true, guardBelow = true }
                }
            };
            art.straight = Model("C01_Straight");
            art.dock = Model("C01_Dock");
            art.corner = Model("C02");
            art.bridge = Model("C03");
            if (!game.TryGetComponent<Feedback>(out var fx)) fx = game.gameObject.AddComponent<Feedback>();
            game.feedback = fx;
            AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/Free UI Click Sound Effects Pack/AUDIO/" + name + ".wav");
            art.silhouette = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Materials/Silhouette.mat");
            fx.calls = Enumerable.Range(1, 7).Select(id => AssetDatabase.LoadAssetAtPath<AudioClip>(
                Root + "Audio/Calls/" + (Species)id + ".wav")).ToArray();
            fx.music = new[] { "button_eyed_afternoons", "a_soft_afternoon", "button_and_thread" }
                .Select(name => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/" + name + ".ogg")).ToArray();
            fx.clack = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/GuardClack.wav");
            fx.button = Clip("Button/SFX_UI_Button_Organic_Plastic_Thin_Select_1");
            fx.negative = Clip("Wooden/SFX_UI_Click_Organic_Wooden_Plastic_Negative_Back_1");
            fx.seat = Clip("Wooden/SFX_UI_Click_Organic_Wooden_Thin_1");
            fx.puff = AssetDatabase.LoadAssetAtPath<Material>("Assets/StylizedShader/FX/Materials/FX_Puff.mat");
            EditorUtility.SetDirty(game);
            EditorUtility.SetDirty(fx);
        }

        static void BuildScene(Campaign campaign)
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save your open scene before creating Parade.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var game = new GameObject("Plush Parade").AddComponent<GameBootstrap>();
            game.campaign = campaign;
            game.scenarioFixture = AssetDatabase.LoadAssetAtPath<LevelAsset>(ScenarioFixturePath);
            game.board = new GameObject("Board").transform;
            game.art = new WorkshopArt
            {
                packing = Model("B01"), parcel = Model("B02"), lamp = Model("C04"),
                toys = Enumerable.Range(1, 7).Select(i => Model($"T0{i}")).ToArray()
            };
            Configure(game);
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.rotation = Quaternion.Euler(64, 0, 0);
            camera.transform.position = -camera.transform.forward * 40;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(187, 209, 245, 255);
            game.view = camera;
            var sun = new GameObject("Softbox").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(52, 137, 0);
            sun.shadows = LightShadows.Soft;
            sun.intensity = .93f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.7f, .69f, .76f);
            game.hud = InterfaceFactory.Create();
            game.art.thread = InterfaceFactory.Thread();
            EditorSceneManager.SaveScene(scene, Scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) }
                .Concat(EditorBuildSettings.scenes.Where(s => s.path != Scene)).ToArray();
        }
    }
}
