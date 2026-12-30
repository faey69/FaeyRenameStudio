using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Faey.RenameStudio.Tests
{
    public class RenameTests
    {
        GameObject root, child, leaf;
        RenameEngine engine;

        [SetUp]
        public void Create()
        {
            root = new GameObject("Hair_Hair_");
            child = new GameObject("hair");
            leaf = new GameObject("Hair_前");
            child.transform.SetParent(root.transform);
            leaf.transform.SetParent(child.transform);
            child.SetActive(false);
            engine = new RenameEngine { suffix = "_A" };
            engine.targets.Add(root);
        }

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(root);

        [Test]
        public void AppendOnceIncludingInactiveAndUndoRedo()
        {
            engine.targets.Add(child);
            var rows = engine.Preview();
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("hair", child.name);
            Assert.IsTrue(engine.Apply(rows));
            Assert.AreEqual("hair_A", child.name);
            Assert.AreEqual("Hair_Hair__A", root.name);
            Assert.AreEqual("Hair_前_A", leaf.name);
            Undo.PerformUndo();
            Assert.AreEqual("Hair_Hair_", root.name);
            Assert.AreEqual("hair", child.name);
            Assert.AreEqual("Hair_前", leaf.name);
            Undo.PerformRedo();
            Assert.AreEqual("Hair_前_A", leaf.name);
        }

        [Test]
        public void ReplaceAllCaseSensitiveAndRemove()
        {
            engine.mode = Mode.Replace;
            Assert.IsEmpty(engine.Preview());
            engine.find = "Hair_";
            engine.replacement = "A";
            Assert.AreEqual(2, engine.Preview().Count);
            Assert.IsTrue(engine.Apply(engine.Preview()));
            Assert.AreEqual("AA", root.name);
            Assert.AreEqual("hair", child.name);
            engine.find = "A";
            engine.replacement = "";
            Assert.IsTrue(engine.Apply(engine.Preview()));
            Assert.AreEqual("", root.name);
            Assert.AreEqual("前", leaf.name);
        }

        [Test]
        public void PrefixAndScope()
        {
            engine.mode = Mode.Prefix;
            engine.prefix = "前";
            engine.inactive = false;
            Assert.AreEqual("前Hair_Hair_", engine.Preview().Single().after);
            engine.includeTargets = false;
            Assert.IsEmpty(engine.Preview());
            engine.inactive = true;
            Assert.AreEqual(2, engine.Preview().Count);
            engine.descendants = false;
            Assert.IsEmpty(engine.Preview());
        }

        [Test]
        public void CollisionWithUnchangedSiblingInvalidatesPreview()
        {
            engine.targets.Clear();
            engine.targets.Add(child);
            engine.descendants = false;
            var rows = engine.Preview();
            var sibling = new GameObject("hair_A");
            sibling.transform.SetParent(root.transform);
            Assert.IsTrue(engine.Preview().Single().duplicate);
            Assert.IsFalse(engine.Apply(rows));
            Assert.AreEqual("hair", child.name);
            sibling.name = "other";
            child.name = "changed";
            Assert.IsFalse(engine.Apply(rows));
        }

        [Test]
        public void RecordsInstanceOverridesOnly()
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/RenameFixture.prefab");
            GameObject instance = null;
            try
            {
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                Assert.IsFalse(RenameEngine.Valid(prefab));
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                engine.targets.Clear();
                engine.targets.Add(instance);
                Assert.IsTrue(engine.Apply(engine.Preview()));
                Assert.IsTrue(PrefabUtility.GetPropertyModifications(instance)
                    .Any(p => p.propertyPath == "m_Name" && p.value == "hair_A"));
                Assert.AreEqual("hair", prefab.transform.GetChild(0).name);
            }
            finally
            {
                if (instance) Object.DestroyImmediate(instance);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator NestedPrefabBatchesKeepOverridesAndSeparateUndoSteps()
        {
            var innerPath = AssetDatabase.GenerateUniqueAssetPath("Assets/RenameInner.prefab");
            var outerPath = AssetDatabase.GenerateUniqueAssetPath("Assets/RenameOuter.prefab");
            var container = new GameObject("Outfit");
            GameObject instance = null;
            string lastAction = null;
            void Observe(in UndoRedoInfo info) => lastAction = info.undoName;
            try
            {
                var inner = PrefabUtility.SaveAsPrefabAsset(root, innerPath);
                var nested = (GameObject)PrefabUtility.InstantiatePrefab(inner);
                nested.transform.SetParent(container.transform);
                var outer = PrefabUtility.SaveAsPrefabAsset(container, outerPath);
                instance = (GameObject)PrefabUtility.InstantiatePrefab(outer);
                var part = instance.transform.GetChild(0).GetChild(0).gameObject;
                part.name = "Custom";
                part.transform.localPosition = Vector3.up;
                PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                PrefabUtility.RecordPrefabInstancePropertyModifications(part.transform);
                engine.targets.Clear();
                engine.targets.Add(instance);
                yield return null;

                Undo.undoRedoEvent += Observe;
                Assert.IsTrue(engine.Apply(engine.Preview(), out string label));
                yield return null;
                Assert.AreEqual("Custom_A", part.name);
                engine.suffix = "_B";
                Assert.IsTrue(engine.Apply(engine.Preview()));
                yield return null;
                Assert.AreEqual("Custom_A_B", part.name);
                Undo.PerformUndo();
                yield return null;
                Assert.AreEqual(label, lastAction);
                Assert.AreEqual("Custom_A", part.name);
                Assert.AreEqual("Hair_前_A", part.transform.GetChild(0).name);
                Undo.PerformUndo();
                yield return null;
                Assert.AreEqual("Custom", part.name);
                Assert.AreEqual("Hair_前", part.transform.GetChild(0).name);
                Assert.AreEqual(Vector3.up, part.transform.localPosition);
                Assert.AreEqual("hair", inner.transform.GetChild(0).name);
                Assert.AreEqual("hair", outer.transform.GetChild(0).GetChild(0).name);
                Assert.IsTrue(PrefabUtility.GetPropertyModifications(instance)
                    .Any(p => p.propertyPath == "m_Name" && p.value == "Custom"));
            }
            finally
            {
                Undo.undoRedoEvent -= Observe;
                if (instance) Object.DestroyImmediate(instance);
                Object.DestroyImmediate(container);
                AssetDatabase.DeleteAsset(outerPath);
                AssetDatabase.DeleteAsset(innerPath);
            }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator OneUndoRestoresLargePrefabAfterEditorUpdates()
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/RenameBatchFixture.prefab");
            GameObject instance = null;
            try
            {
                for (int i = 0; i < 519; i++)
                    new GameObject($"Hair_{i}").transform.SetParent(root.transform);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var objects = instance.GetComponentsInChildren<Transform>(true);
                Assert.AreEqual(522, objects.Length);
                engine.targets.Clear();
                engine.targets.Add(instance);
                engine.prefix = "X_";
                engine.find = "Hair_";
                engine.replacement = "Fringe_";
                yield return null;
                foreach (var mode in new[] { Mode.Prefix, Mode.Suffix, Mode.Replace })
                {
                    engine.mode = mode;
                    var before = objects.Select(o => o.name).ToArray();
                    var rows = engine.Preview();
                    Assert.Greater(rows.Count, 500);
                    Assert.IsTrue(engine.Apply(rows));
                    yield return null;
                    yield return null;
                    Assert.IsTrue(rows.All(r => r.obj.name == r.after));
                    Undo.PerformUndo();
                    yield return null;
                    CollectionAssert.AreEqual(before, objects.Select(o => o.name), mode.ToString());
                    Undo.PerformRedo();
                    yield return null;
                    Assert.IsTrue(rows.All(r => r.obj.name == r.after));
                    Assert.IsTrue(RenameEngine.Restore(rows));
                    yield return null;
                    CollectionAssert.AreEqual(before, objects.Select(o => o.name), mode.ToString());
                }
            }
            finally
            {
                if (instance) Object.DestroyImmediate(instance);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void RestoreNamesPreservesInterveningEditAndIsItselfUndoable()
        {
            var window = ScriptableObject.CreateInstance<StudioWindow>();
            try
            {
                using var english = new L10n.Scope(1);
                window.engine.targets.Add(root);
                window.engine.suffix = "_A";
                window.ApplyBatch(window.engine.Preview());
                Undo.RecordObject(root.transform, "Record Modification");
                root.transform.localPosition = Vector3.right;
                Undo.FlushUndoRecordObjects();
                Undo.IncrementCurrentGroup();

                window.RestoreBatch();
                Assert.AreEqual("Hair_Hair_", root.name);
                Assert.AreEqual("hair", child.name);
                Assert.AreEqual("Hair_前", leaf.name);
                Assert.AreEqual(Vector3.right, root.transform.localPosition);
                StringAssert.Contains("Restored 3", window.Notice());
                Undo.PerformUndo();
                Assert.AreEqual("hair_A", child.name);
                Assert.AreEqual(Vector3.right, root.transform.localPosition);
                Undo.PerformRedo();
                Assert.AreEqual("hair", child.name);
                Assert.AreEqual(Vector3.right, root.transform.localPosition);
            }
            finally { Object.DestroyImmediate(window); }
        }

        [Test]
        public void RestoreRejectsWholeBatchWhenOneNameChangedOrAnObjectWasDeleted()
        {
            var changes = engine.Preview();
            Assert.IsTrue(engine.Apply(changes));
            leaf.name = "Manual";
            Assert.IsFalse(RenameEngine.Restore(changes));
            Assert.AreEqual("Manual", leaf.name);
            Assert.AreEqual("hair_A", child.name);
            Object.DestroyImmediate(leaf);
            Assert.IsFalse(RenameEngine.Restore(changes));
            Assert.AreEqual("Hair_Hair__A", root.name);
        }

        [Test]
        public void NoticeDistinguishesAnotherUndoFromRestoringNames()
        {
            var window = ScriptableObject.CreateInstance<StudioWindow>();
            try
            {
                using var english = new L10n.Scope(1);
                window.engine.targets.Add(root);
                window.engine.suffix = "_A";
                window.ApplyBatch(window.engine.Preview());
                StringAssert.Contains("Rename GameObjects", window.Notice());

                Undo.SetCurrentGroupName("Record Modification");
                Undo.RecordObject(root.transform, "Record Modification");
                root.transform.localPosition = Vector3.right;
                Undo.FlushUndoRecordObjects();
                Undo.IncrementCurrentGroup();
                Undo.PerformUndo();
                Assert.AreEqual(Vector3.zero, root.transform.localPosition);
                Assert.AreEqual("hair_A", child.name);
                StringAssert.Contains("Record Modification", window.Notice());
                using (new L10n.Scope(2))
                {
                    StringAssert.Contains("Rename GameObjects", window.Notice());
                    StringAssert.Contains("変更されたまま", window.Notice());
                }
                Undo.PerformUndo();
                Assert.AreEqual("hair", child.name);
                StringAssert.Contains("Restored 3", window.Notice());
                Undo.PerformRedo();
                Assert.AreEqual("hair_A", child.name);
                StringAssert.Contains("Rename GameObjects", window.Notice());
            }
            finally { Object.DestroyImmediate(window); }
        }

        [Test]
        public void CatalogsAndLanguageSwitch()
        {
            var en = L10n.Load(L10n.English);
            var ja = L10n.Load(L10n.Japanese);
            Assert.IsNotEmpty(en);
            CollectionAssert.AreEquivalent(en.Keys, ja.Keys);
            Assert.IsTrue(L10n.Resolve(0, SystemLanguage.Japanese));
            Assert.IsFalse(L10n.Resolve(0, SystemLanguage.French));
            using (new L10n.Scope(1)) Assert.AreEqual("Rename (3)", L10n.Format("rename.apply", 3));
            using (new L10n.Scope(2)) Assert.AreEqual("名前を変更（3）", L10n.Format("rename.apply", 3));
            Assert.AreEqual("Hair_前_A", engine.Preview().Last().after);
        }

        [Test]
        public void NestedTargetsKeepTheirNumbersAndAppearOnceInHierarchyOrder()
        {
            engine.targets.Insert(0, child);
            var page = new PreviewPage();
            var rows = engine.Preview();
            page.Build(engine, rows, 0);
            CollectionAssert.AreEqual(new[] { root, child, leaf }, page.lines.Select(x => x.obj));
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, page.lines.Select(x => x.target));
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, page.lines.Select(x => x.depth));
            engine.descendants = false;
            page.Build(engine, engine.Preview(), 0);
            CollectionAssert.AreEqual(new[] { 0, 0 }, page.lines.Select(x => x.depth));
        }

        [Test]
        public void UnchangedParentsAreContextAndSelectUsesExactObject()
        {
            var other = new GameObject(leaf.name);
            other.transform.SetParent(root.transform);
            engine.mode = Mode.Replace;
            engine.find = "前";
            var page = new PreviewPage();
            var changes = engine.Preview();
            page.Build(engine, changes, 0);
            CollectionAssert.AreEqual(new[] { root, child, leaf, other }, page.lines.Select(x => x.obj));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 1 }, page.lines.Select(x => x.depth));
            Assert.AreEqual(2, page.lines.Count(x => x.after == null));
            Assert.AreEqual(2, changes.Count);
            var saved = Selection.objects;
            try
            {
                StudioWindow.SelectObject(page.lines[2].obj);
                Assert.AreSame(leaf, Selection.activeGameObject);
                StudioWindow.SelectObject(page.lines[3].obj);
                Assert.AreSame(other, Selection.activeGameObject);
                Assert.AreSame(root, engine.targets.Single());
                Assert.AreEqual("Hair_前", other.name);
            }
            finally { Selection.objects = saved; }
        }

        [Test]
        public void PreviewFiveHundredChangesAcrossTwoTargets()
        {
            engine.targets.Clear();
            engine.includeTargets = false;
            for (int group = 0; group < 2; group++)
            {
                var target = new GameObject("Group");
                target.transform.SetParent(root.transform);
                engine.targets.Add(target);
                for (int i = 0; i < 250; i++)
                    new GameObject($"Part {i}").transform.SetParent(target.transform);
            }
            var changes = engine.Preview();
            var page = new PreviewPage();
            Assert.AreEqual(500, changes.Count);
            for (int i = 0; i * PreviewPage.Size < changes.Count; i++)
            {
                page.Build(engine, changes, i);
                Assert.IsTrue(page.lines[0].target > 0);
                CollectionAssert.AreEqual(changes.Skip(i * PreviewPage.Size).Take(PreviewPage.Size).Select(x => x.obj),
                    page.lines.Where(x => x.after != null).Select(x => x.obj));
                Assert.LessOrEqual(page.lines.Count, PreviewPage.Size + 2);
            }

            const int runs = 100;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < runs; i++) changes = engine.Preview();
            double previewMs = timer.Elapsed.TotalMilliseconds / runs;
            timer.Restart();
            for (int i = 0; i < runs; i++) page.Build(engine, changes, i % 17);
            double pageMs = timer.Elapsed.TotalMilliseconds / runs;
            Debug.Log($"500 objects, mean over {runs} runs: preview {previewMs:F3} ms, page data {pageMs:F3} ms.");
        }

        [Test]
        public void LargeHierarchy()
        {
            for (int i = 0; i < 2000; i++)
                new GameObject(i.ToString()).transform.SetParent(root.transform);
            Assert.AreEqual(2003, engine.Preview().Count);
            Assert.IsFalse(engine.Preview().Any(row => row.duplicate));
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator OpenStudiosAndSwitchLanguage()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Window testing requires a graphics device.");
            var previous = EditorPrefs.HasKey(L10n.Preference) ? EditorPrefs.GetString(L10n.Preference) : null;
            var windows = new System.Collections.Generic.List<EditorWindow>();
            try
            {
                foreach (var ns in new[] { "RenameStudio", "ColorStudio", "Prefabs", "ToggleStudio" })
                {
                    var type = TypeCache.GetTypesDerivedFrom<EditorWindow>()
                        .FirstOrDefault(t => t.FullName == $"Faey.{ns}.StudioWindow");
                    if (type == null) continue;
                    var window = (EditorWindow)ScriptableObject.CreateInstance(type);
                    windows.Add(window);
                    if (window is StudioWindow rename)
                    {
                        rename.engine.targets.Add(root);
                        rename.engine.suffix = "_A";
                    }
                    window.ShowUtility();
                    window.position = new Rect(100, 100, 460, 420);
                }
                var studio = windows.OfType<StudioWindow>().Single();
                studio.ApplyBatch(studio.engine.Preview());
                Debug.Log($"Studio windows tested: {windows.Count}");
                foreach (int choice in new[] { 1, 2, 0 })
                {
                    L10n.Set(choice);
                    foreach (var window in windows) window.Repaint();
                    yield return null;
                    yield return null;
                    Assert.AreEqual(L10n.Resolve(choice, Application.systemLanguage), L10n.IsJapanese);
                    Assert.AreEqual("Hair_前_A", leaf.name);
                    Assert.IsNotNull(studio.Notice());
                }
                studio.RestoreBatch();
                Assert.AreEqual("Hair_前", leaf.name);
            }
            finally
            {
                if (previous == null) EditorPrefs.DeleteKey(L10n.Preference);
                else EditorPrefs.SetString(L10n.Preference, previous);
                foreach (var window in windows) if (window) window.Close();
            }
        }
    }
}
