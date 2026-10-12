using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using GameResources;
using Spawners;

public static class GoldShardSetup
{
    [MenuItem("Tools/Create Gold Shards")]
    public static void Run()
    {
        const string root = "Assets/Game/Prefabs/Shard/";
        const string rockPath = "Assets/Game/Resources/Visuals/RockGold.prefab";
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/GoldOre.mat");
        if(material == null) throw new Exception("GoldOre material missing");
        if(!AssetDatabase.IsValidFolder(root + "ShardGold")) AssetDatabase.CreateFolder(root.TrimEnd('/'), "ShardGold");
        var shards = new Shard[3];
        for(int i=0; i<3; i++)
        {
            string suffix = (i+1).ToString("00");
            string destination = root + "ShardGold/ShardGold_" + suffix + ".prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(destination) != null) throw new Exception("Already exists: " + destination);
            var go = PrefabUtility.LoadPrefabContents(root + "ShardCrystal/ShardCrystal_" + suffix + ".prefab");
            try
            {
                go.name = "ShardGold_" + suffix;
                foreach(var r in go.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterials = r.sharedMaterials.Select(x => material).ToArray();
                if(go.GetComponent<CrystalSparkleRuntime>() == null) go.AddComponent<CrystalSparkleRuntime>();
                var saved = PrefabUtility.SaveAsPrefabAsset(go, destination);
                shards[i] = saved.GetComponent<Shard>();
                if(shards[i] == null || saved.GetComponent<Rigidbody>() == null || saved.GetComponent<Collider>() == null)
                    throw new Exception("Shard physics or component missing: " + destination);
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
        }
        var rock = PrefabUtility.LoadPrefabContents(rockPath);
        try
        {
            var spawner = rock.GetComponentInChildren<ShardSpawner>(true);
            if(spawner == null) spawner = rock.AddComponent<ShardSpawner>();
            var crystal = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Resources/Visuals/RockCrystal.prefab");
            var template = crystal.GetComponentInChildren<ShardSpawner>(true);
            if(template != null) EditorUtility.CopySerialized(template, spawner);
            var so = new SerializedObject(spawner);
            var prefabs = so.FindProperty("_prefabs");
            prefabs.arraySize = shards.Length;
            for(int i=0; i<shards.Length; i++) prefabs.GetArrayElementAtIndex(i).objectReferenceValue = shards[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            if(rock.GetComponent<GoldVisual>() == null) throw new Exception("GoldVisual missing");
            PrefabUtility.SaveAsPrefabAsset(rock, rockPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(rock); }
        AssetDatabase.SaveAssets();
        var resource = AssetDatabase.LoadAssetAtPath<GameObject>(rockPath);
        var check = new SerializedObject(resource.GetComponentInChildren<ShardSpawner>(true));
        var refs = check.FindProperty("_prefabs");
        for(int i=0; i<3; i++) if(refs.GetArrayElementAtIndex(i).objectReferenceValue != shards[i]) throw new Exception("Shard reference mismatch");
        Selection.activeObject = shards[0].gameObject;
        AssetDatabase.OpenAsset(Selection.activeObject);
        Debug.Log("GOLD_SHARDS_OK: 3 gold shard prefabs with physics and sparkle, connected to RockGold hits; references validated.");
    }
}
