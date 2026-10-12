using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using GameResources;
using Loot;

public static class GoldPrefabSetup
{
    const string Root = "Assets/Game/";
    static Material gold;
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Type(UnityEngine.Object target)
    {
        var so = new SerializedObject(target);
        so.FindProperty("_lootType").intValue = (int)LootType.Gold;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static GameObject Clone(string source, string dest, Action<GameObject> edit)
    {
        Check(AssetDatabase.LoadAssetAtPath<GameObject>(dest) == null, "Already exists: " + dest);
        var go = PrefabUtility.LoadPrefabContents(source);
        try
        {
            go.name = Path.GetFileNameWithoutExtension(dest);
            edit(go);
            return PrefabUtility.SaveAsPrefabAsset(go, dest);
        }
        finally { PrefabUtility.UnloadPrefabContents(go); }
    }
    static void Recolor(GameObject go, bool all = false)
    {
        foreach(var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for(int i = 0; i < mats.Length; i++)
                if(mats[i] != null && (all || mats[i].name.IndexOf("Crystal", StringComparison.OrdinalIgnoreCase) >= 0)) mats[i] = gold;
            r.sharedMaterials = mats;
        }
        foreach(var t in go.GetComponentsInChildren<Transform>(true))
            t.name = t.name.Replace("Crystal", "Gold");
    }
    [MenuItem("Tools/Create Gold Prefabs")]
    public static void Run()
    {
        Check(!EditorApplication.isPlaying, "Exit Play Mode first");
        Check(!File.Exists(Root + "Resources/Visuals/RockGold.prefab"), "Gold already exists");
        gold = new Material(Shader.Find("Standard"));
        gold.name = "GoldOre";
        gold.color = new Color(1f, 0.64f, 0.08f);
        gold.SetFloat("_Metallic", 0.72f);
        gold.SetFloat("_Glossiness", 0.55f);
        AssetDatabase.CreateAsset(gold, Root + "Materials/GoldOre.mat");
        var config = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<ResourceConfig>(Root + "Resources/Configs/Crystal.asset"));
        config.name = "Gold";
        Type(config);
        AssetDatabase.CreateAsset(config, Root + "Resources/Configs/Gold.asset");
        var loot = Clone(Root + "Prefabs/LootModels/CrystalLoot.prefab", Root + "Prefabs/LootModels/GoldLoot.prefab", go => { Recolor(go, true); Type(go.GetComponent<LootItem>()); });
        var rock = Clone(Root + "Resources/Visuals/RockCrystal.prefab", Root + "Resources/Visuals/RockGold.prefab", go =>
        {
            Recolor(go);
            var old = go.GetComponent<CrystalVisual>();
            var json = EditorJsonUtility.ToJson(old);
            UnityEngine.Object.DestroyImmediate(old);
            var visual = go.AddComponent<GoldVisual>();
            EditorJsonUtility.FromJsonOverwrite(json, visual);
            Set(go.GetComponent<Resource>(), "_config", config);
            // Metallic ore does not need the crystal sparkle clock.
            foreach(var sparkle in go.GetComponentsInChildren<CrystalSparkleRuntime>(true)) UnityEngine.Object.DestroyImmediate(sparkle);
            foreach(var spawner in go.GetComponentsInChildren<Spawners.ShardSpawner>(true))
            {
                var so = new SerializedObject(spawner);
                var prefabs = so.FindProperty("_prefabs");
                for(int i=0; i<prefabs.arraySize; i++)
                {
                    var original = prefabs.GetArrayElementAtIndex(i).objectReferenceValue as Component;
                    if(original == null) continue;
                    string source = AssetDatabase.GetAssetPath(original);
                    string dest = Root + "Prefabs/Shard/" + original.name.Replace("Crystal", "Gold") + ".prefab";
                    var shard = AssetDatabase.LoadAssetAtPath<GameObject>(dest) ?? Clone(source, dest, x => Recolor(x, true));
                    prefabs.GetArrayElementAtIndex(i).objectReferenceValue = shard.GetComponent(original.GetType());
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        });
        var rubble = Clone(Root + "Resources/Visuals/CrystalRubble.prefab", Root + "Resources/Visuals/GoldRubble.prefab", go => Recolor(go));
        var point = Clone(Root + "Resources/Points/RockCrystalPoint.prefab", Root + "Resources/Points/RockGoldPoint.prefab", go =>
        {
            var respawn = go.GetComponent<ResourceRespawnPoint>();
            var so = new SerializedObject(respawn);
            var old = so.FindProperty("_initialResource").objectReferenceValue as Component;
            Vector3 pos = old.transform.localPosition;
            Quaternion rot = old.transform.localRotation;
            Vector3 scale = old.transform.localScale;
            UnityEngine.Object.DestroyImmediate(old.gameObject);
            var initial = (GameObject)PrefabUtility.InstantiatePrefab(rock, go.transform);
            initial.transform.localPosition = pos;
            initial.transform.localRotation = rot;
            initial.transform.localScale = scale;
            Set(respawn, "_initialResource", initial.GetComponent<Resource>());
            Set(respawn, "_resourcePrefab", rock.GetComponent<Resource>());
            Set(respawn, "_respawnVisualPrefab", rubble);
        });
        string factoryPath = Root + "Prefabs/LootFactory.prefab";
        var factoryRoot = PrefabUtility.LoadPrefabContents(factoryPath);
        try
        {
            var so = new SerializedObject(factoryRoot.GetComponent<LootFactory>());
            var configs = so.FindProperty("_configs");
            int index = configs.arraySize;
            configs.InsertArrayElementAtIndex(index);
            configs.GetArrayElementAtIndex(index).FindPropertyRelative("_lootType").intValue = (int)LootType.Gold;
            configs.GetArrayElementAtIndex(index).FindPropertyRelative("_prefab").objectReferenceValue = loot.GetComponent<LootItem>();
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(factoryRoot, factoryPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(factoryRoot); }
        AssetDatabase.SaveAssets();
        Check(rock.GetComponent<GoldVisual>() != null, "Gold visual missing");
        Check(rock.GetComponent<Resource>().LootType == LootType.Gold, "Wrong resource type");
        Check(rock.GetComponentsInChildren<Collider>(true).Length > 0, "No colliders");
        foreach(var go in new[]{rock, rubble, loot, point})
            foreach(var t in go.GetComponentsInChildren<Transform>(true))
                Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0, "Missing script: " + t.name);
        Check(rock.GetComponentsInChildren<Renderer>(true).Any(r => r.sharedMaterials.Contains(gold)), "No gold material");
        Debug.Log("GOLD_SETUP_OK: gold rock, visual, loot, rubble, respawn point, factory and tool configured; references validated.");
    }
}
