using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using GameResources;
using Loot;

[InitializeOnLoad]
public static class BambooPlayValidation
{
    const string Key="Lumberjack.BambooValidation";
    const string ScenePath="Assets/Editor/BambooValidation.unity";
    const string ReturnScene="Assets/Game/Scenes/TerrainFourIslands.unity";
    static int phase;static double next;static StringBuilder report;
    static Resource resource;static ResourceRegistry registry;static Player.Collector collector;static Player.BackpackStacks backpack;
    static int expected;static Quaternion initialRotation;
    static BambooPlayValidation(){EditorApplication.playModeStateChanged+=Changed;}
    static void Set(UnityEngine.Object obj,string field,UnityEngine.Object value)
    {var so=new SerializedObject(obj);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    static void Check(bool success,string message){if(!success)throw new Exception(message);report.AppendLine("PASS: "+message);}
    [MenuItem("Tools/Lumberjack/Bamboo/Check Harvest Cycle")]
    public static void Run()
    {
        if(Application.isPlaying||SceneManager.GetActiveScene().path!=ReturnScene)throw new Exception("Open TerrainFourIslands in Edit Mode.");
        if(SceneManager.GetActiveScene().isDirty)EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        // Validate the actual player's tool mapping before entering the isolated test scene.
        var selector=UnityEngine.Object.FindObjectOfType<Player.Toolkit.ResourceToolSelector>(true);
        var method=typeof(Player.Toolkit.ResourceToolSelector).GetMethod("GetTool",BindingFlags.NonPublic|BindingFlags.Instance);
        if(!selector||method.Invoke(selector,new object[]{LootType.Bamboo})==null||method.Invoke(selector,new object[]{LootType.Bamboo})!=method.Invoke(selector,new object[]{LootType.Wood}))throw new Exception("Bamboo axe mapping failed.");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var factory=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/LootFactory.prefab"))).GetComponent<LootFactory>();
        var root=new GameObject("Resources");var reg=root.AddComponent<ResourceRegistry>();var spawner=root.AddComponent<ResourceSpawner>();Set(spawner,"_registry",reg);Set(spawner,"_lootFactory",factory);
        var point=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Resources/Points/BambooPoint.prefab"),root.transform);
        var so=new SerializedObject(point.GetComponent<ResourceRespawnPoint>());so.FindProperty("_respawnDelay").floatValue=1.5f;so.ApplyModifiedPropertiesWithoutUndo();
        var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="Ground";ground.transform.localScale=new Vector3(30,.2f,30);ground.transform.position=new Vector3(0,-.1f,0);
        var player=new GameObject("Collector Test");player.transform.position=new Vector3(3,0,0);var bag=player.AddComponent<Player.BackpackStacks>();var col=player.AddComponent<Player.Collector>();Set(col,"_backpackStacks",bag);
        so=new SerializedObject(bag);so.FindProperty("_capacity").intValue=64;so.ApplyModifiedPropertiesWithoutUndo();
        var canvas=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/UI/CanvasLootIcons.prefab"));
        foreach(var counter in canvas.GetComponentsInChildren<UI.ResourceCounterUI>(true))
        {
            so=new SerializedObject(counter);so.FindProperty("_lootType").intValue=(int)LootType.Bamboo;so.FindProperty("_backpack").objectReferenceValue=bag;so.FindProperty("_amountText").objectReferenceValue=counter.GetComponentInChildren<TMPro.TMP_Text>(true);so.ApplyModifiedPropertiesWithoutUndo();
        }
        var camera=new GameObject("Camera").AddComponent<Camera>();camera.transform.position=new Vector3(7,6,-10);camera.transform.LookAt(new Vector3(0,2,0));
        var light=new GameObject("Light").AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(45,-35,0);
        EditorSceneManager.SaveScene(scene,ScenePath);
        SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {phase=0;report=new StringBuilder("Isolated Play Mode test; scene prefab settings unchanged.\nAxe selection: validated against TerrainFourIslands player.\n");next=EditorApplication.timeSinceStartup+.8;EditorApplication.update+=Tick;}
        if(state==PlayModeStateChange.EnteredEditMode)
        {EditorApplication.update-=Tick;SessionState.SetBool(Key,false);EditorSceneManager.OpenScene(ReturnScene);AssetDatabase.DeleteAsset(ScenePath);Debug.Log("Bamboo check finished; returned to TerrainFourIslands.");}
    }
    static void Tick()
    {
        if(!Application.isPlaying||EditorApplication.timeSinceStartup<next)return;
        try
        {
            if(phase==0)
            {
                resource=UnityEngine.Object.FindObjectOfType<Resource>();registry=UnityEngine.Object.FindObjectOfType<ResourceRegistry>();collector=UnityEngine.Object.FindObjectOfType<Player.Collector>();backpack=UnityEngine.Object.FindObjectOfType<Player.BackpackStacks>();
                Check(resource&&resource.IsAvailable&&registry.Count==1,"Bamboo registered and available");
                Check(resource.Config.MaxHealth==3,"Three-hit health preserved");initialRotation=resource.transform.localRotation;
                resource.TakeDamage(1);phase=1;next=EditorApplication.timeSinceStartup+.06;
            }
            else if(phase==1)
            {
                Check(resource.IsAvailable&&!resource.IsDestroyed,"First hit does not destroy bamboo");
                Check(Quaternion.Angle(initialRotation,resource.transform.localRotation)>.05f,"Hit shake animates");
                Check(UnityEngine.Object.FindObjectsOfType<LootItem>().Length==0,"No early loot before final hit");
                resource.TakeDamage(2);Check(resource.IsDestroyed,"Final hit destroys bamboo");
                var loot=UnityEngine.Object.FindObjectsOfType<LootItem>();expected=loot.Sum(x=>x.Amount);
                Check(loot.Length>=3&&loot.Length<=5&&loot.All(x=>x.LootType==LootType.Bamboo),"Drops 3-5 bamboo items");
                foreach(var item in loot)Check(collector.TryCollect(item),"Collector accepts bamboo loot");
                phase=2;next=EditorApplication.timeSinceStartup+.35;
            }
            else if(phase==2)
            {
                Check(Quaternion.Angle(initialRotation,resource.transform.localRotation)>15f,"Fall animation runs");
                phase=3;next=EditorApplication.timeSinceStartup+.75;
            }
            else if(phase==3)
            {
                Check(!resource.gameObject.activeSelf,"Cut bamboo disappears during respawn wait");
                Check(backpack.GetAmount(LootType.Bamboo)==expected,"Collected amount appears in backpack");
                foreach(var c in UnityEngine.Object.FindObjectsOfType<UI.ResourceCounterUI>())
                    Check(c.GetComponent<CanvasGroup>().alpha==1&&c.GetComponentInChildren<TMPro.TMP_Text>(true).text==expected.ToString(),"HUD displays collected bamboo amount");
                Check(UnityEngine.Object.FindObjectsOfType<MeshRenderer>().Any(r=>r.name=="Cut Stems"),"Bamboo stumps appear");
                phase=4;next=EditorApplication.timeSinceStartup+1.8;
            }
            else
            {
                Check(resource.IsAvailable&&!resource.IsDestroyed&&resource.gameObject.activeSelf&&registry.Count==1,"Bamboo respawns and re-registers");
                Check(Quaternion.Angle(initialRotation,resource.transform.localRotation)<.1f,"Respawn restores upright pose");
                resource.TakeDamage(1);Check(!resource.IsDestroyed,"Respawn restores health");Finish(null);
            }
        }
        catch(Exception e){Finish(e);}
    }
    static void Finish(Exception failure)
    {
        EditorApplication.update-=Tick;report.AppendLine(failure==null?"RESULT: PASS":"RESULT: FAIL "+failure);
        File.WriteAllText("Logs/Bamboo/play-validation.txt",report.ToString());EditorApplication.isPlaying=false;
    }
}
