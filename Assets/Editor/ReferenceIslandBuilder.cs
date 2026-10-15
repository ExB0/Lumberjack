using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;

// Explicit, scene-scoped authoring commands. No work runs on import or in a player.
public static class ReferenceIslandBuilder
{
    const string ScenePath = "Assets/Game/Scenes/TestTerrain.unity";
    const string Folder = "Assets/Game/Scenes/TestTerrain/ReferenceIsland";
    const string RootName = "Island Landscape";
    const string Env = "Assets/Game/Prefabs/PolygonFantasyKingdom/Prefabs/Environments/";
    const string Profiles = "Assets/AureDevGames/Water Stylized Shader Orto & Perspective Camera/Textures/TerrainProfiles/";
    static Terrain terrain;
    static float water;
    static Material rockMaterial;
    const string MeadowTexturePath = Folder + "/MeadowGrass_HandPainted_v1.png";

    [MenuItem("Tools/Lumberjack/Reference Island/Use Faceted Ground")]
    public static void UseFacetedGround()
    {
        RequireScene();
        var shader = Shader.Find("Lumberjack/Island Ground Colors");
        if (shader == null || !shader.isSupported) throw new InvalidOperationException("Import the ground color shader first.");
        var root = terrain.transform.Find(RootName);
        if (root == null) throw new InvalidOperationException("Missing landscape root.");
        var scene = SceneManager.GetActiveScene();
        Directory.CreateDirectory("Backups/TestTerrain-Before-FacetedGround");
        string backup = "Backups/TestTerrain-Before-FacetedGround/TestTerrain.unity";
        if (!File.Exists(backup)) EditorSceneManager.SaveScene(scene, backup, true);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Color the island ground with polygon faces");
        var data = terrain.terrainData;
        var alpha = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
        const int segments = 120;
        var random = new System.Random(61426);
        var grid = new Vector3[segments + 1, segments + 1];
        for (int z = 0; z <= segments; z++) for (int x = 0; x <= segments; x++)
        {
            float jitterX = x == 0 || x == segments ? 0 : ((float)random.NextDouble() - .5f) * data.size.x / segments * .5f;
            float jitterZ = z == 0 || z == segments ? 0 : ((float)random.NextDouble() - .5f) * data.size.z / segments * .5f;
            float px = x / (float)segments * data.size.x + jitterX;
            float pz = z / (float)segments * data.size.z + jitterZ;
            grid[z, x] = new Vector3(px, data.GetInterpolatedHeight(px / data.size.x, pz / data.size.z), pz);
        }
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var triangles = new List<int>();
        float maximumMeadowError = 0;
        for (int z = 0; z < segments; z++) for (int x = 0; x < segments; x++)
        {
            var a = grid[z, x]; var b = grid[z + 1, x];
            var c = grid[z, x + 1]; var d = grid[z + 1, x + 1];
            if ((x + z) % 2 == 0)
            {
                GroundFace(a, b, c, data, alpha, vertices, colors, triangles, ref maximumMeadowError);
                GroundFace(c, b, d, data, alpha, vertices, colors, triangles, ref maximumMeadowError);
            }
            else
            {
                GroundFace(a, b, d, data, alpha, vertices, colors, triangles, ref maximumMeadowError);
                GroundFace(a, d, c, data, alpha, vertices, colors, triangles, ref maximumMeadowError);
            }
        }
        string meshPath = Folder + "/FacetedGround.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        bool create = mesh == null;
        if (create) mesh = new Mesh();
        else { Undo.RegisterCompleteObjectUndo(mesh, "Refresh ground mesh"); mesh.Clear(); }
        mesh.name = "FacetedGround";
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        if (create) AssetDatabase.CreateAsset(mesh, meshPath); else EditorUtility.SetDirty(mesh);
        string materialPath = Folder + "/FacetedGround.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "FacetedGround" };
            AssetDatabase.CreateAsset(material, materialPath);
        }
        var ground = root.Find("Faceted Ground - No Textures");
        if (ground == null)
        {
            ground = Child("Faceted Ground - No Textures", root).transform;
            Undo.AddComponent<MeshFilter>(ground.gameObject);
            Undo.AddComponent<MeshRenderer>(ground.gameObject);
            Undo.AddComponent<NavMeshModifier>(ground.gameObject).ignoreFromBuild = true;
        }
        Undo.RecordObject(ground, "Place ground on original terrain");
        ground.position = terrain.transform.position; ground.rotation = Quaternion.identity; ground.localScale = Vector3.one;
        Undo.RecordObject(ground.GetComponent<MeshFilter>(), "Ground geometry");
        Undo.RecordObject(ground.GetComponent<MeshRenderer>(), "Ground colors");
        ground.GetComponent<MeshFilter>().sharedMesh = mesh;
        ground.GetComponent<MeshRenderer>().sharedMaterial = material;
        Undo.RecordObject(terrain, "Use faceted ground appearance");
        terrain.drawHeightmap = false;
        EditorUtility.SetDirty(terrain);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Undo.CollapseUndoOperations(group);
        Preview(); GrassCloseup(); EditorSceneManager.SaveScene(scene); Validate();
        File.WriteAllText("/private/tmp/lumberjack-faceted-ground.txt", "Ground triangles: " + triangles.Count / 3 +
            "\nMaximum grass surface difference from terrain collision: " + maximumMeadowError.ToString("F3") + " m" +
            "\nGround material has no texture; colors are stored on the mesh vertices." +
            "\nOriginal terrain collision, heightmap, paint weights and navigation preserved.\nScene saved: " + !scene.isDirty);
        Debug.Log("Faceted ground saved: " + triangles.Count / 3 + " triangles, vertex colors, no ground textures.");
    }

    static void GroundFace(Vector3 a, Vector3 b, Vector3 c, TerrainData data, float[,,] alpha,
        List<Vector3> vertices, List<Color> colors, List<int> triangles, ref float maximumMeadowError)
    {
        var center = (a + b + c) / 3;
        float groundHeight = data.GetInterpolatedHeight(center.x / data.size.x, center.z / data.size.z);
        int ax = Mathf.Clamp(Mathf.RoundToInt(center.x / data.size.x * (data.alphamapWidth - 1)), 0, data.alphamapWidth - 1);
        int az = Mathf.Clamp(Mathf.RoundToInt(center.z / data.size.z * (data.alphamapHeight - 1)), 0, data.alphamapHeight - 1);
        float macro = Mathf.PerlinNoise(center.x * .045f + 11, center.z * .045f + 37);
        // Broad meadow tones and restrained face variation replace the repeated grass image.
        Color grass = Color.Lerp(new Color(.36f, .53f, .17f), new Color(.47f, .62f, .23f), macro);
        float face = Mathf.PerlinNoise(center.x * 1.91f + 5, center.z * 1.91f + 17) - .5f;
        grass *= 1 + face * .11f;
        Color sand = new Color(.91f, .81f, .58f) * (1 + face * .035f);
        Color stone = new Color(.54f, .55f, .49f);
        Color earth = new Color(.48f, .51f, .21f);
        Color color = grass * alpha[az, ax, 0] + sand * alpha[az, ax, 1] + stone * alpha[az, ax, 2] + earth * alpha[az, ax, 3];
        color.a = 1;
        if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
        if (alpha[az, ax, 0] > .65f)
            maximumMeadowError = Mathf.Max(maximumMeadowError, Mathf.Abs(center.y - groundHeight));
        int first = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c);
        colors.Add(color); colors.Add(color); colors.Add(color);
        triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
    }

    [MenuItem("Tools/Lumberjack/Reference Island/Improve Grass Texture")]
    public static void ImproveGrassTexture()
    {
        RequireScene();
        var importer = AssetImporter.GetAtPath(MeadowTexturePath) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Import the painted meadow texture first.");
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.alphaSource = TextureImporterAlphaSource.None;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 8;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        var scene = SceneManager.GetActiveScene();
        var data = terrain.terrainData;
        Directory.CreateDirectory("Backups/TestTerrain-Before-GrassUpgrade");
        string backup = "Backups/TestTerrain-Before-GrassUpgrade/TestTerrain.unity";
        if (!File.Exists(backup)) EditorSceneManager.SaveScene(scene, backup, true);
        string dataBackup = "Backups/TestTerrain-Before-GrassUpgrade/LandscapeTerrain.asset";
        if (!File.Exists(dataBackup)) File.Copy(AssetDatabase.GetAssetPath(data), dataBackup);
        var layers = data.terrainLayers;
        if (layers.Length != 4) throw new InvalidOperationException("Expected four landscape layers.");
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Improve island grass texture");
        Undo.RegisterCompleteObjectUndo(data, "Painted grass layer");
        string layerPath = Folder + "/MeadowGrass.terrainlayer";
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
        if (layer == null)
        {
            layer = UnityEngine.Object.Instantiate(layers[0]);
            layer.name = "Painted Meadow Grass";
            AssetDatabase.CreateAsset(layer, layerPath);
        }
        else Undo.RecordObject(layer, "Painted meadow material");
        layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(MeadowTexturePath);
        layer.tileSize = new Vector2(6, 6);
        layer.diffuseRemapMin = Vector4.zero;
        layer.diffuseRemapMax = Vector4.one;
        layer.specular = Color.black;
        layer.metallic = 0; layer.smoothness = 0;
        layers[0] = layer; data.terrainLayers = layers;
        EditorUtility.SetDirty(layer); EditorUtility.SetDirty(data);
        terrain.Flush();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Undo.CollapseUndoOperations(group);
        Preview(); GrassCloseup();
        File.WriteAllText("/private/tmp/lumberjack-grass-upgrade.txt", "Painted meadow texture: " + layer.diffuseTexture.width + "x" + layer.diffuseTexture.height +
            "; mip levels: " + layer.diffuseTexture.mipmapCount + "; tiling: " + layer.tileSize +
            "; trilinear; anisotropy 8; uncompressed.\nTerrain heightmap, paint weights, objects and navigation were not altered.\nScene saved: " + !scene.isDirty);
        Debug.Log("Painted meadow grass applied and saved. Landscape shape, paint weights and objects preserved.");
    }

    static void GrassCloseup()
    {
        var go = new GameObject("Temporary grass preview") { hideFlags = HideFlags.HideAndDontSave };
        var camera = go.AddComponent<Camera>();
        camera.CopyFrom(Camera.main);
        camera.transform.position = new Vector3(52, 21, 31);
        camera.transform.LookAt(new Vector3(50, 11.4f, 44));
        var rt = new RenderTexture(1200, 800, 24);
        var oldActive = RenderTexture.active;
        Texture2D image = null;
        try
        {
            camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
            image = new Texture2D(1200, 800, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); image.Apply();
            File.WriteAllBytes("/private/tmp/lumberjack-grass-closeup.png", image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = oldActive; camera.targetTexture = null;
            rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            if (image != null) UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    static void RequireScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Open TestTerrain in Edit Mode.");
        terrain = UnityEngine.Object.FindObjectsOfType<Terrain>().Single(t => t.gameObject.scene == SceneManager.GetActiveScene());
        var ocean = terrain.transform.Find("Ocean");
        if (ocean == null) throw new InvalidOperationException("Missing Terrain/Ocean.");
        water = ocean.position.y;
    }

    [MenuItem("Tools/Lumberjack/Reference Island/Build Landscape")]
    public static void Build()
    {
        RequireScene();
        if (AssetDatabase.IsValidFolder(Folder) || terrain.transform.Find(RootName) != null)
            throw new InvalidOperationException("Reference landscape already exists; refusing to overwrite it.");
        // Resolve every source before changing the scene.
        for (int i = 1; i <= 5; i++) Load("SM_Env_Rock_Cliff_0" + i + ".prefab");
        for (int i = 1; i <= 4; i++) Load("SM_Env_Rock_0" + i + ".prefab");
        var scene = SceneManager.GetActiveScene();
        Directory.CreateDirectory("Backups/TestTerrain-Before-ReferenceIsland");
        EditorSceneManager.SaveScene(scene, "Backups/TestTerrain-Before-ReferenceIsland/TestTerrain.unity", true);
        AssetDatabase.CreateFolder("Assets/Game/Scenes/TestTerrain", "ReferenceIsland");
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Author reference island landscape");
        var previous = terrain.transform.Find("Island Level");
        if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);

        var data = UnityEngine.Object.Instantiate(terrain.terrainData);
        data.name = "Reference Island Terrain";
        AssetDatabase.CreateAsset(data, Folder + "/LandscapeTerrain.asset");
        data.heightmapResolution = 513;
        data.alphamapResolution = 512;
        data.size = new Vector3(100, 40, 100);
        data.treeInstances = new TreeInstance[0];
        for (int i = 0; i < data.detailPrototypes.Length; i++)
            data.SetDetailLayer(0, 0, i, new int[data.detailHeight, data.detailWidth]);
        data.terrainLayers = new[] { Layer("Grass", 6), Layer("Sand", 9), Layer("MossyRock", 6), Layer("Sand", 6, "Earth") };
        data.terrainLayers[0].diffuseRemapMax = new Vector4(.85f, .94f, .69f, 1);
        data.terrainLayers[2].diffuseRemapMax = new Vector4(.8f, .83f, .87f, 1);
        data.terrainLayers[3].diffuseRemapMax = new Vector4(.77f, .68f, .48f, 1);
        var heights = new float[513, 513];
        for (int z = 0; z < 513; z++) for (int x = 0; x < 513; x++)
            heights[z, x] = (Height(x / 512f * 100, z / 512f * 100) - terrain.transform.position.y) / data.size.y;
        data.SetHeights(0, 0, heights);
        var holes = new bool[data.holesResolution, data.holesResolution];
        for (int z = 0; z < data.holesResolution; z++) for (int x = 0; x < data.holesResolution; x++) holes[z, x] = true;
        data.SetHoles(0, 0, holes);
        Undo.RecordObject(terrain, "Landscape terrain");
        Undo.RecordObject(terrain.GetComponent<TerrainCollider>(), "Landscape collision");
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        terrain.heightmapPixelError = 1.5f;
        terrain.drawInstanced = true;
        Paint(data);
        var root = Child(RootName, terrain.transform);
        rockMaterial = new Material(Shader.Find("Standard"));
        rockMaterial.name = "Warm Grey Island Rock";
        rockMaterial.color = new Color(.59f, .60f, .60f);
        rockMaterial.SetFloat("_Glossiness", .05f);
        AssetDatabase.CreateAsset(rockMaterial, Folder + "/CliffRock.mat");
        PlaceCliffs(root.transform);
        PlaceBoulders(root.transform);
        PlaceGrass(root.transform);
        var start = Child("Player Start - Open Clearing", root.transform);
        start.transform.position = Ground(new Vector2(52, 35)) + Vector3.up * .05f;
        Child("Resources - Place Your Prefabs Here", root.transform);
        WaterAndLighting();
        Bake(root);
        EditorUtility.SetDirty(data);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Undo.CollapseUndoOperations(undo);
        Selection.activeGameObject = root;
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.LookAt(new Vector3(50, water + 6, 51), Quaternion.Euler(48, -35, 0), 48);
            SceneView.lastActiveSceneView.Repaint();
        }
        EditorApplication.delayCall += () => { EditorSceneManager.SaveScene(scene); Validate(); Preview(); };
        Debug.Log("Reference island landscape saved. Previous level is preserved in Backups/TestTerrain-Before-ReferenceIsland.");
    }

    static TerrainLayer Layer(string source, float tile, string name = null)
    {
        var original = AssetDatabase.LoadAssetAtPath<TerrainLayer>(Profiles + source + ".terrainlayer");
        if (original == null) throw new InvalidOperationException("Missing terrain layer: " + source);
        var layer = UnityEngine.Object.Instantiate(original);
        layer.name = "Landscape " + (name ?? source);
        layer.tileSize = new Vector2(tile, tile);
        layer.normalScale = .12f;
        layer.normalMapTexture = null;
        layer.smoothness = 0;
        AssetDatabase.CreateAsset(layer, Folder + "/" + (name ?? source) + ".terrainlayer");
        return layer;
    }
    static float Smooth(float a, float b, float value) { return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, value)); }
    static float Coast(float angle)
    {
        return 1 + .12f * Mathf.Sin(angle * 3 + .4f) + .055f * Mathf.Cos(angle * 5 - .6f) + .025f * Mathf.Sin(angle * 9 + .2f);
    }
    static Vector2 Ring(float angle, float radius)
    {
        float coast = Coast(angle);
        return new Vector2(50 + Mathf.Cos(angle) * 34 * coast * radius, 51 + Mathf.Sin(angle) * 32 * coast * radius);
    }
    static float Radius(float x, float z)
    {
        float dx = (x - 50) / 34, dz = (z - 51) / 32;
        return Mathf.Sqrt(dx * dx + dz * dz) / Coast(Mathf.Atan2(dz, dx));
    }
    static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
        return Vector2.Distance(p, Vector2.Lerp(a, b, t));
    }
    static float Terrace(float x, float z)
    {
        float r = Mathf.Sqrt(Mathf.Pow((x - 35) / 12.5f, 2) + Mathf.Pow((z - 68) / 12, 2));
        float cliff = Smooth(1.15f, .84f, r) * 8;
        // The south-east shoulder descends gradually to the central clearing.
        Vector2 a = new Vector2(37, 69), b = new Vector2(62, 43), p = new Vector2(x, z);
        float ramp = 1 - Smooth(4, 8, Segment(p, a, b));
        float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
        return Mathf.Lerp(cliff, (1 - t) * 8, ramp);
    }
    static float Height(float x, float z)
    {
        float r = Radius(x, z);
        // A broad low meadow, surrounded by a wider sand shelf. The user asked to remove the hill.
        float h = water - 6 + 6.9f * Smooth(1.40f, 1.02f, r) + 3.35f * Smooth(.985f, .79f, r);
        float rolling = (Mathf.PerlinNoise(x * .075f + 3, z * .075f + 21) - .5f) * .85f;
        h += rolling * Smooth(.98f, .72f, r);
        float angle = Mathf.Atan2((z - 51) / 32, (x - 50) / 34);
        float beachApproach = 1 - Smooth(.18f, .35f, Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, 4.22f * Mathf.Rad2Deg)) * Mathf.Deg2Rad);
        float gentleBeach = water + 4.25f - 5.6f * Mathf.Clamp01((r - .73f) / .56f);
        h = Mathf.Lerp(h, gentleBeach, beachApproach * Smooth(.65f, .76f, r) * (1 - Smooth(1.24f, 1.45f, r)));
        float boundary = Mathf.Min(Mathf.Min(x, 100 - x), Mathf.Min(z, 100 - z));
        h = Mathf.Lerp(water - 6, h, Smooth(1, 7, boundary));
        return h;
    }
    static void Paint(TerrainData data)
    {
        var alpha = new float[512, 512, 4];
        for (int z = 0; z < 512; z++) for (int x = 0; x < 512; x++)
        {
            float wx = x / 511f * 100, wz = z / 511f * 100;
            float h = Height(wx, wz), slope = data.GetSteepness(x / 511f, z / 511f);
            float sand = 1 - Smooth(water + 1.1f, water + 2.8f, h);
            float rock = Smooth(27, 49, slope) * (1 - sand);
            float n = Mathf.PerlinNoise(wx * .12f + 72, wz * .12f + 11);
            float patch = Smooth(.49f, .7f, n) * .48f;
            float trail = 1 - Smooth(1, 3.2f, Segment(new Vector2(wx, wz), new Vector2(57, 25), new Vector2(46, 64)) + (n - .5f) * 4);
            float earth = Mathf.Max(patch, trail * .3f) * (1 - sand) * (1 - rock);
            float grass = Mathf.Max(.005f, 1 - sand - rock - earth);
            float sum = grass + sand + rock + earth;
            alpha[z, x, 0] = grass / sum; alpha[z, x, 1] = sand / sum;
            alpha[z, x, 2] = rock / sum; alpha[z, x, 3] = earth / sum;
        }
        data.SetAlphamaps(0, 0, alpha);
    }
    static GameObject Child(string name, Transform parent)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        return go;
    }
    static GameObject Load(string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Env + name);
        if (prefab == null) throw new InvalidOperationException("Missing environment prefab: " + name);
        return prefab;
    }
    static Vector3 Ground(Vector2 p)
    {
        return new Vector3(p.x, terrain.SampleHeight(new Vector3(p.x, 0, p.y)) + terrain.transform.position.y, p.y);
    }
    static Bounds BoundsOf(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) throw new InvalidOperationException("No renderer on " + go.name);
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }
    static GameObject Rock(string asset, Transform parent, Vector2 p, Vector3 dimensions, float yaw, float baseY, float tilt = 0)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Load(asset), parent);
        Undo.RegisterCreatedObjectUndo(go, "Place landscape rock");
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        var size = BoundsOf(go).size;
        go.transform.localScale = new Vector3(dimensions.x / size.x, dimensions.y / size.y, dimensions.z / size.z);
        go.transform.rotation = Quaternion.Euler(tilt, yaw, tilt * -.4f);
        var bounds = BoundsOf(go);
        go.transform.position += new Vector3(p.x - bounds.center.x, baseY - bounds.min.y, p.y - bounds.center.z);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            r.sharedMaterials = Enumerable.Repeat(rockMaterial, r.sharedMaterials.Length).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        foreach (var mesh in go.GetComponentsInChildren<MeshFilter>())
            if (mesh.sharedMesh != null && mesh.GetComponent<Collider>() == null)
                Undo.AddComponent<MeshCollider>(mesh.gameObject).sharedMesh = mesh.sharedMesh;
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        return go;
    }
    static void PlaceCliffs(Transform root)
    {
        var shore = Child("Coastal Cliffs", root).transform;
        for (int i = 0; i < 34; i++)
        {
            float a = i / 34f * Mathf.PI * 2;
            // Leave two broad beach approaches, rather than enclosing the island in a wall.
            if (i >= 21 && i <= 24 || i >= 0 && i <= 2) continue;
            var p = Ring(a, .85f);
            float top = Height(Ring(a, .74f).x, Ring(a, .74f).y) + .1f;
            float baseY = water + .5f;
            float height = top - baseY;
            Rock("SM_Env_Rock_Cliff_0" + (i % 5 + 1) + ".prefab", shore, p,
                new Vector3(6.3f + i % 3 * .9f, height, 4.4f + i % 2 * .8f), 90 - a * Mathf.Rad2Deg, baseY, i % 3 - 1);
        }
        var terrace = Child("High Terrace - Rock Faces", root).transform;
        // Faceted rock faces at the edge of the elevated north-west terrace.
        for (int i = 0; i < 15; i++)
        {
            float a = .25f + i / 15f * Mathf.PI * 2;
            if (a > 4.85f && a < 6.1f) continue; // South-east ramp remains open.
            var p = new Vector2(35 + Mathf.Cos(a) * 11.2f, 68 + Mathf.Sin(a) * 10.7f);
            if (Radius(p.x, p.y) > .83f) continue;
            float baseY = water + 3.65f;
            Rock("SM_Env_Rock_Cliff_0" + (i % 5 + 1) + ".prefab", terrace, p,
                new Vector3(5.6f + i % 3 * .7f, 6.4f + i % 3 * .65f, 4.3f), 90 - a * Mathf.Rad2Deg, baseY);
        }
    }
    static void PlaceBoulders(Transform root)
    {
        var beach = Child("Large Shore Boulders - Decorative", root).transform;
        int index = 0;
        float[] angles = { .6f, 1.3f, 1.8f, 2.7f, 3.25f, 3.9f, 4.55f, 5.2f, 5.6f, 6.0f };
        foreach (float a in angles)
        {
            var p = Ring(a, .985f);
            float size = 3.7f + index % 3 * 1.1f;
            Rock("SM_Env_Rock_0" + (index % 4 + 1) + ".prefab", beach, p,
                new Vector3(size * 1.2f, size, size), index * 71, Ground(p).y - .65f, 5);
            for (int j = 0; j < 2; j++)
            {
                var q = p + new Vector2(Mathf.Cos(a + j * 1.7f), Mathf.Sin(a + j * 1.7f)) * (3.6f + j);
                float s = 1.5f + j * .6f;
                Rock("SM_Env_Rock_0" + ((index + j + 2) % 4 + 1) + ".prefab", beach, q,
                    new Vector3(s * 1.4f, s, s), index * 43 + j * 96, Ground(q).y - .35f, -4);
            }
            index++;
        }
        var sea = Child("Offshore Boulders - Decorative", root).transform;
        for (int i = 0; i < 9; i++)
        {
            float a = .4f + i * .71f;
            var p = Ring(a, 1.23f + i % 2 * .04f);
            float s = 3.3f + i % 3 * 1.3f;
            // Seat the base into the seabed; only the upper mass emerges above the water.
            float baseY = Ground(p).y - .4f;
            float tall = Mathf.Max(s, water - baseY + 2.3f + i % 3);
            Rock("SM_Env_Rock_0" + (i % 4 + 1) + ".prefab", sea, p,
                new Vector3(s * 1.1f, tall, s), i * 83, baseY, 7);
        }
        var inland = Child("Terrace Outcrops - Decorative", root).transform;
        Vector2[] positions = { new Vector2(29, 70), new Vector2(34, 76), new Vector2(41, 70), new Vector2(24, 56), new Vector2(73, 43) };
        for (int i = 0; i < positions.Length; i++)
            Rock("SM_Env_Rock_0" + (i % 4 + 1) + ".prefab", inland, positions[i],
                new Vector3(3.3f + i % 2, 2.3f + i % 3 * .7f, 3.2f), i * 113, Ground(positions[i]).y - .9f);
    }
    static void PlaceGrass(Transform root)
    {
        var details = Child("Sparse Grass Details", root).transform;
        Undo.AddComponent<NavMeshModifier>(details.gameObject).ignoreFromBuild = true;
        var random = new System.Random(261013);
        for (int i = 0, attempts = 0; i < 65 && attempts < 1000; attempts++)
        {
            var p = new Vector2(18 + (float)random.NextDouble() * 65, 19 + (float)random.NextDouble() * 65);
            if (Radius(p.x, p.y) > .72f || Vector2.Distance(p, new Vector2(52, 44)) < 11) continue;
            if (terrain.terrainData.GetSteepness(p.x / 100, p.y / 100) > 25) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Load("SM_Env_Grass_Tuft_01.prefab"), details);
            Undo.RegisterCreatedObjectUndo(go, "Place grass tuft");
            go.transform.position = Ground(p) - Vector3.up * .025f;
            go.transform.rotation = Quaternion.Euler(0, (float)random.NextDouble() * 360, 0);
            go.transform.localScale = Vector3.one * (.55f + (float)random.NextDouble() * .6f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            i++;
        }
    }
    static void WaterAndLighting()
    {
        var ocean = terrain.transform.Find("Ocean");
        var renderer = ocean.GetComponent<Renderer>();
        var mat = new Material(renderer.sharedMaterial) { name = "Reference Island Ocean" };
        mat.SetColor("_CellColor", new Color(.028f, .25f, .43f, 1));
        mat.SetColor("_LineColor", new Color(.055f, .31f, .46f, 1));
        mat.SetFloat("_SpecularStrength", .09f);
        mat.SetVector("_WaterTexTiling", new Vector4(.07f, .07f, 0, 0));
        mat.SetVector("_InvFadeParemeter", new Vector4(.3f, .35f, 1, 1));
        AssetDatabase.CreateAsset(mat, Folder + "/Ocean.mat");
        Undo.RecordObject(renderer, "Reference ocean");
        renderer.sharedMaterial = mat;
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        var camera = Camera.main;
        Undo.RecordObject(camera, "Frame island landscape");
        Undo.RecordObject(camera.transform, "Frame island landscape");
        camera.orthographic = false;
        camera.fieldOfView = 43;
        camera.transform.position = new Vector3(104, 79, -30);
        camera.transform.LookAt(new Vector3(50, water + 5, 52));
        camera.depthTextureMode |= DepthTextureMode.Depth;
        camera.nearClipPlane = .3f; camera.farClipPlane = 500;
        foreach (var light in UnityEngine.Object.FindObjectsOfType<Light>())
        {
            if (light.type != LightType.Directional || light.gameObject.scene != SceneManager.GetActiveScene()) continue;
            Undo.RecordObject(light, "Landscape light");
            Undo.RecordObject(light.transform, "Landscape light direction");
            light.transform.rotation = Quaternion.Euler(51, -35, 0);
            light.color = new Color(1, .96f, .88f);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
        }
    }
    static int ConfigureIslandPlayer()
    {
        const string agentName = "Island Player";
        int id = -1;
        for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
        {
            int candidate = NavMesh.GetSettingsByIndex(i).agentTypeID;
            if (NavMesh.GetSettingsNameFromID(candidate) == agentName) id = candidate;
        }
        if (id == -1) id = NavMesh.CreateSettings().agentTypeID;
        var settings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("NavMeshProjectSettings"));
        var agents = settings.FindProperty("m_Settings");
        for (int i = 0; i < agents.arraySize; i++)
        {
            var agent = agents.GetArrayElementAtIndex(i);
            if (agent.FindPropertyRelative("agentTypeID").intValue != id) continue;
            settings.FindProperty("m_SettingNames").GetArrayElementAtIndex(i).stringValue = agentName;
            agent.FindPropertyRelative("agentRadius").floatValue = .5f;
            agent.FindPropertyRelative("agentHeight").floatValue = 2f;
            agent.FindPropertyRelative("agentSlope").floatValue = 45f;
            agent.FindPropertyRelative("agentClimb").floatValue = .75f;
        }
        settings.ApplyModifiedProperties();
        return id;
    }

    static void Bake(GameObject root)
    {
        var ocean = terrain.transform.Find("Ocean");
        var modifier = ocean.GetComponent<NavMeshModifier>() ?? Undo.AddComponent<NavMeshModifier>(ocean.gameObject);
        Undo.RecordObject(modifier, "Exclude ocean from navigation");
        modifier.ignoreFromBuild = true;
        var sea = root.transform.Find("Sea - Not Walkable");
        var volume = sea != null ? sea.GetComponent<NavMeshModifierVolume>() : Undo.AddComponent<NavMeshModifierVolume>(Child("Sea - Not Walkable", root.transform));
        volume.center = new Vector3(50, water * .5f, 50);
        volume.size = new Vector3(100, water + 1, 100);
        volume.area = 1;
        var surface = terrain.GetComponent<NavMeshSurface>() ?? Undo.AddComponent<NavMeshSurface>(terrain.gameObject);
        Undo.RecordObject(surface, "Landscape navigation");
        surface.agentTypeID = ConfigureIslandPlayer();
        var ground = root.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f =>
            f.sharedMesh != null && (f.sharedMesh.name == "FacetedGround" || f.sharedMesh.name == "IllustratedGround"));
        if (ground != null)
        {
            Undo.RecordObject(ground.gameObject, "Use visible ground for navigation and collisions");
            ground.gameObject.layer = LayerMask.NameToLayer("Ground");
            var collider = ground.GetComponent<MeshCollider>();
            if (collider == null) collider = Undo.AddComponent<MeshCollider>(ground.gameObject);
            Undo.RecordObject(collider, "Match visible island ground");
            collider.sharedMesh = ground.sharedMesh;
            var groundModifier = ground.GetComponent<NavMeshModifier>();
            if (groundModifier != null) { Undo.RecordObject(groundModifier, "Bake visible ground"); groundModifier.ignoreFromBuild = false; }
            Undo.RecordObject(terrain.GetComponent<TerrainCollider>(), "Use visible ground collider");
            terrain.GetComponent<TerrainCollider>().enabled = false;
        }
        else
        {
            Undo.RecordObject(terrain.GetComponent<TerrainCollider>(), "Use terrain before visual ground exists");
            terrain.GetComponent<TerrainCollider>().enabled = true;
        }
        var player = GameObject.Find("Player");
        if (player != null && player.TryGetComponent<NavMeshAgent>(out var playerAgent))
        {
            Undo.RecordObject(playerAgent, "Use island navigation profile");
            playerAgent.agentTypeID = surface.agentTypeID;
            PrefabUtility.RecordPrefabInstancePropertyModifications(playerAgent);
            if (ground != null)
            {
                var visual = player.GetComponent<Controller.GroundedPlayerVisual>();
                if (visual == null) visual = Undo.AddComponent<Controller.GroundedPlayerVisual>(player);
                var visualSettings = new SerializedObject(visual);
                visualSettings.FindProperty("_visualRoot").objectReferenceValue = player.GetComponentInChildren<Animator>().transform;
                visualSettings.FindProperty("_groundMarker").objectReferenceValue = player.transform.Find("Circle");
                visualSettings.FindProperty("_groundLayers").intValue = LayerMask.GetMask("Ground");
                visualSettings.ApplyModifiedProperties();
            }
        }
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideVoxelSize = true; surface.voxelSize = .05f;
        surface.buildHeightMesh = true;
        surface.BuildNavMesh();
        surface.navMeshData.name = "LandscapeNavMesh";
        string navPath = Folder + "/LandscapeNavMesh.asset";
        var stored = AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
        if (stored == null) AssetDatabase.CreateAsset(surface.navMeshData, navPath);
        else if (stored != surface.navMeshData)
        {
            var built = surface.navMeshData;
            EditorUtility.CopySerialized(built, stored);
            surface.RemoveData(); surface.navMeshData = stored; surface.AddData();
            UnityEngine.Object.DestroyImmediate(built);
            EditorUtility.SetDirty(stored);
        }
        EditorUtility.SetDirty(surface);
    }

    [MenuItem("Tools/Lumberjack/Reference Island/Save and Bake Navigation")]
    public static void SaveAndBake()
    {
        RequireScene();
        var root = terrain.transform.Find(RootName);
        if (root == null) throw new InvalidOperationException("No reference island.");
        terrain.Flush(); Physics.SyncTransforms(); Bake(root.gameObject);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Validate(); Preview();
    }

    [MenuItem("Tools/Lumberjack/Reference Island/Polish Landscape")]
    public static void Polish()
    {
        RequireScene();
        var root = terrain.transform.Find(RootName);
        if (root == null) throw new InvalidOperationException("Build the reference island first.");
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Polish reference island cliffs and approaches");
        var data = terrain.terrainData;
        Undo.RegisterCompleteObjectUndo(data, "Sculpt landscape approaches");
        var heights = new float[513, 513];
        for (int z = 0; z < 513; z++) for (int x = 0; x < 513; x++)
            heights[z, x] = (Height(x / 512f * 100, z / 512f * 100) - terrain.transform.position.y) / data.size.y;
        data.SetHeights(0, 0, heights);
        var layers = data.terrainLayers;
        Color[] lows = { new Color(.40f,.53f,.13f), new Color(.83f,.73f,.48f), new Color(.46f,.48f,.48f), new Color(.59f,.43f,.23f) };
        Color[] highs = { new Color(.59f,.69f,.22f), new Color(.96f,.86f,.61f), new Color(.60f,.61f,.60f), new Color(.76f,.61f,.35f) };
        for (int i = 0; i < layers.Length; i++)
        {
            Undo.RecordObject(layers[i], "Landscape palette");
            var meadow = i == 0 ? AssetDatabase.LoadAssetAtPath<Texture2D>(MeadowTexturePath) : null;
            layers[i].diffuseTexture = meadow != null ? meadow : GroundTexture(i, lows[i], highs[i]);
            layers[i].diffuseRemapMin = Vector4.zero; layers[i].diffuseRemapMax = Vector4.one;
            float tile = i == 0 ? (meadow != null ? 6 : 11) : 8;
            layers[i].tileSize = new Vector2(tile, tile);
            EditorUtility.SetDirty(layers[i]);
        }
        Paint(data);
        foreach (string name in new[] { "Coastal Cliffs", "High Terrace - Rock Faces", "Faceted Coastal Cliffs", "Faceted Terrace Cliffs" })
        {
            var previous = root.Find(name);
            if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
        }
        rockMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/CliffRock.mat");
        Undo.RecordObject(rockMaterial, "Warm rock palette");
        rockMaterial.color = new Color(.53f, .53f, .50f);
        EditorUtility.SetDirty(rockMaterial);
        FacetedCliffs(root, false);
        var renderer = terrain.transform.Find("Ocean").GetComponent<Renderer>();
        var shader = Shader.Find("Lumberjack/Reference Island Water");
        if (shader == null) throw new InvalidOperationException("Reference water shader has not imported.");
        Undo.RecordObject(renderer.sharedMaterial, "Depth coloured island ocean");
        renderer.sharedMaterial.shader = shader;
        renderer.sharedMaterial.SetColor("_DeepColor", new Color(.025f, .24f, .43f));
        renderer.sharedMaterial.SetColor("_ShallowColor", new Color(.10f, .64f, .66f));
        renderer.sharedMaterial.SetTexture("_IslandHeightMap", HeightTexture());
        renderer.sharedMaterial.SetFloat("_HeightScale", data.size.y);
        renderer.sharedMaterial.SetFloat("_TerrainY", terrain.transform.position.y);
        renderer.sharedMaterial.SetVector("_IslandBounds", new Vector4(terrain.transform.position.x, terrain.transform.position.z, data.size.x, data.size.z));
        EditorUtility.SetDirty(renderer.sharedMaterial);
        var light = UnityEngine.Object.FindObjectsOfType<Light>().First(l => l.type == LightType.Directional && l.gameObject.scene == SceneManager.GetActiveScene());
        Undo.RecordObject(light.transform, "Side lighting for rock faces");
        light.transform.rotation = Quaternion.Euler(46, -65, 0);
        light.shadowStrength = .85f;
        var camera = Camera.main;
        Undo.RecordObject(camera.transform, "Frame landscape");
        camera.transform.position = new Vector3(99, 73, -25);
        camera.transform.LookAt(new Vector3(50, water + 2, 51));
        foreach (string name in new[] { "Large Shore Boulders - Decorative", "Offshore Boulders - Decorative", "Meadow Outcrops - Decorative" })
        {
            var boulders = root.Find(name);
            if (boulders == null && name.Contains("Outcrops")) boulders = root.Find("Terrace Outcrops - Decorative");
            if (boulders == null) throw new InvalidOperationException("Missing landscape group: " + name);
            foreach (Transform b in boulders)
            {
                var bounds = BoundsOf(b.gameObject);
                float burial = name.Contains("Offshore") ? .4f : name.Contains("Outcrops") ? .9f : .65f;
                float y = Ground(new Vector2(bounds.center.x, bounds.center.z)).y - burial;
                Undo.RecordObject(b, "Ground boulder on widened shore");
                b.position += Vector3.up * (y - bounds.min.y);
                PrefabUtility.RecordPrefabInstancePropertyModifications(b);
            }
            if (name.Contains("Outcrops")) { Undo.RecordObject(boulders.gameObject, "Rename low meadow outcrops"); boulders.name = "Meadow Outcrops - Decorative"; }
        }
        foreach (Transform tuft in root.Find("Sparse Grass Details"))
        {
            Undo.RecordObject(tuft, "Ground grass details");
            tuft.position = Ground(new Vector2(tuft.position.x, tuft.position.z)) - Vector3.up * .025f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(tuft);
        }
        terrain.Flush(); Physics.SyncTransforms();
        var start = root.Find("Player Start - Open Clearing");
        Undo.RecordObject(start, "Ground start in the open clearing");
        start.position = Ground(new Vector2(52, 35)) + Vector3.up * .05f;
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = root.gameObject;
        EditorApplication.delayCall += () =>
        {
            Bake(root.gameObject); AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); Validate(); Preview();
        };
    }
    static Texture2D HeightTexture()
    {
        string path = Folder + "/IslandHeightMap.asset";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        bool create = texture == null;
        if (create) texture = new Texture2D(256, 256, TextureFormat.RGBA32, false, true);
        var pixels = new Color[256 * 256];
        for (int z = 0; z < 256; z++) for (int x = 0; x < 256; x++)
        {
            float h = terrain.terrainData.GetInterpolatedHeight(x / 255f, z / 255f) / terrain.terrainData.size.y;
            pixels[z * 256 + x] = new Color(h, h, h, 1);
        }
        texture.name = "IslandHeightMap";
        texture.SetPixels(pixels); texture.Apply(false, false);
        texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
        if (create) AssetDatabase.CreateAsset(texture, path); else EditorUtility.SetDirty(texture);
        return texture;
    }
    static Texture2D GroundTexture(int index, Color low, Color high)
    {
        string path = Folder + "/GroundPalette" + index + ".asset";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        bool create = texture == null;
        if (create) texture = new Texture2D(128, 128, TextureFormat.RGB24, true);
        else Undo.RegisterCompleteObjectUndo(texture, "Ground colour variation");
        var pixels = new Color[128 * 128];
        var random = new System.Random(310 + index);
        for (int z = 0; z < 128; z++) for (int x = 0; x < 128; x++)
        {
            float a = x / 128f * Mathf.PI * 2, b = z / 128f * Mathf.PI * 2;
            float n = .5f + .17f * Mathf.Sin(a + .8f * Mathf.Cos(b)) + .14f * Mathf.Sin(b * 2 + a) + .08f * Mathf.Cos(a * 3 - b * 2);
            n += ((float)random.NextDouble() - .5f) * .12f;
            pixels[z * 128 + x] = Color.Lerp(low, high, n);
        }
        texture.name = "GroundPalette" + index;
        texture.SetPixels(pixels); texture.Apply(true, false);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;
        if (create) AssetDatabase.CreateAsset(texture, path); else EditorUtility.SetDirty(texture);
        return texture;
    }
    static void FacetedCliffs(Transform root, bool terrace)
    {
        var go = Child(terrace ? "Faceted Terrace Cliffs" : "Faceted Coastal Cliffs", root);
        var vertices = new List<Vector3>();
        var submeshes = new[] { new List<int>(), new List<int>(), new List<int>() };
        int count = terrace ? 40 : 76;
        for (int i = 0; i < count; i++)
        {
            float a = i / (float)count * Mathf.PI * 2, b = (i + 1) / (float)count * Mathf.PI * 2;
            if (terrace && a > 5.15f && a < 6.05f || !terrace && (a > 3.82f && a < 4.64f || a < .42f)) continue;
            var p0 = CliffPoint(a, 0, terrace); var p1 = CliffPoint(b, 0, terrace);
            var p2 = CliffPoint(a, 1, terrace); var p3 = CliffPoint(b, 1, terrace);
            var p4 = CliffPoint(a, 2, terrace); var p5 = CliffPoint(b, 2, terrace);
            if (terrace && (Radius(p0.x, p0.z) > .95f || Radius(p1.x, p1.z) > .95f)) continue;
            AddTriangle(vertices, submeshes[i % 3], p0, p2, p1);
            AddTriangle(vertices, submeshes[(i + 1) % 3], p1, p2, p3);
            AddTriangle(vertices, submeshes[(i + 1) % 3], p2, p4, p3);
            AddTriangle(vertices, submeshes[(i + 2) % 3], p3, p4, p5);
        }
        string path = Folder + (terrace ? "/TerraceCliffs.asset" : "/CoastalCliffs.asset");
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool createMesh = mesh == null;
        if (createMesh) mesh = new Mesh(); else { Undo.RegisterCompleteObjectUndo(mesh, "Rock faces"); mesh.Clear(); }
        mesh.name = terrace ? "TerraceCliffs" : "CoastalCliffs";
        mesh.SetVertices(vertices); mesh.subMeshCount = 3;
        for (int i = 0; i < 3; i++) mesh.SetTriangles(submeshes[i], i);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        if (createMesh) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
        Undo.AddComponent<MeshFilter>(go).sharedMesh = mesh;
        var renderer = Undo.AddComponent<MeshRenderer>(go);
        var materials = new Material[3];
        for (int i = 0; i < 3; i++)
        {
            string materialPath = Folder + "/RockFace" + i + ".mat";
            materials[i] = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (materials[i] == null) { materials[i] = new Material(rockMaterial); AssetDatabase.CreateAsset(materials[i], materialPath); }
            materials[i].color = new Color(.52f + i * .026f, .52f + i * .024f, .48f + i * .027f);
            EditorUtility.SetDirty(materials[i]);
        }
        renderer.sharedMaterials = materials;
        Undo.AddComponent<MeshCollider>(go).sharedMesh = mesh;
    }
    static Vector3 CliffPoint(float a, int ring, bool terrace)
    {
        Vector2 p;
        if (terrace)
        {
            float r = ring == 0 ? .83f : ring == 1 ? .98f : 1.16f;
            p = new Vector2(35 + Mathf.Cos(a) * 12.5f * r, 68 + Mathf.Sin(a) * 12 * r);
        }
        else p = Ring(a, ring == 0 ? .82f : ring == 1 ? .90f : 1.0f);
        var ground = Ground(p);
        ground.y += ring == 1 ? 1.1f : .22f;
        return ground - terrain.transform.position;
    }
    static void AddTriangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
    {
        int start = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c);
        triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
    }

    [MenuItem("Tools/Lumberjack/Reference Island/Validate Landscape")]
    public static void Validate()
    {
        RequireScene();
        var root = terrain.transform.Find(RootName);
        if (root == null) throw new InvalidOperationException("No reference island.");
        var s = new StringBuilder();
        int missing = 0;
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        int resources = UnityEngine.Object.FindObjectsOfType<GameResources.ResourceRespawnPoint>().Count(p => p.gameObject.scene == SceneManager.GetActiveScene());
        int land = LandComponents();
        NavMeshHit startHit;
        var filter = IslandNavigationFilter();
        bool start = NavMesh.SamplePosition(Ground(new Vector2(52, 35)), out startHit, 1, filter);
        bool terrace = Reachable(startHit.position, Ground(new Vector2(35, 67)), 2);
        bool beach = Reachable(startHit.position, Ground(Ring(4.2f, .95f)), 2);
        bool seaWalkable = NavMesh.SamplePosition(new Vector3(5, water - 2, 5), out var seaHit, 1, filter);
        s.AppendLine("Scene: " + SceneManager.GetActiveScene().path);
        s.AppendLine("Compilation errors: " + EditorUtility.scriptCompilationFailed);
        s.AppendLine("Dry land components: " + land);
        s.AppendLine("Harvestable resource points: " + resources);
        s.AppendLine("Missing scripts: " + missing);
        s.AppendLine("Start on navigation: " + start);
        s.AppendLine("Start navigation position: " + startHit.position);
        s.AppendLine("North meadow reachable: " + terrace);
        s.AppendLine("Beach reachable: " + beach);
        s.AppendLine("Sea walkable: " + seaWalkable);
        s.AppendLine("Rock colliders: " + root.GetComponentsInChildren<MeshCollider>().Length);
        s.AppendLine("Navigation vertices: " + NavMesh.CalculateTriangulation().vertices.Length);
        s.AppendLine("Project agent maximum slope: " + terrain.GetComponent<NavMeshSurface>().GetBuildSettings().agentSlope);
        foreach (var p in new[] { new Vector2(35,67), new Vector2(38,68), new Vector2(39,67), new Vector2(40,66), new Vector2(41,65), new Vector2(42,64), new Vector2(46,60), new Vector2(50,56), new Vector2(54,52), Ring(4.2f,.95f), Ring(4.2f,.85f) })
        {
            var ground = Ground(p);
            bool found = NavMesh.SamplePosition(ground, out var hit, 2, filter);
            var path = new NavMeshPath();
            bool routed = found && NavMesh.CalculatePath(startHit.position, hit.position, filter, path);
            s.AppendLine("Approach " + p + " ground=" + ground.y + " slope=" + dataSlope(p) + " mesh=" + found + " hit=" + hit.position + " route=" + routed + "/" + path.status);
        }
        s.AppendLine("Terrain data: " + AssetDatabase.GetAssetPath(terrain.terrainData));
        s.AppendLine("Scene saved: " + !SceneManager.GetActiveScene().isDirty);
        foreach (Transform group in root) s.AppendLine(group.name + ": " + group.childCount);
        s.AppendLine("PASS: " + (!EditorUtility.scriptCompilationFailed && land == 1 && resources == 0 && missing == 0 && start && terrace && beach && !seaWalkable));
        File.WriteAllText("/private/tmp/lumberjack-reference-island-report.txt", s.ToString());
        Debug.Log(s.ToString());
    }
    static bool Reachable(Vector3 start, Vector3 target, float tolerance)
    {
        var path = new NavMeshPath();
        var filter = IslandNavigationFilter();
        return NavMesh.SamplePosition(target, out var hit, tolerance, filter) && NavMesh.CalculatePath(start, hit.position, filter, path) && path.status == NavMeshPathStatus.PathComplete;
    }
    static NavMeshQueryFilter IslandNavigationFilter() => new NavMeshQueryFilter
    {
        agentTypeID = terrain.GetComponent<NavMeshSurface>().agentTypeID,
        areaMask = 1
    };
    static float dataSlope(Vector2 p) { return terrain.terrainData.GetSteepness(p.x / 100, p.y / 100); }
    static int LandComponents()
    {
        const int n = 129;
        var land = new bool[n, n];
        for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            land[z, x] = terrain.terrainData.GetInterpolatedHeight(x / 128f, z / 128f) + terrain.transform.position.y > water + .15f;
        int count = 0;
        var queue = new Queue<Vector2Int>();
        Vector2Int[] steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
        {
            if (!land[z, x]) continue;
            count++; land[z, x] = false; queue.Enqueue(new Vector2Int(x, z));
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var d in steps)
                {
                    var q = p + d;
                    if (q.x < 0 || q.y < 0 || q.x >= n || q.y >= n || !land[q.y, q.x]) continue;
                    land[q.y, q.x] = false; queue.Enqueue(q);
                }
            }
        }
        return count;
    }

    [MenuItem("Tools/Lumberjack/Reference Island/Render Preview")]
    public static void Preview()
    {
        RequireScene();
        var camera = Camera.main;
        var rt = new RenderTexture(1600, 1000, 24);
        var oldTarget = camera.targetTexture;
        var oldActive = RenderTexture.active;
        Texture2D image = null;
        try
        {
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            image = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0);
            image.Apply();
            File.WriteAllBytes("/private/tmp/lumberjack-reference-island-preview.png", image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
            rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            if (image != null) UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
