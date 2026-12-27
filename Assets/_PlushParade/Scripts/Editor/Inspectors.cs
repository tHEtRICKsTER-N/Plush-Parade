using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Editor
{
    [CustomEditor(typeof(LevelAsset))]
    public sealed class LevelInspector : UnityEditor.Editor
    {
        public static void Sync(LevelAsset level)
        {
            Undo.RecordObject(level,"Sync Boxes");
            foreach (var dock in level.layout.docks)
                if (dock != null && !level.boxes.Any(b=>b.id==dock.id))
                    level.boxes.Add(new Contents { id=dock.id });
            EditorUtility.SetDirty(level);
        }

        public override void OnInspectorGUI()
        {
            var level = (LevelAsset)target;
            if (GUILayout.Button("Open Level Editor",GUILayout.Height(30))) LevelStudio.Edit(level);
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("layout"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("milliseconds"));
            serializedObject.ApplyModifiedProperties();
            using (new EditorGUI.DisabledScope(!level.layout))
                if (GUILayout.Button("Sync Boxes")) Sync(level);
            serializedObject.Update();
            var boxes = serializedObject.FindProperty("boxes");
            for (int i=0;i<boxes.arraySize;i++)
            {
                var box = boxes.GetArrayElementAtIndex(i);
                var groups = box.FindPropertyRelative("groups");
                var content = level.boxes[i];
                var dock = level.layout ? level.layout.docks.FirstOrDefault(d=>d?.id==content.id) : null;
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(box.FindPropertyRelative("id"),GUIContent.none,GUILayout.Width(70));
                GUILayout.Label($"Port {(dock == null ? -1 : level.layout.Index(dock))}   ·   {content.groups.Sum(g=>(long)g.count)}/8");
                bool remove = GUILayout.Button("Remove",GUILayout.Width(70));
                EditorGUILayout.EndHorizontal();
                if (dock == null) EditorGUILayout.HelpBox("Unmatched ID. Rename or remove manually.",MessageType.Error);
                GUILayout.Label("Front to back                 Count      Link to next",EditorStyles.miniBoldLabel);
                for (int j=0;j<groups.arraySize;j++)
                {
                    var row = groups.GetArrayElementAtIndex(j);
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.PropertyField(row.FindPropertyRelative("species"),GUIContent.none);
                    EditorGUILayout.PropertyField(row.FindPropertyRelative("count"),GUIContent.none,GUILayout.Width(36));
                    EditorGUILayout.PropertyField(row.FindPropertyRelative("link"),GUIContent.none,GUILayout.Width(18));
                    if (GUILayout.Button("↑",GUILayout.Width(23)) && j>0) groups.MoveArrayElement(j,j-1);
                    if (GUILayout.Button("−",GUILayout.Width(23))) groups.DeleteArrayElementAtIndex(j);
                    EditorGUILayout.EndHorizontal();
                }
                if (GUILayout.Button("+ Group"))
                {
                    int index = groups.arraySize++;
                    var row = groups.GetArrayElementAtIndex(index);
                    row.FindPropertyRelative("count").intValue = 2;
                    row.FindPropertyRelative("link").boolValue = false;
                    row.FindPropertyRelative("species").intValue = 1;
                }
                EditorGUILayout.EndVertical();
                if (remove) { boxes.DeleteArrayElementAtIndex(i); break; }
            }
            serializedObject.ApplyModifiedProperties();
            EditorGUILayout.LabelField(string.Join("   ",level.boxes.SelectMany(b=>b.groups).GroupBy(g=>g.species)
                .Select(g=>$"{g.Key} {g.Sum(r=>(long)r.count)}")),EditorStyles.wordWrappedLabel);
            Report(LevelChecks.Level(level),"Validate Level");
        }

        public static void Report(LevelChecks report,string action)
        {
            foreach (var error in report.Errors) EditorGUILayout.HelpBox(error,MessageType.Error);
            if (report.Warnings.Count>0) EditorGUILayout.HelpBox(string.Join("\n",report.Warnings),MessageType.Warning);
            if (GUILayout.Button(action))
            {
                if (report.Errors.Count == 0) Debug.Log($"{action} passed with {report.Warnings.Count} warnings.");
                else Debug.LogError(string.Join("\n",report.Errors));
            }
        }
    }

    [CustomEditor(typeof(Campaign))]
    sealed class CampaignInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var catalogue = (Campaign)target;
            LevelInspector.Report(LevelChecks.Campaign(catalogue),"Validate Campaign");
        }
    }

    [CustomEditor(typeof(BoardLayout))]
    sealed class LayoutInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var layout = (BoardLayout)target;
            foreach (var dock in layout.docks)
                if (dock != null) GUILayout.Label($"{dock.id} → slot {layout.Index(dock)}");
            var report = new LevelChecks();
            report.CheckRoute(layout);
            if (report.Errors.Count == 0 && layout.docks.Length>1 && GUILayout.Button("Even spacing between ports"))
            {
                Undo.RecordObjects(layout.slots,"Distribute belt slots");
                Workshop.Distribute(layout);
                foreach (var slot in layout.slots) EditorUtility.SetDirty(slot);
            }
            LevelInspector.Report(report,"Validate Route");
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.InSelectionHierarchy)]
        static void Draw(BoardLayout layout,GizmoType type)
        {
            var report = new LevelChecks();
            report.CheckRoute(layout);
            Gizmos.color = report.Errors.Count>0 ? Color.red : Color.cyan;
            if (report.Errors.Count>0) Handles.Label(layout.transform.position,report.Errors[0]);
            if (layout.slots.All(s=>s))
            for (int i=0;i<layout.slots.Length;i++)
            {
                Vector3 At(float t) => layout.Point(i,t)+Vector3.up*.4f;
                Handles.Label(At(0),i.ToString());
                Gizmos.DrawWireSphere(At(0),.52f);
                for (int j=0;j<8;j++) Gizmos.DrawLine(At(j/8f),At((j+1)/8f));
                var side = Vector3.Cross(At(.55f)-At(.4f),Vector3.up)*.5f;
                Gizmos.DrawLine(At(.4f)+side,At(.55f));
                Gizmos.DrawLine(At(.4f)-side,At(.55f));
            }
            foreach (var dock in layout.docks)
            {
                if (dock?.box == null || !dock.port) continue;
                Handles.Label(dock.box.position,$"{dock.id} → {layout.Index(dock)}");
                Gizmos.DrawLine(dock.box.position,dock.port.position);
                Gizmos.matrix = dock.box.localToWorldMatrix;
                Gizmos.DrawWireCube(Vector3.up*.65f,LevelChecks.Footprint);
                Gizmos.matrix = Matrix4x4.identity;
            }
        }
    }
}
