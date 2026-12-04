using System;
using System.IO;
using System.Linq;
using Levels;
using Player;
using GameResources;
using Loot;
using Tutorial.Tutorial3D;
using TMPro;
using UI;
using UnloadingArea.Trading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static partial class Level01ObjectivesAuthoring
{
    private static T[] All<T>() where T : Component => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
    private static void Set(Object obj, string field, Object value)
    {
        var so = new SerializedObject(obj);
        var p = so.FindProperty(field) ?? throw new Exception(obj.name + "." + field);
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }
    private static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath("5302535af1044152a457ed104f1f4b91"));
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Connect Scene")]
    public static void Connect()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Game/Scenes/Level01.unity" || EditorApplication.isPlaying) throw new Exception("Open Level01 in Edit Mode first.");
        if (All<LevelObjectivesView>().Length > 0) throw new Exception("Already connected; validate existing setup instead of duplicating it.");
        var completion = All<LevelCompletionTracker>().Single();
        var collector = All<Collector>().Single();
        var harvester = All<Harvester>().Single();
        var arrow = All<ArrowLine>().Single();
        var registry = All<ResourceRegistry>().Single();
        var spawner = All<ResourceSpawner>().Single();
        var factory = All<LootFactory>().Single();
        var wood = All<ResourceRespawnPoint>().Single(p => p.name == "WoodPoint");
        EditorSceneManager.SaveScene(scene, "Backups/Level01-Before-Objectives/Level01-before-connect.unity", true);
        factory.gameObject.SetActive(true);
        Set(spawner, "_registry", registry); Set(spawner, "_lootFactory", factory);
        foreach (var point in All<ResourceRespawnPoint>()) Set(point, "_initialResource", point.GetComponentInChildren<Resource>(true));
        Set(collector, "_backpackStacks", collector.GetComponent<BackpackStacks>());
        Set(All<Controller.ThirdPerson>().Single(), "_targetPlayer", harvester.GetComponent<Controller.Mover>());
        Set(harvester.GetComponent<UnloadingAreaImpacter>(), "_rewardPool", All<Spawners.RewardPool>().Single());
        Set(arrow, "_from", harvester.transform);

        // Four existing wood resource prefabs guarantee at least 12 wood without waiting for respawns.
        for (int i = 1; i <= 3; i++)
        {
            var copy = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Resources/Points/WoodPoint.prefab"), wood.transform.parent);
            copy.name = "Tutorial Wood " + (i + 1);
            copy.transform.position = Ground(wood.transform.position + new Vector3(i % 2 * 5, 0, i / 2 * 5 + 4));
            Set(copy.GetComponent<ResourceRespawnPoint>(), "_initialResource", copy.GetComponentInChildren<Resource>(true));
        }
        wood.transform.position = Ground(wood.transform.position);
        var trader = All<Trader>().FirstOrDefault();
        if (trader == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Trader/TraderWood.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, completion.transform);
            go.name = "Tutorial Trader - Ready";
            go.transform.position = Ground(new Vector3(44, 12, 54));
            trader = go.GetComponentInChildren<Trader>(true);
        }
        foreach (var zone in completion.GetComponentsInChildren<UnloadingArea.UnloadZone>(true)) zone.gameObject.SetActive(false);
        var tracker = completion.gameObject.AddComponent<LevelObjectivesTracker>();
        Set(tracker, "_levelDefinition", AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/Game/Levels/Level01.asset"));
        Set(tracker, "_playerCollector", collector);
        var ts = new SerializedObject(tracker); ts.FindProperty("_traders").arraySize = 1;
        ts.FindProperty("_traders").GetArrayElementAtIndex(0).objectReferenceValue = trader; ts.ApplyModifiedPropertiesWithoutUndo();
        Set(completion, "_objectivesTracker", tracker);
        var target = new GameObject("Tutorial Waypoint");
        target.transform.SetParent(completion.transform.parent, false);
        target.transform.position = Ground(new Vector3(44, 12, 39));
        var trigger = target.AddComponent<SphereCollider>(); trigger.isTrigger = true; trigger.radius = 1.3f;
        var reached = target.AddComponent<LevelObjectiveTarget>(); Set(reached, "_tracker", tracker);
        var rs = new SerializedObject(reached); rs.FindProperty("_objectiveId").stringValue = "reach_island"; rs.ApplyModifiedPropertiesWithoutUndo();
        var marker = new GameObject("Waypoint Ring"); marker.transform.SetParent(target.transform, false);
        var ring = marker.AddComponent<LineRenderer>(); ring.useWorldSpace = false; ring.loop = true; ring.positionCount = 48; ring.widthMultiplier = .12f;
        ring.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        AssetDatabase.CreateAsset(ring.sharedMaterial, "Assets/Game/Materials/Level01Waypoint.mat");
        ring.startColor = ring.endColor = new Color(1f,.79f,.16f);
        for (int i=0;i<48;i++) { float a=i*Mathf.PI*2/48; ring.SetPosition(i,new Vector3(Mathf.Cos(a)*1.2f,.12f,Mathf.Sin(a)*1.2f)); }
        var tutorial = target.AddComponent<TutorialController>();
        Set(tutorial,"_harvester",harvester); Set(tutorial,"_arrow",arrow); Set(tutorial,"_objectivesTracker",tracker);
        var tut = new SerializedObject(tutorial); var steps=tut.FindProperty("_steps"); steps.arraySize=3;
        var targets = new[] { target.transform, wood.transform, trader.transform };
        var ids = new[] { "reach_island", "collect_wood", "sell_wood" };
        for (int i=0;i<3;i++) { var step=steps.GetArrayElementAtIndex(i); step.FindPropertyRelative("_type").intValue=(int)Tutorial.Tutorial3D.TutorialStepType.CompleteObjective; step.FindPropertyRelative("_target").objectReferenceValue=targets[i]; step.FindPropertyRelative("_objectiveId").stringValue=ids[i]; step.FindPropertyRelative("_completionDistance").floatValue=1.3f; step.FindPropertyRelative("_waitForSale").boolValue=i==2; step.FindPropertyRelative("_saleLootType").enumValueIndex=0; step.FindPropertyRelative("_requiredSaleAmount").intValue=10; }
        tut.ApplyModifiedPropertiesWithoutUndo();
        BuildUI(tracker);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Inspect();
        Debug.Log("LEVEL01 OBJECTIVES CONNECTED");
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Finish References")]
    public static void FinishReferences()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "Level01") throw new Exception("Open Level01 in Edit Mode");
        var wallet = All<PlayerWallet>().Single();
        Set(wallet, "_moneyText", All<TextMeshProUGUI>().Single(t => PathOf(t.transform) == "CanvasWalletIcon/VisualWallet/Count"));
        foreach (var counter in All<ResourceCounterUI>())
        {
            Set(counter, "_backpack", All<Collector>().Single().BackpackStacks);
            Set(counter, "_amountText", counter.GetComponentInChildren<TMP_Text>(true));
        }
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Backups/Level01-Before-Objectives/Level01-before-final-repair.unity", true);
        var actualTrader=All<Trader>().SingleOrDefault();
        if(actualTrader==null)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Trader/TraderWood.prefab"), All<LevelCompletionTracker>().Single().transform);
            go.name="Tutorial Trader - Ready"; go.transform.position=Ground(new Vector3(44,12,54));
            actualTrader=go.GetComponentInChildren<Trader>();
        }
        var trackerSO=new SerializedObject(All<LevelObjectivesTracker>().Single());
        trackerSO.FindProperty("_traders").arraySize=1; trackerSO.FindProperty("_traders").GetArrayElementAtIndex(0).objectReferenceValue=actualTrader; trackerSO.ApplyModifiedPropertiesWithoutUndo();
        var tutorialSO=new SerializedObject(All<TutorialController>().Single());
        tutorialSO.FindProperty("_steps").GetArrayElementAtIndex(2).FindPropertyRelative("_target").objectReferenceValue=actualTrader.transform; tutorialSO.ApplyModifiedPropertiesWithoutUndo();
        var trader = new SerializedObject(actualTrader);
        trader.FindProperty("_requirements").GetArrayElementAtIndex(0).FindPropertyRelative("_pendingAmount").intValue=0;
        trader.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(trader.targetObject);
        // The scene was replaced before this branch; refresh its stale build-list GUID.
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Select(s => new EditorBuildSettingsScene(s.path,s.enabled)).ToArray();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Validate();
    }
    private static Vector3 Ground(Vector3 p)
    {
        var ground=All<MeshCollider>().First(c=>c.name=="Faceted Ground");
        if (!ground.Raycast(new Ray(new Vector3(p.x,100,p.z),Vector3.down),out var hit,200)) throw new Exception("No ground at " + p);
        return hit.point;
    }
    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 lo, Vector2 hi)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent,false);
        r.anchorMin=min; r.anchorMax=max; r.offsetMin=lo; r.offsetMax=hi; return r;
    }
    private static UnityEngine.UI.Image Back(RectTransform r, Color color, bool hit=false)
    {
        var img=r.gameObject.AddComponent<UnityEngine.UI.Image>(); img.color=color; img.raycastTarget=hit; return img;
    }
    private static TMP_Text Label(string name, Transform parent, string text, Vector2 min, Vector2 max, Vector2 lo, Vector2 hi, float size=28)
    {
        var r=Rect(name,parent,min,max,lo,hi); var t=r.gameObject.AddComponent<TextMeshProUGUI>();
        t.font=Font; t.text=text; t.fontSize=size; t.color=new Color(.96f,.93f,.82f); t.alignment=TextAlignmentOptions.MidlineLeft; t.raycastTarget=false;
        return t;
    }
    private static UnityEngine.UI.Button Button(string name, Transform parent, string text, Vector2 min, Vector2 max, Vector2 lo, Vector2 hi)
    {
        var r=Rect(name,parent,min,max,lo,hi); var img=Back(r,new Color(.23f,.36f,.19f),true);
        var b=r.gameObject.AddComponent<UnityEngine.UI.Button>(); b.targetGraphic=img;
        var label=Label("Label",r,text,Vector2.zero,Vector2.one,new Vector2(10,4),new Vector2(-10,-4)); label.alignment=TextAlignmentOptions.Center;
        return b;
    }
    private static void BuildUI(LevelObjectivesTracker tracker)
    {
        var root=Rect("Level Objectives Canvas",null,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var canvas=root.gameObject.AddComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=20;
        var scaler=root.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1080,1920); scaler.matchWidthOrHeight=.5f;
        root.gameObject.AddComponent<GraphicRaycaster>();
        var open=Button("Open Objectives",root,"Цели",Vector2.one,Vector2.one,new Vector2(-220,-290),new Vector2(-30,-210));
        var window=Rect("Objectives Window",root,new Vector2(.06f,.29f),new Vector2(.94f,.72f),Vector2.zero,Vector2.zero);
        Back(window,new Color(.10f,.16f,.12f,.98f),true);
        Label("Title",window,"Цели острова",new Vector2(0,1),Vector2.one,new Vector2(30,-85),new Vector2(-160,-15),36);
        var close=Button("Close",window,"×",Vector2.one,Vector2.one,new Vector2(-100,-85),new Vector2(-20,-15));
        var counter=Label("Completion",window,"0 / 3",Vector2.zero,new Vector2(1,0),new Vector2(30,15),new Vector2(-30,65),26);
        var scroll=Rect("Scroll View",window,Vector2.zero,Vector2.one,new Vector2(24,90),new Vector2(-24,-110));
        var sr=scroll.gameObject.AddComponent<ScrollRect>(); sr.horizontal=false; sr.vertical=true; sr.movementType=ScrollRect.MovementType.Clamped;
        var viewport=Rect("Viewport",scroll,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-24,0));
        Back(viewport,Color.white,true); viewport.gameObject.AddComponent<Mask>().showMaskGraphic=false;
        var content=Rect("Content",viewport,new Vector2(0,1),Vector2.one,Vector2.zero,Vector2.zero); content.pivot=new Vector2(.5f,1);
        var layout=content.gameObject.AddComponent<VerticalLayoutGroup>(); layout.padding=new RectOffset(0,0,0,0); layout.spacing=14; layout.childControlHeight=true; layout.childControlWidth=true; layout.childForceExpandHeight=false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        var bar=Rect("Vertical Scrollbar",scroll,new Vector2(1,0),Vector2.one,new Vector2(-14,0),Vector2.zero); Back(bar,new Color(.2f,.26f,.2f),true);
        var handle=Rect("Handle",bar,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero); var handleImage=Back(handle,new Color(.73f,.78f,.52f),true);
        var sb=bar.gameObject.AddComponent<Scrollbar>(); sb.direction=Scrollbar.Direction.BottomToTop; sb.handleRect=handle; sb.targetGraphic=handleImage;
        sr.viewport=viewport; sr.content=content; sr.verticalScrollbar=sb; sr.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.Permanent;
        var row=Rect("Level Objective Row",null,Vector2.zero,new Vector2(1,0),Vector2.zero,new Vector2(650,160));
        Back(row,new Color(.19f,.26f,.18f)); row.gameObject.AddComponent<LayoutElement>().preferredHeight=160;
        var view=row.gameObject.AddComponent<LevelObjectiveRowView>(); var group=row.gameObject.AddComponent<CanvasGroup>();
        var desc=Label("Description",row,"",Vector2.zero,Vector2.one,new Vector2(24,52),new Vector2(-90,-18),30);
        var progress=Label("Progress",row,"",Vector2.zero,new Vector2(1,0),new Vector2(24,12),new Vector2(-95,48),24);
        var check=Rect("Checkmark",row,new Vector2(1,.5f),new Vector2(1,.5f),new Vector2(-68,-20),new Vector2(-24,20));
        var shortArm=Rect("Short",check,new Vector2(.1f,.3f),new Vector2(.5f,.48f),Vector2.zero,Vector2.zero); Back(shortArm,new Color(.65f,.9f,.32f)); shortArm.localRotation=Quaternion.Euler(0,0,-45);
        var longArm=Rect("Long",check,new Vector2(.35f,.45f),new Vector2(1,.63f),Vector2.zero,Vector2.zero); Back(longArm,new Color(.65f,.9f,.32f)); longArm.localRotation=Quaternion.Euler(0,0,45);
        Set(view,"_descriptionText",desc); Set(view,"_progressText",progress); Set(view,"_checkmark",check.gameObject); Set(view,"_canvasGroup",group);
        var prefab=PrefabUtility.SaveAsPrefabAsset(row.gameObject,"Assets/Game/Prefabs/UI/LevelObjectiveRow.prefab"); Object.DestroyImmediate(row.gameObject);
        var ui=root.gameObject.AddComponent<LevelObjectivesView>(); Set(ui,"_tracker",tracker); Set(ui,"_openButton",open); Set(ui,"_closeButton",close); Set(ui,"_window",window.gameObject); Set(ui,"_scrollRect",sr); Set(ui,"_content",content); Set(ui,"_rowPrefab",prefab.GetComponent<LevelObjectiveRowView>()); Set(ui,"_completionText",counter);
        window.gameObject.SetActive(false);
    }
}
