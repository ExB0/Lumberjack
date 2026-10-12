using System;
using UnityEditor;
using UnityEngine;
using GameResources;

public static class GoldGlowSetup
{
    [MenuItem("Tools/Enable Gold Glow")]
    public static void Run()
    {
        const string root = "Assets/Game/";
        var gold = AssetDatabase.LoadAssetAtPath<Material>(root + "Materials/GoldOre.mat");
        var crystal = AssetDatabase.LoadAssetAtPath<Material>(root + "Materials/CrystalOre.mat");
        if (gold == null || crystal == null) throw new Exception("Missing ore material");
        Undo.RecordObject(gold, "Enable Gold Glow");
        gold.shader = crystal.shader;
        gold.CopyPropertiesFromMaterial(crystal);
        gold.SetColor("_MainColor", new Color(1f, 0.64f, 0.08f));
        gold.SetColor("_InnerColor", new Color(1f, 0.56f, 0.06f));
        gold.SetColor("_RimColor", new Color(1f, 0.78f, 0.22f));
        gold.SetColor("_SparkleColor", new Color(1f, 0.93f, 0.58f));
        gold.SetColor("_Color", new Color(1f, 0.64f, 0.08f));
        gold.SetFloat("_SparkleTime", 0f);
        EditorUtility.SetDirty(gold);
        foreach(var path in new[]{"Resources/Visuals/RockGold.prefab", "Resources/Visuals/GoldRubble.prefab", "Prefabs/LootModels/GoldLoot.prefab"})
        {
            var go = PrefabUtility.LoadPrefabContents(root + path);
            try
            {
                if(go.GetComponent<CrystalSparkleRuntime>() == null) go.AddComponent<CrystalSparkleRuntime>();
                PrefabUtility.SaveAsPrefabAsset(go, root + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
        }
        AssetDatabase.SaveAssets();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(root + "Resources/Visuals/RockGold.prefab");
        AssetDatabase.OpenAsset(Selection.activeObject);
        Debug.Log("GOLD_GLOW_OK: crystal rim glow and animated sparkle enabled with golden colors.");
    }
}
