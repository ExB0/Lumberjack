using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class Level01ObjectivesAuthoring
{
    private const string Report = "Backups/Level01-Before-Objectives/inspection.txt";
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Inspect")]
    public static void Inspect()
    {
        var scene = SceneManager.GetActiveScene();
        var b = new StringBuilder();
        b.AppendLine($"Scene: {scene.path}, dirty: {scene.isDirty}, playing: {EditorApplication.isPlaying}, compiling: {EditorApplication.isCompiling}");
        foreach (var root in scene.GetRootGameObjects())
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            var components = t.GetComponents<Component>();
            if (!components.Any(c => c is MonoBehaviour) && t.parent != null) continue;
            b.AppendLine($"\n{PathOf(t)} active={t.gameObject.activeInHierarchy} pos={t.position}");
            foreach (var c in components)
            {
                if (c == null) { b.AppendLine("MISSING SCRIPT"); continue; }
                b.AppendLine(c.GetType().FullName);
                if (c is MonoBehaviour && !c.GetType().Namespace?.StartsWith("Unity") == true)
                    b.AppendLine(EditorJsonUtility.ToJson(c));
            }
        }
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Report));
        File.WriteAllText(Report, b.ToString());
        Debug.Log("Level01 inspection saved to " + Report);
    }
    private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
}
