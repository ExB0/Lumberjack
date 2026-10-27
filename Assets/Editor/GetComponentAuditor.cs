using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public class GetComponentAuditor : EditorWindow
{
    private const string SCRIPTS_PATH = "Assets/Game/Scripts";

    private class Result
    {
        public string FilePath;
        public string ClassName;
        public List<int> LineNumbers = new List<int>();
    }

    private List<Result> _results = new List<Result>();
    private Vector2 _scroll;
    private HashSet<string> _ignoredFiles = new HashSet<string>();

    [MenuItem("Tools/GetComponent Auditor")]
    public static void ShowWindow()
    {
        var w = GetWindow<GetComponentAuditor>("GetComponent Auditor");
        w.minSize = new Vector2(600, 400);
        w.LoadIgnored();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);
        if (GUILayout.Button("Scan Scripts", GUILayout.Height(30)))
        {
            Scan();
        }

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField($"Ќайдено скриптов без RequireComponent: {_results.Count}", EditorStyles.boldLabel);

        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        for (int i = 0; i < _results.Count; i++)
        {
            var r = _results[i];

            EditorGUILayout.BeginVertical("box");

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(r.ClassName, EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("ѕерейти", GUILayout.Width(80)))
            {
                GoToFile(r);
            }
            if (GUILayout.Button("«абыть", GUILayout.Width(80)))
            {
                _ignoredFiles.Add(r.FilePath);
                SaveIgnored();
                _results.RemoveAt(i);
                i--;
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField(r.FilePath, EditorStyles.miniLabel);
            EditorGUILayout.LabelField($"GetComponent вызовы на строках: {string.Join(", ", r.LineNumbers)}", EditorStyles.miniLabel);

            EditorGUILayout.EndVertical();
        }

        EditorGUILayout.EndScrollView();
    }

    private void Scan()
    {
        _results.Clear();
        LoadIgnored();

        if (!Directory.Exists(SCRIPTS_PATH))
        {
            EditorUtility.DisplayDialog("ќшибка", $"ѕуть не найден: {SCRIPTS_PATH}", "OK");
            return;
        }

        var files = Directory.GetFiles(SCRIPTS_PATH, "*.cs", SearchOption.AllDirectories);

        // “ќЋ№ ќ строгий GetComponent Ч с учЄтом слова после (не InChildren/InParent и не TryGetComponent).
        // (?<!Try) Ч исключает TryGetComponent
        // GetComponent Ч сам вызов
        // (?!\w) Ч следующий символ Ќ≈ буква/цифра/подчЄркивание (отсекает InChildren, InParent, InAll и т.п.)
        // \s*[<(] Ч затем открывающа€ скобка или углова€ скобка (generic)
        var getCompRegex = new Regex(@"(?<!Try)\bGetComponent(?!\w)\s*[<(]", RegexOptions.Compiled);
        var requireRegex = new Regex(@"\[RequireComponent\s*\(", RegexOptions.Compiled);

        int progress = 0;
        foreach (var file in files)
        {
            progress++;
            if (EditorUtility.DisplayCancelableProgressBar(
                "—канирование скриптов", file, (float)progress / files.Length))
                break;

            string content = File.ReadAllText(file);
            var matches = getCompRegex.Matches(content);
            if (matches.Count == 0) continue;

            if (requireRegex.IsMatch(content)) continue;
            if (_ignoredFiles.Contains(file)) continue;

            // »щем строки с GetComponent
            var lineNumbers = new List<int>();
            var lines = content.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (getCompRegex.IsMatch(lines[i]))
                    lineNumbers.Add(i + 1);
            }

            string className = ExtractClassName(content) ?? Path.GetFileNameWithoutExtension(file);

            _results.Add(new Result
            {
                FilePath = file.Replace('\\', '/'),
                ClassName = className,
                LineNumbers = lineNumbers
            });
        }

        EditorUtility.ClearProgressBar();
        _results = _results.OrderBy(r => r.ClassName).ToList();
    }

    private static string ExtractClassName(string content)
    {
        var m = Regex.Match(content, @"\bclass\s+(\w+)");
        return m.Success ? m.Groups[1].Value : null;
    }

    private void GoToFile(Result r)
    {
        var asset = AssetDatabase.LoadAssetAtPath<MonoScript>(r.FilePath);
        if (asset != null)
        {
            AssetDatabase.OpenAsset(asset);
            Selection.activeObject = asset;
        }
        else
        {
            var obj = AssetDatabase.LoadAssetAtPath<Object>(r.FilePath);
            if (obj != null)
                EditorGUIUtility.PingObject(obj);
        }
    }

    private const string PREF_KEY = "GetComponentAuditor_Ignored";

    private void LoadIgnored()
    {
        _ignoredFiles.Clear();
        var raw = EditorPrefs.GetString(PREF_KEY, "");
        if (string.IsNullOrEmpty(raw)) return;
        foreach (var s in raw.Split('|'))
            if (!string.IsNullOrEmpty(s))
                _ignoredFiles.Add(s);
    }

    private void SaveIgnored()
    {
        EditorPrefs.SetString(PREF_KEY, string.Join("|", _ignoredFiles));
    }

    [MenuItem("Tools/GetComponent Auditor/Clear Ignored List")]
    private static void ClearIgnored()
    {
        EditorPrefs.DeleteKey(PREF_KEY);
        Debug.Log("[GetComponentAuditor] —писок 'забытых' очищен.");
    }
}