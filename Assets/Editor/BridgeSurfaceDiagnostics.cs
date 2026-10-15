using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Paths;
public static class BridgeSurfaceDiagnostics
{
    [MenuItem("Tools/Lumberjack/Bridge/Inspect Deck and Player")]
    public static void Inspect()
    {
        var s=new StringBuilder();s.AppendLine("Scene="+SceneManager.GetActiveScene().path+" playing="+Application.isPlaying);
        foreach(var bridge in UnityEngine.Object.FindObjectsOfType<PathSpawner>(true)) {
            s.AppendLine("SPAWNER "+bridge.name+" enabled="+bridge.isActiveAndEnabled+" built="+bridge.IsBuilt+" transform="+bridge.transform.position+" scale="+bridge.transform.lossyScale+" settings="+EditorJsonUtility.ToJson(bridge));
            var so=new SerializedObject(bridge);foreach(var key in new[]{"_startPoint","_endPoint"}) {var tr=so.FindProperty(key).objectReferenceValue as Transform;if(tr)s.AppendLine(key+" "+tr.position);}
            var surface=so.FindProperty("_navigationSurface").objectReferenceValue; s.AppendLine("NAV surface="+(surface?surface.name:"NULL"));
        }
        foreach(var agent in UnityEngine.Object.FindObjectsOfType<NavMeshAgent>()) {
            s.AppendLine("AGENT "+agent.name+" position="+agent.transform.position+" base="+agent.baseOffset+" onNav="+agent.isOnNavMesh+" type="+agent.agentTypeID);
            var visual=agent.GetComponent<Controller.GroundedPlayerVisual>();if(visual){s.AppendLine("VISUAL "+EditorJsonUtility.ToJson(visual));var so=new SerializedObject(visual);var tr=so.FindProperty("_visualRoot").objectReferenceValue as Transform;if(tr)s.AppendLine("Visual root pos="+tr.position+" local="+tr.localPosition);}
            foreach(var hit in Physics.RaycastAll(agent.transform.position+Vector3.up*10,Vector3.down,30,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))s.AppendLine("RAY "+hit.collider.name+" layer="+hit.collider.gameObject.layer+" y="+hit.point.y);
        }
        foreach(string name in new[]{"BridgeSection","BridgeThreshold"}) {
            var root=PrefabUtility.LoadPrefabContents("Assets/Game/Prefabs/Buildings/TestSceneBridge/"+name+".prefab");
            try {
                var surface=root.GetComponent<BoxCollider>();s.AppendLine(name+" surfaceBounds="+surface.bounds+" localCenter="+surface.center+" size="+surface.size);
                foreach(var mf in root.GetComponentsInChildren<MeshFilter>()) {
                    if(mf.name!="Deck")continue;
                    s.AppendLine("DECK "+mf.GetComponent<Renderer>().bounds+" local="+mf.transform.localPosition+" scale="+mf.transform.localScale);
                    var c=mf.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mf.sharedMesh;Physics.SyncTransforms();
                    foreach(var p in new[]{Vector3.zero,new Vector3(.3f,0,0),new Vector3(-.3f,0,0),new Vector3(0,0,1)}) {if(c.Raycast(new Ray(root.transform.TransformPoint(p)+Vector3.up*10,Vector3.down),out var h,20))s.AppendLine("visual mesh at "+p+" y="+h.point.y);else s.AppendLine("visual mesh MISS "+p);}
                }
            }finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        File.WriteAllText("/private/tmp/bridge-surface-diagnostics.txt",s.ToString());Debug.Log(s.ToString());
    }

    static PathSpawner testBridge;
    static UnityEngine.AI.NavMeshAgent testAgent;
    static Controller.Mover testMover;
    static bool moverEnabled;
    static double deadline;
    static int lastFrame;
    static float lastX;
    static int phase;
    static Vector3 originalPosition;
    static StringBuilder walkLog;
    [MenuItem("Tools/Lumberjack/Bridge/Run Play Mode Walk Check")]
    public static void WalkCheck()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode first.");
        if(SceneManager.GetActiveScene().name!="TerrainTwoIslands")throw new Exception("Open TerrainTwoIslands.");
        testBridge=UnityEngine.Object.FindObjectsOfType<PathSpawner>().First(b=>b.name=="PathSpawner");
        testAgent=UnityEngine.Object.FindObjectsOfType<NavMeshAgent>().First(a=>a.GetComponent<Controller.Mover>());
        testMover=testAgent.GetComponent<Controller.Mover>();moverEnabled=testMover.enabled; originalPosition=testAgent.transform.position;
        walkLog=new StringBuilder();walkLog.AppendLine("Runtime bridge traversal; original player="+originalPosition);
        phase=0;deadline=EditorApplication.timeSinceStartup+30;lastFrame=-1;
        var purchase=UnityEngine.Object.FindObjectsOfType<LandPurchaseData>().FirstOrDefault(p=>new SerializedObject(p).FindProperty("_path").objectReferenceValue==testBridge);
        if(purchase&&purchase.Price==0&&!testBridge.IsBuilt&&!testBridge.IsBuilding){
            if(!purchase.TryPurchase())throw new Exception("Zero-price purchase refused");
            walkLog.AppendLine("Built through real zero-price LandPurchaseData.TryPurchase flow.");
        } else throw new Exception("Test requires the existing zero-price unbuilt purchase; no funds will be spent.");
        EditorApplication.update-=WalkTick;EditorApplication.update+=WalkTick;
    }
    static void WalkTick()
    {
        if(!Application.isPlaying||!testAgent){EditorApplication.update-=WalkTick;return;}
        if(EditorApplication.timeSinceStartup>deadline){FinishWalk("TIMEOUT");return;}
        if(!testBridge.IsBuilt||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;
        if(phase==0){
            var filter=new NavMeshQueryFilter{agentTypeID=testAgent.agentTypeID,areaMask=NavMesh.AllAreas};
            for(float x=86;x<=115;x+=.5f) {
                if(NavMesh.SamplePosition(new Vector3(x,9.2f,55),out var n,3,filter))walkLog.AppendLine("NAV x="+x+" height="+n.position.y);
            }
            testMover.enabled=false;
            // Only disable the purchase barrier for this temporary, unpaid runtime check.
            var land=testBridge.GetComponentInParent<LandPurchaseData>();
            if(!land)land=UnityEngine.Object.FindObjectOfType<LandPurchaseData>();
            if(land){var so=new SerializedObject(land);var blocker=so.FindProperty("_passageBlockersRoot").objectReferenceValue as Transform;if(blocker)blocker.gameObject.SetActive(false);}
            testAgent.Warp(new Vector3(86,9.2f,55));phase=1;lastX=85;deadline=EditorApplication.timeSinceStartup+40;return;
        }
        var agentPos=testAgent.transform.position;
        if(Mathf.Abs(agentPos.x-lastX)>=.35f){
            var visual=testAgent.GetComponent<Controller.GroundedPlayerVisual>();var vs=new SerializedObject(visual);var root=vs.FindProperty("_visualRoot").objectReferenceValue as Transform;
            walkLog.AppendLine("WALK agent="+agentPos.ToString("F3")+" visual="+root.position.ToString("F3")+" next="+testAgent.nextPosition.ToString("F3"));
            foreach(var h in Physics.RaycastAll(agentPos+Vector3.up*5,Vector3.down,12,8,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))walkLog.AppendLine("  HIT "+h.collider.name+" y="+h.point.y);
            lastX=agentPos.x;
        }
        if(phase==1&&agentPos.x>114){walkLog.AppendLine("REACHED MINERAL BANK; returning");phase=2;}
        if(phase==2&&agentPos.x<86){FinishWalk("PASS: CROSSED BOTH DIRECTIONS");return;}
        typeof(Controller.Mover).GetMethod("TryMove",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(testMover,new object[]{Vector3.right*((phase==1?4:-4)*Mathf.Min(Time.deltaTime,.05f))});
    }
    static void FinishWalk(string status)
    {
        EditorApplication.update-=WalkTick;walkLog.AppendLine(status);File.WriteAllText("/private/tmp/bridge-walk-check.txt",walkLog.ToString());
        if(testMover)testMover.enabled=moverEnabled;Debug.Log("Bridge walk check: "+status);
    }
}
