using System;
using System.IO;
using System.Linq;
using Animations;
using Levels;
using Tutorial.Tutorial3D;
using UnloadingArea;
using UnloadingArea.Trading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class Level1HouseAuthoring
{
    const string ScenePath = "Assets/Game/Scenes/Level1.unity";
    const string DefinitionPath = "Assets/Game/Levels/Level1.asset";
    [MenuItem("Tools/Lumberjack/Level1/Replace Trader With House %#F2")]
    public static void Install()
    {
        if (EditorApplication.isPlaying) throw new Exception("Exit Play Mode first");
        var current = SceneManager.GetActiveScene();
        if (current.isDirty) throw new Exception("Save your open scene before installing Level1 house");
        var scene = current.path == ScenePath ? current : EditorSceneManager.OpenScene(ScenePath);
        Directory.CreateDirectory("Temp/Level1HouseValidation");
        if (!File.Exists("Temp/Level1HouseValidation/before.unity")) File.Copy(ScenePath, "Temp/Level1HouseValidation/before.unity");
        var tracker = Object.FindObjectOfType<LevelObjectivesTracker>();
        var tutorial = Object.FindObjectOfType<TutorialController>();
        var traders = Object.FindObjectsOfType<Trader>();
        var zone = Object.FindObjectsOfType<UnloadZone>().FirstOrDefault(z => z.name == "House Unload Zone");
        if (!zone && traders.Length != 1) throw new Exception("Expected exactly one trader in Level1");
        if (!zone)
        {
            var oldRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(traders[0].gameObject);
            if (!oldRoot) oldRoot = traders[0].gameObject;
            Vector3 position = oldRoot.transform.position;
            foreach (var hit in Physics.RaycastAll(position + Vector3.up * 50, Vector3.down, 100))
                if (hit.collider is TerrainCollider) { position.y = hit.point.y + .08f; break; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/UnloadingArea/UnloadingArea.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = "House Unload Zone";
            instance.transform.SetParent(tracker.transform, true);
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.Euler(-90, 0, 0);
            instance.transform.localScale = new Vector3(3, 3, 1);
            zone = instance.GetComponent<UnloadZone>();
            var supplies = instance.GetComponent<ListNecessarySupplies>();
            if (!supplies) supplies = instance.AddComponent<ListNecessarySupplies>();
            var supplyData = new SerializedObject(supplies);
            var requirements = supplyData.FindProperty("_requirements"); requirements.arraySize = 1;
            var requirement = requirements.GetArrayElementAtIndex(0);
            requirement.FindPropertyRelative("_lootType").enumValueIndex = 0;
            requirement.FindPropertyRelative("_requiredAmount").intValue = 10;
            requirement.FindPropertyRelative("_pendingAmount").intValue = 0;
            supplyData.ApplyModifiedPropertiesWithoutUndo();
            var box = instance.GetComponent<BoxCollider>();
            box.isTrigger = true; box.center = new Vector3(0, -.2f, 0); box.size = new Vector3(1.4f, 1.9f, 3);
            var body = instance.GetComponent<Rigidbody>();
            if (!body) body = instance.AddComponent<Rigidbody>();
            body.isKinematic = true; body.useGravity = false;
            var z = new SerializedObject(zone);
            z.FindProperty("_appearEffect").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Buildings/CottageSmall 1.prefab").GetComponent<AppearEffect>();
            z.FindProperty("_collectorLayer").intValue = 1 << Object.FindObjectOfType<Player.UnloadingAreaImpacter>().gameObject.layer;
            z.ApplyModifiedPropertiesWithoutUndo();
            // Remove the whole trading stand, including its merchant and trigger.
            Object.DestroyImmediate(oldRoot);
        }
        // A merchant added to a stand can be an independent nested prefab instance.
        var stand = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "TableWood");
        if (stand)
        {
            Vector3 site = stand.transform.position;
            foreach (var hit in Physics.RaycastAll(site + Vector3.up * 50, Vector3.down, 100))
                if (hit.collider is TerrainCollider) { site.y = hit.point.y + .08f; break; }
            zone.transform.position = site;
            Object.DestroyImmediate(stand);
        }
        // The original merchant stand was elevated; use the walkable ground height.
        Physics.SyncTransforms();
        if (UnityEngine.AI.NavMesh.SamplePosition(zone.transform.position, out var ground, 5, UnityEngine.AI.NavMesh.AllAreas))
        {
            var grounded = zone.transform.position; grounded.y = ground.position.y + .03f;
            zone.transform.position = grounded;
        }
        else throw new Exception("No walkable ground beneath the house site");
        if (!AssetDatabase.LoadAssetAtPath<LevelDefinition>(DefinitionPath)) AssetDatabase.CopyAsset("Assets/Game/Levels/Level01.asset", DefinitionPath);
        var definition = AssetDatabase.LoadAssetAtPath<LevelDefinition>(DefinitionPath);
        var data = new SerializedObject(definition);
        data.FindProperty("_sceneName").stringValue = "Level1";
        var objectives = data.FindProperty("_objectives"); objectives.arraySize = 3;
        objectives.GetArrayElementAtIndex(1).FindPropertyRelative("_description").stringValue = "Собери 10 древесины";
        var build = objectives.GetArrayElementAtIndex(2);
        build.FindPropertyRelative("_id").stringValue = "build_house";
        build.FindPropertyRelative("_description").stringValue = "Построй дом за 10 древесины";
        build.FindPropertyRelative("_type").enumValueIndex = (int)LevelObjectiveType.BuildStructure;
        build.FindPropertyRelative("_requiredAmount").intValue = 1;
        build.FindPropertyRelative("_icon").objectReferenceValue = AssetDatabase.LoadAllAssetsAtPath("Assets/Game/UI/BuildHouse.png").OfType<Sprite>().First();
        data.ApplyModifiedPropertiesWithoutUndo();
        var tracking = new SerializedObject(tracker);
        tracking.FindProperty("_levelDefinition").objectReferenceValue = definition;
        tracking.FindProperty("_traders").arraySize = 0;
        var zones = tracking.FindProperty("_buildZones"); zones.arraySize = 1; zones.GetArrayElementAtIndex(0).objectReferenceValue = zone;
        tracking.ApplyModifiedPropertiesWithoutUndo();
        var guidance = new SerializedObject(tutorial);
        var steps = guidance.FindProperty("_steps"); steps.arraySize = 3;
        var last = steps.GetArrayElementAtIndex(2);
        last.FindPropertyRelative("_target").objectReferenceValue = zone.transform;
        last.FindPropertyRelative("_objectiveId").stringValue = "build_house";
        last.FindPropertyRelative("_waitForSale").boolValue = false;
        guidance.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Selection.activeGameObject = zone.gameObject;
        File.WriteAllText("Temp/Level1HouseValidation/install.txt", $"Level1 saved. Traders={Object.FindObjectsOfType<Trader>().Length}; zone={zone.transform.position}; requirements=10 wood; build_house=1 cottage; separate Level1 definition.");
        Debug.Log("Level1: seller replaced by a 10-wood house construction zone.");
    }
    [MenuItem("Tools/Lumberjack/Level1/Validate House Construction %#F1")]
    public static void Validate()
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath) throw new Exception("Play Level1 first");
        var zone = Object.FindObjectOfType<UnloadZone>();
        var requirement = zone.GetComponent<ListNecessarySupplies>().Requirements.Single();
        var collector = Object.FindObjectOfType<Player.Collector>();
        var mover = Object.FindObjectOfType<Controller.Mover>();
        var agent = mover.GetComponent<UnityEngine.AI.NavMeshAgent>();
        var tracker = Object.FindObjectOfType<LevelObjectivesTracker>();
        // Do not persist progression during an editor validation run.
        Object.FindObjectOfType<LevelCompletionTracker>().enabled = false;
        collector.BackpackStacks.SetCapacity(30);
        tracker.ReportReached("reach_island");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/LootModels/WoodLoot.prefab");
        Action<int> give = count => {
            for (int i = 0; i < count; i++)
            {
                var item = Object.Instantiate(prefab, mover.transform.position + Vector3.up, Quaternion.identity).GetComponent<Loot.LootItem>();
                item.Initialize(Loot.LootType.Wood, 1); collector.RequestCollection(item);
            }
        };
        give(9);
        int phase = 0, builds = 0;
        zone.Built += _ => builds++;
        double started = EditorApplication.timeSinceStartup;
        string folder = "Temp/Level1HouseValidation"; Directory.CreateDirectory(folder);
        EditorApplication.CallbackFunction tick = null;
        tick = () => {
            if (!EditorApplication.isPlaying || !tracker) { EditorApplication.update -= tick; return; }
            try
            {
                if (EditorApplication.timeSinceStartup - started > 30) throw new Exception("Construction test timed out at phase " + phase + " unloaded=" + requirement.UnloadedAmount + " backpack=" + collector.BackpackStacks.GetAmount(Loot.LootType.Wood));
                if (phase == 0 && collector.BackpackStacks.GetAmount(Loot.LootType.Wood) == 9)
                {
                    Vector3 target = zone.transform.TransformPoint(new Vector3(-0.5f, -0.8f, 0f));
                    if (!UnityEngine.AI.NavMesh.SamplePosition(target, out var hit, 3, UnityEngine.AI.NavMesh.AllAreas) || !agent.Warp(hit.position)) throw new Exception("Cannot reach construction trigger");
                    ScreenCapture.CaptureScreenshot(folder + "/zone.png"); phase = 1;
                }
                if (phase == 1 && requirement.UnloadedAmount == 9)
                {
                    if (zone.Construction || zone.BuiltStructure || builds != 0) throw new Exception("House built before tenth wood");
                    File.WriteAllText(folder + "/result.txt", "PASS: 9 wood accepted, no house built.\n");
                    give(1); phase = 2;
                }
                if (phase == 2 && zone.BuiltStructure)
                {
                    if (requirement.UnloadedAmount != 10 || collector.BackpackStacks.GetAmount(Loot.LootType.Wood) != 0 || builds != 1 || !tracker.AreAllObjectivesCompleted || Object.FindObjectsOfType<Trader>().Length != 0 || zone.gameObject.activeSelf)
                        throw new Exception("Incorrect build result");
                    if (Quaternion.Angle(zone.GetBuildingRotation(), zone.BuiltStructure.transform.rotation) > 0.1f)
                        throw new Exception("Built house rotation does not match marker");
                    if (Vector3.Dot(zone.BuiltStructure.transform.up, Vector3.up) < .999f)
                        throw new Exception("House is not upright");
                    Levels.LevelProgressService.IsCompleted(1);
                    ScreenCapture.CaptureScreenshot(folder + "/house.png");
                    File.AppendAllText(folder + "/result.txt", "PASS: front-edge unloading and placement rotation verified; saved progress readable; tenth wood consumed; cottage appeared; build event once; all three objectives complete; no trader; zone hidden. Player save intentionally not modified.\n");
                    Debug.Log("Level1 house validation PASS"); EditorApplication.update -= tick;
                }
            }
            catch (Exception e) { EditorApplication.update -= tick; File.AppendAllText(folder + "/result.txt", "FAIL: " + e); Debug.LogException(e); }
        };
        EditorApplication.update += tick;
    }

}
