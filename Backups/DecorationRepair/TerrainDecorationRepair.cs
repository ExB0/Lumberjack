using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TerrainDecorationRepair
{
    const string Source = "Assets/Game/Scenes/TestTerrain/ReferenceIsland/LandscapeTerrain.asset";
    [MenuItem("Tools/Lumberjack/Decorations/Inspect")]
    public static void Inspect()
    {
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(Source);
        var b = new StringBuilder();
        for(int i=0;i<data.treePrototypes.Length;i++)
        {
            var p=data.treePrototypes[i].prefab;
            var rows=data.treeInstances.Where(t=>t.prototypeIndex==i).ToArray();
            b.AppendLine($"{i}: {p.name}, count={rows.Length}, scale={p.transform.localScale}, rotation={p.transform.localEulerAngles}");
            foreach(var r in p.GetComponentsInChildren<Renderer>(true))
                foreach(var m in r.sharedMaterials) b.AppendLine($" material={m.name} shader={m.shader.name}");
            b.AppendLine("colors="+string.Join(",",rows.Select(t=>t.color.ToString()).Distinct()));
        }
        Directory.CreateDirectory("Backups/DecorationRepair");
        File.WriteAllText("Backups/DecorationRepair/inspection.txt",b.ToString());
        Debug.Log(b.ToString());
    }
    [MenuItem("Tools/Lumberjack/Decorations/Repair Empty Prototypes")]
    public static void Repair()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        var data=AssetDatabase.LoadAssetAtPath<TerrainData>(Source);
        if(data.treeInstanceCount!=0) throw new InvalidOperationException("Terrain has instances; refusing to remove prototypes.");
        var expected=new[]{"SM_Env_Grass_Tuft_02","Desert_Pebbles_1","Desert_Rock_1"};
        if(data.treePrototypes.Any(p=>p.prefab==null || !expected.Contains(p.prefab.name)))
            throw new InvalidOperationException("Unexpected prototype; refusing modification.");
        const string settingsPath="Assets/PluginYourGames/Resources/SettingsYG2.asset";
        var settings=AssetDatabase.LoadMainAssetAtPath(settingsPath);
        var serialized=new SerializedObject(settings);
        var log=serialized.FindProperty("Basic.logInEditor");
        if(log==null) throw new InvalidOperationException("YG log setting not found.");
        Directory.CreateDirectory("Backups/DecorationRepair");
        if(!File.Exists("Backups/DecorationRepair/LandscapeTerrain.asset"))
            File.Copy(Source,"Backups/DecorationRepair/LandscapeTerrain.asset");
        if(!File.Exists("Backups/DecorationRepair/SettingsYG2.asset"))
            File.Copy(settingsPath,"Backups/DecorationRepair/SettingsYG2.asset");
        Undo.RecordObject(data,"Remove unused incompatible terrain prototypes");
        data.treePrototypes=Array.Empty<TreePrototype>();
        EditorUtility.SetDirty(data);
        log.boolValue=false;
        serialized.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        File.WriteAllText("Backups/DecorationRepair/result.txt",$"prototypes={data.treePrototypes.Length}, instances={data.treeInstanceCount}, YG logInEditor={log.boolValue}");
        Debug.Log("Unused Terrain prototypes removed. YG informational editor logging disabled.");
    }
}
