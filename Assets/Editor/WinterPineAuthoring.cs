using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class WinterPineAuthoring
{
    const string Tree = "Assets/Game/Resources/Visuals/Tree.prefab";
    const string SnowFolder = "Assets/HQP STUDIOS/Low Poly Trees and Vegetation - Pack/Prefabs/Trees/Pine Trees/Snow Pine Trees/";
    const string Output = "Logs/WinterPine/";

    [MenuItem("Tools/Lumberjack/Winter Pine/Inspect Models")]
    public static void Inspect()
    {
        Directory.CreateDirectory(Output);
        var report = new StringBuilder();
        Preview(Tree, "Original", report);
        foreach (int i in new[] {1, 3, 5, 7}) Preview(SnowFolder + "Snow_Pine_Tree_" + i + ".prefab", "Snow" + i, report);
        File.WriteAllText(Output + "inspection.txt", report.ToString());
        Debug.Log("Winter pine model previews ready in Logs/WinterPine.");
    }

    static void Preview(string path, string name, StringBuilder report)
    {
        var preview = new PreviewRenderUtility();
        try
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var model = UnityEngine.Object.Instantiate(source);
            foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
            preview.AddSingleGO(model);
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            report.AppendLine(name + " bounds " + bounds);
            foreach (var r in renderers) report.AppendLine(r.name + ": " + string.Join(", ", r.sharedMaterials.Select(m => m ? m.name + " / " + m.shader.name : "NULL")));
            var camera = preview.camera;
            camera.orthographic = true;
            camera.orthographicSize = bounds.size.y * .64f;
            camera.nearClipPlane = .01f; camera.farClipPlane = 1000;
            camera.transform.position = bounds.center + new Vector3(1, .5f, -1).normalized * bounds.size.magnitude * 2;
            camera.transform.LookAt(bounds.center);
            camera.clearFlags = CameraClearFlags.Color; camera.backgroundColor = new Color(.63f,.74f,.83f);
            preview.lights[0].intensity = 1.2f; preview.lights[0].transform.rotation = Quaternion.Euler(45, -35, 0);
            preview.lights[1].intensity = .5f;
            preview.ambientColor = new Color(.5f,.5f,.5f);
            preview.BeginStaticPreview(new Rect(0,0,700,800));
            preview.Render();
            var texture = preview.EndStaticPreview();
            File.WriteAllBytes(Output + name + ".png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }
        finally { preview.Cleanup(); }
    }
    const string WinterTree = "Assets/Game/Resources/Visuals/WinterPine.prefab";
    const string AssetFolder = "Assets/Game/Resources/Visuals/WinterPineAssets";

    [MenuItem("Tools/Lumberjack/Winter Pine/Create Winter Prefab")]
    public static void Create()
    {
        if (Application.isPlaying) throw new Exception("Exit Play Mode first.");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(WinterTree)) throw new Exception("WinterPine already exists; refusing overwrite.");
        if (!AssetDatabase.IsValidFolder(AssetFolder)) AssetDatabase.CreateFolder("Assets/Game/Resources/Visuals", "WinterPineAssets");
        if (!AssetDatabase.CopyAsset(Tree, WinterTree)) throw new Exception("Could not copy source tree.");
        var root = PrefabUtility.LoadPrefabContents(WinterTree);
        var report = new StringBuilder();
        try
        {
            root.name = "WinterPine";
            var filter = root.GetComponentsInChildren<MeshFilter>().Single();
            var renderer = filter.GetComponent<MeshRenderer>();
            var materials = renderer.sharedMaterials;
            int leaf = Array.FindIndex(materials, m => m.name.IndexOf("Leaf", StringComparison.OrdinalIgnoreCase) >= 0);
            if (leaf < 0) throw new Exception("Foliage material not found.");
            var foliage = new Material(materials[leaf]) { name = "WinterPine Needles" };
            foliage.color = new Color(.27f,.43f,.36f); foliage.SetFloat("_Glossiness", 0);
            AssetDatabase.CreateAsset(foliage, AssetFolder + "/Needles.mat");
            materials[leaf] = foliage; renderer.sharedMaterials = materials;
            var snow = new Material(Shader.Find("Standard")) { name = "WinterPine Snow" };
            snow.color = new Color(.91f,.96f,1f); snow.SetFloat("_Glossiness", .05f);
            AssetDatabase.CreateAsset(snow, AssetFolder + "/Snow.mat");
            var mesh = MakeSnow(filter.sharedMesh, leaf, report);
            AssetDatabase.CreateAsset(mesh, AssetFolder + "/SnowCaps.asset");
            var caps = new GameObject("Snow Caps"); caps.layer = root.layer;
            caps.transform.SetParent(filter.transform, false);
            caps.AddComponent<MeshFilter>().sharedMesh = mesh;
            caps.AddComponent<MeshRenderer>().sharedMaterial = snow;
            PrefabUtility.SaveAsPrefabAsset(root, WinterTree);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        Preview(WinterTree, "WinterPine", report);
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(WinterTree);
        report.AppendLine("Resource preserved: " + (asset.GetComponent<GameResources.Resource>() != null));
        report.AppendLine("TreeVisual preserved: " + (asset.GetComponent<GameResources.TreeVisual>() != null));
        report.AppendLine("Collider preserved: " + (asset.GetComponent<Collider>() != null));
        report.AppendLine("Missing scripts: " + asset.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)));
        File.WriteAllText(Output + "validation.txt", report.ToString());
        Selection.activeObject = asset; EditorGUIUtility.PingObject(asset);
        Debug.Log("Created WinterPine prefab. " + report);
    }

    static Mesh MakeSnow(Mesh source, int submesh, StringBuilder report)
    {
        var v = source.vertices; var indices = source.GetTriangles(submesh);
        var parent = Enumerable.Range(0, v.Length).ToArray();
        Func<int,int> find = null;
        find = i => parent[i] == i ? i : (parent[i] = find(parent[i]));
        var weld = new System.Collections.Generic.Dictionary<Vector3Int,int>();
        foreach (int i in indices)
        {
            var key = new Vector3Int(Mathf.RoundToInt(v[i].x*10000),Mathf.RoundToInt(v[i].y*10000),Mathf.RoundToInt(v[i].z*10000));
            if (weld.TryGetValue(key, out int other)) parent[find(i)] = find(other); else weld[key] = i;
        }
        for(int i=0;i<indices.Length;i+=3) {parent[find(indices[i+1])]=find(indices[i]); parent[find(indices[i+2])]=find(indices[i]);}
        var groups = indices.Distinct().GroupBy(i => find(i)).ToDictionary(g=>g.Key,g=>g.Select(i=>v[i]).ToArray());
        report.AppendLine("Foliage sections: " + groups.Count);
        var vertices = new System.Collections.Generic.List<Vector3>(); var triangles = new System.Collections.Generic.List<int>();
        Action<Vector3,Vector3,Vector3> add = (a,b,c) => {int n=vertices.Count; vertices.Add(a);vertices.Add(b);vertices.Add(c);triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);};
        for(int t=0;t<indices.Length;t+=3)
        {
            var section=groups[find(indices[t])]; float min=section.Min(p=>p.y),max=section.Max(p=>p.y);
            float cutoff=min+(max-min)*.22f;
            var polygon=new System.Collections.Generic.List<Vector3>{v[indices[t]],v[indices[t+1]],v[indices[t+2]]};
            if(Vector3.Cross(polygon[1]-polygon[0],polygon[2]-polygon[0]).normalized.y < .06f) continue;
            var clipped=new System.Collections.Generic.List<Vector3>();
            for(int e=0;e<polygon.Count;e++)
            {
                var a=polygon[e];var b=polygon[(e+1)%polygon.Count];bool ai=a.y>=cutoff,bi=b.y>=cutoff;
                if(ai)clipped.Add(a);
                if(ai!=bi)clipped.Add(Vector3.Lerp(a,b,(cutoff-a.y)/(b.y-a.y)));
            }
            if(clipped.Count<3)continue;
            var top=clipped.Select(p=>new Vector3(p.x*1.035f,p.y+.065f,p.z*1.035f)).ToArray();
            for(int j=1;j<top.Length-1;j++)add(top[0],top[j],top[j+1]);
            for(int j=0;j<top.Length;j++)
            {
                int k=(j+1)%top.Length;
                var a=top[j];var b=top[k];var c=b-Vector3.up*.065f;var d=a-Vector3.up*.065f;
                add(a,d,c);add(a,c,b);
            }
        }
        var mesh=new Mesh{name="WinterPine Snow Caps"};
        if(vertices.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        report.AppendLine("Snow triangles: "+triangles.Count/3);
        return mesh;
    }

    [MenuItem("Tools/Lumberjack/Winter Pine/Create Resource Point")]
    public static void CreatePoint()
    {
        const string path = "Assets/Game/Resources/Points/WinterWoodPoint.prefab";
        if (Application.isPlaying) throw new Exception("Exit Play Mode first.");
        var winter = AssetDatabase.LoadAssetAtPath<GameObject>(WinterTree);
        if (!winter) throw new Exception("Create WinterPine first.");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) throw new Exception("WinterWoodPoint already exists.");
        if (!AssetDatabase.CopyAsset("Assets/Game/Resources/Points/WoodPoint.prefab", path)) throw new Exception("Could not copy WoodPoint.");
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.name = "WinterWoodPoint";
            root.transform.position = Vector3.zero;
            var resource = root.GetComponentInChildren<GameResources.Resource>();
            var pine = resource.GetComponentsInChildren<MeshFilter>().Single();
            var winterPine = winter.GetComponentsInChildren<MeshFilter>().Single(f => f.name != "Snow Caps");
            pine.GetComponent<MeshRenderer>().sharedMaterials = winterPine.GetComponent<MeshRenderer>().sharedMaterials;
            var caps = UnityEngine.Object.Instantiate(winter.transform.Find("PineTree/Snow Caps").gameObject, pine.transform, false);
            caps.name = "Snow Caps";
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        var report = new StringBuilder(File.ReadAllText(Output + "validation.txt"));
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var respawn = asset.GetComponent<GameResources.ResourceRespawnPoint>();
        report.AppendLine("Resource point created: " + (respawn != null));
        report.AppendLine("Initial resource bound: " + (new SerializedObject(respawn).FindProperty("_initialResource").objectReferenceValue != null));
        report.AppendLine("Extraction point preserved: " + (respawn.GetExtractionPoint() != null));
        foreach (var prefab in new[] {winter,asset})
        {
            if (prefab.GetComponentsInChildren<Transform>(true).Any(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)) throw new Exception("Missing script.");
            foreach(var r in prefab.GetComponentsInChildren<MeshRenderer>())
                foreach(var m in r.sharedMaterials)
                    if(!m || !m.shader || ShaderUtil.ShaderHasError(m.shader))throw new Exception("Invalid material or shader.");
            var resource = prefab.GetComponentInChildren<GameResources.Resource>();
            if (!new SerializedObject(resource).FindProperty("_config").objectReferenceValue) throw new Exception("Resource config missing.");
        }
        report.AppendLine("Both prefabs: valid materials, shaders, scripts and resource config.");
        report.AppendLine("Editor compiling: " + EditorApplication.isCompiling);
        report.AppendLine("Play Mode harvesting and respawn: not run.");
        File.WriteAllText(Output+"validation.txt",report.ToString());
        Selection.activeObject = asset; EditorGUIUtility.PingObject(asset);
        Debug.Log("WinterWoodPoint ready. " + report);
    }
}
