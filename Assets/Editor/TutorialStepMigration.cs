using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using GameResources;
using Tutorial.Tutorial3D;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnloadingArea;

public static class TutorialStepMigration
{
    private const string ControllerGuid = "99b867fd37daaa14d8174b1f5f49029e";

    [MenuItem("Tools/Lumberjack/Tutorial/Migrate steps to enum")]
    public static void MigrateFromMenu() => Debug.Log(MigrateAll());

    public static string MigrateAll()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before migrating.");
        Scene original = SceneManager.GetActiveScene();
        string backup = Path.Combine("Library", "TutorialStepMigrationBackup", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        var report = new List<string>();
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Game/Scenes" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string source = File.ReadAllText(path);
                if (!source.Contains(ControllerGuid)) continue;
                bool legacy = HasLegacySteps(source);
                Backup(path, backup);
                Scene scene = SceneManager.GetSceneByPath(path);
                bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
                if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    int changed = 0;
                    foreach (GameObject root in scene.GetRootGameObjects())
                        foreach (TutorialController controller in root.GetComponentsInChildren<TutorialController>(true))
                            changed += Migrate(controller, legacy);
                    if (changed > 0)
                    {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                        if (!alreadyLoaded) PreserveOtherComponents(path, source);
                        report.Add(path + ": " + changed + " steps");
                    }
                }
                finally
                {
                    if (!alreadyLoaded) EditorSceneManager.CloseScene(scene, true);
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string source = File.ReadAllText(path);
                if (!source.Contains(ControllerGuid)) continue;
                bool legacy = HasLegacySteps(source);
                Backup(path, backup);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int changed = 0;
                    foreach (TutorialController controller in root.GetComponentsInChildren<TutorialController>(true))
                        changed += Migrate(controller, legacy);
                    if (changed > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        PreserveOtherComponents(path, source);
                        report.Add(path + ": " + changed + " steps");
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }
        finally
        {
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
        }
        return string.Join("\n", report) + "\nBackups: " + backup;
    }

    private static void Backup(string path, string folder)
    {
        string destination = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        File.Copy(path, destination, true);
    }

    // Unity can clear unrelated missing asset references when saving an old scene.
    // Keep only the serialized TutorialController changes for assets opened by this migration.
    private static void PreserveOtherComponents(string path, string original)
    {
        const string pattern = @"^--- !u!114 &(?<id>[^\r\n]+)\r?\n.*?(?=^--- !u!|\z)";
        const RegexOptions options = RegexOptions.Multiline | RegexOptions.Singleline;
        var changed = new Dictionary<string, string>();
        foreach (Match block in Regex.Matches(File.ReadAllText(path), pattern, options))
            if (block.Value.Contains(ControllerGuid)) changed[block.Groups["id"].Value] = block.Value;
        string result = Regex.Replace(original, pattern, block =>
        {
            string replacement;
            return block.Value.Contains(ControllerGuid) && changed.TryGetValue(block.Groups["id"].Value, out replacement)
                ? replacement : block.Value;
        }, options);
        File.WriteAllText(path, result);
    }

    private static bool HasLegacySteps(string source)
    {
        const string pattern = @"^--- !u!114 &[^\r\n]+\r?\n.*?(?=^--- !u!|\z)";
        foreach (Match block in Regex.Matches(source, pattern, RegexOptions.Multiline | RegexOptions.Singleline))
            if (block.Value.Contains(ControllerGuid) &&
                (block.Value.Contains("_steps:\n  - _target:") || block.Value.Contains("_steps:\r\n  - _target:")))
                return true;
        return false;
    }

    private static int Migrate(TutorialController controller, bool forceLegacy)
    {
        var serialized = new SerializedObject(controller);
        SerializedProperty steps = serialized.FindProperty("_steps");
        int changed = 0;
        for (int i = 0; i < steps.arraySize; i++)
        {
            SerializedProperty step = steps.GetArrayElementAtIndex(i);
            SerializedProperty type = step.FindPropertyRelative("_type");
            if (!forceLegacy && type.intValue != (int)TutorialStepType.NotConfigured) continue;
            TutorialStepType inferred = Infer(step);
            if (inferred == TutorialStepType.NotConfigured) continue;
            if (changed == 0) Undo.RecordObject(controller, "Migrate tutorial step types");
            type.intValue = (int)inferred;
            changed++;
        }
        if (changed > 0) serialized.ApplyModifiedProperties();
        return changed;
    }

    private static TutorialStepType Infer(SerializedProperty step)
    {
        if (step.FindPropertyRelative("_button").objectReferenceValue != null) return TutorialStepType.ClickButton;
        if (step.FindPropertyRelative("_waitForInventory").boolValue) return TutorialStepType.HaveResource;
        if (!string.IsNullOrWhiteSpace(step.FindPropertyRelative("_objectiveId").stringValue))
            return TutorialStepType.CompleteObjective;
        if (step.FindPropertyRelative("_waitForSale").boolValue) return TutorialStepType.SellResource;
        var target = step.FindPropertyRelative("_target").objectReferenceValue as Transform;
        if (target == null) return TutorialStepType.NotConfigured;
        if (target.GetComponentInChildren<Resource>(true) != null) return TutorialStepType.DestroyResource;
        if (target.GetComponentInChildren<UnloadZone>(true) != null) return TutorialStepType.BuildStructure;
        return TutorialStepType.ReachTarget;
    }
}
