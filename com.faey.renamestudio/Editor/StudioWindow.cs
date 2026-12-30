using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Faey.RenameStudio.L10n;

namespace Faey.RenameStudio
{
    internal sealed class StudioWindow : EditorWindow
    {
        [MenuItem("Tools/Faey/Rename Studio")]
        static void Open() => GetWindow<StudioWindow>("Faey Rename Studio");

        readonly RenameEngine engine = new();
        readonly L10n.Window language = new();
        readonly string[] modes = new string[3];
        List<RenameEngine.Change> rows = new();
        Vector2 scroll;
        const int PageSize = 30;
        int page, applied;
        bool dirty = true, hovered, stale, duplicates;

        void OnEnable()
        {
            minSize = new Vector2(460, 420);
            wantsMouseEnterLeaveWindow = true;
            Undo.undoRedoPerformed += Edited;
            EditorApplication.hierarchyChanged += Invalidate;
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= Edited;
            EditorApplication.hierarchyChanged -= Invalidate;
        }

        void Invalidate() { dirty = true; Repaint(); }
        void OnInspectorUpdate() => language.Poll(this);
        void OnFocus() => language.Poll(this);
        void OnLostFocus() => hovered = false;
        void Edited()
        {
            page = applied = 0;
            stale = false;
            Invalidate();
        }

        static void Heading(string label)
        {
            GUILayout.Space(7);
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        }

        void OnGUI()
        {
            using var locale = language.Begin(() =>
            {
                modes[0] = Text("rename.prefix");
                modes[1] = Text("rename.suffix");
                modes[2] = Text("rename.replace");
            });
            if (dirty && Event.current.type == EventType.Layout)
            {
                engine.targets.RemoveAll(obj => !RenameEngine.Valid(obj));
                rows = engine.Preview();
                duplicates = rows.Exists(row => row.duplicate);
                page = Mathf.Min(page, Mathf.Max(0, rows.Count - 1) / PageSize);
                dirty = false;
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("FAEY    /    Rename Studio", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                GUILayout.Label("0.1.0", EditorStyles.miniLabel);
                Selector();
            }
            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;
                Heading(Text("rename.targets"));
                Drop();
                var next = (GameObject)EditorGUILayout.ObjectField(Text("rename.add"), null, typeof(GameObject), true);
                if (RenameEngine.Valid(next) && !engine.targets.Contains(next))
                {
                    engine.targets.Add(next);
                    Edited();
                }
                for (int i = 0; i < engine.targets.Count; i++)
                {
                    using var line = new EditorGUILayout.HorizontalScope();
                    var obj = engine.targets[i];
                    var value = (GameObject)EditorGUILayout.ObjectField(obj, typeof(GameObject), true);
                    if (GUILayout.Button(Text("rename.remove"), GUILayout.Width(85)) || !value)
                    {
                        engine.targets.RemoveAt(i--);
                        Edited();
                    }
                    else if (value != obj && RenameEngine.Valid(value) && !engine.targets.Contains(value))
                    {
                        engine.targets[i] = value;
                        Edited();
                    }
                }

                EditorGUI.BeginChangeCheck();
                engine.includeTargets = EditorGUILayout.ToggleLeft(Text("rename.include"), engine.includeTargets);
                engine.descendants = EditorGUILayout.ToggleLeft(Text("rename.children"), engine.descendants);
                engine.inactive = EditorGUILayout.ToggleLeft(Text("rename.inactive"), engine.inactive);
                Heading(Text("rename.settings"));
                engine.mode = (Mode)GUILayout.Toolbar((int)engine.mode, modes);
                if (engine.mode == Mode.Replace)
                {
                    engine.find = EditorGUILayout.TextField(Text("rename.find"), engine.find);
                    engine.replacement = EditorGUILayout.TextField(Text("rename.with"), engine.replacement);
                    EditorGUILayout.LabelField(Text("rename.hint"), EditorStyles.wordWrappedMiniLabel);
                }
                else if (engine.mode == Mode.Prefix)
                    engine.prefix = EditorGUILayout.TextField(modes[0], engine.prefix);
                else engine.suffix = EditorGUILayout.TextField(modes[1], engine.suffix);
                if (EditorGUI.EndChangeCheck()) Edited();

                Heading(Format("rename.preview", rows.Count));
                if (stale) EditorGUILayout.HelpBox(Text("rename.stale"), MessageType.Warning);
                if (applied > 0) EditorGUILayout.HelpBox(Format("rename.done", applied), MessageType.Info);
                if (rows.Count == 0) EditorGUILayout.LabelField(Text("rename.empty"), EditorStyles.wordWrappedLabel);
                else DrawRows();
            }
            using (new EditorGUI.DisabledScope(dirty || rows.Count == 0 || EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button(Format("rename.apply", rows.Count), GUILayout.Height(30)))
                {
                    stale = !engine.Apply(rows);
                    applied = stale ? 0 : rows.Count;
                    page = 0;
                    Invalidate();
                }
        }

        void DrawRows()
        {
            EditorGUILayout.HelpBox(Text("rename.animation"), MessageType.Warning);
            if (duplicates) EditorGUILayout.HelpBox(Text("rename.duplicate"), MessageType.Warning);
            if (rows.Count > PageSize)
            {
                int last = (rows.Count - 1) / PageSize;
                using var nav = new EditorGUILayout.HorizontalScope();
                using (new EditorGUI.DisabledScope(page == 0))
                    if (GUILayout.Button(Text("rename.previous"))) page--;
                GUILayout.Label($"{page + 1} / {last + 1}", EditorStyles.centeredGreyMiniLabel);
                using (new EditorGUI.DisabledScope(page == last))
                    if (GUILayout.Button(Text("rename.next"))) page++;
            }
            for (int i = page * PageSize; i < Mathf.Min(rows.Count, (page + 1) * PageSize); i++)
            {
                var row = rows[i];
                using var line = new EditorGUILayout.HorizontalScope(EditorStyles.helpBox);
                if (GUILayout.Button(row.duplicate ? "!" : "•", GUILayout.Width(24)))
                    EditorGUIUtility.PingObject(row.obj);
                EditorGUILayout.LabelField(row.before, EditorStyles.wordWrappedLabel);
                GUILayout.Label("→", GUILayout.Width(18));
                EditorGUILayout.LabelField(row.after.Length == 0 ? Text("rename.blank") : row.after,
                    EditorStyles.wordWrappedLabel);
            }
        }

        void Drop()
        {
            var hint = Text("rename.drop.hint");
            var style = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            float height = Mathf.Max(58, 38 + style.CalcHeight(new GUIContent(hint), position.width - 40));
            var area = GUILayoutUtility.GetRect(0, height, GUILayout.ExpandWidth(true));
            var e = Event.current;
            if (hovered && (e.rawType == EventType.DragUpdated || e.rawType == EventType.DragPerform ||
                e.rawType == EventType.DragExited || e.rawType == EventType.MouseLeaveWindow ||
                e.rawType == EventType.MouseUp || e.rawType == EventType.KeyDown && e.keyCode == KeyCode.Escape))
            {
                hovered = false;
                Repaint();
            }
            bool over = area.Contains(e.mousePosition);
            if (over && (e.type == EventType.DragUpdated || e.type == EventType.DragPerform))
            {
                var refs = DragAndDrop.objectReferences;
                bool valid = refs.Length > 0;
                foreach (var item in refs)
                    if (item is not GameObject obj || !RenameEngine.Valid(obj) || engine.targets.Contains(obj))
                        valid = false;
                DragAndDrop.visualMode = valid ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Rejected;
                if (valid && e.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    foreach (GameObject obj in refs)
                        if (!engine.targets.Contains(obj)) engine.targets.Add(obj);
                    Edited();
                }
                else hovered = valid;
                Repaint();
                e.Use();
            }
            if (e.type != EventType.Repaint) return;
            bool hot = hovered && over && DragAndDrop.objectReferences.Length > 0;
            var accent = new Color(.13f, .60f, .96f);
            var fill = accent;
            fill.a = hot ? .34f : .16f;
            EditorGUI.DrawRect(area, fill);
            float line = hot ? 3 : 2;
            EditorGUI.DrawRect(new Rect(area.x, area.y, area.width, line), accent);
            EditorGUI.DrawRect(new Rect(area.x, area.yMax - line, area.width, line), accent);
            EditorGUI.DrawRect(new Rect(area.x, area.y, line, area.height), accent);
            EditorGUI.DrawRect(new Rect(area.xMax - line, area.y, line, area.height), accent);
            GUI.Label(new Rect(area.x, area.y + 6, area.width, 24),
                hot ? Text("rename.drop.ready") : "+  " + Text("rename.drop.idle"),
                new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 14 });
            GUI.Label(new Rect(area.x + 6, area.y + 29, area.width - 12, height - 38), hint, style);
        }
    }
}
