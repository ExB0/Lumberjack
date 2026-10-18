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
using UnityEngine.UI;
using GameResources;
using Loot;

public static class BambooAuthoring
{
    const string ScenePath = "Assets/Game/Scenes/TerrainFourIslands.unity";
    const string Folder = "Assets/Game/Prefabs/BambooAssets";
    const string VisualPath = "Assets/Game/Resources/Visuals/Bamboo.prefab";
    const string PointPath = "Assets/Game/Resources/Points/BambooPoint.prefab";
    const string LootPath = "Assets/Game/Prefabs/LootModels/BambooLoot.prefab";
    const string ConfigPath = "Assets/Game/Resources/Configs/Bamboo.asset";
    const string IconPath = "Assets/Game/UI/Resourse/Bamboo.png";
    const string LogFolder = "Logs/Bamboo";
    static string Hierarchy(Transform t) => t.parent ? Hierarchy(t.parent)+"/"+t.name : t.name;
    [MenuItem("Tools/Lumberjack/Bamboo/Inspect Scene")]
    public static void Inspect()
    {
        var scene = SceneManager.GetActiveScene(); var log = new StringBuilder();
        log.AppendLine("Scene: "+scene.path+" dirty="+scene.isDirty+" play="+Application.isPlaying);
        foreach(var root in scene.GetRootGameObjects()) log.AppendLine("Root: "+root.name+" "+root.transform.position);
        foreach(var p in UnityEngine.Object.FindObjectsOfType<ResourceSpawner>()) log.AppendLine("Spawner: "+Hierarchy(p.transform)+" "+EditorJsonUtility.ToJson(p));
        foreach(var p in UnityEngine.Object.FindObjectsOfType<ResourceRegistry>()) log.AppendLine("Registry: "+Hierarchy(p.transform));
        foreach(var p in UnityEngine.Object.FindObjectsOfType<LootFactory>()) log.AppendLine("Factory: "+Hierarchy(p.transform)+" "+EditorJsonUtility.ToJson(p));
        foreach(var p in UnityEngine.Object.FindObjectsOfType<UI.ResourceCounterUI>(true)) log.AppendLine("Counter: "+Hierarchy(p.transform)+" "+EditorJsonUtility.ToJson(p));
        foreach(var p in UnityEngine.Object.FindObjectsOfType<Player.BackpackStacks>()) log.AppendLine("Backpack: "+Hierarchy(p.transform));
        foreach(var p in UnityEngine.Object.FindObjectsOfType<ResourceRespawnPoint>()) log.AppendLine("Point: "+Hierarchy(p.transform)+" "+p.transform.position);
        foreach(var t in UnityEngine.Object.FindObjectsOfType<Transform>()) if(t.name.Contains("Island")||t.name=="Player")log.AppendLine("Land/player: "+Hierarchy(t)+" "+t.position);
        Directory.CreateDirectory(LogFolder);File.WriteAllText(LogFolder+"/inspection.txt",log.ToString());Debug.Log("Bamboo scene inspection ready.");
    }
    static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(target); var p=so.FindProperty(field);
        if(p==null)throw new Exception("Missing field "+field+" on "+target.name);
        p.objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void SetType(UnityEngine.Object target)
    {
        var so=new SerializedObject(target);so.FindProperty("_lootType").intValue=(int)LootType.Bamboo;so.ApplyModifiedPropertiesWithoutUndo();
    }
    static GameObject Clone(string source,string dest,Action<GameObject> change)
    {
        var root=PrefabUtility.LoadPrefabContents(source);
        try {root.name=Path.GetFileNameWithoutExtension(dest);change(root);return PrefabUtility.SaveAsPrefabAsset(root,dest);}
        finally {PrefabUtility.UnloadPrefabContents(root);}
    }
    static Material Material(string name,Color color)
    {
        var mat=new Material(Shader.Find("Standard")){name=name,color=color};mat.SetFloat("_Glossiness",.08f);
        AssetDatabase.CreateAsset(mat,Folder+"/"+name+".mat");return mat;
    }
    sealed class Geometry
    {
        public readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<int>[] triangles={new List<int>(),new List<int>(),new List<int>(),new List<int>()};
        public void Tri(Vector3 a,Vector3 b,Vector3 c,int material)
        {int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);triangles[material].AddRange(new[]{i,i+1,i+2});}
        public void Tube(Vector3 a,Vector3 b,float ra,float rb,int material, bool cap=false)
        {
            var axis=(b-a).normalized;var x=Vector3.Cross(axis,Vector3.forward).normalized;var z=Vector3.Cross(x,axis);
            for(int i=0;i<8;i++)
            {
                float t=i*Mathf.PI/4,u=(i+1)*Mathf.PI/4;
                var p=x*Mathf.Cos(t)+z*Mathf.Sin(t);var q=x*Mathf.Cos(u)+z*Mathf.Sin(u);
                Tri(a+p*ra,b+p*rb,b+q*rb,material);Tri(a+p*ra,b+q*rb,a+q*ra,material);
                if(cap)Tri(b,b+q*rb,b+p*rb,3);
            }
        }
        public void Leaf(Vector3 origin,float angle,float length,float width)
        {
            var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));var side=Vector3.Cross(Vector3.up,direction)*width;
            var center=origin+direction*length*.42f+Vector3.up*length*.15f;
            var tip=origin+direction*length-Vector3.up*length*.38f;
            var ridge=center+Vector3.up*width*.3f;
            Vector3[] edge={origin,center+side,tip,center-side};
            for(int i=0;i<4;i++){var a=edge[i];var b=edge[(i+1)%4];Tri(a,b,ridge,2);Tri(b,a,ridge-Vector3.up*.012f,2);}
        }
        public Mesh Save(string name)
        {
            var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.subMeshCount=4;
            for(int i=0;i<4;i++)mesh.SetTriangles(triangles[i],i);
            mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/"+name+".asset");return mesh;
        }
    }
    static Mesh BuildMesh(bool stump)
    {
        var g=new Geometry();
        Vector3[] roots={new Vector3(0,0,.2f),new Vector3(-.5f,0,.02f),new Vector3(.48f,0,.05f),new Vector3(-.25f,0,-.4f),new Vector3(.32f,0,-.43f),new Vector3(.04f,0,.7f)};
        float[] heights={5.35f,4.25f,4.55f,3.2f,3.65f,4.65f};
        for(int s=0;s<roots.Length;s++)
        {
            float h=heights[s],r=s==0?.19f:.16f;
            var lean=new Vector3(roots[s].x*.55f,0,roots[s].z*.4f);
            if(stump){g.Tube(roots[s],roots[s]+Vector3.up*(.24f+s*.018f),r,r*.96f,0,true);continue;}
            int segments=6;
            for(int j=0;j<segments;j++)
            {
                float t=(float)j/segments,u=(float)(j+1)/segments;
                Vector3 a=roots[s]+Vector3.up*h*t+lean*t*t,b=roots[s]+Vector3.up*h*u+lean*u*u;
                float radius=r*(1f-.22f*t),next=r*(1f-.22f*u);
                g.Tube(a,b,radius,next,0,j==segments-1);
                var axis=(b-a).normalized;
                g.Tube(b-axis*.07f,b-axis*.025f,next,next*1.2f,1);
                g.Tube(b-axis*.025f,b+axis*.035f,next*1.2f,next*1.2f,1);
                g.Tube(b+axis*.035f,b+axis*.07f,next*1.2f,next,1);
                if(j==segments-1||j==3)
                {
                    int leaves=j==segments-1?4:2;
                    for(int l=0;l<leaves;l++)g.Leaf(b,s*1.1f+l*2.1f,j==segments-1?.78f:.53f,j==segments-1?.15f:.1f);
                }
            }
        }
        return g.Save(stump?"BambooStumps":"BambooClump");
    }
    static GameObject MeshObject(string name,Mesh mesh,Material[] mats,Transform parent)
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);go.layer=7;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=mats;return go;
    }
    static void ConfigureIcon(SpriteRenderer renderer,Sprite icon)
    {
        var size=renderer.sprite.bounds.size;float ratio=Mathf.Max(size.x,size.y)/Mathf.Max(icon.bounds.size.x,icon.bounds.size.y);
        renderer.transform.localScale*=ratio;renderer.sprite=icon;renderer.color=Color.white;
    }
    [MenuItem("Tools/Lumberjack/Bamboo/Create And Place")]
    public static void Create()
    {
        var scene=SceneManager.GetActiveScene();
        if(Application.isPlaying||scene.path!=ScenePath)throw new Exception("Open TerrainFourIslands in Edit Mode.");
        if(AssetDatabase.LoadAssetAtPath<GameObject>(PointPath))throw new Exception("Bamboo already created; refusing overwrite.");
        Directory.CreateDirectory(LogFolder);Directory.CreateDirectory("Backups/TerrainFourIslands-Before-Bamboo");
        EditorSceneManager.SaveScene(scene,"Backups/TerrainFourIslands-Before-Bamboo/LiveScene.unity",true);
        string factoryPath="Assets/Game/Prefabs/LootFactory.prefab";
        File.Copy(factoryPath,"Backups/TerrainFourIslands-Before-Bamboo/LootFactory.prefab",true);
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Game/Prefabs","BambooAssets");
        var importer=(TextureImporter)AssetImporter.GetAtPath(IconPath);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=512;importer.spritePixelsPerUnit=100;
        importer.SaveAndReimport();var icon=AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
        var mats=new[]{Material("BambooGreen",new Color(.34f,.53f,.08f)),Material("BambooNodes",new Color(.62f,.75f,.18f)),Material("BambooLeaves",new Color(.31f,.5f,.07f)),Material("BambooCut",new Color(.8f,.78f,.36f))};
        var mesh=BuildMesh(false);var stumpMesh=BuildMesh(true);
        var config=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<ResourceConfig>("Assets/Game/Resources/Configs/Wood.asset"));
        config.name="Bamboo";SetType(config);AssetDatabase.CreateAsset(config,ConfigPath);
        var visual=Clone("Assets/Game/Resources/Visuals/Tree.prefab",VisualPath,root=>
        {
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))UnityEngine.Object.DestroyImmediate(f.gameObject);
            MeshObject("Bamboo Model",mesh,mats,root.transform);
            Set(root.GetComponent<Resource>(),"_config",config);
            var box=root.GetComponent<BoxCollider>();box.center=new Vector3(0,.95f,0);box.size=new Vector3(1.5f,1.9f,1.5f);
        });
        GameObject stump;
        var stumpRoot=new GameObject("BambooStumps");
        try{MeshObject("Cut Stems",stumpMesh,mats,stumpRoot.transform);stump=PrefabUtility.SaveAsPrefabAsset(stumpRoot,Folder+"/BambooStumps.prefab");}
        finally{UnityEngine.Object.DestroyImmediate(stumpRoot);}
        var loot=Clone("Assets/Game/Prefabs/LootModels/WoodLoot.prefab",LootPath,root=>
        {SetType(root.GetComponent<LootItem>());ConfigureIcon(root.GetComponentInChildren<SpriteRenderer>(true),icon);});
        var point=Clone("Assets/Game/Resources/Points/WoodPoint.prefab",PointPath,root=>
        {
            root.transform.position=Vector3.zero;
            var respawn=root.GetComponent<ResourceRespawnPoint>();
            var old=root.GetComponentInChildren<Resource>(true);UnityEngine.Object.DestroyImmediate(old.gameObject);
            var initial=(GameObject)PrefabUtility.InstantiatePrefab(visual,root.transform);initial.transform.localPosition=Vector3.zero;
            Set(respawn,"_initialResource",initial.GetComponent<Resource>());Set(respawn,"_respawnVisualPrefab",stump);
            var extraction=respawn.GetExtractionPoint();extraction.localPosition=new Vector3(0,0,-1.55f);
        });
        var factoryRoot=PrefabUtility.LoadPrefabContents(factoryPath);
        try{AddLoot(factoryRoot.GetComponent<LootFactory>(),loot.GetComponent<LootItem>());PrefabUtility.SaveAsPrefabAsset(factoryRoot,factoryPath);}
        finally{PrefabUtility.UnloadPrefabContents(factoryRoot);}
        Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Add bamboo resources");
        var factory=UnityEngine.Object.FindObjectOfType<LootFactory>();
        if(!factory)
        {var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(factoryPath),scene);Undo.RegisterCreatedObjectUndo(go,"Add loot factory");factory=go.GetComponent<LootFactory>();}
        AddLoot(factory,loot.GetComponent<LootItem>());
        var registry=UnityEngine.Object.FindObjectOfType<ResourceRegistry>();
        var spawner=UnityEngine.Object.FindObjectOfType<ResourceSpawner>();
        if(!registry||!spawner)throw new Exception("Scene resource system missing.");
        Undo.RecordObject(spawner,"Bind resource system");Set(spawner,"_registry",registry);Set(spawner,"_lootFactory",factory);
        var group=new GameObject("Bamboo Resources");group.transform.SetParent(spawner.transform,false);Undo.RegisterCreatedObjectUndo(group,"Place bamboo");
        var player=UnityEngine.Object.FindObjectOfType<Player.Harvester>();
        var basePosition=player.transform.position;
        var offsets=new[]{new Vector3(-4,0,6),new Vector3(3,0,8),new Vector3(7,0,5)};
        for(int i=0;i<offsets.Length;i++)
        {
            var candidate=basePosition+offsets[i];
            if(!NavMesh.SamplePosition(candidate,out var nav,4,NavMesh.AllAreas))throw new Exception("No walkable ground for bamboo.");
            var pos=nav.position;
            if(Physics.Raycast(pos+Vector3.up*8,Vector3.down,out var hit,16,1<<3))pos.y=hit.point.y;
            var go=(GameObject)PrefabUtility.InstantiatePrefab(point,group.transform);go.name="BambooPoint "+(i+1);go.transform.position=pos;
            go.transform.rotation=Quaternion.Euler(0,i*55,0);
        }
        var backpack=player.GetComponentInChildren<Player.BackpackStacks>(true);
        var counters=UnityEngine.Object.FindObjectsOfType<UI.ResourceCounterUI>(true);
        var wood=counters.First(c=>new SerializedObject(c).FindProperty("_lootType").intValue==(int)LootType.Wood);
        var bambooCounter=UnityEngine.Object.Instantiate(wood.gameObject,wood.transform.parent,false);bambooCounter.name="Bamboo";
        Undo.RegisterCreatedObjectUndo(bambooCounter,"Add bamboo counter");
        SetType(bambooCounter.GetComponent<UI.ResourceCounterUI>());
        var image=bambooCounter.GetComponent<UnityEngine.UI.Image>()??bambooCounter.GetComponentInChildren<UnityEngine.UI.Image>(true);
        image.sprite=icon;image.preserveAspect=true;
        foreach(var counter in UnityEngine.Object.FindObjectsOfType<UI.ResourceCounterUI>(true))
        {Undo.RecordObject(counter,"Bind resource counter");Set(counter,"_backpack",backpack);Set(counter,"_amountText",counter.GetComponentInChildren<TMPro.TMP_Text>(true));}
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject=group;
        if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.Frame(new Bounds(basePosition+new Vector3(1,2,6),new Vector3(15,9,12)),false);
        Validate();RenderPreview();
    }
    static void AddLoot(LootFactory factory,LootItem prefab)
    {
        var so=new SerializedObject(factory);var configs=so.FindProperty("_configs");
        for(int i=0;i<configs.arraySize;i++)if(configs.GetArrayElementAtIndex(i).FindPropertyRelative("_lootType").intValue==(int)LootType.Bamboo)return;
        int index=configs.arraySize;configs.InsertArrayElementAtIndex(index);
        var item=configs.GetArrayElementAtIndex(index);item.FindPropertyRelative("_lootType").intValue=(int)LootType.Bamboo;item.FindPropertyRelative("_prefab").objectReferenceValue=prefab;
        so.ApplyModifiedPropertiesWithoutUndo();if(PrefabUtility.IsPartOfPrefabInstance(factory))PrefabUtility.RecordPrefabInstancePropertyModifications(factory);
    }
    [MenuItem("Tools/Lumberjack/Bamboo/Validate")]
    public static void Validate()
    {
        var log=new StringBuilder();
        foreach(var path in new[]{VisualPath,PointPath,LootPath})
        {
            var go=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!go)throw new Exception("Missing "+path);
            foreach(var t in go.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)throw new Exception("Missing script "+path);
            foreach(var r in go.GetComponentsInChildren<Renderer>(true))foreach(var mat in r.sharedMaterials)if(!mat||!mat.shader||ShaderUtil.ShaderHasError(mat.shader))throw new Exception("Material error "+path);
            log.AppendLine(path+": scripts and materials valid");
        }
        var resource=AssetDatabase.LoadAssetAtPath<GameObject>(VisualPath).GetComponent<Resource>();
        if(resource.LootType!=LootType.Bamboo)throw new Exception("Wrong type");
        log.AppendLine("Health: "+resource.Config.MaxHealth+"; destroy loot: "+resource.Config.DestroyLootMin+"-"+resource.Config.DestroyLootMax);
        log.AppendLine("Mesh triangles: "+AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/BambooClump.asset").triangles.Length/3);
        var points=UnityEngine.Object.FindObjectsOfType<ResourceRespawnPoint>().Where(p=>p.GetComponentInChildren<Resource>()?.LootType==LootType.Bamboo).ToArray();
        if(points.Length!=3)throw new Exception("Expected three bamboo points.");
        foreach(var p in points)
        {
            var so=new SerializedObject(p);if(!so.FindProperty("_initialResource").objectReferenceValue)throw new Exception("No initial resource");
            bool onNav=NavMesh.SamplePosition(p.GetExtractionPoint().position,out var nav,1.2f,NavMesh.AllAreas);
            if(!onNav)throw new Exception("Unreachable extraction point");
            log.AppendLine(p.name+" at "+p.transform.position+"; extraction on NavMesh="+onNav);
        }
        log.AppendLine("Icon loaded: "+(AssetDatabase.LoadAssetAtPath<Sprite>(IconPath)!=null));
        log.AppendLine("Editor compilation succeeded; Play Mode validation pending.");
        File.WriteAllText(LogFolder+"/validation.txt",log.ToString());Debug.Log(log.ToString());
    }
    [MenuItem("Tools/Lumberjack/Bamboo/Render Preview")]
    public static void RenderPreview()
    {
        var preview=new PreviewRenderUtility();
        try
        {
            var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(VisualPath));
            foreach(var b in go.GetComponentsInChildren<MonoBehaviour>(true))b.enabled=false;
            preview.AddSingleGO(go);var camera=preview.camera;camera.orthographic=true;camera.orthographicSize=3.5f;camera.nearClipPlane=.01f;camera.farClipPlane=100;
            camera.transform.position=new Vector3(9,7,-12);camera.transform.LookAt(new Vector3(0,2.7f,0));camera.clearFlags=CameraClearFlags.Color;camera.backgroundColor=new Color(.65f,.76f,.83f);
            preview.lights[0].intensity=1.2f;preview.lights[0].transform.rotation=Quaternion.Euler(45,-35,0);preview.lights[1].intensity=.5f;preview.ambientColor=new Color(.5f,.5f,.5f);
            preview.BeginStaticPreview(new Rect(0,0,800,900));preview.Render();var texture=preview.EndStaticPreview();File.WriteAllBytes(LogFolder+"/Bamboo.png",texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
        }
        finally{preview.Cleanup();}
    }
}
