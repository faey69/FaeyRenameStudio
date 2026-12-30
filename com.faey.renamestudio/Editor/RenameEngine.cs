using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Faey.RenameStudio.Tests")]

namespace Faey.RenameStudio
{
    internal enum Mode { Prefix, Suffix, Replace }

    internal sealed class RenameEngine
    {
        internal readonly List<GameObject> targets = new();
        internal bool includeTargets = true, descendants = true, inactive = true;
        internal Mode mode = Mode.Suffix;
        internal string prefix = "", suffix = "", find = "", replacement = "";

        internal readonly struct Change
        {
            internal readonly GameObject obj;
            internal readonly string before, after;
            internal readonly bool duplicate;
            internal Change(GameObject obj, string before, string after, bool duplicate = false)
            {
                this.obj = obj;
                this.before = before;
                this.after = after;
                this.duplicate = duplicate;
            }
        }

        readonly HashSet<string> duplicates = new();
        readonly List<int> siblings = new();
        readonly Dictionary<GameObject, int> indices = new();
        readonly List<Transform> hierarchy = new();
        readonly HashSet<GameObject> seen = new();
        readonly HashSet<Transform> selected = new();
        readonly HashSet<Transform> parents = new();
        readonly HashSet<UnityEngine.SceneManagement.Scene> scenes = new();
        readonly HashSet<string> names = new();
        readonly List<GameObject> roots = new();

        internal static bool Valid(GameObject obj) => obj && !EditorUtility.IsPersistent(obj) &&
            obj.scene.IsValid() && obj.scene.isLoaded && (obj.hideFlags & HideFlags.NotEditable) == 0;

        internal List<Change> Preview()
        {
            var changes = new List<Change>();
            if (mode == Mode.Replace ? find.Length == 0 || find == replacement :
                (mode == Mode.Prefix ? prefix : suffix).Length == 0) return changes;

            seen.Clear();
            indices.Clear();
            parents.Clear();
            scenes.Clear();
            selected.Clear();
            if (descendants && targets.Count > 1)
                foreach (var target in targets)
                    if (Valid(target)) selected.Add(target.transform);
            foreach (var target in targets)
            {
                if (!Valid(target) || seen.Contains(target) || CoveredByAncestor(target)) continue;
                if (includeTargets) Visit(target);
                if (!descendants) continue;
                target.GetComponentsInChildren(inactive, hierarchy);
                foreach (var item in hierarchy)
                    if (item.gameObject != target) Visit(item.gameObject);
            }

            // Compare final names with every sibling, including unchanged objects.
            foreach (var parent in parents)
            {
                names.Clear();
                for (int i = 0; i < parent.childCount; i++) Count(parent.GetChild(i).gameObject);
                MarkDuplicates();
            }
            foreach (var scene in scenes)
            {
                names.Clear();
                scene.GetRootGameObjects(roots);
                foreach (var root in roots) Count(root);
                MarkDuplicates();
            }
            return changes;

            // Traverse overlapping targets in hierarchy order even when a child was added first.
            bool CoveredByAncestor(GameObject target)
            {
                if (selected.Count < 2) return false;
                for (var parent = target.transform.parent; parent; parent = parent.parent)
                    if (selected.Contains(parent)) return true;
                return false;
            }

            void Visit(GameObject obj)
            {
                if (!seen.Add(obj) || !Valid(obj) || (!inactive && !obj.activeInHierarchy)) return;
                var before = obj.name;
                var after = mode switch
                {
                    Mode.Prefix => prefix + before,
                    Mode.Suffix => before + suffix,
                    _ => before.Replace(find, replacement)
                };
                if (before == after) return;
                indices.Add(obj, changes.Count);
                changes.Add(new Change(obj, before, after));
                if (obj.transform.parent) parents.Add(obj.transform.parent);
                else scenes.Add(obj.scene);
            }

            void Count(GameObject obj)
            {
                bool changed = indices.TryGetValue(obj, out int index);
                if (changed) siblings.Add(index);
                var name = changed ? changes[index].after : obj.name;
                if (!names.Add(name)) duplicates.Add(name);
            }

            void MarkDuplicates()
            {
                foreach (int i in siblings)
                {
                    var row = changes[i];
                    if (duplicates.Contains(row.after))
                        changes[i] = new Change(row.obj, row.before, row.after, true);
                }
                duplicates.Clear();
                siblings.Clear();
            }
        }

        internal bool Apply(List<Change> displayed) => Apply(displayed, out _);

        internal bool Apply(List<Change> displayed, out string undoLabel)
        {
            undoLabel = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode || displayed.Count == 0) return false;
            var fresh = Preview();
            if (fresh.Count != displayed.Count) return false;
            for (int i = 0; i < fresh.Count; i++)
            {
                var row = fresh[i];
                var prior = displayed[i];
                if (row.obj != prior.obj || row.before != prior.before ||
                    row.after != prior.after || row.duplicate != prior.duplicate) return false;
            }

            undoLabel = L10n.Text("rename.undo");
            WriteNames(fresh, undoLabel, false);
            return true;
        }

        // This is a new edit, not a rewind of the global Undo stack. Validate the
        // entire batch first so later manual renames cannot be overwritten.
        internal static bool Restore(List<Change> batch)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || batch == null || batch.Count == 0)
                return false;
            foreach (var row in batch)
                if (!Valid(row.obj) || row.obj.name != row.after) return false;
            WriteNames(batch, L10n.Text("rename.restore"), true);
            return true;
        }

        static void WriteNames(List<Change> batch, string label, bool restore)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(label);
            try
            {
                foreach (var row in batch)
                {
                    // Let Unity record the name and its prefab override in the same
                    // serialized edit. Do not separately record the whole instance.
                    using var serialized = new SerializedObject(row.obj);
                    using var name = serialized.FindProperty("m_Name");
                    name.stringValue = restore ? row.before : row.after;
                    serialized.ApplyModifiedProperties();
                }
                Undo.CollapseUndoOperations(group);
            }
            finally
            {
                Undo.IncrementCurrentGroup();
            }
        }
    }
}
