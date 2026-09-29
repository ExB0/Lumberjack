#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace EditorTools
{
    public class NamespaceChecker : EditorWindow
    {
        private const string ScanRoot = "Assets/Game/Scripts";
        private const string RootNamespacePrefix = ""; // например "MyGame"

        private class Entry
        {
            public string AssetPath;
            public string ExpectedNamespace;
            public string ActualNamespace;
        }

        private readonly List<Entry> _mismatches = new List<Entry>();
        private readonly HashSet<string> _ignored = new HashSet<string>();
        private Vector2 _scroll;
        private string _lastReport = "";

        [MenuItem("Tools/Namespace Checker")]
        private static void Open()
        {
            var window = GetWindow<NamespaceChecker>("Namespace Checker");
            window.minSize = new Vector2(700, 350);
            window.Scan();
        }

        private void OnGUI()
        {
            DrawToolbar();

            if (_mismatches.Count == 0)
            {
                EditorGUILayout.HelpBox("Несоответствий не найдено.", MessageType.Info);
                if (!string.IsNullOrEmpty(_lastReport))
                    EditorGUILayout.HelpBox(_lastReport, MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField($"Найдено несоответствий: {_mismatches.Count}", EditorStyles.boldLabel);
            if (!string.IsNullOrEmpty(_lastReport))
                EditorGUILayout.HelpBox(_lastReport, MessageType.Info);

            EditorGUILayout.Space(4);
            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
            for (int i = _mismatches.Count - 1; i >= 0; i--)
                DrawEntry(_mismatches[i], i);
            EditorGUILayout.EndScrollView();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("Rescan", EditorStyles.toolbarButton, GUILayout.Width(80)))
                Scan();

            if (GUILayout.Button("Clear Ignored", EditorStyles.toolbarButton, GUILayout.Width(110)))
            {
                _ignored.Clear();
                Scan();
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField($"Ignored: {_ignored.Count}", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawEntry(Entry entry, int index)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            // Левая часть — информация
            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            EditorGUILayout.LabelField(entry.AssetPath, EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Expected: {entry.ExpectedNamespace}");
            var actual = string.IsNullOrEmpty(entry.ActualNamespace) ? "<none>" : entry.ActualNamespace;
            EditorGUILayout.LabelField($"Actual:   {actual}");
            EditorGUILayout.EndVertical();

            // Правая часть — кнопки
            EditorGUILayout.BeginVertical(GUILayout.Width(180));

            EditorGUILayout.BeginHorizontal();

            // Копировать namespace (приоритет — Expected)
            string toCopy = !string.IsNullOrEmpty(entry.ExpectedNamespace)
                ? entry.ExpectedNamespace
                : entry.ActualNamespace;

            if (GUILayout.Button(new GUIContent("Copy", "Скопировать Expected namespace"), GUILayout.Width(80), GUILayout.Height(22)))
            {
                EditorGUIUtility.systemCopyBuffer = toCopy;
                _lastReport = $"Скопировано: {toCopy}";
            }

            // Открыть скрипт в IDE
            if (GUILayout.Button(new GUIContent("Открыть", "Открыть скрипт в IDE"), GUILayout.Width(80), GUILayout.Height(22)))
            {
                var obj = AssetDatabase.LoadAssetAtPath<Object>(entry.AssetPath);
                if (obj != null)
                    AssetDatabase.OpenAsset(obj);
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();

            // Перейти — выделяет и подсвечивает ассет в Project
            if (GUILayout.Button(new GUIContent("Перейти", "Выделить и показать в Project"), GUILayout.Width(80), GUILayout.Height(22)))
            {
                var obj = AssetDatabase.LoadAssetAtPath<Object>(entry.AssetPath);
                if (obj != null)
                {
                    Selection.activeObject = obj;
                    EditorGUIUtility.PingObject(obj);
                }
            }

            // Убрать из списка
            if (GUILayout.Button(new GUIContent("Убрать", "Скрыть из списка"), GUILayout.Width(80), GUILayout.Height(22)))
            {
                _ignored.Add(entry.AssetPath);
                _mismatches.RemoveAt(index);
                GUIUtility.ExitGUI();
                return;
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        private void Scan()
        {
            _mismatches.Clear();
            _lastReport = "";

            if (!Directory.Exists(ScanRoot))
            {
                Debug.LogWarning($"[NamespaceChecker] Папка не найдена: {ScanRoot}");
                return;
            }

            var guids = AssetDatabase.FindAssets("t:MonoScript", new[] { ScanRoot });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".cs"))
                    continue;

                if (_ignored.Contains(path))
                    continue;

                var expected = BuildExpectedNamespace(path);
                var actual = ExtractNamespace(File.ReadAllText(path));

                if (expected != actual)
                {
                    _mismatches.Add(new Entry
                    {
                        AssetPath = path,
                        ExpectedNamespace = expected,
                        ActualNamespace = actual
                    });
                }
            }

            _mismatches.Sort((a, b) => string.CompareOrdinal(a.AssetPath, b.AssetPath));
            Repaint();
        }

        private static string BuildExpectedNamespace(string assetPath)
        {
            var normalized = assetPath.Replace('\\', '/');
            if (!normalized.StartsWith(ScanRoot + "/"))
                return string.Empty;

            var relative = normalized.Substring(ScanRoot.Length + 1);
            var lastSlash = relative.LastIndexOf('/');
            if (lastSlash < 0)
                return string.IsNullOrEmpty(RootNamespacePrefix) ? string.Empty : RootNamespacePrefix;

            var folderPart = relative.Substring(0, lastSlash);
            var ns = folderPart.Replace('/', '.');
            return string.IsNullOrEmpty(RootNamespacePrefix) ? ns : RootNamespacePrefix + "." + ns;
        }

        private static string ExtractNamespace(string source)
        {
            var match = Regex.Match(source, @"^\s*namespace\s+([A-Za-z_][\w\.]*)\s*[{\;]", RegexOptions.Multiline);
            return match.Success ? match.Groups[1].Value : string.Empty;
        }
    }
}
#endif