using System;
using UnityEditor;
using UnityEngine;
using GameResources;

public static class GoldLootIconSetup
{
    [MenuItem("Tools/Apply Gold Loot Icon")]
    public static void Run()
    {
        const string path = "Assets/Game/Prefabs/LootModels/GoldLoot.prefab";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/LootModels/CrystalLoot.prefab");
        var icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/UI/Resourse/Gold.png");
        if(source == null || icon == null) throw new Exception("Loot template or gold sprite missing");
        var go = PrefabUtility.LoadPrefabContents(path);
        try
        {
            go.GetComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
            var original = source.GetComponentInChildren<SpriteRenderer>(true);
            var target = go.GetComponentInChildren<SpriteRenderer>(true);
            if(original == null || target == null) throw new Exception("Loot icon renderer missing");
            target.sharedMaterials = original.sharedMaterials;
            target.sprite = icon;
            target.color = Color.white;
            // Preserve the emblem's physical size for sprites with different image dimensions.
            var oldSize = original.sprite.bounds.size;
            var newSize = icon.bounds.size;
            var scale = original.transform.localScale;
            float ratio = Mathf.Max(oldSize.x, oldSize.y) / Mathf.Max(newSize.x, newSize.y);
            target.transform.localScale = scale * ratio;
            foreach(var sparkle in go.GetComponents<CrystalSparkleRuntime>()) UnityEngine.Object.DestroyImmediate(sparkle);
            PrefabUtility.SaveAsPrefabAsset(go, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(go); }
        AssetDatabase.SaveAssets();
        var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(saved.GetComponentInChildren<SpriteRenderer>(true).sprite != icon) throw new Exception("Icon validation failed");
        Selection.activeObject = saved;
        AssetDatabase.OpenAsset(saved);
        Debug.Log("GOLD_LOOT_ICON_OK: normal resource bag with Gold.png emblem; Gold loot type preserved.");
    }
}
