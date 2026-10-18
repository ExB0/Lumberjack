using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;

// Scoped repair: clone scene assets; retain the original assets and a live-scene backup.
public static class IslandShoreRepair
{
    const string Folder="Assets/Game/Scenes/TerrainThreeIslands";
    static float Influence(Vector3 p,float x)
    {
        var q=new Vector2(Mathf.Max(0,Mathf.Abs(p.x-x)-2.5f),Mathf.Max(0,Mathf.Abs(p.z-55)-3.6f));
        float t=Mathf.Clamp01(q.magnitude/8f);
        return 1-t*t*t*(t*(t*6-15)+10); // smooth slope and curvature at both ends
    }
    static Vector3Int Key(Vector3 p) { return new Vector3Int(Mathf.RoundToInt(p.x*10000),Mathf.RoundToInt(p.y*10000),Mathf.RoundToInt(p.z*10000)); }
    [MenuItem("Tools/Lumberjack/Three Islands/Repair Meadow Shore Transitions")]
    public static void Repair()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/Game/Scenes/TerrainThreeIslands.unity"||Application.isPlaying)throw new Exception("Open TerrainThreeIslands in Edit Mode.");
        var ground=GameObject.Find("Terrain/Island Landscape/Faceted Ground").GetComponent<MeshFilter>();
        var original=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Scenes/TestTerrain/ReferenceIsland/IllustratedGround.asset");
        if(ground.sharedMesh.name=="MeadowSmoothShore")throw new Exception("Repair already applied.");
        var old=ground.sharedMesh.vertices;var basis=original.vertices;
        if(old.Length!=basis.Length||old.Where((p,i)=>Mathf.Abs(p.x-basis[i].x)>.001f||Mathf.Abs(p.z-basis[i].z)>.001f).Any())throw new Exception("Ground topology changed; refusing automatic repair.");
        var nav=GameObject.Find("Terrain").GetComponent<NavMeshSurface>();
        var water=GameObject.Find("Terrain/Ocean").GetComponent<MeshRenderer>();
        Directory.CreateDirectory("Backups/TerrainThreeIslands-Before-Shore-Repair");
        string backup="Backups/TerrainThreeIslands-Before-Shore-Repair/LiveScene-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity";
        if(!EditorSceneManager.SaveScene(scene,backup,true))throw new Exception("Backup failed.");
        Capture("before");
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Smooth meadow bridge shores");
        var mesh=UnityEngine.Object.Instantiate(ground.sharedMesh);mesh.name="MeadowSmoothShore";
        int changed=0;float maxChange=0;
        for(int i=0;i<old.Length;i++)
        {
            float w=Mathf.Max(Influence(basis[i],18.5f),Influence(basis[i],87f));
            bool oldPad=(basis[i].x>=12&&basis[i].x<=29||basis[i].x>=79&&basis[i].x<=94)&&Mathf.Abs(basis[i].z-55)<=7;
            if(w<=0&&!oldPad)continue;
            float y=Mathf.Lerp(basis[i].y,9.2f,w);
            maxChange=Mathf.Max(maxChange,Mathf.Abs(old[i].y-y));old[i].y=y;changed++;
        }
        mesh.vertices=old;
        // This mesh has separate vertices for each triangle. Average shared-position normals explicitly.
        var sums=new Dictionary<Vector3Int,Vector3>();var tri=mesh.triangles;
        for(int i=0;i<tri.Length;i+=3){int a=tri[i],b=tri[i+1],c=tri[i+2];var n=Vector3.Cross(old[b]-old[a],old[c]-old[a]);foreach(int j in new[]{a,b,c}){var k=Key(old[j]);sums.TryGetValue(k,out var sum);sums[k]=sum+n;}}
        var normals=new Vector3[old.Length];for(int i=0;i<old.Length;i++)normals[i]=sums[Key(old[i])].normalized;
        mesh.normals=normals;mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/MeadowSmoothShore.asset"));
        var collider=ground.GetComponent<MeshCollider>();Undo.RecordObjects(new UnityEngine.Object[]{ground,collider},"Smooth shore mesh and collision");ground.sharedMesh=mesh;collider.sharedMesh=mesh;
        PrefabUtility.RecordPrefabInstancePropertyModifications(ground);PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
        Physics.SyncTransforms();
        // Keep shoreline foam/depth consistent with the adjusted bank, without touching other islands.
        var material=UnityEngine.Object.Instantiate(water.sharedMaterial);material.name="OceanSmoothMeadowShore";
        var map=UnityEngine.Object.Instantiate((Texture2D)material.GetTexture("_IslandHeightMap"));map.name="SeabedSmoothMeadowShore";
        var bounds=material.GetVector("_IslandBounds");var colors=map.GetPixels();
        for(int z=0;z<map.height;z++)for(int x=0;x<map.width;x++)
        {
            float px=bounds.x+x*bounds.z/(map.width-1),pz=bounds.y+z*bounds.w/(map.height-1);
            if(pz<43||pz>67||!((px>7&&px<30)||(px>76&&px<99)))continue;
            if(collider.Raycast(new Ray(new Vector3(px,60,pz),Vector3.down),out var hit,80))colors[z*map.width+x]=new Color(hit.point.y/40,0,0,1);
        }
        map.SetPixels(colors);map.Apply();AssetDatabase.CreateAsset(map,AssetDatabase.GenerateUniqueAssetPath(Folder+"/SeabedSmoothMeadowShore.asset"));material.SetTexture("_IslandHeightMap",map);
        AssetDatabase.CreateAsset(material,AssetDatabase.GenerateUniqueAssetPath(Folder+"/OceanSmoothMeadowShore.mat"));Undo.RecordObject(water,"Match shoreline water");water.sharedMaterial=material;PrefabUtility.RecordPrefabInstancePropertyModifications(water);
        Undo.RecordObject(nav,"Refresh shore navigation");nav.BuildNavMesh();if(!nav.navMeshData)throw new Exception("Navigation bake failed.");
        AssetDatabase.CreateAsset(nav.navMeshData,AssetDatabase.GenerateUniqueAssetPath(Folder+"/NavigationSmoothShore.asset"));PrefabUtility.RecordPrefabInstancePropertyModifications(nav);
        var filter=new NavMeshQueryFilter{agentTypeID=nav.agentTypeID,areaMask=NavMesh.AllAreas};
        string report="Changed vertices: "+changed+"; max height change: "+maxChange.ToString("F3")+"\n";
        foreach(float x in new[]{18f,88f})
        {
            var point=new Vector3(x,9.2f,55);bool sampled=NavMesh.SamplePosition(point,out var hit,1.5f,filter);var path=new NavMeshPath();
            bool walk=sampled&&NavMesh.SamplePosition(new Vector3(50,11.4f,50),out var start,2,filter)&&NavMesh.CalculatePath(start.position,hit.position,filter,path)&&path.status==NavMeshPathStatus.PathComplete;
            bool flat=collider.Raycast(new Ray(point+Vector3.up*20,Vector3.down),out var floor,30)&&Mathf.Abs(floor.point.y-9.2f)<.02f;
            report+="Bank "+x+": flat deck level="+flat+", walkable from meadow="+walk+"\n";
        }
        report+="Shared original mesh/material/nav assets preserved.\n";File.WriteAllText("/private/tmp/shore-repair-validation.txt",report);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Undo.CollapseUndoOperations(group);Capture("after");Debug.Log(report);
    }
    static void Capture(string suffix)
    {
        foreach(float x in new[]{18f,88f})
        {
            var go=new GameObject("Shore repair preview"){hideFlags=HideFlags.HideAndDontSave};var cam=go.AddComponent<Camera>();var focus=new Vector3(x,8,55);
            cam.transform.position=focus+new Vector3(x<50?-32:32,32,-16);cam.transform.LookAt(focus);cam.orthographic=true;cam.orthographicSize=14;cam.farClipPlane=250;
            var rt=new RenderTexture(1000,800,24);var active=RenderTexture.active;Texture2D image=null;
            try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;image=new Texture2D(1000,800,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1000,800),0,0);image.Apply();File.WriteAllBytes("/private/tmp/shore-"+x+"-"+suffix+".png",image.EncodeToPNG());}
            finally{cam.targetTexture=null;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);if(image)UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(go);}
        }
    }
}
