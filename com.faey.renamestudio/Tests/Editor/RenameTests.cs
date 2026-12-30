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
                    window.ShowUtility();
                    window.position = new Rect(100, 100, 460, 420);
                }
                Assert.IsTrue(windows.Any(w => w is StudioWindow));
                Debug.Log($"Studio windows tested: {windows.Count}");
                foreach (int choice in new[] { 1, 2, 0 })
                {
                    L10n.Set(choice);
                    foreach (var window in windows) window.Repaint();
                    yield return null;
                    yield return null;
                    Assert.AreEqual(L10n.Resolve(choice, Application.systemLanguage), L10n.IsJapanese);
                    Assert.AreEqual("Hair_前_A", engine.Preview().Last().after);
                }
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
