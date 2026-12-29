using System;
using System.Collections.Generic;
using System.Linq;
using PlushParade.Core;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Editor
{
    public sealed class LevelStudio : EditorWindow
    {
        [SerializeField] LevelAsset level;
        [SerializeField] int selected;
        [SerializeField] int seed = 1, stageNumber = 1;
        LevelAsset preview;
        BoardLayout routePreview;
        int previewSeed;
        Campaign campaign;
        readonly Dictionary<Species,Texture2D> pictures = new();
        readonly List<Row> clipboard = new();
        GameSession trial;
        Core.Tool? trialTool;
        double lastTime;
        bool paused;
        int taps;
        long lastTick;
        string feedback;
        Vector2 scroll, issuesScroll;
        const string Ink = "352940", Muted = "74677B", Mint = "80E2C0", Pink = "FFB2C5",
            Paper = "FFFDF9", Sand = "F1ECE9", Gold = "FFCE66";

        [MenuItem("Plush Parade/Level Editor %#l",priority=1)]
        public static void Open()
        {
            var window = GetWindow<LevelStudio>("Plush Parade");
            if (Selection.activeObject is LevelAsset asset) window.Bind(asset);
            window.Show();
        }

        public static void Edit(LevelAsset asset)
        {
            Open();
            GetWindow<LevelStudio>().Bind(asset);
        }

        void OnEnable()
        {
            minSize = new Vector2(840,620);
            campaign = AssetDatabase.LoadAssetAtPath<Campaign>(Workshop.Catalogue);
            if (!level) Generate(stageNumber);
            foreach (Species species in Enum.GetValues(typeof(Species)))
                pictures[species] = AssetDatabase.LoadAssetAtPath<Texture2D>(
                    Workshop.Root+"Scripts/Editor/Portraits/"+species+".png");
            Undo.undoRedoPerformed += ResetTrial;
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= ResetTrial;
            ClearPreview();
        }

        void ClearPreview()
        {
            if (preview) DestroyImmediate(preview);
            if (routePreview) DestroyImmediate(routePreview.gameObject);
        }

        void Generate(int number)
        {
            ClearPreview();
            stageNumber = number;
            previewSeed = seed;
            preview = CreateInstance<LevelAsset>();
            preview.hideFlags = HideFlags.HideAndDontSave;
            preview.name = $"Stage {number} seed {seed}";
            routePreview = RouteBuilder.Build(number,code=>new GameObject(code));
            routePreview.gameObject.hideFlags = HideFlags.HideAndDontSave;
            preview.layout = routePreview;
            PuzzleGenerator.Generate(preview,number,seed);
            level = preview;
            selected = 0;
            groupScroll = Vector2.zero;
            ResetTrial();
        }

        void Pin(int value)
        {
            var game = UnityEngine.Object.FindAnyObjectByType<GameBootstrap>();
            if (!game || Application.isPlaying)
            {
                ShowNotification(new GUIContent("Open Parade in Edit Mode first"));
                return;
            }
            Undo.RecordObject(game,"Set campaign seed");
            game.fixedSeed = value;
            EditorUtility.SetDirty(game);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            ShowNotification(new GUIContent(value==0 ? "Random campaigns enabled" : $"Pinned seed {value} for all stages"));
        }
        void OnInspectorUpdate() => Repaint();

        void ResetTrial()
        {
            trial = null;
            feedback = "";
            Repaint();
        }

        void Bind(LevelAsset asset)
        {
            GUI.FocusControl(null);
            ClearPreview();
            level = asset;
            selected = 0;
            issuesScroll = groupScroll = Vector2.zero;
            ResetTrial();
        }

        void Change(string action,Action edit)
        {
            Undo.RecordObject(level,action);
            edit();
            EditorUtility.SetDirty(level);
            ResetTrial();
            GUI.FocusControl(null);
            GUIUtility.ExitGUI();
        }

        void Update()
        {
            if (trial != null && (!level || !level.layout || trial.State.Capacity != level.layout.slots.Length))
                ResetTrial();
            if (trial == null || paused || trial.State.Result != Status.Playing) return;
            double now = EditorApplication.timeSinceStartup;
            if (trialTool.HasValue) { lastTime=now; return; }
            trial.Advance(TimeSpan.FromSeconds(Math.Clamp(now-lastTime,0,.15)));
            lastTime = now;
            if (trial.State.Tick == lastTick) return;
            trial.DrainEvents();
            lastTick = trial.State.Tick;
            Repaint();
        }

        static Color Tint(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out var color);
            return color;
        }

        static void Tile(Rect r,string color,float radius=9)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Tint(color),0,radius);
        }

        static void Label(Rect r,string text,int size=13,string color=Ink,bool bold=false,bool center=false)
        {
            var style = new GUIStyle(EditorStyles.label)
            {
                fontSize=size, fontStyle=bold ? FontStyle.Bold : FontStyle.Normal,
                alignment=center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft,
                normal={textColor=Tint(color)}, clipping=TextClipping.Clip
            };
            GUI.Label(r,text,style);
        }

        static bool Button(Rect r,string text,string color=Sand,string tip="",bool enabled=true)
        {
            bool over = enabled && r.Contains(Event.current.mousePosition);
            Tile(r,over ? "C9B8FF" : enabled ? color : "F7F5F3",7);
            Label(r,text,13,enabled ? Ink : "B9B2BE",true,true);
            if (!enabled) return false;
            EditorGUIUtility.AddCursorRect(r,MouseCursor.Link);
            return GUI.Button(r,new GUIContent("",tip),GUIStyle.none);
        }

        void Toy(Rect r,Species species)
        {
            if (pictures.TryGetValue(species,out var image) && image)
                GUI.DrawTexture(r,image,ScaleMode.ScaleToFit);
            else Label(r,"?",13,Ink,true,true);
        }

        void OnGUI()
        {
            float w = Mathf.Max(820,position.width-16);
            float h = Mathf.Max(604,position.height-16);
            scroll = GUI.BeginScrollView(new Rect(0,0,position.width,position.height),scroll,new Rect(0,0,w,h));
            Tile(new Rect(0,0,w+16,h+16),"ECE7F2",0);
            Header(w);
            if (level)
            {
                selected = Mathf.Clamp(selected,0,Mathf.Max(0,level.boxes.Count-1));
                var checks = LevelChecks.Level(level);
                int stage = level==preview ? stageNumber : campaign ? Array.FindIndex(campaign.Stages,s=>s.level==level)+1 : 0;
                if (stage>0 && level.boxes.All(b=>b?.groups!=null))
                    foreach (var e in CampaignValidator.Validate(level.Convert(),stage))
                        if (e.Code=="Placement" || e.Code=="MissingStitch") checks.Errors.Add(e.ToString());
                float side = Mathf.Clamp(w*.49f,432,545);
                Rect board = new(16,76,w-side-30,h-80);
                Rect edit = new(w-side,76,side,h-80);
                DrawBoard(board,checks.Errors.Count==0);
                if (trial == null) Inspector(edit,checks,stage);
                else TrialPanel(edit);
            }
            else Label(new Rect(24,104,600,30),"Choose a level asset above or open a campaign level.",16);
            GUI.EndScrollView();
        }

        void Header(float w)
        {
            Tile(new Rect(0,0,w+16,60),Ink,0);
            Label(new Rect(18,0,153,60),"Plush Parade",19,Paper,true);
            for (int i=1;i<=3;i++)
                if (Button(new Rect(167+(i-1)*72,13,66,34),"Level "+i,
                    preview && stageNumber==i ? Pink : "E7DFF5","Generate a temporary board"))
                    Generate(i);
            if (preview)
            {
                Label(new Rect(390,15,42,30),"Seed",12,Paper,true);
                seed = EditorGUI.IntField(new Rect(432,20,89,20),seed);
                if (Button(new Rect(530,13,70,34),"Apply",Mint)) Generate(stageNumber);
                if (Button(new Rect(606,13,66,34),"Roll",Gold))
                {
                    seed = UnityEngine.Random.Range(1,int.MaxValue);
                    Generate(stageNumber);
                }
                if (Button(new Rect(678,13,64,34),"Pin",Paper,"Use this preview seed in Parade",previewSeed!=0))
                    Pin(previewSeed);
                if (Button(new Rect(748,13,72,34),"Unpin",Paper,"Randomize every new campaign"))
                    Pin(0);
                return;
            }
            EditorGUI.BeginChangeCheck();
            var asset = (LevelAsset)EditorGUI.ObjectField(new Rect(392,20,w-626,20),level,typeof(LevelAsset),false);
            if (EditorGUI.EndChangeCheck()) Bind(asset);
            if (Button(new Rect(w-222,13,102,34),"Duplicate",Paper,"Make an independent puzzle",level))
            {
                var copy = Instantiate(level);
                var path = AssetDatabase.GenerateUniqueAssetPath(Workshop.Root+"Data/"+level.name+" Copy.asset");
                AssetDatabase.CreateAsset(copy,path);
                Bind(copy);
                EditorGUIUtility.PingObject(copy);
            }
            if (Button(new Rect(w-110,13,108,34),level && EditorUtility.IsDirty(level) ? "Save edits" : "Save",Mint,
                "Write this level to disk",level))
            {
                AssetDatabase.SaveAssetIfDirty(level);
                ShowNotification(new GUIContent("Saved "+level.name));
            }
        }

        void StartTrial()
        {
            trial = new GameSession(level.Convert());
            trial.Refill();
            trialTool=null;
            lastTick = 0;
            paused = false;
            feedback = "";
            taps = 0;
            lastTime = EditorApplication.timeSinceStartup;
        }

        void DrawBoard(Rect area,bool valid)
        {
            Tile(area,"DEE9FA",16);
            Label(new Rect(area.x+16,area.y+9,200,32),trial==null ? "Board preview" : "Test run",17,Ink,true);
            if (Button(new Rect(area.xMax-116,area.y+10,102,32),trial==null ? "Test level" : "End test",
                trial==null ? Mint : Pink,"Play a temporary copy",valid || trial!=null))
            {
                if (trial!=null) ResetTrial();
                else StartTrial();
            }
            var layout = level.layout;
            if (!layout) return;
            float scale = Mathf.Min((area.width-40)/Mathf.Max(1,layout.size.x),
                (area.height-124)/Mathf.Max(1,layout.size.y));
            Vector2 Map(Vector3 p) => area.center + new Vector2(p.x*scale,7-p.z*scale);
            var slots = layout.slots;
            if (slots.Length>1 && slots.All(s=>s))
            {
                if (Event.current.type==EventType.Repaint)
                {
                    var path = new Vector3[slots.Length*8+1];
                    for (int i=0;i<path.Length;i++) path[i]=Map(layout.Point(i/8%slots.Length,i%8/8f));
                    foreach (var dock in layout.docks)
                    {
                        if (!dock.box || !dock.port) continue;
                        var p = Map(dock.port.position);
                        var q = Map(dock.box.position);
                        var delta = q-p;
                        var bridge = new Vector2(Mathf.Max(scale,Mathf.Abs(delta.x)),Mathf.Max(scale,Mathf.Abs(delta.y)));
                        Tile(new Rect((p+q-bridge)*.5f,bridge),"90B9CE");
                    }
                    var previous = Handles.color;
                    Handles.color = Tint("536681");
                    for (int k=0;k<path.Length-1;k++)
                    {
                        var normal = Vector3.Cross((path[k+1]-path[k]).normalized,Vector3.forward)*scale*.68f;
                        Handles.DrawAAConvexPolygon(path[k]+normal,path[k+1]+normal,path[k+1]-normal,path[k]-normal);
                        Handles.DrawSolidDisc(path[k],Vector3.forward,scale*.68f);
                    }
                    Handles.color = previous;
                }
                for (int i=0;i<slots.Length;i++)
                {
                    var pos = Map(slots[i].position);
                    var r = new Rect(pos.x-11,pos.y-11,22,22);
                    if (trial!=null && i<trial.State.Capacity && trial.State.Slots[i] is Core.Toy toy)
                        Toy(r,toy.Species);
                    else Label(r,i.ToString(),10,Paper,true,true);
                }
            }
            foreach (var dock in layout.docks)
            {
                if (dock?.box==null) continue;
                int index = level.boxes.FindIndex(b=>b.id==dock.id);
                Vector2 center = Map(dock.box.position);
                var f = dock.box.forward;
                var away = new Vector2(f.x,-f.z);
                var right = new Vector2(-away.y,away.x);
                bool vertical = Mathf.Abs(f.z)>.5f;
                float unit = scale*1.07f;
                Vector2 size = (vertical ? new Vector2(2.55f,4.45f) : new Vector2(4.45f,2.55f))*unit;
                Rect bounds = new(center-size*.5f,size);
                var badge = center+away*(2.14f*unit+10);
                var tag = new Rect(badge.x-12,badge.y-11,24,22);
                bool active = selected==index && trial==null;
                var outline = active ? "935AD5" : bounds.Contains(Event.current.mousePosition) ? "B498E0" : "DCB78C";
                Tile(bounds,outline);
                Tile(new Rect(bounds.x+3,bounds.y+3,bounds.width-6,bounds.height-6),"FFF1CE",6);
                int cell=0;
                void Paint(Species species,int count,bool link)
                {
                    for (int j=0;j<count && cell<8;j++,cell++)
                    {
                        var p = center+right*((cell%2-.5f)*unit)+away*((cell/2-1.5f)*unit);
                        Toy(new Rect(p.x-unit*.52f,p.y-unit*.52f,unit*1.04f,unit*1.04f),species);
                        if (link && j==count-1)
                        {
                            var knot = p+away*unit*.44f;
                            Tile(new Rect(knot.x-6,knot.y-4,12,8),"F6A500");
                        }
                    }
                }
                if (trial!=null)
                {
                    var state = trial.State.Boxes.FirstOrDefault(b=>b.Id==dock.id);
                    if (state!=null)
                    {
                        cell = 8-state.Count;
                        foreach (var g in state.Groups) Paint(g.Species,g.Count,g.StitchedToNext);
                        if (state.Sealed) Tile(bounds,"80E2C077");
                    }
                }
                else if (index>=0)
                {
                    var rows = level.boxes[index].groups;
                    cell = (int)Math.Max(0,8-rows.Sum(g=>(long)Math.Max(0,g.count)));
                    foreach (var row in rows) Paint(row.species,row.count,row.link);
                }
                Tile(tag,active ? Pink : Paper);
                Label(tag,dock.id,12,Ink,true,true);
                if (index<0) continue;
                EditorGUIUtility.AddCursorRect(bounds,MouseCursor.Link);
                if (GUI.Button(bounds,GUIContent.none,GUIStyle.none) || GUI.Button(tag,GUIContent.none,GUIStyle.none))
                {
                    if (trial==null) { selected=index; groupScroll=Vector2.zero; }
                    else if (trialTool.HasValue)
                    {
                        var outcome=trial.Use(trialTool.Value,dock.id);
                        feedback=outcome.Message;
                        if(outcome.Accepted)
                        {
                            if(trialTool==Core.Tool.Thimble) taps++;
                            trialTool=null;
                            lastTime=EditorApplication.timeSinceStartup;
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
            Label(new Rect(area.x,area.yMax-36,area.width,28),
                trial==null ? $"Click a box to edit   ·   {slots.Length} slots clockwise" : "Click a box to release its front group",12,Muted,true,true);
        }

        void Inspector(Rect area,LevelChecks report,int stage)
        {
            Tile(area,Paper,16);
            float x=area.x+16, y=area.y+14, w=area.width-32;
            if (preview)
            {
                Label(new Rect(x,y,w,22),$"Seed {previewSeed}   ·   Trial edits are temporary. Pin keeps only the seed.",12,Muted,true);
            }
            else
            {
                Label(new Rect(x,y,70,22),"Layout",12,Muted,true);
                EditorGUI.BeginChangeCheck();
                var route = (BoardLayout)EditorGUI.ObjectField(new Rect(x+56,y+2,w-258,20),level.layout,typeof(BoardLayout),false);
                if (EditorGUI.EndChangeCheck()) Change("Choose route",()=>{
                    level.layout=route;
                    if (route) LevelInspector.Sync(level);
                    selected=0;
                });
                if (Button(new Rect(x+w-195,y-2,60,27),"Sync",Sand,"Add missing boxes without removing existing contents",level.layout))
                    Change("Sync boxes",()=>LevelInspector.Sync(level));
                Label(new Rect(x+w-122,y,68,22),"ms / slot",12,Muted,true);
                EditorGUI.BeginChangeCheck();
                int ms = EditorGUI.DelayedIntField(new Rect(x+w-58,y+2,58,20),level.milliseconds);
                if (EditorGUI.EndChangeCheck()) Change("Change travel speed",()=>level.milliseconds=Math.Max(1,ms));
            }
            y+=36;
            float tabWidth=Mathf.Min(58,w/Mathf.Max(1,level.boxes.Count));
            for (int i=0;i<level.boxes.Count;i++)
                if (Button(new Rect(x+i*tabWidth,y,tabWidth-4,28),level.boxes[i].id,i==selected ? Pink : Sand))
                { selected=i; groupScroll=Vector2.zero; }
            y+=39;
            if (level.boxes.Count>0)
            {
                var box=level.boxes[selected];
                var rows=box.groups;
                long total=rows.Sum(r=>(long)r.count);
                Label(new Rect(x,y,w-151,28),$"Box {box.id}    ·    {total} / 8",17,Ink,true);
                if (Button(new Rect(x+w-146,y,68,27),"Copy"))
                {
                    clipboard.Clear();
                    clipboard.AddRange(rows);
                    ShowNotification(new GUIContent("Copied box "+box.id));
                }
                if (Button(new Rect(x+w-72,y,72,27),"Paste",Sand,"Replace groups in this box",clipboard.Count>0))
                    Change("Paste groups",()=>box.groups=new List<Row>(clipboard));
                y+=34;
                Label(new Rect(x,y,w,22),"FRONT   ·   First group leaves first",11,Muted,true);
                y+=24;
                float listHeight=area.height-382;
                float line=35;
                var viewport = new Rect(x,y,w,listHeight);
                groupScroll=GUI.BeginScrollView(viewport,groupScroll,new Rect(0,0,w-16,Mathf.Max(listHeight,rows.Count*line)));
                if (rows.Count==0) Label(new Rect(0,0,w,50),"Choose a toy below to start filling this box.",13,Muted);
                for (int i=0;i<rows.Count;i++) GroupLine(rows,i,w-17,i*line,total,stage);
                GUI.EndScrollView();
                y+=listHeight+6;
                Label(new Rect(x,y,w,22),total>=8 ? "Box full    ·    Click a group name to replace toys" :
                    "Add to the back    ·    Shift-click for one toy",12,Muted,true);
                y+=26;
                var species = (Species[])Enum.GetValues(typeof(Species));
                float width=w/species.Length;
                int j=0;
                foreach (var animal in species)
                {
                    float left=x+j++*width;
                    long count = level.boxes.Sum(b=>b.groups.Where(g=>g.species==animal).Sum(g=>(long)g.count));
                    bool single=Event.current.shift || total==7;
                    if (Button(new Rect(left,y,width-3,69),"",Sand,"Add "+animal,total<8))
                        Change("Add "+animal,()=>Append(rows,animal,single ? 1 : 2));
                    Toy(new Rect(left+width/2-20,y+2,38,38),animal);
                    Label(new Rect(left-2,y+38,width,16),animal.ToString(),10,Ink,true,true);
                    Label(new Rect(left-2,y+52,width,16),count+"/8",10,count==8 ? "157251" : count==0 ? Muted : "A74B32",true,true);
                }
                y+=75;
                Label(new Rect(x,y,w,20),"Counts show all boxes combined. Aim for eight of each toy used.",11,Muted);
                y+=26;
                if (!level.layout || !level.layout.docks.Any(d=>d?.id==box.id))
                {
                    if (Button(new Rect(x,y,w,28),"Remove unmatched box "+box.id,Pink))
                        Change("Remove unmatched box",()=>level.boxes.RemoveAt(selected));
                }
                else if (stage==0 && campaign)
                {
                    if (Button(new Rect(x,y,w,28),"Assign to legacy test data…"))
                    {
                        var menu = new GenericMenu();
                        for (int i=0;i<3;i++)
                        {
                            int slot=i;
                            menu.AddItem(new GUIContent("Replace Level "+(i+1)),false,()=>{
                                Undo.RecordObject(campaign,"Assign campaign level");
                                campaign.Stages[slot].level=level;
                                EditorUtility.SetDirty(campaign);
                                AssetDatabase.SaveAssetIfDirty(campaign);
                                Repaint();
                            });
                        }
                        menu.ShowAsContext();
                    }
                }
                else Label(new Rect(x,y,w,27),stage==3 ? "Stitch links a group with the one below it." :
                    "Use + and − for singles. Undo with Ctrl+Z.",12,Muted);
                y+=32;
            }
            var lines=report.Errors.Concat(report.Warnings).ToList();
            Tile(new Rect(x,y,w,area.yMax-y-12),report.Errors.Count>0 ? "FFE1E4" : lines.Count>0 ? "FFF0C8" : "DBF7ED");
            Label(new Rect(x+10,y+5,w-20,24),report.Errors.Count>0 ? $"Fix {report.Errors.Count} issues before testing" :
                lines.Count>0 ? "Ready to test   ·   Review notes" : "Ready to test",14,Ink,true);
            if (lines.Count==0) lines.Add("Layout, groups and toy totals pass validation.");
            var style = new GUIStyle(EditorStyles.wordWrappedLabel){normal={textColor=Tint(Ink)},fontSize=12};
            var message=new GUIContent(string.Join("\n",lines));
            var height=style.CalcHeight(message,w-42);
            issuesScroll=GUI.BeginScrollView(new Rect(x+10,y+32,w-20,area.yMax-y-45),issuesScroll,new Rect(0,0,w-42,height));
            GUI.Label(new Rect(0,0,w-42,height),message,style);
            GUI.EndScrollView();
        }

        Vector2 groupScroll;
        static void Append(List<Row> groups,Species species,int count)
        {
            if (groups.Count>0 && groups.Last().species==species)
            {
                var row=groups.Last();
                row.count+=count;
                groups[groups.Count-1]=row;
            }
            else groups.Add(new Row{species=species,count=count});
        }

        void GroupLine(List<Row> rows,int index,float width,float y,long total,int stage)
        {
            var row=rows[index];
            Tile(new Rect(0,y,width,32),row.link ? "FFF1C7" : "F4F1F6");
            Toy(new Rect(3,y+1,30,30),row.species);
            float x=width-258;
            EditorGUI.BeginChangeCheck();
            var species=(Species)EditorGUI.EnumPopup(new Rect(35,y+6,x-40,20),row.species);
            if (EditorGUI.EndChangeCheck()) Change("Replace group",()=>{row.species=species; rows[index]=row;});
            Rect At(float dx,float w=26)=>new(x+dx,y+3,w,26);
            if (Button(At(0),"−",Paper,"Remove one",row.count>1))
                Change("Remove toy",()=>{row.count--;rows[index]=row;});
            Label(At(26),row.count.ToString(),13,Ink,true,true);
            if (Button(At(52),"+",Paper,"Add one",total<8))
                Change("Add toy",()=>{row.count++;rows[index]=row;});
            if (Button(At(87,70),row.link ? "Unlink" : "Stitch",row.link ? Gold : Paper,"Link to the following group",
                row.link || (index>0 && index+1<rows.Count && (stage==0 || stage==3)
                    && !level.boxes.Any(b=>b.groups.Any(g=>g.link)))))
                Change("Toggle stitch",()=>{row.link=!row.link;rows[index]=row;});
            void Move(int target) => Change("Move group",()=>{
                rows.RemoveAt(index);
                rows.Insert(target,row);
            });
            if (Button(At(167),"↑",Paper,"Move toward front",index>0)) Move(index-1);
            if (Button(At(197),"↓",Paper,"Move toward back",index<rows.Count-1)) Move(index+1);
            if (Button(At(230),"×","FFD7DD","Remove group")) Change("Remove group",()=>rows.RemoveAt(index));
        }

        void TrialPanel(Rect area)
        {
            Tile(area,Paper,16);
            var state=trial.State;
            float x=area.x+22,y=area.y+25,w=area.width-44;
            Label(new Rect(x,y,w,32),state.Result==Status.Playing ? "Try your puzzle" : state.Result.ToString(),22,Ink,true);
            Label(new Rect(x,y+42,w,28),"This run leaves your level unchanged.",13,Muted);
            Label(new Rect(x,y+96,w,34),$"Belt   {state.Occupancy} / {state.Capacity}      ·      {taps} taps",18,Ink,true);
            Tile(new Rect(x,y+138,w,12),Sand);
            if (state.Occupancy>0) Tile(new Rect(x,y+138,w*state.Occupancy/state.Capacity,12),state.Full ? Pink : Mint);
            Label(new Rect(x,y+168,w,28),feedback ?? "",14,Muted);
            if (Button(new Rect(x,y+215,110,36),paused ? "Resume" : "Pause",Sand,"",state.Result==Status.Playing))
            {
                paused=!paused;
                lastTime=EditorApplication.timeSinceStartup;
            }
            if (Button(new Rect(x+120,y+215,124,36),"Start over",Mint))
                StartTrial();
            if (Button(new Rect(x,y+268,w,36),"Back to editing",Pink)) ResetTrial();
            if(trial==null || state.Result!=Status.Playing) return;
            for(int i=0;i<5;i++)
            {
                var tool=(Core.Tool)i;
                if(!Button(new Rect(x+i%2*w/2,y+320+i/2*42,w/2-4,37),tool.ToString(),
                    trialTool==tool ? Mint : Sand,"Trial only",!trial.Locked(tool))) continue;
                if(GameSession.Information(tool))
                {
                    var outcome=trial.Use(tool);
                    feedback=outcome.Target==null ? outcome.Message : "Try box "+outcome.Target;
                }
                else trialTool=trialTool==tool ? null : tool;
            }
            if(Button(new Rect(x+w/2,y+404,w/2-4,37),"Refill",Mint)) trial.Refill();
        }
    }
}
