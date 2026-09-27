using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;

public class TMPTextFinder : EditorWindow
{
    private Vector2 _scrollPos;
    private List<TMPEntry> _entries = new List<TMPEntry>();
    private string _filter = "";
    private bool _onlyWithLetters = true;

    // Временно скрытые компоненты (сбрасывается при Refresh)
    private HashSet<Component> _hidden = new HashSet<Component>();

    private class TMPEntry
    {
        public Component Component;
        public string Text;
        public string GameObjectPath;
        public bool IsUGUI;
    }

    [MenuItem("Tools/TMP Text Finder")]
    public static void Open()
    {
        var window = GetWindow<TMPTextFinder>("TMP Text Finder");
        window.minSize = new Vector2(600, 300);
        window.Refresh();
    }

    private void OnGUI()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Button("Обновить", EditorStyles.toolbarButton, GUILayout.Width(80)))
            Refresh();

        GUILayout.Label("Фильтр:", GUILayout.Width(50));
        _filter = GUILayout.TextField(_filter, EditorStyles.toolbarSearchField);

        _onlyWithLetters = GUILayout.Toggle(_onlyWithLetters, "Только с буквами",
            EditorStyles.toolbarButton, GUILayout.Width(130));

        GUILayout.FlexibleSpace();

        int visibleCount = 0;
        foreach (var e in _entries)
            if (e.Component != null && !_hidden.Contains(e.Component)) visibleCount++;

        GUILayout.Label($"Показано: {visibleCount} / {_entries.Count}", EditorStyles.label);

        if (_hidden.Count > 0)
        {
            if (GUILayout.Button($"Вернуть скрытые ({_hidden.Count})",
                EditorStyles.toolbarButton, GUILayout.Width(160)))
            {
                _hidden.Clear();
            }
        }

        EditorGUILayout.EndHorizontal();

        if (_entries.Count == 0)
        {
            EditorGUILayout.HelpBox("Объекты не найдены. Нажмите 'Обновить'.", MessageType.Info);
            return;
        }

        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

        foreach (var entry in _entries)
        {
            if (entry.Component == null) continue;
            if (_hidden.Contains(entry.Component)) continue;

            string display = string.IsNullOrEmpty(entry.Text)
                ? "<пусто>"
                : entry.Text.Replace("\n", " ").Replace("\r", " ");

            if (!string.IsNullOrEmpty(_filter) &&
                display.IndexOf(_filter, System.StringComparison.OrdinalIgnoreCase) < 0 &&
                entry.GameObjectPath.IndexOf(_filter, System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            // Тип компонента
            string typeLabel = entry.IsUGUI ? "[UGUI]" : "[TMP3D]";
            GUILayout.Label(typeLabel, GUILayout.Width(60));

            // Название объекта (кликабельно)
            if (GUILayout.Button(entry.GameObjectPath, EditorStyles.label, GUILayout.ExpandWidth(true)))
            {
                Selection.activeGameObject = entry.Component.gameObject;
                EditorGUIUtility.PingObject(entry.Component.gameObject);
            }

            // Текст
            string shortText = display.Length > 60 ? display.Substring(0, 60) + "..." : display;
            GUILayout.Label(shortText, EditorStyles.miniLabel, GUILayout.Width(300));

            // Перейти
            if (GUILayout.Button("Перейти", GUILayout.Width(70)))
            {
                Selection.activeGameObject = entry.Component.gameObject;
                EditorGUIUtility.PingObject(entry.Component.gameObject);
                SceneView.FrameLastActiveSceneView();
            }

            // Убрать из списка (только на текущую сессию)
            if (GUILayout.Button("Убрать", GUILayout.Width(70)))
            {
                _hidden.Add(entry.Component);
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    private void Refresh()
    {
        _entries.Clear();
        _hidden.Clear(); // при новом сканировании скрытые снова появляются

        var uguiTexts = Resources.FindObjectsOfTypeAll<TextMeshProUGUI>();
        foreach (var tmp in uguiTexts)
        {
            if (!IsSceneObject(tmp)) continue;
            AddEntry(tmp, tmp.text, true);
        }

        var tmp3dTexts = Resources.FindObjectsOfTypeAll<TextMeshPro>();
        foreach (var tmp in tmp3dTexts)
        {
            if (!IsSceneObject(tmp)) continue;
            AddEntry(tmp, tmp.text, false);
        }
    }

    private void AddEntry(Component comp, string text, bool isUGUI)
    {
        if (_onlyWithLetters && !ContainsLetters(text))
            return;

        _entries.Add(new TMPEntry
        {
            Component = comp,
            Text = text,
            GameObjectPath = GetGameObjectPath(comp.gameObject),
            IsUGUI = isUGUI
        });
    }

    private static bool ContainsLetters(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        return Regex.IsMatch(text, @"\p{L}");
    }

    private static bool IsSceneObject(Component comp)
    {
        if (comp == null) return false;
        if (EditorUtility.IsPersistent(comp)) return false;
        if (comp.gameObject == null) return false;
        if (!comp.gameObject.scene.IsValid()) return false;
        if (comp.gameObject.scene.name == null) return false;
        return true;
    }

    private static string GetGameObjectPath(GameObject go)
    {
        string path = go.name;
        Transform t = go.transform.parent;
        while (t != null)
        {
            path = t.name + "/" + path;
            t = t.parent;
        }
        return path;
    }
}