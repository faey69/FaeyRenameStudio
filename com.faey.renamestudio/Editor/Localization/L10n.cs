using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace Faey.RenameStudio
{
    internal static class L10n
    {
        internal const string Preference = "com.faey.studio.uiLanguage";
        internal const string English = "a51c07c9b5694a7e92f767a9df434ce5";
        internal const string Japanese = "660f811473f54960b8d147b337612243";
        const string Tip = "Language for all Faey Studios / すべてのFaey Studioの表示言語";

        [Serializable] internal class Entry { public string key = null, value = null; }
        [Serializable] internal class Catalog { public Entry[] entries = null; }

        static Dictionary<string,string> en, ja;
        static readonly HashSet<string> reported = new();
        static readonly Dictionary<(bool,string),GUIContent> content = new();
        static readonly GUIContent[] options =
        {
            new("Auto / 自動", Tip), new("English", Tip), new("日本語", Tip)
        };
        static int revision;
        static int? active;
        static int Choice => EditorPrefs.GetString(Preference, "") switch { "en" => 1, "ja" => 2, _ => 0 };
        internal static bool Resolve(int choice, SystemLanguage system) =>
            choice == 2 || choice == 0 && system == SystemLanguage.Japanese;
        internal static bool IsJapanese => Resolve(active ?? Choice, Application.systemLanguage);
        internal static void Set(int choice)
        {
            if (choice == 0) EditorPrefs.DeleteKey(Preference);
            else EditorPrefs.SetString(Preference, choice == 2 ? "ja" : "en");
        }

        internal static void Selector()
        {
            int choice = active ?? Choice;
            options[0].text = Application.systemLanguage == SystemLanguage.Japanese
                ? "Auto / 自動 (日本語)" : "Auto / 自動 (English)";
            bool changed = GUI.changed;
            int next = EditorGUILayout.Popup(choice, options, EditorStyles.toolbarPopup, GUILayout.Width(155));
            GUI.changed = changed;
            if (choice != next) EditorApplication.delayCall += () => Set(next);
        }

        // One instance per window. Call Poll from OnInspectorUpdate and OnFocus.
        internal sealed class Window
        {
            int choice = -1, version = -1;
            internal void Poll(EditorWindow window)
            {
                if (choice != Choice || version != revision) window.Repaint();
            }

            internal Scope Begin(Action refresh = null)
            {
                bool update = false;
                if (choice < 0 || Event.current.type == EventType.Layout)
                {
                    int next = Choice;
                    update = choice != next || version != revision;
                    choice = next;
                    version = revision;
                }
                var scope = new Scope(choice);
                try
                {
                    if (update) refresh?.Invoke();
                    return scope;
                }
                catch
                {
                    scope.Dispose();
                    throw;
                }
            }
        }

        internal readonly struct Scope : IDisposable
        {
            readonly int? previous;
            internal Scope(int choice) { previous = active; active = choice; }
            public void Dispose() => active = previous;
        }

        internal static void Invalidate()
        {
            en = ja = null;
            content.Clear();
            revision++;
        }

        static void Report(string error)
        {
            if (reported.Add(error)) Debug.LogWarning("Faey Rename Studio localization: " + error);
        }

        internal static Dictionary<string,string> Parse(string json)
        {
            var values = new Dictionary<string,string>(StringComparer.Ordinal);
            var items = JsonUtility.FromJson<Catalog>(json)?.entries;
            if (items == null) throw new FormatException("Missing entries");
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item?.key) || string.IsNullOrWhiteSpace(item.value))
                    throw new FormatException("Empty localization key or value");
                values.Add(item.key, item.value);
            }
            return values;
        }

        internal static Dictionary<string,string> Load(string guid)
        {
            try
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                if (asset) return Parse(asset.text);
                Report("Missing catalog " + guid);
            }
            catch (Exception e) { Report(guid + " " + e.Message); }
            return new Dictionary<string,string>();
        }

        static string Lookup(string key, bool japanese, bool optional = false)
        {
            if (japanese && (ja ??= Load(Japanese)).TryGetValue(key, out var translated)) return translated;
            if ((en ??= Load(English)).TryGetValue(key, out var fallback))
            {
                if (japanese) Report("ja " + key);
                return fallback;
            }
            if (optional) return "";
            Report("en " + key);
            return key;
        }

        internal static string Text(string key) => Lookup(key, IsJapanese);

        internal static GUIContent Content(string key)
        {
            bool japanese = IsJapanese;
            var id = (japanese, key);
            if (!content.TryGetValue(id, out var value))
                content[id] = value = new GUIContent(Lookup(key, japanese), Lookup(key + ".tooltip", japanese, true));
            return value;
        }

        internal static string Format(string key, params object[] args)
        {
            bool japanese = IsJapanese;
            for (;;)
            {
                string template = Lookup(key, japanese);
                if (template == key) break;
                try { return string.Format(CultureInfo.GetCultureInfo(japanese ? "ja-JP" : "en-US"), template, args); }
                catch (FormatException) { Report("Invalid format " + key); }
                if (!japanese) break;
                japanese = false;
            }
            return key + " " + string.Join(" ", args);
        }
    }

    internal sealed class CatalogImporter : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] from)
        {
            foreach (var paths in new[] { imported, deleted, moved, from })
                foreach (string path in paths)
                    if (path.EndsWith("/Localization/en.json", StringComparison.Ordinal) ||
                        path.EndsWith("/Localization/ja.json", StringComparison.Ordinal))
                    {
                        L10n.Invalidate();
                        return;
                    }
        }
    }
}
