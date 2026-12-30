using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Faey.RenameStudio.L10n;

namespace Faey.RenameStudio
{
    // The page can include unchanged ancestors. Only the original change list goes to Apply.
    internal sealed class PreviewPage
    {
        internal const int Size = 30;
        internal readonly List<(GameObject obj, string before, string after, bool duplicate, int depth, int target)> lines = new();
        readonly Dictionary<Transform, int> numbers = new();
        readonly Dictionary<Transform, int> depths = new();
        readonly List<Transform> path = new();

        internal void Build(RenameEngine engine, List<RenameEngine.Change> changes, int page)
        {
            lines.Clear();
            numbers.Clear();
            depths.Clear();
            for (int i = 0; i < engine.targets.Count; i++)
                if (engine.targets[i]) numbers[engine.targets[i].transform] = i + 1;

            int end = Mathf.Min(changes.Count, (page + 1) * Size);
            for (int i = page * Size; i < end; i++)
            {
                var change = changes[i];
                if (!change.obj) continue;
                var item = change.obj.transform;
                path.Clear();
                int depth = 0, top = 0;
                // Walk only as far as the nearest visible parent. When a page starts
                // mid-branch, repeat the path from the outermost selected target.
                for (var node = item; node; node = node.parent)
                {
                    if (depths.TryGetValue(node, out int existing))
                    {
                        depth = existing + 1;
                        top = path.Count - 1;
                        break;
                    }
                    path.Add(node);
                    if (!engine.descendants) break;
                    if (numbers.ContainsKey(node)) top = path.Count - 1;
                }
                for (int j = top; j >= 0; j--)
                {
                    var node = path[j];
                    numbers.TryGetValue(node, out int number);
                    depths[node] = depth;
                    lines.Add((node.gameObject, j == 0 ? change.before : node.name,
                        j == 0 ? change.after : null, j == 0 && change.duplicate, depth++, number));
                }
            }
        }
    }

    internal sealed class StudioWindow : EditorWindow
    {
        [MenuItem("Tools/Faey/Rename Studio")]
        static void Open() => GetWindow<StudioWindow>("Faey Rename Studio");

        internal readonly RenameEngine engine = new();
        readonly L10n.Window language = new();
        readonly string[] modes = new string[3];
        List<RenameEngine.Change> rows = new();
        Vector2 scroll;
        readonly PreviewPage preview = new();
        GUIStyle boldName;
        const int PageSize = PreviewPage.Size;
        int page;
        List<RenameEngine.Change> lastBatch;
        string undoLabel, undoneAction;
        bool restored, restoreRejected;
        bool dirty = true, hovered, stale, duplicates;

        void OnEnable()
        {
            minSize = new Vector2(460, 420);
            wantsMouseEnterLeaveWindow = true;
            Undo.undoRedoEvent += OnUndoRedo;
            EditorApplication.hierarchyChanged += Invalidate;
        }

        void OnDisable()
        {
            Undo.undoRedoEvent -= OnUndoRedo;
            EditorApplication.hierarchyChanged -= Invalidate;
        }

        void Invalidate() { dirty = true; Repaint(); }
        void OnInspectorUpdate() => language.Poll(this);
        void OnFocus() => language.Poll(this);
        void OnLostFocus() => hovered = false;
        void Edited()
        {
            page = 0;
            lastBatch = null;
            restored = restoreRejected = false;
            undoneAction = null;
            stale = false;
            Invalidate();
        }

        internal void ApplyBatch(List<RenameEngine.Change> changes)
        {
            Edited();
            stale = !engine.Apply(changes, out undoLabel);
            if (!stale) lastBatch = changes;
        }

        internal void RestoreBatch()
        {
            restored = RenameEngine.Restore(lastBatch);
            restoreRejected = !restored;
            Invalidate();
        }

        void OnUndoRedo(in UndoRedoInfo info)
        {
            // An unrelated Undo can run before the rename. Check the actual names
            // once per event without advancing Unity's history on the user's behalf.
            if (lastBatch == null)
            {
                Edited();
                return;
            }
            bool allBefore = true, allAfter = true;
            foreach (var change in lastBatch)
            {
                if (!change.obj) { Edited(); return; }
                string current = change.obj.name;
                allBefore &= current == change.before;
                allAfter &= current == change.after;
            }
            if (!allBefore && !allAfter) { Edited(); return; }
            restored = allBefore;
            restoreRejected = false;
            undoneAction = allAfter && !info.isRedo ? info.undoName ?? "" : null;
            Invalidate();
        }

        internal string Notice()
        {
            if (lastBatch == null) return null;
            if (restoreRejected) return Text("rename.restoreRejected");
            if (restored) return Format("rename.restored", lastBatch.Count);
            if (undoneAction == "") return Format("rename.unnamedUndo", undoLabel);
            if (undoneAction != null)
                return Format("rename.stillApplied", undoneAction, undoLabel);
            return Format("rename.done", lastBatch.Count, undoLabel);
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
                preview.Build(engine, rows, page);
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
                    GUILayout.Label($"#{i + 1}", EditorStyles.boldLabel, GUILayout.Width(42));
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
                if (rows.Count == 0) EditorGUILayout.LabelField(Text("rename.empty"), EditorStyles.wordWrappedLabel);
                else DrawRows();
            }
            var notice = Notice();
            if (notice != null)
            {
                using var status = new EditorGUILayout.HorizontalScope();
                EditorGUILayout.HelpBox(notice, restoreRejected ? MessageType.Warning : MessageType.Info);
                if (!restored && !restoreRejected)
                {
                    using var disabled = new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode);
                    if (GUILayout.Button(Content("rename.restore"), GUILayout.Width(116), GUILayout.Height(30)))
                        RestoreBatch();
                }
            }
            using (new EditorGUI.DisabledScope(dirty || rows.Count == 0 || EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button(Format("rename.apply", rows.Count), GUILayout.Height(30)))
                {
                    GUI.FocusControl(null);
                    EditorGUIUtility.editingTextField = false;
                    ApplyBatch(rows);
                }
        }

        void DrawRows()
        {
            EditorGUILayout.HelpBox(Text("rename.animation"), MessageType.Warning);
            if (duplicates) EditorGUILayout.HelpBox(Text("rename.duplicate"), MessageType.Warning);
            if (rows.Count > PageSize)
            {
                int last = (rows.Count - 1) / PageSize;
                int previous = page;
                using var nav = new EditorGUILayout.HorizontalScope();
                using (new EditorGUI.DisabledScope(page == 0))
                    if (GUILayout.Button(Text("rename.previous"))) page--;
                GUILayout.Label($"{page + 1} / {last + 1}", EditorStyles.centeredGreyMiniLabel);
                using (new EditorGUI.DisabledScope(page == last))
                    if (GUILayout.Button(Text("rename.next"))) page++;
                if (previous != page) preview.Build(engine, rows, page);
            }
            boldName ??= new GUIStyle(EditorStyles.wordWrappedLabel) { fontStyle = FontStyle.Bold };
            var select = Content("rename.select");
            foreach (var row in preview.lines)
            {
                if (row.depth == 0) GUILayout.Space(7);
                using var line = new EditorGUILayout.HorizontalScope(EditorStyles.helpBox);
                using var disabled = new EditorGUI.DisabledScope(!row.obj);
                float indent = Mathf.Min(row.depth * 13, position.width * .18f);
                GUILayout.Space(indent);
                if (GUILayout.Button(row.duplicate ? "!" : row.depth == 0 ? "•" : "↳", GUILayout.Width(24)))
                    EditorGUIUtility.PingObject(row.obj);
                var style = row.target > 0 ? boldName : EditorStyles.wordWrappedLabel;
                var before = row.before.Length == 0 ? Text("rename.blank") : row.before;
                var name = row.target > 0 ? $"#{row.target}  {before}" : before;
                if (row.after == null) GUILayout.Label(name, style, GUILayout.ExpandWidth(true));
                else
                {
                    GUILayout.Label(name, style, GUILayout.Width((position.width - 150) * .55f - indent));
                    GUILayout.Label("→", GUILayout.Width(18));
                    GUILayout.Label(row.after.Length == 0 ? Text("rename.blank") : row.after,
                        style, GUILayout.ExpandWidth(true));
                }
                if (GUILayout.Button(select, GUILayout.Width(62))) SelectObject(row.obj);
            }
        }

        internal static void SelectObject(GameObject obj)
        {
            if (!obj) return;
            Selection.activeGameObject = obj;
            EditorGUIUtility.PingObject(obj);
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
