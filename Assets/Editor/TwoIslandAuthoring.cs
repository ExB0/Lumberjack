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

public static class TwoIslandAuthoring
{
    const string ScenePath = "Assets/Game/Scenes/TerrainTwoIslands.unity";
    const string Folder = "Assets/Game/Scenes/TerrainTwoIslands";
    static void Guard() { if (SceneManager.GetActiveScene().path != ScenePath || EditorApplication.isPlaying) throw new Exception("Open TerrainTwoIslands in Edit Mode."); }
    [MenuItem("Tools/Lumberjack/Two Islands/Inspect Layout")]
    public static void Inspect()
    {
        Guard(); var s = new StringBuilder();
        foreach(var r in SceneManager.GetActiveScene().GetRootGameObjects()) s.AppendLine("ROOT " + r.name + " " + r.transform.position);
        foreach(var t in UnityEngine.Object.FindObjectsOfType<Terrain>()) {
            s.AppendLine("TERRAIN " + t.name + " " + t.transform.position + " size " + t.terrainData.size);
            for(int z=30;z<=70;z+=10) { for(int x=65;x<=95;x+=5) s.Append($"({x},{z})={t.SampleHeight(new Vector3(x,0,z))+t.transform.position.y:F2} "); s.AppendLine(); }
        }
        foreach(var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>()) if(r.name.Contains("Ground") || r.name.Contains("Ocean") || r.name.Contains("Water")) s.AppendLine("RENDER " + r.name + " " + r.bounds + " mat="+AssetDatabase.GetAssetPath(r.sharedMaterial)+" shader="+r.sharedMaterial.shader.name+" pos="+r.transform.position);
        foreach(var p in UnityEngine.Object.FindObjectsOfType<Paths.PathSpawner>()) s.AppendLine("BRIDGE " + p.name + " " + EditorJsonUtility.ToJson(p));
        foreach(string name in new[]{"BridgeSection","BridgeThreshold"}) { var p=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Buildings/TestSceneBridge/"+name+".prefab"); s.AppendLine("PREFAB "+name+" scale="+p.transform.localScale+" collider="+p.GetComponent<BoxCollider>().size+" center="+p.GetComponent<BoxCollider>().center); }
        foreach(var n in UnityEngine.Object.FindObjectsOfType<NavMeshSurface>()) s.AppendLine("NAV " + n.name + " " + n.collectObjects + " " + n.GetBuildSettings().agentSlope);
        File.WriteAllText("/private/tmp/two-islands-inspect.txt",s.ToString()); Debug.Log(s.ToString());
    }
    const float Water = 7.14f;
    const float Deck = 9.2f;
    static readonly Vector3 Start = new Vector3(88,Deck,55);
    static readonly Vector3 End = new Vector3(112,Deck,55);
    const string Env = "Assets/Game/Prefabs/PolygonFantasyKingdom/Prefabs/Environments/";
    static Terrain left;
    static float Smooth(float a,float b,float v) { return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v)); }
    static float LeftHeight(float x,float z)
    {
        float y=left.SampleHeight(new Vector3(x,0,z))+left.transform.position.y;
        float mask=Smooth(79,84,x)*(1-Smooth(90,94,x))*(1-Smooth(3.6f,6.5f,Mathf.Abs(z-55)));
        return Mathf.Lerp(y,Deck,mask);
    }
    static float RightHeight(float x,float z)
    {
        float dx=(x-144)/36f,dz=(z-53)/34f;
        float a=Mathf.Atan2(dz,dx);
        float radius=1+.06f*Mathf.Sin(a*3+.5f)+.035f*Mathf.Sin(a*5-1)+.022f*Mathf.Cos(a*9);
        float d=Mathf.Sqrt(dx*dx+dz*dz)/radius;
        float y;
        if(d>1.14f) y=1.14f;
        else if(d>1.01f) y=Mathf.Lerp(7.3f,1.14f,Smooth(1.01f,1.14f,d));
        else if(d>.85f) y=Mathf.Lerp(9.25f,7.3f,Mathf.InverseLerp(.85f,1.01f,d));
        else if(d>.72f) y=Mathf.Lerp(11.35f,9.25f,Smooth(.72f,.85f,d));
        else y=11.35f+(.20f*(Mathf.PerlinNoise(x*.09f,z*.09f)-.5f));
        float mask=Smooth(106,110,x)*(1-Smooth(117,125,x))*(1-Smooth(3.6f,6.5f,Mathf.Abs(z-55)));
        return Mathf.Lerp(y,Deck,mask);
    }
    static GameObject Child(string name,Transform parent)
    {
        var go=new GameObject(name); go.transform.SetParent(parent,false); Undo.RegisterCreatedObjectUndo(go,"Create mineral island"); return go;
    }
    static Mesh GridMesh()
    {
        const int n=180; var v=new Vector3[(n+1)*(n+1)]; var tr=new int[n*n*6];
        for(int z=0;z<=n;z++) for(int x=0;x<=n;x++) { float px=94+x*100f/n,pz=3+z*100f/n; v[z*(n+1)+x]=new Vector3(px,RightHeight(px,pz),pz); }
        int k=0; for(int z=0;z<n;z++) for(int x=0;x<n;x++) {int a=z*(n+1)+x,b=a+n+1; tr[k++]=a;tr[k++]=b;tr[k++]=a+1;tr[k++]=a+1;tr[k++]=b;tr[k++]=b+1;}
        var m=new Mesh {name="MineralIslandGround"};m.vertices=v;m.triangles=tr;m.RecalculateNormals();m.RecalculateBounds();return m;
    }
    static Material Solid(string name,Color color)
    {
        var mat=new Material(Shader.Find("Standard")){name=name}; mat.color=color;mat.SetFloat("_Glossiness",.06f); AssetDatabase.CreateAsset(mat,Folder+"/"+name+".mat");return mat;
    }
    static Bounds BoundsOf(GameObject go)
    {
        var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;
    }
    static void Rock(Transform parent,int variant,bool cliff,Vector2 p,Vector3 size,float yaw,Material mat)
    {
        string file=Env+(cliff?"SM_Env_Rock_Cliff_0":"SM_Env_Rock_0")+variant+".prefab";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(file); if(!prefab)throw new Exception(file);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);Undo.RegisterCreatedObjectUndo(go,"Place mineral island rock");
        go.transform.position=Vector3.zero;go.transform.rotation=Quaternion.identity;go.transform.localScale=Vector3.one;
        var b=BoundsOf(go);go.transform.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);go.transform.rotation=Quaternion.Euler(0,yaw,0);
        b=BoundsOf(go); float baseY=Mathf.Max(Water-.9f,RightHeight(p.x,p.y)-.45f);
        go.transform.position+=new Vector3(p.x-b.center.x,baseY-b.min.y,p.y-b.center.z);
        foreach(var r in go.GetComponentsInChildren<Renderer>()) {r.sharedMaterials=Enumerable.Repeat(mat,r.sharedMaterials.Length).ToArray();PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
        foreach(var mf in go.GetComponentsInChildren<MeshFilter>()) {
            mf.gameObject.layer=0;
            if(mf.GetComponent<Collider>()==null)Undo.AddComponent<MeshCollider>(mf.gameObject).sharedMesh=mf.sharedMesh;
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
    }
    [MenuItem("Tools/Lumberjack/Two Islands/Build Mineral Island")]
    public static void Build()
    {
        Guard(); if(GameObject.Find("Mineral Island"))throw new Exception("Mineral Island already exists. Use Undo or the backup before rebuilding.");
        left=UnityEngine.Object.FindObjectOfType<Terrain>();if(left==null)throw new Exception("Missing original terrain.");
        var mineralShader=Shader.Find("Lumberjack/Mineral Island Ground"); var seaShader=Shader.Find("Lumberjack/Two Island Water");
        if(mineralShader==null||seaShader==null||ShaderUtil.ShaderHasError(mineralShader)||ShaderUtil.ShaderHasError(seaShader))throw new Exception("Import valid island shaders first.");
        var scene=SceneManager.GetActiveScene(); Directory.CreateDirectory("Backups/TerrainTwoIslands-Before-MineralIsland");
        if(!File.Exists("Backups/TerrainTwoIslands-Before-MineralIsland/TerrainTwoIslands.unity"))EditorSceneManager.SaveScene(scene,"Backups/TerrainTwoIslands-Before-MineralIsland/TerrainTwoIslands.unity",true);
        Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Add mineral island and bridge approaches");int undo=Undo.GetCurrentGroup();
        var ground=left.GetComponentsInChildren<MeshFilter>().First(f=>f.name=="Faceted Ground");
        var original=ground.sharedMesh;var clone=UnityEngine.Object.Instantiate(original);clone.name="MeadowGroundWithBridgeApproach";
        var vertices=clone.vertices;var normals=clone.normals;
        for(int i=0;i<vertices.Length;i++) {
            var p=ground.transform.TransformPoint(vertices[i]);
            if(p.x<79||p.x>94||Mathf.Abs(p.z-55)>6.5f)continue;
            p.y=LeftHeight(p.x,p.z);vertices[i]=ground.transform.InverseTransformPoint(p);
            var normal=new Vector3(LeftHeight(p.x-.1f,p.z)-LeftHeight(p.x+.1f,p.z),.2f,LeftHeight(p.x,p.z-.1f)-LeftHeight(p.x,p.z+.1f)).normalized;
            normals[i]=ground.transform.InverseTransformDirection(normal);
        }
        clone.vertices=vertices;clone.normals=normals;clone.RecalculateBounds();AssetDatabase.CreateAsset(clone,Folder+"/MeadowGroundWithBridgeApproach.asset");
        Undo.RecordObject(ground,"Prepare meadow approach");ground.sharedMesh=clone;
        var collider=ground.GetComponent<MeshCollider>();Undo.RecordObject(collider,"Match approach collider");collider.sharedMesh=clone;
        var originalLandscape=left.transform.Find("Island Landscape");
        int moved=0;
        foreach(var group in new[]{"Large Shore Boulders - Decorative","Offshore Boulders - Decorative","Meadow Outcrops - Decorative"}) {
            var parent=originalLandscape.Find(group);if(!parent)continue;
            foreach(Transform rock in parent) {var b=BoundsOf(rock.gameObject);if(b.max.x<79||b.min.x>95||b.max.z<50.5f||b.min.z>59.5f)continue;
                Undo.RecordObject(rock,"Clear bridge approach");float target=rock.position.z<55?49-b.extents.z:61+b.extents.z;rock.position+=new Vector3(0,0,target-b.center.z);PrefabUtility.RecordPrefabInstancePropertyModifications(rock);moved++;
            }
        }
        var root=Child("Mineral Island",left.transform);
        var surface=Child("Ochre Ground and Sand Beach",root.transform);surface.layer=ground.gameObject.layer;
        var mesh=GridMesh();AssetDatabase.CreateAsset(mesh,Folder+"/MineralIslandGround.asset");surface.AddComponent<MeshFilter>().sharedMesh=mesh;
        var material=new Material(mineralShader){name="MineralGround"};AssetDatabase.CreateAsset(material,Folder+"/MineralGround.mat");surface.AddComponent<MeshRenderer>().sharedMaterial=material;surface.AddComponent<MeshCollider>().sharedMesh=mesh;
        var crags=Child("Rocky Ridges - Decorative",root.transform).transform;
        var warm=Solid("WarmSandstone",new Color(.57f,.40f,.28f)); var lightRock=Solid("GoldenSandstone",new Color(.67f,.49f,.32f));var grey=Solid("SlateRock",new Color(.43f,.44f,.46f));
        Rock(crags,2,true,new Vector2(129,76),new Vector3(13,8,9),-30,lightRock);
        Rock(crags,4,true,new Vector2(148,80),new Vector3(12,10,8),15,warm);
        Rock(crags,1,true,new Vector2(164,70),new Vector3(10,7,8),30,grey);
        Rock(crags,3,true,new Vector2(169,48),new Vector3(9,8.5f,15),65,warm);
        Rock(crags,5,true,new Vector2(155,29),new Vector3(13,7,8),-20,grey);
        Rock(crags,2,true,new Vector2(125,33),new Vector3(9,5,7),20,lightRock);
        var shore=Child("Coastal Boulders - Decorative",root.transform).transform;
        var rnd=new System.Random(151026);
        for(int i=0;i<22;i++) {
            float a=i*Mathf.PI*2/22f; var p=new Vector2(144+38*Mathf.Cos(a),53+35*Mathf.Sin(a));
            if(p.x<119&&Mathf.Abs(p.y-55)<10)continue;
            float r=2+(float)rnd.NextDouble()*2.8f;
            Rock(shore,i%4+1,false,p,new Vector3(r,r*(.65f+(float)rnd.NextDouble()*.45f),r*.9f),i*71,grey);
        }
        var rubble=Child("Ridge Scree - Decorative",root.transform).transform;
        var centers=new[]{new Vector2(129,76),new Vector2(148,80),new Vector2(164,70),new Vector2(169,48),new Vector2(155,29),new Vector2(125,33)};
        for(int i=0;i<50;i++) {var c=centers[i%centers.Length];float a=(float)rnd.NextDouble()*6.28f;float r=4+(float)rnd.NextDouble()*4;var p=c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;if(RightHeight(p.x,p.y)<9)continue;float size=.35f+(float)rnd.NextDouble()*1.1f;Rock(rubble,i%4+1,false,p,new Vector3(size,size*.65f,size*.8f),i*47,i%3==0?warm:grey);}
        Child("Resources - Place Gold and Crystals Here",root.transform);
        var volume=Child("Sea - Not Walkable",root.transform).AddComponent<NavMeshModifierVolume>(); volume.center=new Vector3(144,3.57f,53);volume.size=new Vector3(100,8.14f,100);volume.area=1;
        var connection=Child("Bridge Connection - Ready to Build",left.transform);
        var start=Child("StartPoint - Meadow Bank",connection.transform).transform;start.position=Start;
        var end=Child("EndPoint - Mineral Bank",connection.transform).transform;end.position=End;
        var nav=left.GetComponent<NavMeshSurface>();
        var bridge=connection.AddComponent<Paths.PathSpawner>();var so=new SerializedObject(bridge);
        so.FindProperty("_startPoint").objectReferenceValue=start;so.FindProperty("_endPoint").objectReferenceValue=end;
        so.FindProperty("_segmentPrefab").objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Buildings/TestSceneBridge/BridgeSection.prefab");
        so.FindProperty("_endCapPrefab").objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Buildings/TestSceneBridge/BridgeThreshold.prefab");
        so.FindProperty("_fitToSpan").boolValue=true;so.FindProperty("_sequentialPlacement").boolValue=true;so.FindProperty("_navigationSurface").objectReferenceValue=nav;so.ApplyModifiedProperties();
        // The duplicate scene gets its own ocean material and combined seabed map.
        var waterRenderer=left.GetComponentsInChildren<MeshRenderer>().First(r=>r.sharedMaterial&&r.sharedMaterial.shader.name=="Lumberjack/Reference Island Water");
        var waterMat=new Material(waterRenderer.sharedMaterial){name="TwoIslandOcean",shader=seaShader};
        var heightmap=new Texture2D(768,384,TextureFormat.RFloat,false,true){name="TwoIslandSeabed",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var pixels=new Color[768*384];for(int z=0;z<384;z++)for(int x=0;x<768;x++){float px=x/767f*200,pz=z/383f*110;float h=px<=100&&pz<=100?LeftHeight(px,pz):1.14f;h=Mathf.Max(h,RightHeight(px,pz));pixels[z*768+x]=new Color(h/40,0,0,1);}heightmap.SetPixels(pixels);heightmap.Apply();AssetDatabase.CreateAsset(heightmap,Folder+"/TwoIslandSeabed.asset");
        waterMat.SetTexture("_IslandHeightMap",heightmap);waterMat.SetVector("_IslandBounds",new Vector4(0,0,200,110));AssetDatabase.CreateAsset(waterMat,Folder+"/TwoIslandOcean.mat");
        Undo.RecordObject(waterRenderer,"Water around both islands");waterRenderer.sharedMaterial=waterMat;
        foreach(var r in scene.GetRootGameObjects()) if(r.name=="Ocean") {Undo.RecordObject(r,"Disable overlapping ocean");r.SetActive(false);}
        Undo.RecordObject(nav,"Navigation for both islands");nav.collectObjects=CollectObjects.Volume;nav.center=new Vector3(100,15,53);nav.size=new Vector3(210,50,120);Physics.SyncTransforms();nav.BuildNavMesh();if(nav.navMeshData==null)throw new Exception("NavMesh bake failed");
        AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/TwoIslandNavigation.asset");
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Undo.CollapseUndoOperations(undo);
        var sv=SceneView.lastActiveSceneView;if(sv!=null)sv.LookAt(new Vector3(100,9,53),Quaternion.Euler(52,0,0),108,false);
        Preview(); Validate();Debug.Log("Mineral island built. Shifted coastal rocks for approach: "+moved);
    }
    [MenuItem("Tools/Lumberjack/Two Islands/Render Overview")]
    public static void Preview()
    {
        Guard();var go=new GameObject("Temporary two-island preview"){hideFlags=HideFlags.HideAndDontSave};var cam=go.AddComponent<Camera>();
        cam.transform.position=new Vector3(103,154,-63);cam.transform.LookAt(new Vector3(103,8,53));cam.orthographic=true;cam.orthographicSize=64;cam.farClipPlane=700;cam.clearFlags=CameraClearFlags.Skybox;
        var rt=new RenderTexture(1800,1100,24);var old=RenderTexture.active;Texture2D img=null;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;img=new Texture2D(1800,1100,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1800,1100),0,0);img.Apply();File.WriteAllBytes("/private/tmp/two-islands-preview.png",img.EncodeToPNG());}
        finally{RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);if(img)UnityEngine.Object.DestroyImmediate(img);UnityEngine.Object.DestroyImmediate(go);}
    }
    static bool Route(Vector3 a,Vector3 b,NavMeshQueryFilter f)
    {
        if(!NavMesh.SamplePosition(a,out var ah,2,f)||!NavMesh.SamplePosition(b,out var bh,2,f))return false;
        var path=new NavMeshPath();return NavMesh.CalculatePath(ah.position,bh.position,f,path)&&path.status==NavMeshPathStatus.PathComplete;
    }
    [MenuItem("Tools/Lumberjack/Two Islands/Validate Layout and Bridge Fit")]
    public static void Validate()
    {
        Guard();left=UnityEngine.Object.FindObjectOfType<Terrain>();var nav=left.GetComponent<NavMeshSurface>();var f=new NavMeshQueryFilter{agentTypeID=nav.agentTypeID,areaMask=NavMesh.AllAreas};
        var s=new StringBuilder();s.AppendLine("Scene: "+SceneManager.GetActiveScene().path);s.AppendLine("Compile errors: "+EditorUtility.scriptCompilationFailed);
        s.AppendLine("Mineral shader errors: "+ShaderUtil.ShaderHasError(Shader.Find("Lumberjack/Mineral Island Ground")));
        s.AppendLine("Sea shader errors: "+ShaderUtil.ShaderHasError(Shader.Find("Lumberjack/Two Island Water")));
        s.AppendLine("Meadow to bridge approach: "+Route(new Vector3(52,11.4f,35),Start,f));s.AppendLine("Mineral approach to clearing: "+Route(End,new Vector3(143,11.4f,52),f));
        s.AppendLine("Crossing BEFORE bridge (must be false): "+Route(Start,End,f));
        s.AppendLine("Bridge endpoints: "+Start+" -> "+End+"; width 5.2m; span "+Vector3.Distance(Start,End));
        var originalNav=nav.navMeshData;var temp=new GameObject("Temporary bridge fit validation"){hideFlags=HideFlags.DontSave};var runtimeBridge=UnityEngine.Object.FindObjectsOfType<Paths.PathSpawner>().FirstOrDefault(b=>b.name=="PathSpawner");temp.transform.SetParent(runtimeBridge?runtimeBridge.transform:left.transform,false);
        try {
            var section=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Buildings/TestSceneBridge/BridgeSection.prefab");var cap=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Buildings/TestSceneBridge/BridgeThreshold.prefab");
            float capLength=cap.GetComponent<BoxCollider>().size.x*cap.transform.localScale.x;float length=Vector3.Distance(Start,End);float remaining=length-2*capLength;
            int count=Mathf.Max(1,Mathf.RoundToInt(remaining/(section.GetComponent<BoxCollider>().size.x*section.transform.localScale.x)));float step=remaining/count,offset=0;
            for(int i=0;i<count+2;i++) {var prefab=i==0||i==count+1?cap:section;float len=i==0||i==count+1?capLength:step;var instance=UnityEngine.Object.Instantiate(prefab,temp.transform);instance.transform.position=Start+Vector3.right*(offset+len*.5f);instance.transform.rotation=Quaternion.identity;var scale=prefab.transform.localScale;scale.x*=len/(prefab.GetComponent<BoxCollider>().size.x*scale.x);instance.transform.localScale=scale;foreach(var mod in instance.GetComponentsInChildren<NavMeshModifier>())mod.ignoreFromBuild=false;offset+=len;}
            Physics.SyncTransforms();nav.BuildNavMesh();s.AppendLine("Crossing WITH fitted prefab deck: "+Route(new Vector3(52,11.4f,35),new Vector3(143,11.4f,52),f));s.AppendLine("Reverse crossing WITH deck: "+Route(new Vector3(143,11.4f,52),new Vector3(52,11.4f,35),f));s.AppendLine("Fitted sections: "+count+" plus two thresholds");
        }
        finally {UnityEngine.Object.DestroyImmediate(temp);var testNav=nav.navMeshData;nav.RemoveData();nav.navMeshData=originalNav;nav.AddData();if(testNav&&testNav!=originalNav)UnityEngine.Object.DestroyImmediate(testNav);Physics.SyncTransforms();}
        s.AppendLine("Unbuilt crossing restored: "+!Route(Start,End,f));
        var bridge=UnityEngine.Object.FindObjectOfType<Paths.PathSpawner>();
        var check=typeof(Paths.PathSpawner).GetMethod("ValidateConfiguration",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        s.AppendLine("Existing PathSpawner configuration valid: "+check.Invoke(bridge,null));
        int missing=SceneManager.GetActiveScene().GetRootGameObjects().Sum(r=>r.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)));s.AppendLine("Missing scripts: "+missing);
        File.WriteAllText("/private/tmp/two-islands-validation.txt",s.ToString());Debug.Log(s.ToString());
    }
    static Mesh CragMesh(Vector3 dimensions,int seed,Color color)
    {
        var random=new System.Random(seed);var rings=new Vector3[3,9];
        for(int j=0;j<9;j++) {
            float angle=j*Mathf.PI*2/9;float r=.87f+(float)random.NextDouble()*.22f;
            rings[0,j]=new Vector3(Mathf.Cos(angle)*dimensions.x*.5f*r,0,Mathf.Sin(angle)*dimensions.z*.5f*r);
            rings[1,j]=new Vector3(Mathf.Cos(angle)*dimensions.x*.39f*r,dimensions.y*(.25f+(float)random.NextDouble()*.18f),Mathf.Sin(angle)*dimensions.z*.38f*r);
            rings[2,j]=new Vector3(Mathf.Cos(angle)*dimensions.x*.19f*r+dimensions.x*.06f,dimensions.y*(.7f+(float)random.NextDouble()*.2f),Mathf.Sin(angle)*dimensions.z*.17f*r);
        }
        var vs=new List<Vector3>();var ts=new List<int>();var cs=new List<Color>();
        Action<Vector3,Vector3,Vector3> face=(a,b,c)=>{int index=vs.Count;vs.Add(a);vs.Add(b);vs.Add(c);ts.Add(index);ts.Add(index+1);ts.Add(index+2);Color shade=color.linear*(.9f+(float)random.NextDouble()*.14f);cs.Add(shade);cs.Add(shade);cs.Add(shade);};
        for(int ring=0;ring<2;ring++) for(int j=0;j<9;j++) {int n=(j+1)%9;face(rings[ring,j],rings[ring+1,j],rings[ring,n]);face(rings[ring,n],rings[ring+1,j],rings[ring+1,n]);}
        var peak=new Vector3(dimensions.x*.07f,dimensions.y,dimensions.z*.01f);for(int j=0;j<9;j++)face(rings[2,j],peak,rings[2,(j+1)%9]);
        var mesh=new Mesh();mesh.SetVertices(vs);mesh.SetTriangles(ts,0);mesh.SetColors(cs);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    [MenuItem("Tools/Lumberjack/Two Islands/Finish Rocky Ridges")]
    public static void FinishRidges()
    {
        Guard();var root=GameObject.Find("Mineral Island").transform;var parent=root.Find("Rocky Ridges - Decorative");
        Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Shape angular mineral ridges");
        while(parent.childCount>0)Undo.DestroyObjectImmediate(parent.GetChild(0).gameObject);
        var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/FacetedRidges.mat");
        if(!material){material=new Material(Shader.Find("Lumberjack/Island Ground Colors")){name="FacetedRidges"};AssetDatabase.CreateAsset(material,Folder+"/FacetedRidges.mat");}
        var positions=new[]{new Vector2(129,76),new Vector2(148,80),new Vector2(164,70),new Vector2(169,48),new Vector2(155,29),new Vector2(125,33)};
        var sizes=new[]{new Vector3(15,9,11),new Vector3(13,11,10),new Vector3(11,7,10),new Vector3(12,9,16),new Vector3(15,7,10),new Vector3(10,5.5f,9)};
        for(int i=0;i<positions.Length;i++) {
            Color color=i==2||i==4?new Color(.49f,.48f,.46f):new Color(.66f,.47f,.29f);
            var mesh=CragMesh(sizes[i],100+i*73,color);mesh.name="MineralCrag"+i;
            string path=Folder+"/MineralCrag"+i+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);mesh=saved;}else AssetDatabase.CreateAsset(mesh,path);
            var go=Child("Mineral Ridge "+(i+1),parent);go.transform.position=new Vector3(positions[i].x,RightHeight(positions[i].x,positions[i].y)-.35f,positions[i].y);go.transform.rotation=Quaternion.Euler(0,i*37,0);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;go.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        left=UnityEngine.Object.FindObjectOfType<Terrain>();var nav=left.GetComponent<NavMeshSurface>();var savedNav=nav.navMeshData;Physics.SyncTransforms();nav.BuildNavMesh();var baked=nav.navMeshData;
        nav.RemoveData();EditorUtility.CopySerialized(baked,savedNav);UnityEngine.Object.DestroyImmediate(baked);nav.navMeshData=savedNav;nav.AddData();EditorUtility.SetDirty(savedNav);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());Preview();Validate();
    }

    [MenuItem("Tools/Lumberjack/Two Islands/Include Runtime Bridges in Navigation")]
    public static void IncludeRuntimeBridges()
    {
        Guard(); var terrain=UnityEngine.Object.FindObjectOfType<Terrain>();var nav=terrain.GetComponent<NavMeshSurface>();var scene=SceneManager.GetActiveScene();
        const string backup="Backups/TerrainTwoIslands-Before-BridgeNavigation";Directory.CreateDirectory(backup);
        if(!File.Exists(backup+"/TerrainTwoIslands.unity"))EditorSceneManager.SaveScene(scene,backup+"/TerrainTwoIslands.unity",true);
        var saved=nav.navMeshData;string path=AssetDatabase.GetAssetPath(saved);
        if(!string.IsNullOrEmpty(path)&&!File.Exists(backup+"/Navigation.asset"))File.Copy(path,backup+"/Navigation.asset");
        Undo.RecordObject(nav,"Include runtime bridge geometry");
        // The purchase system spawns its deck under LevelSystems, outside Terrain.
        // A bounded world-space collection includes it without reparenting gameplay objects.
        nav.collectObjects=CollectObjects.Volume;nav.center=new Vector3(100,15,53);nav.size=new Vector3(210,50,120);
        Physics.SyncTransforms();nav.BuildNavMesh();var baked=nav.navMeshData;
        if(baked==null)throw new Exception("Navigation bake failed.");
        if(saved&&path.StartsWith(Folder+"/",StringComparison.Ordinal)) {
            Undo.RegisterCompleteObjectUndo(saved,"Bake bridge-ready navigation");nav.RemoveData();EditorUtility.CopySerialized(baked,saved);UnityEngine.Object.DestroyImmediate(baked);nav.navMeshData=saved;nav.AddData();EditorUtility.SetDirty(saved);
        } else AssetDatabase.CreateAsset(baked,AssetDatabase.GenerateUniqueAssetPath(Folder+"/BridgeReadyNavigation.asset"));
        EditorUtility.SetDirty(nav);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("Navigation now includes the purchase-system bridge within the two-island bounds.");
    }

}
