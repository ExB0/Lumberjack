using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class TMPFontReplacer : EditorWindow
{
    private TMP_FontAsset _targetFont;
    private bool _includeUGUI = true;
    private bool _include3D = true;
    private bool _includeInactive = true;
    private bool _includePrefabs = false;

    private Vector2 _scrollPos;
    private List<Component> _found = new List<Component>();
    private HashSet<Component> _excluded = new HashSet<Component>();
    private string _lastReport = "";

    [MenuItem("Tools/TMP Font Replacer")]
    public static void Open()
    {
        var w = GetWindow<TMPFontReplacer>("TMP Font Replacer");
        w.minSize = new Vector2(500, 400);
        w.Scan();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(5);

        EditorGUILayout.LabelField("Настройки замены", EditorStyles.boldLabel);

        _targetFont = (TMP_FontAsset)EditorGUILayout.ObjectField(
            "Целевой шрифт", _targetFont, typeof(TMP_FontAsset), false);

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Что обрабатывать:", EditorStyles.boldLabel);

        _includeUGUI = EditorGUILayout.ToggleLeft("TextMeshProUGUI (UGUI)", _includeUGUI);
        _include3D = EditorGUILayout.ToggleLeft("TextMeshPro (3D)", _include3D);
        _includeInactive = EditorGUILayout.ToggleLeft("Включая неактивные объекты", _includeInactive);
        _includePrefabs = EditorGUILayout.ToggleLeft("Включая префабы из Project", _includePrefabs);

        EditorGUILayout.Space(8);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Сканировать сцену", GUILayout.Height(25)))
            Scan();

        GUI.enabled = _targetFont != null && _found.Count > 0;

        if (GUILayout.Button("Заменить шрифт у всех", GUILayout.Height(25)))
        {
            if (EditorUtility.DisplayDialog(
                "Подтверждение",
                $"Заменить шрифт у {VisibleCount()} объектов на «{_targetFont.name}»?",
                "Заменить", "Отмена"))
            {
                ApplyReplace();
            }
        }

        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        if (_targetFont == null)
        {
            EditorGUILayout.HelpBox("Укажите целевой шрифт (TMP_Font Asset).", MessageType.Warning);
        }

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField($"Найдено объектов: {_found.Count}  |  Показано: {VisibleCount()}",
            EditorStyles.boldLabel);

        if (!string.IsNullOrEmpty(_lastReport))
            EditorGUILayout.HelpBox(_lastReport, MessageType.Info);

        EditorGUILayout.Space(4);
        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

        foreach (var comp in _found)
        {
            if (comp == null) continue;
            if (_excluded.Contains(comp)) continue;

            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            string type = comp is TextMeshProUGUI ? "[UGUI]" : "[TMP3D]";
            GUILayout.Label(type, GUILayout.Width(60));

            TMP_FontAsset current = null;
            string text = "";

            if (comp is TextMeshProUGUI ugui) { current = ugui.font; text = ugui.text; }
            else if (comp is TextMeshPro tmp) { current = tmp.font; text = tmp.text; }

            string path = GetPath(comp.gameObject);
            if (GUILayout.Button(path, EditorStyles.label, GUILayout.ExpandWidth(true)))
            {
                Selection.activeGameObject = comp.gameObject;
                EditorGUIUtility.PingObject(comp.gameObject);
            }

            GUILayout.Label(current != null ? current.name : "<none>",
                EditorStyles.miniLabel, GUILayout.Width(180));

            string shortText = string.IsNullOrEmpty(text) ? "<пусто>" : text.Replace("\n", " ");
            if (shortText.Length > 40) shortText = shortText.Substring(0, 40) + "...";
            GUILayout.Label(shortText, EditorStyles.miniLabel, GUILayout.Width(200));

            if (GUILayout.Button("Перейти", GUILayout.Width(65)))
            {
                Selection.activeGameObject = comp.gameObject;
                EditorGUIUtility.PingObject(comp.gameObject);
                SceneView.FrameLastActiveSceneView();
            }

            if (GUILayout.Button("Убрать", GUILayout.Width(65)))
                _excluded.Add(comp);

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    private int VisibleCount()
    {
        int n = 0;
        foreach (var c in _found)
            if (c != null && !_excluded.Contains(c)) n++;
        return n;
    }

    private void Scan()
    {
        _found.Clear();
        _excluded.Clear();
        _lastReport = "";

        // --- UGUI ---
        if (_includeUGUI)
        {
            var all = _includeInactive
                ? Resources.FindObjectsOfTypeAll<TextMeshProUGUI>()
                : Object.FindObjectsOfType<TextMeshProUGUI>(false);

            foreach (var t in all)
            {
                if (t == null) continue;
                if (!_includePrefabs && !IsSceneObject(t)) continue;
                if (!_includeInactive && !t.gameObject.activeInHierarchy) continue;
                _found.Add(t);
            }
        }

        // --- 3D TMP ---
        if (_include3D)
        {
            var all = _includeInactive
                ? Resources.FindObjectsOfTypeAll<TextMeshPro>()
                : Object.FindObjectsOfType<TextMeshPro>(false);

            foreach (var t in all)
            {
                if (t == null) continue;
                if (!_includePrefabs && !IsSceneObject(t)) continue;
                if (!_includeInactive && !t.gameObject.activeInHierarchy) continue;
                _found.Add(t);
            }
        }
    }

    private void ApplyReplace()
    {
        if (_targetFont == null) return;

        int changed = 0;

        Undo.SetCurrentGroupName("Replace TMP Font");
        int group = Undo.GetCurrentGroup();

        foreach (var comp in _found)
        {
            if (comp == null) continue;
            if (_excluded.Contains(comp)) continue;

            if (comp is TextMeshProUGUI ugui)
            {
                if (ugui.font == _targetFont) continue;
                Undo.RecordObject(ugui, "Replace TMP Font");
                ugui.font = _targetFont;
                EditorUtility.SetDirty(ugui);
                changed++;
            }
            else if (comp is TextMeshPro tmp)
            {
                if (tmp.font == _targetFont) continue;
                Undo.RecordObject(tmp, "Replace TMP Font");
                tmp.font = _targetFont;
                EditorUtility.SetDirty(tmp);
                changed++;
            }
        }

        Undo.CollapseUndoOperations(group);

        // Помечаем сцены как изменённые
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
        {
            var scene = EditorSceneManager.GetSceneAt(i);
            if (scene.isLoaded) EditorSceneManager.MarkSceneDirty(scene);
        }

        AssetDatabase.SaveAssets();

        _lastReport = $"Готово! Заменено компонентов: {changed} на «{_targetFont.name}».";
        Debug.Log($"[TMP Font Replacer] {_lastReport}");
    }

    private static bool IsSceneObject(Component comp)
    {
        if (comp == null) return false;
        if (EditorUtility.IsPersistent(comp)) return false;
        var go = comp.gameObject;
        if (go == null) return false;
        if (!go.scene.IsValid()) return false;
        if (string.IsNullOrEmpty(go.scene.name)) return false;
        return true;
    }

    private static string GetPath(GameObject go)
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