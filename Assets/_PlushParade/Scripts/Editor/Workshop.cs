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
    public static class Workshop
    {
        public const string Root = "Assets/_PlushParade/";
        public const string Scene = Root + "Scenes/Parade.unity";
        public const string Catalogue = Root + "Data/Campaign.asset";

        static readonly string[][] Recipes =
        {
            new[] { "133", "133", "11" },
            new[] { "4411", "5522", "3312", "3551", "4423" },
            new[] { "2341", "3452", "4563", "5114", "6625", "1236" }
        };

        public static GameObject Model(string code)
        {
            string path = AssetDatabase.FindAssets(code + " t:Model", new[] { Root + "Art/Models" })
                .Select(AssetDatabase.GUIDToAssetPath).Single(p => p.Contains("/" + code));
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        [MenuItem("Plush Parade/Create Missing Campaign Assets")]
        public static void Create()
        {
            foreach (string folder in new[] { "Data", "Prefabs", "Prefabs/Layouts", "Scenes" })
                if (!AssetDatabase.IsValidFolder(Root + folder))
                    AssetDatabase.CreateFolder((Root + folder).Substring(0, (Root + folder).LastIndexOf('/')),
                        folder.Split('/').Last());

            var campaign = AssetDatabase.LoadAssetAtPath<Campaign>(Catalogue);
            bool fresh = !campaign;
            if (fresh) campaign = ScriptableObject.CreateInstance<Campaign>();
            for (int n = 1; n <= 3; n++)
            {
                var layout = Layout(n);
                string path = Root + $"Data/Level{n}.asset";
                var level = AssetDatabase.LoadAssetAtPath<LevelAsset>(path);
                if (!level)
                {
                    level = ScriptableObject.CreateInstance<LevelAsset>();
                    level.layout = layout;
                    int i = 0;
                    foreach (string pairs in Recipes[n-1])
                    {
                        var box = new Contents { id = ((char)('A'+i++)).ToString() };
                        foreach (char c in pairs)
                        {
                            var species = (Species)(c-'0');
                            var rows = box.groups;
                            if (rows.Count > 0 && rows.Last().species == species)
                            {
                                var row = rows.Last();
                                row.count += 2;
                                rows[rows.Count-1] = row;
                            }
                            else rows.Add(new Row { species = species, count = 2,
                                link = n == 3 && box.id == "A" && rows.Count == 1 });
                        }
                        level.boxes.Add(box);
                    }
                    AssetDatabase.CreateAsset(level, path);
                }
                if (!fresh) continue;
                var stage = campaign.Stages[n-1];
                stage.level = level;
                stage.capacity = layout.slots.Length;
                stage.boxes = layout.docks.Length;
                stage.species = level.boxes.SelectMany(b => b.groups).Select(g => g.species).Distinct().ToArray();
                stage.taps = n == 1 ? new(3,4) : n == 2 ? new(9,12) : new(13,16);
            }
            if (fresh) AssetDatabase.CreateAsset(campaign, Catalogue);
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene)) BuildScene(campaign);
            AssetDatabase.SaveAssets();
        }

        static BoardLayout Layout(int n)
        {
            string path = Root + $"Prefabs/Layouts/Route{n}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<BoardLayout>(path);
            if (existing) return existing;
            var root = new GameObject("Route" + n).AddComponent<BoardLayout>();
            var slots = new List<Transform>();
            var docks = new List<Dock>();
            int w = n == 2 ? 7 : 5, h = n + 2;
            root.size = new Vector2(2*w+2.6f, 2*h+14.2f);
            Transform Place(string code, Vector3 pos, float yaw = 0)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(Model(code));
                go.transform.SetParent(root.transform);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0,yaw,0));
                return go.transform;
            }
            Transform Slot(Vector3 pos)
            {
                var anchor = new GameObject($"Slot {slots.Count:00}").transform;
                anchor.SetParent(root.transform);
                anchor.position = pos;
                slots.Add(anchor);
                return anchor;
            }

            var platform = Place("S01", Vector3.zero);
            platform.localScale = new Vector3(root.size.x/16.6f,1,root.size.y/16.6f);
            for (int side = 0; side < 4; side++)
            {
                int width = side%2 == 0 ? w : h;
                int depth = side%2 == 0 ? h : w;
                var rotation = Quaternion.Euler(0,90*side,0);
                for (int x = 3-width; x <= width-3; x += 2)
                {
                    var pos = rotation * new Vector3(x,0,depth);
                    var port = Slot(pos);
                    bool inner = side%2 == 1;
                    bool hasBox = inner ? n == 3 && x == -2 :
                        n == 1 ? (side == 0 ? x == 0 : x != 0) :
                        n == 2 ? (side == 0 ? Mathf.Abs(x)==2 : x%4==0) : x != 0;
                    var tile = Place(hasBox ? "C01_Dock" : "C01_Straight",pos,side*90);
                    if (!hasBox) continue;
                    // Reflect the rail gap across the travel axis, retaining the chevron.
                    if (inner) tile.localScale = new Vector3(1,1,-1);
                    float yaw = side*90 + (inner ? 180 : 0);
                    Vector3 outward = Quaternion.Euler(0,yaw,0)*Vector3.forward;
                    var bridge = Place("C03",pos+outward*1.13f,yaw);
                    if (inner) bridge.localScale = new Vector3(1,1,.68f);
                    string id = ((char)('A'+docks.Count)).ToString();
                    var box = new GameObject("Box "+id).transform;
                    box.SetParent(root.transform);
                    box.SetPositionAndRotation(pos+outward*(inner ? 3.9f : 4.35f),Quaternion.Euler(0,yaw,0));
                    docks.Add(new Dock { id=id, box=box, port=port });
                }
                var center = rotation * new Vector3(width-2,0,depth-2);
                Place("C02",center,side*90);
                int count = n == 1 && side%2 == 1 ? 1 : 2;
                for (int i=0; i<count; i++)
                    Slot(center + Quaternion.Euler(0,90*side+90f*(i+.5f)/count,0)*Vector3.forward*2);
            }
            root.slots = slots.ToArray();
            root.docks = docks.ToArray();
            Distribute(root);
            var saved = PrefabUtility.SaveAsPrefabAsset(root.gameObject,path);
            Object.DestroyImmediate(root.gameObject);
            return saved.GetComponent<BoardLayout>();
        }

        // Resample each port-to-port span separately so changing spacing cannot move a crossing.
        public static void Distribute(BoardLayout layout)
        {
            var slots = layout.slots;
            var positions = slots.Select(s=>s.position).ToArray();
            var ports = layout.docks.Select(layout.Index).OrderBy(i=>i).ToArray();
            for (int i=0;i<ports.Length;i++)
            {
                int start = ports[i];
                int end = i+1 == ports.Length ? ports[0]+slots.Length : ports[i+1];
                var samples = new List<Vector3> { positions[start] };
                var distances = new List<float> { 0 };
                for (int s=start;s<end;s++)
                for (int k=1;k<=32;k++)
                {
                    var pos = layout.Point(s%slots.Length,k/32f);
                    distances.Add(distances.Last()+Vector3.Distance(samples.Last(),pos));
                    samples.Add(pos);
                }
                for (int s=start+1;s<end;s++)
                {
                    float length = distances.Last()*(s-start)/(end-start);
                    int j = distances.FindIndex(d=>d>=length);
                    positions[s%slots.Length] = Vector3.Lerp(samples[j-1],samples[j],
                        Mathf.InverseLerp(distances[j-1],distances[j],length));
                }
            }
            for (int i=0;i<slots.Length;i++) slots[i].position = positions[i];
        }

        static void BuildScene(Campaign campaign)
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save your open scene before creating Parade.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var game = new GameObject("Plush Parade").AddComponent<GameBootstrap>();
            game.campaign = campaign;
            game.board = new GameObject("Board").transform;
            game.art = new WorkshopArt
            {
                packing = Model("B01"), parcel = Model("B02"), lamp = Model("C04"),
                toys = Enumerable.Range(1,7).Select(i => Model($"T0{i}")).ToArray()
            };
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.rotation = Quaternion.Euler(64,0,0);
            camera.transform.position = -camera.transform.forward*40;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(187,209,245,255);
            game.view = camera;
            var sun = new GameObject("Softbox").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(52,137,0);
            sun.shadows = LightShadows.Soft;
            sun.intensity = .93f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.7f,.69f,.76f);
            game.hud = InterfaceFactory.Create();
            game.art.thread = InterfaceFactory.Thread();
            EditorSceneManager.SaveScene(scene,Scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene,true) }
                .Concat(EditorBuildSettings.scenes.Where(s=>s.path!=Scene)).ToArray();
        }
    }
}
