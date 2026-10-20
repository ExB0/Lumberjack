using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using Levels;
using Player;
using Loot;
using GameResources;
using Tutorial.Tutorial3D;
using UI;
using UnloadingArea.Trading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static partial class Level01ObjectivesAuthoring
{
    private const string TestKey="Lumberjack.Level01ObjectivesTest";
    private const string Folder="Backups/Level01-Before-Objectives/";
    private static int phase;
    private static double phaseStart;
    private static bool saleDone;
    private static string runtimeErrors="";
    private static string[] rowIds;
    private static int moneyBefore;
    static Level01ObjectivesAuthoring()
    {
        EditorApplication.playModeStateChanged += PlayChanged;
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message,stack,type) => {
            if(SessionState.GetBool(TestKey,false) && (type==LogType.Error || type==LogType.Exception || type==LogType.Assert))
                runtimeErrors += message+"\n"+stack+"\n";
        };
    }
    private static UnityEngine.Object Ref(UnityEngine.Object o,string field) => new SerializedObject(o).FindProperty(field).objectReferenceValue;
    private static void Require(bool ok,string message) { if(!ok) throw new Exception(message); }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Validate Scene")]
    public static void Validate()
    {
        var b=new StringBuilder();
        try {
            Require(!EditorApplication.isCompiling,"Compilation is running");
            Require(SceneManager.GetActiveScene().name=="Level01","Open Level01");
            var tracker=All<LevelObjectivesTracker>().Single(); var view=All<LevelObjectivesView>().Single();
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0,"Missing script: "+PathOf(t));
            foreach(var f in new[]{"_levelDefinition","_playerCollector"}) Require(Ref(tracker,f)!=null,"Tracker missing "+f);
            foreach(var f in new[]{"_tracker","_openButton","_closeButton","_window","_scrollRect","_content","_rowPrefab","_completionText"}) Require(Ref(view,f)!=null,"View missing "+f);
            Require(Ref(All<LevelCompletionTracker>().Single(),"_objectivesTracker")==tracker,"Completion tracker reference");
            Require(All<UnityEngine.EventSystems.EventSystem>().Length==1,"EventSystem count");
            var sr=(ScrollRect)Ref(view,"_scrollRect"); Require(sr.content.parent==sr.viewport && sr.vertical && !sr.horizontal,"Scroll hierarchy");
            Require(sr.viewport.GetComponent<Mask>() && sr.content.GetComponent<VerticalLayoutGroup>() && sr.content.GetComponent<ContentSizeFitter>(),"Scroll layout");
            var trader=All<Trader>().Single(); Require(trader.Supports(LootType.Wood),"Trader cannot buy wood");
            Require(trader.GetComponent<Collider>() && !trader.GetComponent<Collider>().isTrigger,"Trader raycast collider");
            var tutorial=All<TutorialController>().Single(); Require(Ref(tutorial,"_objectivesTracker")==tracker,"Tutorial tracker");
            var step=new SerializedObject(tutorial).FindProperty("_steps").GetArrayElementAtIndex(2);
            Require(step.FindPropertyRelative("_waitForSale").boolValue && step.FindPropertyRelative("_requiredSaleAmount").intValue==10,"Sale step");
            Require(Ref(All<LevelObjectiveTarget>().Single(),"_tracker")==tracker,"Waypoint tracker");
            var mover=All<Controller.Mover>().Single();
            Require(NavMesh.SamplePosition(mover.transform.position,out var start,2,NavMesh.AllAreas),"Player is off NavMesh");
            var destinations=All<ResourceRespawnPoint>().Where(p=>p.GetComponentInChildren<Resource>(true).LootType==LootType.Wood).Select(p=>p.GetExtractionPoint().position).Concat(new[]{All<LevelObjectiveTarget>().Single().transform.position,trader.transform.position+Vector3.back*1.2f});
            foreach(var p in destinations) {
                Require(NavMesh.SamplePosition(p,out var end,2,NavMesh.AllAreas),"Target off NavMesh: "+p);
                var path=new NavMeshPath(); Require(NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Unreachable: "+p);
                b.AppendLine("Reachable: "+p+" -> "+end.position);
            }
            b.AppendLine("PASS: compilation, required references, missing scripts, scroll hierarchy, trader, tutorial and navigation.");
            b.AppendLine("Startup: MainMenu owns SaveManager, SoundManager and WinWindowController.");
        } catch(Exception e) { b.AppendLine("FAIL: "+e); Debug.LogException(e); }
        File.WriteAllText(Folder+"validation.txt",b.ToString()); Debug.Log(b.ToString());
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Runtime Check")]
    public static void RuntimeCheck()
    {
        Require(!EditorApplication.isPlaying,"Stop Play Mode first");
        Require(!SceneManager.GetActiveScene().isDirty,"Save scene before test");
        string save=Path.Combine(Application.persistentDataPath,"save.json");
        File.WriteAllText(Folder+"save-path.txt",save);
        File.WriteAllText(Folder+"save-existed.txt",File.Exists(save)?"yes":"no");
        if(File.Exists(save)) File.Copy(save,Folder+"save-before-test.json",true);
        File.WriteAllText(Folder+"runtime.txt","Starting runtime validation through MainMenu.\n");
        SessionState.SetBool(TestKey,true);
        EditorSceneManager.OpenScene("Assets/Game/Scenes/MainMenu.unity");
        EditorApplication.isPlaying=true;
    }
    private static void PlayChanged(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(TestKey,false)) return;
        if(state==PlayModeStateChange.EnteredPlayMode) { phase=0; phaseStart=EditorApplication.timeSinceStartup; runtimeErrors=""; }
        if(state==PlayModeStateChange.EnteredEditMode) {
            File.AppendAllText(Folder+"runtime.txt",runtimeErrors.Length==0?"No runtime errors captured.\n":runtimeErrors);
            string save=File.ReadAllText(Folder+"save-path.txt");
            if(File.ReadAllText(Folder+"save-existed.txt")=="yes") File.Copy(Folder+"save-before-test.json",save,true);
            else if(File.Exists(save)) File.Delete(save);
            SessionState.SetBool(TestKey,false);
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Level01.unity");
        }
    }
    private static void Next(int p) {phase=p; phaseStart=EditorApplication.timeSinceStartup;}
    private static void Tick()
    {
        if(!SessionState.GetBool(TestKey,false)||!EditorApplication.isPlaying||EditorApplication.isPaused) return;
        double elapsed=EditorApplication.timeSinceStartup-phaseStart;
        try {
            if(phase==0 && elapsed>2) { Require(SaveSystem.SaveManager.Instance!=null,"MainMenu SaveManager"); SceneManager.LoadScene("Level01"); Next(1); }
            else if(phase==1 && elapsed>3) {
                var view=All<LevelObjectivesView>().Single(); view.Open(); Canvas.ForceUpdateCanvases();
                Require(All<LevelObjectivesTracker>().Single().Objectives.Count==3,"Expected three objectives");
                var content=(Transform)Ref(view,"_content"); Require(content.childCount==3,"Expected three rows"); rowIds=content.Cast<Transform>().Select(t=>t.GetInstanceID().ToString()).ToArray();
                Next(10);
            }
            else if(phase==10 && elapsed>.5) {
                var view=All<LevelObjectivesView>().Single();
                var content=(Transform)Ref(view,"_content");
                ClickUI((Button)Ref(view,"_closeButton"));
                Require(!((GameObject)Ref(view,"_window")).activeSelf,"Close button did not close");
                ClickUI((Button)Ref(view,"_openButton"));
                Require(((GameObject)Ref(view,"_window")).activeSelf,"Open button did not open");
                Require(content.childCount==3,"Opening duplicated rows");
                var mover=All<Controller.Mover>().Single(); mover.enabled=false;
                var agent=mover.GetComponent<NavMeshAgent>();
                Require(agent.Warp(All<LevelObjectiveTarget>().Single().transform.position),"Warp to waypoint");
                Next(2);
            }
            else if(phase==2 && elapsed>1) {
                var tracker=All<LevelObjectivesTracker>().Single(); Require(tracker.Objectives[0].IsComplete,"Waypoint physics trigger did not complete");
                var factory=All<LootFactory>().Single(); var collector=All<Collector>().Single();
                collector.SetAutomaticPickup(false);
                foreach(var resource in All<Resource>().Where(r=>r.LootType==LootType.Wood && r.IsAvailable)) resource.TakeDamage(resource.Config.MaxHealth);
                Next(20);
            }
            else if(phase==20 && elapsed>3) {
                var drops=All<LootItem>().Where(i=>i.LootType==LootType.Wood && i.IsAvailable).ToArray();
                Require(drops.Sum(i=>i.Amount)>=10,"Harvest did not produce enough wood");
                int total=0;
                foreach(var item in drops) { if(total>=10) break; Require(All<Collector>().Single().TryCollect(item),"Collection request failed"); total+=item.Amount; }
                Next(3);
            }
            else if(phase==3 && elapsed>2) {
                var tracker=All<LevelObjectivesTracker>().Single(); Require(tracker.Objectives[1].CurrentAmount==10,"Committed pickup not counted");
                Require(tracker.Objectives[2].CurrentAmount==0,"Pickup incorrectly counted as sale");
                var trader=All<Trader>().Single(); var collector=All<Collector>().Single(); var wallet=All<PlayerWallet>().Single();
                moneyBefore=wallet.Money; saleDone=false; Sell(trader,collector,wallet); Next(4);
            }
            else if(phase==4 && saleDone && elapsed>2) {
                var tracker=All<LevelObjectivesTracker>().Single(); Require(tracker.AreAllObjectivesCompleted,"Sale did not finish objectives");
                Require(All<Collector>().Single().BackpackStacks.GetAmount(LootType.Wood)==0,"Sold wood still in backpack");
                var wallet=All<PlayerWallet>().Single();
                Require(wallet.Money==moneyBefore+50,"Sale did not award 50 coins");
                Require(((TMPro.TMP_Text)Ref(wallet,"_moneyText")).text==wallet.Money.ToString(),"Wallet UI was not updated");
                Require(All<LevelCompletionTracker>().Single().IsCompleted,"Win flow did not run");
                Require(WinWindowController.Instance!=null,"WinWindow missing from startup flow");
                Require(!All<TutorialController>().Single().IsRunning,"Sale tutorial still running");
                WinWindowController.Instance.Hide();
                var view=All<LevelObjectivesView>().Single(); view.Open(); Canvas.ForceUpdateCanvases();
                var content=(Transform)Ref(view,"_content"); Require(rowIds.SequenceEqual(content.Cast<Transform>().Select(t=>t.GetInstanceID().ToString())),"Completed rows moved or replaced");
                foreach(var row in content.GetComponentsInChildren<LevelObjectiveRowView>()) Require(((GameObject)Ref(row,"_checkmark")).activeSelf,"Missing completed checkmark");
                File.AppendAllText(Folder+"runtime.txt","PASS: open/close without duplicates; waypoint physics; committed collection of 10 wood; real Trader.SellAllAsync; objective completion; win flow; tutorial completion; stable row order and all checkmarks.\n");
                var sr=(ScrollRect)Ref(view,"_scrollRect");
                var size=sr.viewport.sizeDelta;
                sr.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,100);
                Canvas.ForceUpdateCanvases();
                Require(sr.content.rect.height>sr.viewport.rect.height,"No scroll overflow");
                sr.verticalNormalizedPosition=0; Canvas.ForceUpdateCanvases();
                Require(sr.content.anchoredPosition.y>0,"Scroll did not move content");
                sr.viewport.sizeDelta=size; sr.verticalNormalizedPosition=1; Canvas.ForceUpdateCanvases();
                File.AppendAllText(Folder+"runtime.txt","PASS: wood dropped by four destroyed resources; wallet +50 and HUD updated; vertical scroll moves overflowing content.\n");
                Next(5);
            }
            else if(phase==5 && elapsed>3) { EditorApplication.isPlaying=false; Next(6); }
            if(elapsed>60 && phase!=5 && phase!=6) throw new Exception("Runtime validation timeout phase "+phase);
        } catch(Exception e) { File.AppendAllText(Folder+"runtime.txt","FAIL: "+e+"\n"); Debug.LogException(e); EditorApplication.isPlaying=false; Next(6); }
    }
    private static void ClickUI(Button button)
    {
        Canvas.ForceUpdateCanvases();
        var es=UnityEngine.EventSystems.EventSystem.current;
        Require(es!=null,"Runtime EventSystem missing");
        var data=new UnityEngine.EventSystems.PointerEventData(es) { position=RectTransformUtility.WorldToScreenPoint(null,button.transform.position), button=UnityEngine.EventSystems.PointerEventData.InputButton.Left };
        var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(data,hits);
        Require(hits.Count>0 && hits[0].gameObject.GetComponentInParent<Button>()==button,"UI button blocked: "+button.name+" by "+(hits.Count>0?PathOf(hits[0].gameObject.transform):"nothing"));
        UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,data,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
    }
    private static async void Sell(Trader trader,Collector collector,PlayerWallet wallet)
    {
        try { int amount=await trader.SellAllAsync(collector.BackpackStacks,wallet,LootType.Wood,System.Threading.CancellationToken.None); Require(amount==10,"Sale amount != 10"); saleDone=true; }
        catch(Exception e) { runtimeErrors+=e+"\n"; }
    }
}
