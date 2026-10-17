using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using Unity.AI.Navigation;

public static class ThreeIslandAuthoring
{
    const string ScenePath = "Assets/Game/Scenes/TerrainThreeIslands.unity";
    const string Folder = "Assets/Game/Scenes/TerrainThreeIslands";
    static void Guard() { if(SceneManager.GetActiveScene().path != ScenePath || EditorApplication.isPlaying) throw new Exception("Open TerrainThreeIslands in Edit Mode."); }
    static string PathOf(Transform t) { return t.parent ? PathOf(t.parent)+"/"+t.name : t.name; }
    [MenuItem("Tools/Lumberjack/Three Islands/Inspect Layout")]
    public static void Inspect()
    {
        Guard();var s=new StringBuilder();
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects()) s.AppendLine("ROOT "+root.name+" "+root.transform.position+" active="+root.activeSelf);
        foreach(var t in UnityEngine.Object.FindObjectsOfType<Terrain>()) s.AppendLine("TERRAIN "+PathOf(t.transform)+" "+t.transform.position+" data="+AssetDatabase.GetAssetPath(t.terrainData)+" size="+t.terrainData.size+" draw="+t.drawHeightmap);
        foreach(var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true)) if(r.name.Contains("Ground")||r.name.Contains("Ocean")||r.name.Contains("Water")) {
            s.AppendLine("RENDER "+PathOf(r.transform)+" "+r.bounds+" active="+r.gameObject.activeInHierarchy+" enabled="+r.enabled+" pos="+r.transform.position+" scale="+r.transform.lossyScale+" mat="+AssetDatabase.GetAssetPath(r.sharedMaterial));
            if(r.sharedMaterial) s.AppendLine(EditorJsonUtility.ToJson(r.sharedMaterial));
            var mf=r.GetComponent<MeshFilter>(); if(mf) s.AppendLine("MESH "+AssetDatabase.GetAssetPath(mf.sharedMesh));
        }
        foreach(var p in UnityEngine.Object.FindObjectsOfType<Paths.PathSpawner>(true)) {s.AppendLine("BRIDGE "+PathOf(p.transform)+" "+EditorJsonUtility.ToJson(p)); var so=new SerializedObject(p); foreach(string prop in new[]{"_startPoint","_endPoint"}) {var t=so.FindProperty(prop).objectReferenceValue as Transform;s.AppendLine(prop+" "+(t?t.position.ToString():"null"));}}
        foreach(var n in UnityEngine.Object.FindObjectsOfType<NavMeshSurface>()) s.AppendLine("NAV "+PathOf(n.transform)+" "+EditorJsonUtility.ToJson(n));
        Physics.SyncTransforms();
        for(int z=35;z<=65;z+=10){for(int x=0;x<=25;x+=2) {var hits=Physics.RaycastAll(new Vector3(x,60,z),Vector3.down,80,1<<3);s.Append("("+x+","+z+")="+string.Join(",",hits.Select(h=>h.point.y.ToString("F2")+"/"+h.collider.name))+" ");}s.AppendLine();}
        File.WriteAllText("/private/tmp/three-islands-inspect.txt",s.ToString());Debug.Log("Three-island inspection written.");
    }
    [MenuItem("Tools/Lumberjack/Three Islands/Render Overview")]
    public static void Preview()
    {
        Guard(); Render(new Vector3(45,8,53),91,"/private/tmp/three-islands-preview.png"); Render(new Vector3(-44,10,53),43,"/private/tmp/winter-island-preview.png");
    }
    static void Render(Vector3 focus,float size,string output)
    {
        var go=new GameObject("Temporary island overview"){hideFlags=HideFlags.HideAndDontSave};var cam=go.AddComponent<Camera>();
        cam.transform.position=focus+new Vector3(0,160,-130);cam.transform.LookAt(focus);cam.orthographic=true;cam.orthographicSize=size;cam.farClipPlane=800;cam.clearFlags=CameraClearFlags.Skybox;
        var rt=new RenderTexture(2000,1100,24);var old=RenderTexture.active;Texture2D img=null;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;img=new Texture2D(2000,1100,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,2000,1100),0,0);img.Apply();File.WriteAllBytes(output,img.EncodeToPNG());}
        finally{cam.targetTexture=null;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);if(img)UnityEngine.Object.DestroyImmediate(img);UnityEngine.Object.DestroyImmediate(go);}
    }
    const float Water=7.14f, Deck=9.2f;
    static readonly Vector3 WinterBank=new Vector3(-12,Deck,55);
    static readonly Vector3 MeadowBank=new Vector3(18,Deck,55);
    static float Smooth(float a,float b,float x) { return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x)); }
    static float LakeDistance(float x,float z) {
        float dx=(x+45)/10.5f,dz=(z-49)/8.2f,a=Mathf.Atan2(dz,dx);
        return Mathf.Sqrt(dx*dx+dz*dz)/(1+.045f*Mathf.Sin(a*3+.3f)+.025f*Mathf.Sin(a*7));
    }
    static float WinterHeight(float x,float z) {
        float dx=(x+44)/36f,dz=(z-53)/34f,a=Mathf.Atan2(dz,dx);
        float d=Mathf.Sqrt(dx*dx+dz*dz)/(1+.055f*Mathf.Sin(3*a+.9f)+.03f*Mathf.Cos(5*a-.4f)+.018f*Mathf.Sin(8*a));
        float y;
        if(d>1.14f)y=1.14f;
        else if(d>1.01f)y=Mathf.Lerp(7.3f,1.14f,Smooth(1.01f,1.14f,d));
        else if(d>.85f)y=Mathf.Lerp(9.25f,7.3f,Mathf.InverseLerp(.85f,1.01f,d));
        else if(d>.72f)y=Mathf.Lerp(11.4f,9.25f,Smooth(.72f,.85f,d));
        else y=11.4f+.42f*(Mathf.PerlinNoise((x+100)*.065f,z*.065f)-.5f);
        float lake=1-Smooth(.95f,1.26f,LakeDistance(x,z));
        y=Mathf.Lerp(y,11.05f,lake);
        float pad=Smooth(-23,-17,x)*(1-Smooth(-10,-6,x))*(1-Smooth(3.6f,7,Mathf.Abs(z-55)));
        return Mathf.Lerp(y,Deck,pad);
    }
    static float MeadowPad(float x,float z,float y) {
        float pad=Smooth(12,16,x)*(1-Smooth(21,29,x))*(1-Smooth(3.6f,7,Mathf.Abs(z-55)));
        return Mathf.Lerp(y,Deck,pad);
    }
    static GameObject Child(string name,Transform parent) {
        var go=new GameObject(name);go.transform.SetParent(parent,false);Undo.RegisterCreatedObjectUndo(go,"Add winter biome");return go;
    }
    static Mesh SnowMesh() {
        const int n=200;var v=new Vector3[(n+1)*(n+1)];var t=new int[n*n*6];
        for(int z=0;z<=n;z++)for(int x=0;x<=n;x++){float px=-94+x*.5f,pz=3+z*.5f;v[z*(n+1)+x]=new Vector3(px,WinterHeight(px,pz),pz);}
        int k=0;for(int z=0;z<n;z++)for(int x=0;x<n;x++){int a=z*(n+1)+x,b=a+n+1;t[k++]=a;t[k++]=b;t[k++]=a+1;t[k++]=a+1;t[k++]=b;t[k++]=b+1;}
        var m=new Mesh{name="WinterGroundAndFrozenLake"};m.vertices=v;m.triangles=t;m.RecalculateNormals();m.RecalculateBounds();return m;
    }
    static Mesh SnowPeak(Vector3 size,int seed) {
        var rng=new System.Random(seed);const int count=11;var ring=new Vector3[3,count];
        for(int i=0;i<count;i++){float a=i*Mathf.PI*2/count,r=.85f+(float)rng.NextDouble()*.25f;
            ring[0,i]=new Vector3(Mathf.Cos(a)*size.x*.5f*r,0,Mathf.Sin(a)*size.z*.5f*r);
            ring[1,i]=new Vector3(Mathf.Cos(a)*size.x*.36f*r,size.y*(.27f+(float)rng.NextDouble()*.13f),Mathf.Sin(a)*size.z*.38f*r);
            ring[2,i]=new Vector3(Mathf.Cos(a)*size.x*.19f*r+size.x*.08f,size.y*(.57f+(float)rng.NextDouble()*.18f),Mathf.Sin(a)*size.z*.22f*r);
        }
        var vs=new List<Vector3>();var ts=new List<int>();var cs=new List<Color>();
        Action<Vector3,Vector3,Vector3,bool> face=(a,b,c,snow)=>{int n=vs.Count;vs.Add(a);vs.Add(b);vs.Add(c);ts.Add(n);ts.Add(n+1);ts.Add(n+2);var baseColor=snow?new Color(.91f,.96f,1):new Color(.43f,.51f,.63f);Color col=baseColor.linear*(.92f+(float)rng.NextDouble()*.13f);cs.Add(col);cs.Add(col);cs.Add(col);};
        for(int r=0;r<2;r++)for(int i=0;i<count;i++){int j=(i+1)%count;face(ring[r,i],ring[r+1,i],ring[r,j],false);face(ring[r,j],ring[r+1,i],ring[r+1,j],false);}
        var top=new Vector3(size.x*.10f,size.y,size.z*.03f);for(int i=0;i<count;i++)face(ring[2,i],top,ring[2,(i+1)%count],true);
        var m=new Mesh();m.SetVertices(vs);m.SetTriangles(ts,0);m.SetColors(cs);m.RecalculateNormals();m.RecalculateBounds();return m;
    }
    static GameObject MeshObject(string name,Transform parent,Mesh mesh,Material mat,int layer) {
        var go=Child(name,parent);go.layer=layer;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;go.AddComponent<MeshCollider>().sharedMesh=mesh;return go;
    }
    static Bounds RenderBounds(GameObject go) {var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
    static void Boulders(Transform parent,Material material) {
        var points=new List<Vector3>();var rng=new System.Random(171026);
        for(int i=0;i<24;i++){float a=i*Mathf.PI*2/24;var p=new Vector3(-44+37*Mathf.Cos(a),0,53+35*Mathf.Sin(a));if(p.x>-20&&Mathf.Abs(p.z-55)<10)continue;p.y=1.8f+(float)rng.NextDouble()*2.9f;points.Add(p);}
        points.AddRange(new[]{new Vector3(-64,3.1f,58),new Vector3(-24,2.6f,70),new Vector3(-27,2.2f,33),new Vector3(-62,2.1f,32),new Vector3(-53,1.6f,27)});
        for(int i=0;i<points.Count;i++)PlaceRock(parent,material,points[i],i);
        for(int i=0;i<24;i++){float a=(float)rng.NextDouble()*Mathf.PI*2;float r=5+(float)rng.NextDouble()*7;var p=new Vector3(-54+r*Mathf.Cos(a),.35f+(float)rng.NextDouble()*.75f,74+r*Mathf.Sin(a));if(WinterHeight(p.x,p.z)>9)PlaceRock(parent,material,p,i+50);}
    }
    static void PlaceRock(Transform parent,Material mat,Vector3 p,int i) {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Rock_0"+(i%4+1)+".prefab");
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);Undo.RegisterCreatedObjectUndo(go,"Place snow covered rock");go.name="Snow Boulder "+(i+1);
        go.transform.position=Vector3.zero;go.transform.rotation=Quaternion.identity;go.transform.localScale=Vector3.one;
        var b=RenderBounds(go);go.transform.localScale=new Vector3(p.y/b.size.x,p.y*.8f/b.size.y,p.y*.86f/b.size.z);go.transform.rotation=Quaternion.Euler(0,i*73,0);b=RenderBounds(go);
        go.transform.position+=new Vector3(p.x-b.center.x,Mathf.Max(Water-.8f,WinterHeight(p.x,p.z)-.25f)-b.min.y,p.z-b.center.z);
        foreach(var r in go.GetComponentsInChildren<Renderer>()){r.sharedMaterials=Enumerable.Repeat(mat,r.sharedMaterials.Length).ToArray();PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
        foreach(var mf in go.GetComponentsInChildren<MeshFilter>()){mf.gameObject.layer=0;if(!mf.GetComponent<Collider>())Undo.AddComponent<MeshCollider>(mf.gameObject).sharedMesh=mf.sharedMesh;}
        var mod=Undo.AddComponent<NavMeshModifier>(go);mod.overrideArea=true;mod.area=1;PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
    }
    [MenuItem("Tools/Lumberjack/Three Islands/Build Winter Island")]
    public static void Build() {
        Guard();var scene=SceneManager.GetActiveScene();var terrain=GameObject.Find("Terrain");
        if(terrain.transform.Find("Winter Island"))throw new Exception("Winter Island already exists; refusing to overwrite it.");
        var shader=Shader.Find("Lumberjack/Winter Island Ground");var rockShader=Shader.Find("Lumberjack/Snow Covered Rock");
        if(!shader||!rockShader||ShaderUtil.ShaderHasError(shader)||ShaderUtil.ShaderHasError(rockShader))throw new Exception("Winter shaders must compile first.");
        var meadow=terrain.transform.Find("Island Landscape/Faceted Ground").GetComponent<MeshFilter>();var nav=terrain.GetComponent<NavMeshSurface>();
        var water=terrain.transform.Find("Ocean").GetComponent<MeshRenderer>();var oldMat=water.sharedMaterial;var oldMap=oldMat.GetTexture("_IslandHeightMap") as Texture2D;
        if(!oldMap)throw new Exception("Current ocean has no readable seabed map.");
        string backup="Backups/TerrainThreeIslands-Before-Winter";Directory.CreateDirectory(backup);
        if(!File.Exists(backup+"/TerrainThreeIslands.unity"))File.Copy(ScenePath,backup+"/TerrainThreeIslands.unity");
        // Capture a dirty live scene without discarding any user's changes.
        EditorSceneManager.SaveScene(scene,backup+"/LiveScene.unity",true);
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Add winter island and bridge approaches");
        var root=Child("Winter Island",terrain.transform);
        var mat=new Material(shader){name="Snow and Walkable Ice"};AssetDatabase.CreateAsset(mat,Folder+"/WinterGround.mat");
        var mesh=SnowMesh();AssetDatabase.CreateAsset(mesh,Folder+"/WinterGround.asset");
        MeshObject("Snow Ground and Walkable Frozen Lake",root.transform,mesh,mat,3);
        // Keep a native TerrainData copy for later terrain authoring; the rendered collider follows the same sampled surface.
        var td=new TerrainData{name="WinterTerrain",heightmapResolution=513,size=new Vector3(100,40,100)};
        var heights=new float[513,513];for(int z=0;z<513;z++)for(int x=0;x<513;x++)heights[z,x]=WinterHeight(-94+x*100f/512,3+z*100f/512)/40;
        td.SetHeights(0,0,heights);AssetDatabase.CreateAsset(td,Folder+"/WinterTerrain.asset");
        var native=Child("Terrain Heightfield - Authoring Source",root.transform);native.transform.position=new Vector3(-94,0,3);var tc=native.AddComponent<Terrain>();tc.terrainData=td;tc.drawHeightmap=false;tc.drawTreesAndFoliage=false;
        var peaks=Child("Snow Capped Ridges - Decorative",root.transform).transform;
        var peakMat=new Material(Shader.Find("Lumberjack/Island Ground Colors")){name="Winter Ridge Colors"};AssetDatabase.CreateAsset(peakMat,Folder+"/WinterRidges.mat");
        var ps=new[]{new Vector3(-55,0,75),new Vector3(-65,0,72),new Vector3(-44,0,79)};
        var sizes=new[]{new Vector3(15,12,13),new Vector3(10,6.5f,9),new Vector3(9,5.4f,8)};
        for(int i=0;i<ps.Length;i++){var m=SnowPeak(sizes[i],1710+i*29);m.name="WinterPeak"+i;AssetDatabase.CreateAsset(m,Folder+"/WinterPeak"+i+".asset");var g=MeshObject("Snow Ridge "+(i+1),peaks,m,peakMat,0);g.transform.position=new Vector3(ps[i].x,WinterHeight(ps[i].x,ps[i].z)-.35f,ps[i].z);var mod=g.AddComponent<NavMeshModifier>();mod.overrideArea=true;mod.area=1;}
        var rockMat=new Material(rockShader){name="Snow Covered Slate"};AssetDatabase.CreateAsset(rockMat,Folder+"/SnowCoveredSlate.mat");Boulders(Child("Snow Covered Boulders - Decorative",root.transform).transform,rockMat);
        Child("Resources - Place Winter Trees and Crystals Here",root.transform);
        var lakeMarker=Child("Frozen Lake - Walkable",root.transform);lakeMarker.transform.position=new Vector3(-45,11.05f,49);
        var sea=Child("Sea - Not Walkable",root.transform).AddComponent<NavMeshModifierVolume>();sea.center=new Vector3(-44,3.57f,53);sea.size=new Vector3(100,8.14f,100);sea.area=1;
        // Clone only the meadow ground. Original TestTerrain and TerrainTwoIslands assets remain shared and untouched.
        var meadowMesh=UnityEngine.Object.Instantiate(meadow.sharedMesh);meadowMesh.name="MeadowGroundWithTwoApproaches";var vs=meadowMesh.vertices;
        for(int i=0;i<vs.Length;i++)vs[i].y=MeadowPad(vs[i].x,vs[i].z,vs[i].y);meadowMesh.vertices=vs;meadowMesh.RecalculateNormals();meadowMesh.RecalculateBounds();AssetDatabase.CreateAsset(meadowMesh,Folder+"/MeadowGroundWithTwoApproaches.asset");
        Undo.RecordObject(meadow,"Shape western landing");meadow.sharedMesh=meadowMesh;var mc=meadow.GetComponent<MeshCollider>();Undo.RecordObject(mc,"Match landing collision");mc.sharedMesh=meadowMesh;
        foreach(string group in new[]{"Large Shore Boulders - Decorative","Offshore Boulders - Decorative","Meadow Outcrops - Decorative"}) {
            var p=terrain.transform.Find("Island Landscape/"+group);if(!p)continue;
            foreach(Transform t in p){var b=RenderBounds(t.gameObject);if(b.max.x<10||b.min.x>29||b.max.z<50.5f||b.min.z>59.5f)continue;Undo.RecordObject(t,"Clear winter bridge approach");float target=b.center.z<55?49-b.extents.z:61+b.extents.z;t.position+=Vector3.forward*(target-b.center.z);PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
        }
        var landing=Child("Winter Bridge Approaches - Place Your Bridge Here",terrain.transform);
        Child("Meadow Bank",landing.transform).transform.position=MeadowBank;Child("Winter Bank",landing.transform).transform.position=WinterBank;
        // Preserve ocean appearance and extend its shoreline information to the new island.
        var waterMat=new Material(oldMat){name="ThreeIslandOcean"};var bounds=oldMat.GetVector("_IslandBounds");
        const int w=1152,h=424;var tex=new Texture2D(w,h,TextureFormat.RFloat,false,true){name="ThreeIslandSeabed",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};var colors=new Color[w*h];
        for(int z=0;z<h;z++)for(int x=0;x<w;x++){float px=-100+x*300f/(w-1),pz=z*110f/(h-1);float y=1.14f;float u=(px-bounds.x)/bounds.z,v=(pz-bounds.y)/bounds.w;if(u>=0&&u<=1&&v>=0&&v<=1)y=oldMap.GetPixelBilinear(u,v).r*40;y=MeadowPad(px,pz,y);y=Mathf.Max(y,WinterHeight(px,pz));colors[z*w+x]=new Color(y/40,0,0,1);}
        tex.SetPixels(colors);tex.Apply();AssetDatabase.CreateAsset(tex,Folder+"/ThreeIslandSeabed.asset");waterMat.SetTexture("_IslandHeightMap",tex);waterMat.SetVector("_IslandBounds",new Vector4(-100,0,300,110));AssetDatabase.CreateAsset(waterMat,Folder+"/ThreeIslandOcean.mat");Undo.RecordObject(water,"Extend winter shoreline");water.sharedMaterial=waterMat;
        Undo.RecordObject(nav,"Navigation for three islands");nav.collectObjects=CollectObjects.Volume;nav.center=new Vector3(50,15,53);nav.size=new Vector3(310,50,120);Physics.SyncTransforms();nav.BuildNavMesh();if(!nav.navMeshData)throw new Exception("NavMesh bake failed");AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/ThreeIslandNavigation.asset");
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Undo.CollapseUndoOperations(undo);
        Selection.activeGameObject=root;var sv=SceneView.lastActiveSceneView;if(sv)sv.LookAt(new Vector3(44,8,53),Quaternion.Euler(51,0,0),145,false);
        Preview();Validate();Debug.Log("Winter biome created and saved in TerrainThreeIslands.");
    }
    static bool Route(Vector3 a,Vector3 b,NavMeshQueryFilter f) {
        if(!NavMesh.SamplePosition(a,out var ah,1.5f,f)||!NavMesh.SamplePosition(b,out var bh,1.5f,f))return false;
        var p=new NavMeshPath();return NavMesh.CalculatePath(ah.position,bh.position,f,p)&&p.status==NavMeshPathStatus.PathComplete;
    }
    [MenuItem("Tools/Lumberjack/Three Islands/Validate Winter Island")]
    public static void Validate() {
        Guard();var nav=GameObject.Find("Terrain").GetComponent<NavMeshSurface>();var f=new NavMeshQueryFilter{agentTypeID=nav.agentTypeID,areaMask=NavMesh.AllAreas};var s=new StringBuilder();
        s.AppendLine("Scene: "+ScenePath);s.AppendLine("Compile errors: "+EditorUtility.scriptCompilationFailed);
        s.AppendLine("Winter shader errors: "+ShaderUtil.ShaderHasError(Shader.Find("Lumberjack/Winter Island Ground")));s.AppendLine("Snow rock shader errors: "+ShaderUtil.ShaderHasError(Shader.Find("Lumberjack/Snow Covered Rock")));
        var lake=new Vector3(-45,11.05f,49);
        s.AppendLine("Winter landing to ice: "+Route(WinterBank,lake,f));s.AppendLine("Across frozen lake: "+Route(new Vector3(-58,11.4f,49),new Vector3(-31,11.4f,49),f));
        s.AppendLine("Meadow to western landing: "+Route(new Vector3(52,11.4f,35),MeadowBank,f));
        s.AppendLine("Sea gap is blocked before bridge: "+!Route(MeadowBank,WinterBank,f));
        int matched=0;float error=0;for(int z=-3;z<=3;z++)for(int x=-4;x<=4;x++){var p=lake+new Vector3(x*1.5f,0,z*1.5f);if(Physics.Raycast(p+Vector3.up*5,Vector3.down,out var hit,10,1<<3)&&NavMesh.SamplePosition(p,out var nh,.5f,f)){matched++;error=Mathf.Max(error,Mathf.Abs(hit.point.y-nh.position.y));}}
        s.AppendLine("Ice collision/NavMesh samples: "+matched+"/63; max height error="+error.ToString("F3"));
        s.AppendLine("Bridge approach markers: "+MeadowBank+" -> "+WinterBank+"; level corridor width 7.2m");
        var original=nav.navMeshData;var test=new GameObject("Temporary winter bridge fit"){hideFlags=HideFlags.DontSave};
        try{test.layer=3;test.transform.position=(MeadowBank+WinterBank)*.5f-Vector3.up*.15f;var box=test.AddComponent<BoxCollider>();box.size=new Vector3(30,.3f,5.2f);Physics.SyncTransforms();nav.BuildNavMesh();s.AppendLine("Prepared bridge corridor connects both directions: "+(Route(lake,new Vector3(52,11.4f,35),f)&&Route(new Vector3(52,11.4f,35),lake,f)));}
        finally{UnityEngine.Object.DestroyImmediate(test);var data=nav.navMeshData;nav.RemoveData();nav.navMeshData=original;nav.AddData();if(data&&data!=original)UnityEngine.Object.DestroyImmediate(data);Physics.SyncTransforms();}
        s.AppendLine("Temporary test bridge removed: "+!Route(MeadowBank,WinterBank,f));
        int missing=SceneManager.GetActiveScene().GetRootGameObjects().Sum(r=>r.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)));s.AppendLine("Missing scripts: "+missing);
        File.WriteAllText("/private/tmp/three-islands-validation.txt",s.ToString());Debug.Log(s.ToString());
    }
    static NavMeshAgent walkAgent;
    static Controller.Mover walkMover;
    static bool oldMoverEnabled;
    static Vector3 oldPlayerPosition;
    static Quaternion oldPlayerRotation;
    static int walkIndex,walkFrame,walkSamples;
    static float walkError;
    static double walkDeadline;
    static readonly Vector3[] WalkPoints={new Vector3(-32,11.4f,49),new Vector3(-45,11.4f,38),new Vector3(-45,11.4f,60),new Vector3(-58,11.4f,49)};
    [MenuItem("Tools/Lumberjack/Three Islands/Check Player Walking on Ice")]
    public static void WalkCheck() {
        if(!Application.isPlaying||SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Enter Play Mode in TerrainThreeIslands first.");
        if(walkAgent)throw new Exception("Walk check already running.");
        walkAgent=UnityEngine.Object.FindObjectsOfType<NavMeshAgent>().First(a=>a.GetComponent<Controller.Mover>());
        walkMover=walkAgent.GetComponent<Controller.Mover>();oldMoverEnabled=walkMover.enabled;oldPlayerPosition=walkAgent.transform.position;oldPlayerRotation=walkAgent.transform.rotation;
        walkMover.enabled=false;walkIndex=0;walkFrame=-1;walkSamples=0;walkError=0;walkDeadline=EditorApplication.timeSinceStartup+70;
        if(!walkAgent.Warp(new Vector3(-58,11.4f,49))){FinishWalk("FAIL: player could not enter winter navigation");return;}
        EditorApplication.update-=WalkTick;EditorApplication.update+=WalkTick;
        Debug.Log("Winter ice walk check started using the player's own movement and collision checks.");
    }
    static void WalkTick() {
        if(!Application.isPlaying||!walkAgent){EditorApplication.update-=WalkTick;walkAgent=null;return;}
        if(EditorApplication.timeSinceStartup>walkDeadline){FinishWalk("FAIL: traversal timed out at "+walkAgent.transform.position);return;}
        if(walkFrame==Time.frameCount)return;walkFrame=Time.frameCount;
        var p=walkAgent.transform.position;
        if(!walkAgent.isOnNavMesh){FinishWalk("FAIL: player left navigation");return;}
        if(Physics.Raycast(p+Vector3.up*2,Vector3.down,out var hit,4,1<<3)) {walkSamples++;walkError=Mathf.Max(walkError,Mathf.Abs(hit.point.y-p.y));}
        else {FinishWalk("FAIL: missing ground collision");return;}
        var delta=WalkPoints[walkIndex]-p;delta.y=0;
        if(delta.magnitude<.25f){walkIndex++;if(walkIndex==WalkPoints.Length){FinishWalk(walkError<.15f?"PASS: walked across ice in both axes and returned to snow":"FAIL: height mismatch");return;}delta=WalkPoints[walkIndex]-p;delta.y=0;}
        typeof(Controller.Mover).GetMethod("TryMove",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(walkMover,new object[]{delta.normalized*(5*Mathf.Min(Time.deltaTime,.05f))});
    }
    static void FinishWalk(string status) {
        EditorApplication.update-=WalkTick;
        File.WriteAllText("/private/tmp/winter-ice-walk.txt",status+"\nGround samples: "+walkSamples+"\nMaximum agent/ground height difference: "+walkError.ToString("F3")+"\nMovement: existing Controller.Mover.TryMove and NavMeshAgent\n");
        if(walkAgent){walkAgent.Warp(oldPlayerPosition);walkAgent.transform.rotation=oldPlayerRotation;}if(walkMover)walkMover.enabled=oldMoverEnabled;walkAgent=null;Debug.Log(status);
    }
}
