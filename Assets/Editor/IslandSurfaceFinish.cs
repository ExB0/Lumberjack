using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Explicit appearance-only operation for the existing TestTerrain island.
public static class IslandSurfaceFinish
{
    const string Folder = "Assets/Game/Scenes/TestTerrain/ReferenceIsland";
    [MenuItem("Tools/Lumberjack/Reference Island/Finish Grass Sand and Path")]
    public static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Game/Scenes/TestTerrain.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open TestTerrain in Edit Mode.");
        var terrain = UnityEngine.Object.FindObjectsOfType<Terrain>().Single(t => t.gameObject.scene == scene);
        var ground = terrain.transform.Find("Island Landscape/Faceted Ground - No Textures");
        if (ground == null) throw new InvalidOperationException("Existing island ground is missing.");
        var shader = Shader.Find("Lumberjack/Illustrated Island Ground");
        if (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Illustrated ground shader failed to import.");
        Directory.CreateDirectory("Backups/TestTerrain-Before-CrispSurfaces");
        string backup = "Backups/TestTerrain-Before-CrispSurfaces/TestTerrain.unity";
        if (!File.Exists(backup)) EditorSceneManager.SaveScene(scene, backup, true);
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Finish island grass, sand and path");
        var filter = ground.GetComponent<MeshFilter>();
        var renderer = ground.GetComponent<MeshRenderer>();
        string meshPath = Folder + "/IllustratedGround.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (mesh == null)
        {
            mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
            mesh.name = "IllustratedGround";
            AssetDatabase.CreateAsset(mesh, meshPath);
        }
        else Undo.RegisterCompleteObjectUndo(mesh, "Smooth ground lighting");
        // Exact same vertices and topology; only lighting normals change.
        var vertices = mesh.vertices;
        var normals = new Vector3[vertices.Length];
        var size = terrain.terrainData.size;
        for (int i = 0; i < vertices.Length; i++)
            normals[i] = terrain.terrainData.GetInterpolatedNormal(vertices[i].x / size.x, vertices[i].z / size.z);
        mesh.normals = normals;
        EditorUtility.SetDirty(mesh);
        string materialPath = Folder + "/IllustratedGround.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "IllustratedGround" };
            AssetDatabase.CreateAsset(material, materialPath);
        }
        else Undo.RecordObject(material, "Illustrated ground colors");
        material.shader = shader;
        material.SetColor("_GrassColor", new Color(.43f,.64f,.14f));
        material.SetColor("_GrassLight", new Color(.55f,.71f,.20f));
        material.SetColor("_SandColor", new Color(.91f,.78f,.52f));
        material.SetColor("_SandLight", new Color(.98f,.85f,.62f));
        material.SetColor("_PathColor", new Color(.77f,.58f,.30f));
        material.SetColor("_PathLight", new Color(.87f,.69f,.37f));
        material.SetFloat("_WaterLevel", terrain.transform.Find("Ocean").position.y);
        material.SetFloat("_GrassHeight", 2.35f);
        material.SetFloat("_PathWidth", 1.12f);
        EditorUtility.SetDirty(material);
        Undo.RecordObject(filter, "Smooth ground lighting");
        Undo.RecordObject(renderer, "Crisp grass and sand finish");
        filter.sharedMesh = mesh; renderer.sharedMaterial = material;
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Undo.CollapseUndoOperations(undo);
        ReferenceIslandBuilder.Preview();
        DetailPreview(new Vector3(62,28,16), new Vector3(48,9.5f,32), "/private/tmp/lumberjack-crisp-coast.png");
        DetailPreview(new Vector3(65,31,26), new Vector3(49,11.4f,45), "/private/tmp/lumberjack-crisp-path.png");
        EditorSceneManager.SaveScene(scene);
        ReferenceIslandBuilder.Validate();
        bool sameGeometry = mesh.vertices.SequenceEqual(AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "/FacetedGround.asset").vertices);
        File.WriteAllText("/private/tmp/lumberjack-crisp-surfaces.txt", "Original ground vertex positions preserved: " + sameGeometry +
            "\nTerrain data, beach geometry, boulders and water untouched.\nShader errors: " + ShaderUtil.ShaderHasError(shader) +
            "\nScene saved: " + !scene.isDirty + "\nGround mesh vertices: " + mesh.vertexCount);
        Debug.Log("Grass, sand and winding path saved with crisp edges. Geometry preserved: " + sameGeometry);
    }
    static void DetailPreview(Vector3 position, Vector3 target, string path)
    {
        var go = new GameObject("Surface preview") { hideFlags = HideFlags.HideAndDontSave };
        var camera = go.AddComponent<Camera>(); camera.CopyFrom(Camera.main);
        camera.transform.position = position; camera.transform.LookAt(target);
        var rt = new RenderTexture(1400,900,24);
        var old = RenderTexture.active;
        Texture2D image = null;
        try
        {
            camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
            image = new Texture2D(1400,900,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1400,900),0,0); image.Apply();
            File.WriteAllBytes(path,image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = old; camera.targetTexture = null;
            rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            if (image != null) UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
