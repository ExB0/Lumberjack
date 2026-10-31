using System;
using System.IO;
using System.Linq;
using System.Reflection;
using GameResources;
using Levels;
using Tutorial.Tutorial3D;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class Level01GuidanceRepair
{
    const string Dir="Backups/ObjectivesRestyle-20261025/";
    static void Set(object o,string n,object v) => o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(o,v);
    static T Get<T>(object o,string n) => (T)o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);
    static void Call(object o,string n) => o.GetType().GetMethod(n,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,null);
    static void Require(bool value,string message) {if(!value) throw new Exception(message);}

    public static Sprite SolidSprite()
    {
        const string path="Assets/Game/UI/Objectives/SolidFill.png";
        if(!File.Exists(path)) {
            var texture=new Texture2D(4,4,TextureFormat.RGBA32,false);
            texture.SetPixels(Enumerable.Repeat(Color.white,16).ToArray());texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
        }
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.mipmapEnabled=false;importer.isReadable=true;importer.filterMode=FilterMode.Bilinear;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Repair Guidance and Progress")]
    public static void Apply()
    {
        Require(!EditorApplication.isPlaying,"Stop Play Mode first.");
        var scene=SceneManager.GetActiveScene();Require(scene.name=="Level01","Open Level01 first.");
        Level01ObjectivesStyle.ClearPreview();
        Directory.CreateDirectory(Dir);
        File.Copy(scene.path,Dir+"Level01-before-guidance.unity",true);
        const string path="Assets/Game/Prefabs/UI/LevelObjectiveRow.prefab";
        File.Copy(path,Dir+"Row-before-fill.prefab",true);
        var sprite=SolidSprite();var go=PrefabUtility.LoadPrefabContents(path);
        try {
            var fill=go.transform.Find("Progress Track/Fill").GetComponent<UnityEngine.UI.Image>();
            fill.sprite=sprite;fill.type=UnityEngine.UI.Image.Type.Filled;fill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.rectTransform.offsetMin=Vector2.zero;fill.rectTransform.offsetMax=Vector2.zero;
            PrefabUtility.SaveAsPrefabAsset(go,path);
        } finally {PrefabUtility.UnloadPrefabContents(go);}
        var target=Object.FindObjectOfType<LevelObjectiveTarget>();
        var ring=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="Waypoint Ring");
        Require(ring.gameObject!=target.gameObject,"Marker must not disable the tutorial controller.");
        var so=new SerializedObject(target);so.FindProperty("_markerVisual").objectReferenceValue=ring.gameObject;so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Test();
        Level01ObjectivesStyle.Preview();
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Test Guidance Regression %#u")]
    public static void Test()
    {
        var original=SceneManager.GetActiveScene();
        var testScene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        string result="";
        try {
            var data=AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/Game/Levels/Level01.asset");
            var root=new GameObject("Guidance regression fixture");
            var tracker=root.AddComponent<LevelObjectivesTracker>();Set(tracker,"_levelDefinition",data);tracker.Initialize();
            var marker=new GameObject("Marker");marker.transform.SetParent(root.transform);
            var waypoint=new GameObject("Waypoint",typeof(BoxCollider));waypoint.transform.SetParent(root.transform);
            waypoint.GetComponent<BoxCollider>().isTrigger=true;
            var target=waypoint.AddComponent<LevelObjectiveTarget>();Set(target,"_tracker",tracker);Set(target,"_objectiveId","reach_island");Set(target,"_markerVisual",marker);
            Call(target,"OnEnable");Require(marker.activeSelf,"Unreached marker hidden");
            tracker.ReportReached("reach_island");Require(!marker.activeSelf,"Completed marker remains visible");
            Call(target,"OnDisable");marker.SetActive(true);Call(target,"OnEnable");Require(!marker.activeSelf,"Completed marker returns after re-enable");Call(target,"OnDisable");
            result+="PASS marker: completion event and re-enable hide marker, controller object stays active.\n";
            var config=AssetDatabase.FindAssets("t:ResourceConfig").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ResourceConfig>).First(c=>c.LootType==Loot.LootType.Wood);
            var first=Tree("First",Vector3.zero,config);var second=Tree("Second",Vector3.right*5,config);
            var arrow=root.AddComponent<ArrowLine>();Set(arrow,"line",root.GetComponent<LineRenderer>());
            var controller=root.AddComponent<TutorialController>();Set(controller,"_arrow",arrow);Set(controller,"_objectivesTracker",tracker);
            var step=new TutorialStep();Set(step,"_type",TutorialStepType.CompleteObjective);Set(step,"_objectiveId","collect_wood");Set(step,"_target",first.transform);
            Set(controller,"_steps",new[]{step});controller.Begin();
            Require(Get<Transform>(arrow,"_target")==first.transform,"Initial tree not selected");
            first.TakeDamage(int.MaxValue);Call(controller,"Update");
            Require(first.IsDestroyed && Get<Transform>(arrow,"_target")==second.transform,"Arrow did not switch from felled tree");
            second.TakeDamage(int.MaxValue);Call(controller,"Update");Require(Get<Transform>(arrow,"_target")==null,"No resources but arrow remains");
            Set(second,"_isDestroyed",false);second.gameObject.SetActive(true);Set(controller,"_nextResourceSearch",0f);Call(controller,"Update");
            Require(Get<Transform>(arrow,"_target")==second.transform,"Respawned resource not found");
            arrow.Hide();Call(arrow,"Update");Require(root.GetComponent<LineRenderer>().positionCount==0,"Hidden arrow redraws");
            tracker.Objectives.Single(o=>o.Definition.Id=="collect_wood").Complete();Call(controller,"Update");Require(!controller.IsRunning,"Completed collection step still running");
            result+="PASS guidance: actual TakeDamage destroys first tree; arrow selects second; empty resources hide arrow; reappearing resource is found; Hide persists; collection completes.\n";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/UI/LevelObjectiveRow.prefab");
            var row=Object.Instantiate(prefab).GetComponent<UI.LevelObjectiveRowView>();
            var state=new LevelObjectiveState(data.Objectives.First(d=>d.Type==LevelObjectiveType.CollectResource));
            var fill=Get<UnityEngine.UI.Image>(row,"_progressFill");
            row.Bind(state);Require(fill.fillAmount==0,"Empty progress");state.AddProgress(5);row.Bind(state);Require(Mathf.Approximately(fill.fillAmount,.5f),"Half progress");
            state.Complete();row.Bind(state);Require(fill.fillAmount==1,"Full progress");
            Require(fill.sprite.texture.GetPixels32().All(c=>c.a==255),"Fill sprite contains transparent margins");
            Require(fill.rectTransform.offsetMin==Vector2.zero && fill.rectTransform.offsetMax==Vector2.zero,"Full bar leaves side gaps");
            result+="PASS progress: 0/50/100 percent; opaque sprite throughout; fill bounds equal track bounds.\n";
            Debug.Log(result);
        } catch(Exception e) {result+="FAIL: "+e;Debug.LogException(e);}
        finally {EditorSceneManager.CloseScene(testScene,true);SceneManager.SetActiveScene(original);File.WriteAllText(Dir+"guidance-regression.txt",result);}
    }
    static Resource Tree(string name,Vector3 position,ResourceConfig config)
    {
        var parent=new GameObject(name+" respawn",typeof(ResourceRespawnPoint));
        var go=new GameObject(name);go.transform.SetParent(parent.transform);go.transform.position=position;
        var resource=go.AddComponent<Resource>();Set(resource,"_config",config);return resource;
    }
}
