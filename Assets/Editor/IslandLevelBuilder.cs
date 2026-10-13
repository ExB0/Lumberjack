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
using GameResources;
using Loot;

// Scene-specific authoring tool. Nothing runs automatically on import or in a player.
public static class IslandLevelBuilder
{
    const string ScenePath = "Assets/Game/Scenes/TestTerrain.unity";
    const string Folder = "Assets/Game/Scenes/TestTerrain/Island";
    const string RootName = "Island Level";
    const string Profiles = "Assets/AureDevGames/Water Stylized Shader Orto & Perspective Camera/Textures/TerrainProfiles/";
    const string Environment = "Assets/Game/Prefabs/PolygonFantasyKingdom/Prefabs/Environments/";
    const string Report = "/private/tmp/lumberjack-island-report.txt";
    static Terrain terrain;
    static float water;
    static readonly List<Vector2> occupied = new List<Vector2>();

    static void RequireScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Open TestTerrain in Edit Mode before using this tool.");
        terrain = UnityEngine.Object.FindObjectsOfType<Terrain>().Single(t => t.gameObject.scene == SceneManager.GetActiveScene());
        Transform ocean = terrain.transform.Find("Ocean");
        if (ocean == null) throw new InvalidOperationException("Terrain/Ocean was not found.");
        water = ocean.position.y;
    }

    [MenuItem("Tools/Lumberjack/Island/Inspect Scene")]
    public static void Inspect()
    {
        RequireScene();
        var s = new StringBuilder();
        s.AppendLine("Scene: " + SceneManager.GetActiveScene().path);
        s.AppendLine("Dirty: " + SceneManager.GetActiveScene().isDirty);
        s.AppendLine("Terrain: " + terrain.terrainData.size + " position " + terrain.transform.position);
        s.AppendLine("Terrain data: " + AssetDatabase.GetAssetPath(terrain.terrainData));
        s.AppendLine("Water Y: " + water);
        foreach (var l in terrain.terrainData.terrainLayers)
            s.AppendLine("Layer: " + AssetDatabase.GetAssetPath(l));
        s.AppendLine("Log path: " + Application.consoleLogPath);
        s.AppendLine("Compile errors: " + EditorUtility.scriptCompilationFailed);
        foreach (var r in SceneManager.GetActiveScene().GetRootGameObjects()) s.AppendLine("Root: " + r.name);
        File.WriteAllText("/private/tmp/lumberjack-island-inspect.txt", s.ToString());
        Debug.Log(s.ToString());
    }

    [MenuItem("Tools/Lumberjack/Island/Build Single Island")]
    public static void Build()
    {
        RequireScene();
        if (terrain.transform.Find(RootName) != null)
            throw new InvalidOperationException("Island already exists. Restore the scene backup before rebuilding.");
        if (AssetDatabase.IsValidFolder(Folder))
            throw new InvalidOperationException("Island assets already exist; refusing to overwrite them.");
        var scene = SceneManager.GetActiveScene();
        Directory.CreateDirectory("Backups/TestTerrain-Before-Island");
        if (!File.Exists("Backups/TestTerrain-Before-Island/TestTerrain.unity"))
            EditorSceneManager.SaveScene(scene, "Backups/TestTerrain-Before-Island/TestTerrain.unity", true);
        AssetDatabase.CreateFolder("Assets/Game/Scenes/TestTerrain", "Island");
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build single island level");
        Undo.RecordObject(terrain, "Assign island terrain");
        Undo.RecordObject(terrain.GetComponent<TerrainCollider>(), "Assign island collider");
        TerrainData data = UnityEngine.Object.Instantiate(terrain.terrainData);
        data.name = "Single Island Terrain";
        AssetDatabase.CreateAsset(data, Folder + "/IslandTerrain.asset");
        data.heightmapResolution = 513;
        data.size = new Vector3(100f, Mathf.Max(24f, water + 15f), 100f);
        data.alphamapResolution = 512;
        data.treeInstances = new TreeInstance[0];
        for (int i = 0; i < data.detailPrototypes.Length; i++)
            data.SetDetailLayer(0, 0, i, new int[data.detailHeight, data.detailWidth]);
        data.terrainLayers = new[] { Layer("Grass", 8f), Layer("Sand", 10f), Layer("MossyRock", 8f), Layer("Road", 7f) };
        float[,] heights = new float[513, 513];
        for (int z = 0; z < 513; z++)
            for (int x = 0; x < 513; x++)
                heights[z, x] = Height(x / 512f * 100f, z / 512f * 100f) / data.size.y;
        data.SetHeights(0, 0, heights);
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        terrain.heightmapPixelError = 2f;
        terrain.drawInstanced = true;
        // The cloned terrain may have holes from the old disconnected landforms.
        var holes = new bool[data.holesResolution, data.holesResolution];
        for (int z = 0; z < data.holesResolution; z++) for (int x = 0; x < data.holesResolution; x++) holes[z, x] = true;
        data.SetHoles(0, 0, holes);
        Paint(data);

        GameObject root = Child(RootName, terrain.transform);
        ResourceRegistry registry = root.AddComponent<ResourceRegistry>();
        GameObject lootGO = Spawn("Assets/Game/Prefabs/LootFactory.prefab", root.transform, new Vector2(50, 42), 0f, 1f);
        LootFactory loot = lootGO.GetComponent<LootFactory>();
        Transform trees = Child("Woodland - Harvestable Trees", root.transform).transform;
        Transform rocks = Child("Quarry - Harvestable Stone", root.transform).transform;
        Transform decor = Child("Shore and Undergrowth", root.transform).transform;
        decor.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        occupied.Clear();
        var random = new System.Random(241013);
        ScatterResources("Assets/Game/Resources/Points/WoodPoint.prefab", trees, 33,
            new[] { new Vector2(31, 51), new Vector2(39, 68), new Vector2(53, 71), new Vector2(67, 44), new Vector2(30, 35) },
            9f, random, registry, loot);
        ScatterResources("Assets/Game/Resources/Points/RockPoint.prefab", rocks, 17,
            new[] { new Vector2(66, 63), new Vector2(70, 56), new Vector2(54, 58), new Vector2(41, 29) },
            6f, random, registry, loot);
        for (int i = 0, attempts = 0; i < 90 && attempts < 1200; attempts++)
        {
            Vector2 p = new Vector2(23f + (float)random.NextDouble() * 54f, 23f + (float)random.NextDouble() * 54f);
            if (Height(p.x, p.y) < water + 2.8f || Radius(p.x, p.y) > .85f || PathDistance(p) < 2.6f || Clearing(p) < 8f) continue;
            if (occupied.Any(q => Vector2.Distance(p, q) < 2f)) continue;
            string asset = i % 3 == 0 ? "SM_Env_Bush_Small_01.prefab" : "SM_Env_Grass_Tuft_01.prefab";
            Spawn(Environment + asset, decor, p, (float)random.NextDouble() * 360f, .7f + (float)random.NextDouble() * .45f);
            i++;
        }
        for (int i = 0; i < 11; i++)
        {
            float a = .15f + i * .22f;
            Vector2 p = new Vector2(50f + Mathf.Cos(a) * 27f, 51f + Mathf.Sin(a) * 26f);
            Spawn(Environment + "SM_Env_Rock_Cliff_01.prefab", decor, p, -a * Mathf.Rad2Deg + 30f, .3f + i % 3 * .055f);
        }
        GameObject spawn = Child("Player Start - Clearing", root.transform);
        spawn.transform.position = Ground(new Vector2(50, 42)) + Vector3.up * .05f;
        BakeNavigation(root);
        var camera = Camera.main;
        if (camera != null)
        {
            Undo.RecordObject(camera.transform, "Frame island camera");
            Undo.RecordObject(camera, "Frame island camera");
            camera.transform.position = new Vector3(110, 85, -24);
            camera.transform.LookAt(new Vector3(50, water + 3f, 50));
            camera.orthographic = false;
            camera.fieldOfView = 45f;
            camera.orthographicSize = 42f;
            camera.nearClipPlane = .3f;
            camera.farClipPlane = 500f;
            camera.depthTextureMode |= DepthTextureMode.Depth;
        }
        foreach (var light in UnityEngine.Object.FindObjectsOfType<Light>())
        {
            if (light.type != LightType.Directional || light.gameObject.scene != scene) continue;
            Undo.RecordObject(light, "Island sunlight");
            Undo.RecordObject(light.transform, "Island sunlight");
            light.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
            light.color = new Color(1f, .96f, .87f);
            light.intensity = 1.05f;
            light.shadows = LightShadows.Soft;
        }
        EditorUtility.SetDirty(data);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = root;
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.LookAt(new Vector3(50, water + 3, 50), Quaternion.Euler(48, -38, 0), 50f);
            SceneView.lastActiveSceneView.Repaint();
        }
        Validate();
        Preview();
        Debug.Log("Single island saved in TestTerrain. Original scene backed up in Backups/TestTerrain-Before-Island.");
    }

    static TerrainLayer Layer(string name, float tiling)
    {
        TerrainLayer source = AssetDatabase.LoadAssetAtPath<TerrainLayer>(Profiles + name + ".terrainlayer");
        if (source == null) throw new InvalidOperationException("Missing terrain layer " + name);
        TerrainLayer layer = UnityEngine.Object.Instantiate(source);
        layer.name = "Island " + name;
        layer.tileSize = new Vector2(tiling, tiling);
        layer.normalScale = .2f;
        layer.smoothness = 0f;
        AssetDatabase.CreateAsset(layer, Folder + "/" + name + ".terrainlayer");
        return layer;
    }
    static float Radius(float x, float z)
    {
        float dx = (x - 50f) / 32f, dz = (z - 51f) / 30f;
        float a = Mathf.Atan2(dz, dx);
        return Mathf.Sqrt(dx * dx + dz * dz) / (1f + .06f * Mathf.Sin(a * 3f + .4f) + .035f * Mathf.Cos(a * 5f));
    }
    static float Smooth(float a, float b, float v) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v)); }
    static float Height(float x, float z)
    {
        float r = Radius(x, z);
        float inland = Smooth(1.15f, .72f, r);
        float h = water - 4.5f + inland * 7.7f;
        float hill = 3.4f * Mathf.Exp(-((x - 65f) * (x - 65f) / 110f + (z - 65f) * (z - 65f) / 120f));
        float rolling = (Mathf.PerlinNoise(x * .065f + 31f, z * .065f + 12f) - .5f) * 1.15f;
        h += (hill + rolling) * Smooth(.96f, .66f, r);
        float clear = 1f - Smooth(6f, 11f, Clearing(new Vector2(x, z)));
        return Mathf.Lerp(h, water + 3.2f, clear);
    }
    static float Clearing(Vector2 p) { return Vector2.Distance(p, new Vector2(50, 42)); }
    static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
        return Vector2.Distance(p, Vector2.Lerp(a, b, t));
    }
    static float PathDistance(Vector2 p)
    {
        float dx = (p.x - 50) / 20f, dz = (p.y - 51) / 17f;
        float loop = Mathf.Abs(Mathf.Sqrt(dx * dx + dz * dz) - 1f) * 17f;
        return Mathf.Min(loop, Mathf.Min(Segment(p, new Vector2(50, 23), new Vector2(50, 42)),
            Mathf.Min(Segment(p, new Vector2(50, 42), new Vector2(34, 54)), Segment(p, new Vector2(50, 42), new Vector2(66, 61)))));
    }
    static void Paint(TerrainData data)
    {
        var alpha = new float[512, 512, 4];
        for (int z = 0; z < 512; z++) for (int x = 0; x < 512; x++)
        {
            float wx = x / 511f * 100f, wz = z / 511f * 100f;
            float h = Height(wx, wz), slope = data.GetSteepness(x / 511f, z / 511f);
            float sand = 1f - Smooth(water + .9f, water + 2.8f, h);
            float rock = Smooth(21f, 36f, slope) * (1f - sand);
            float path = (1f - Smooth(.8f, 2.2f, PathDistance(new Vector2(wx, wz)))) * (1f - sand) * .7f;
            path = Mathf.Max(path, (1f - Smooth(4f, 7f, Clearing(new Vector2(wx, wz)))) * .22f);
            float grass = Mathf.Max(.01f, 1f - sand - rock - path);
            float sum = grass + sand + rock + path;
            alpha[z, x, 0] = grass / sum; alpha[z, x, 1] = sand / sum;
            alpha[z, x, 2] = rock / sum; alpha[z, x, 3] = path / sum;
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
    static Vector3 Ground(Vector2 p)
    {
        return new Vector3(p.x, terrain.SampleHeight(new Vector3(p.x, 0, p.y)) + terrain.transform.position.y, p.y);
    }
    static GameObject Spawn(string path, Transform parent, Vector2 p, float rotation, float scale)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) throw new InvalidOperationException("Missing prefab: " + path);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        Undo.RegisterCreatedObjectUndo(go, "Place " + prefab.name);
        go.transform.position = Ground(p);
        go.transform.rotation = Quaternion.Euler(0, rotation, 0);
        go.transform.localScale = Vector3.one * scale;
        return go;
    }
    static void ScatterResources(string path, Transform parent, int count, Vector2[] centers, float radius,
        System.Random random, ResourceRegistry registry, LootFactory loot)
    {
        int placed = 0;
        for (int attempt = 0; attempt < 5000 && placed < count; attempt++)
        {
            Vector2 center = centers[attempt % centers.Length];
            float a = (float)random.NextDouble() * Mathf.PI * 2;
            float r = Mathf.Sqrt((float)random.NextDouble()) * radius;
            Vector2 p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            if (Radius(p.x, p.y) > .78f || Height(p.x, p.y) < water + 2.8f || Clearing(p) < 9f || PathDistance(p) < 2.6f) continue;
            if (occupied.Any(q => Vector2.Distance(p, q) < 3.6f)) continue;
            var go = Spawn(path, parent, p, (float)random.NextDouble() * 360, .92f + (float)random.NextDouble() * .2f);
            go.name = (path.Contains("Wood") ? "Tree " : "Stone ") + (placed + 1).ToString("00");
            var point = go.GetComponent<ResourceRespawnPoint>();
            var serialized = new SerializedObject(point);
            serialized.FindProperty("_registry").objectReferenceValue = registry;
            serialized.FindProperty("_lootFactory").objectReferenceValue = loot;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            foreach (var resource in go.GetComponentsInChildren<Resource>(true))
            {
                var sr = new SerializedObject(resource);
                sr.FindProperty("_lootFactory").objectReferenceValue = loot;
                sr.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(point);
            occupied.Add(p);
            placed++;
        }
        if (placed != count) Debug.LogWarning("Placed " + placed + " / " + count + " " + parent.name);
    }
    static void BakeNavigation(GameObject root)
    {
        var ocean = terrain.transform.Find("Ocean");
        var modifier = ocean.GetComponent<NavMeshModifier>();
        if (modifier == null) modifier = Undo.AddComponent<NavMeshModifier>(ocean.gameObject);
        Undo.RecordObject(modifier, "Exclude water from navigation");
        modifier.ignoreFromBuild = true;
        var volume = Child("Sea - Not Walkable", root.transform).AddComponent<NavMeshModifierVolume>();
        volume.center = new Vector3(50f, water * .5f, 50f);
        volume.size = new Vector3(100f, water + 1f, 100f);
        volume.area = 1;
        var surface = terrain.GetComponent<NavMeshSurface>();
        if (surface == null) surface = Undo.AddComponent<NavMeshSurface>(terrain.gameObject);
        Undo.RecordObject(surface, "Bake island navigation");
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideVoxelSize = true;
        surface.voxelSize = .15f;
        surface.BuildNavMesh();
        surface.navMeshData.name = "Island Navigation";
        AssetDatabase.CreateAsset(surface.navMeshData, Folder + "/IslandNavMesh.asset");
        EditorUtility.SetDirty(surface);
    }

    [MenuItem("Tools/Lumberjack/Island/Validate Island")]
    public static void Validate()
    {
        RequireScene();
        var s = new StringBuilder();
        s.AppendLine("Scene: " + SceneManager.GetActiveScene().path);
        s.AppendLine("Compilation errors: " + EditorUtility.scriptCompilationFailed);
        var root = terrain.transform.Find(RootName);
        if (root == null) throw new InvalidOperationException("Island has not been built.");
        var points = root.GetComponentsInChildren<ResourceRespawnPoint>();
        int missing = 0, dependencies = 0, floating = 0, reachable = 0;
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        var start = Ground(new Vector2(50, 42));
        NavMeshHit startHit;
        bool startOnMesh = NavMesh.SamplePosition(start, out startHit, 2f, 1);
        foreach (var p in points)
        {
            var so = new SerializedObject(p);
            if (so.FindProperty("_registry").objectReferenceValue == null || so.FindProperty("_lootFactory").objectReferenceValue == null || so.FindProperty("_resourcePrefab").objectReferenceValue == null) dependencies++;
            if (Mathf.Abs(p.transform.position.y - Ground(new Vector2(p.transform.position.x, p.transform.position.z)).y) > .1f) floating++;
            var extraction = p.GetExtractionPoint();
            NavMeshHit hit;
            var navPath = new NavMeshPath();
            if (startOnMesh && extraction != null && NavMesh.SamplePosition(extraction.position, out hit, 1.8f, 1) && NavMesh.CalculatePath(startHit.position, hit.position, 1, navPath) && navPath.status == NavMeshPathStatus.PathComplete) reachable++;
            else s.AppendLine("Unreachable: " + p.name);
        }
        int components = LandComponents();
        s.AppendLine("Dry land components: " + components);
        s.AppendLine("Trees: " + root.Find("Woodland - Harvestable Trees").childCount);
        s.AppendLine("Stone: " + root.Find("Quarry - Harvestable Stone").childCount);
        s.AppendLine("Missing scripts: " + missing);
        s.AppendLine("Missing resource dependencies: " + dependencies);
        s.AppendLine("Ungrounded resource points: " + floating);
        s.AppendLine("Reachable resource points: " + reachable + "/" + points.Length);
        s.AppendLine("NavMesh vertices: " + NavMesh.CalculateTriangulation().vertices.Length);
        s.AppendLine("Scene saved: " + !SceneManager.GetActiveScene().isDirty);
        s.AppendLine("PASS: " + (components == 1 && missing == 0 && dependencies == 0 && floating == 0 && reachable == points.Length && !EditorUtility.scriptCompilationFailed));
        File.WriteAllText(Report, s.ToString());
        Debug.Log(s.ToString());
    }

    [MenuItem("Tools/Lumberjack/Island/Finish Island")]
    public static void Finish()
    {
        RequireScene();
        var root = terrain.transform.Find(RootName);
        if (root == null) throw new InvalidOperationException("Build the island first.");
        Undo.SetCurrentGroupName("Finish island shoreline and approaches");
        var layers = terrain.terrainData.terrainLayers;
        Undo.RecordObject(layers[3], "Sandy woodland paths");
        layers[3].diffuseTexture = layers[1].diffuseTexture;
        layers[3].normalMapTexture = null;
        layers[3].diffuseRemapMax = new Vector4(.82f, .8f, .72f, 1f);
        EditorUtility.SetDirty(layers[3]);
        var camera = Camera.main;
        Undo.RecordObject(camera, "Perspective water depth");
        camera.orthographic = false;
        camera.fieldOfView = 45f;
        var oceanRenderer = terrain.transform.Find("Ocean").GetComponent<Renderer>();
        var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/IslandWater.mat");
        if (material == null)
        {
            material = new Material(oceanRenderer.sharedMaterial);
            material.name = "Island Water";
            AssetDatabase.CreateAsset(material, Folder + "/IslandWater.mat");
        }
        Undo.RecordObject(oceanRenderer, "Island water material");
        material.SetColor("_CellColor", new Color(.065f, .32f, .46f, 1f));
        material.SetColor("_LineColor", new Color(.16f, .43f, .54f, 1f));
        material.SetFloat("_SpecularStrength", .12f);
        material.SetVector("_WaterTexTiling", new Vector4(.032f, .032f, 0f, 0f));
        material.SetVector("_InvFadeParemeter", new Vector4(.5f, .4f, 1f, 1f));
        oceanRenderer.sharedMaterial = material;
        PrefabUtility.RecordPrefabInstancePropertyModifications(oceanRenderer);
        EditorUtility.SetDirty(material);
        // Break up the cliff row into a small natural outcrop in the northeast.
        var cliffs = root.Find("Shore and Undergrowth").Cast<Transform>()
            .Where(t => t.name.Contains("Rock_Cliff")).ToArray();
        Vector2[] outcrop = { new Vector2(71,67), new Vector2(74,61), new Vector2(68,73),
            new Vector2(75,56), new Vector2(63,76), new Vector2(58,77), new Vector2(79,51),
            new Vector2(72,69), new Vector2(73,64), new Vector2(66,74), new Vector2(75,58) };
        for (int i = 0; i < cliffs.Length; i++)
        {
            Undo.RecordObject(cliffs[i], "Natural cliff group");
            cliffs[i].position = Ground(outcrop[i % outcrop.Length]) - Vector3.up * .25f;
            cliffs[i].rotation = Quaternion.Euler(0, i * 73f, 0);
            cliffs[i].localScale = Vector3.one * (i < 7 ? .24f + i % 3 * .035f : .12f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(cliffs[i]);
        }
        var start = Ground(new Vector2(50, 42));
        NavMeshHit startHit;
        if (!NavMesh.SamplePosition(start, out startHit, 2f, 1)) throw new InvalidOperationException("Start is not on NavMesh.");
        foreach (var point in root.GetComponentsInChildren<ResourceRespawnPoint>())
        {
            var extraction = point.GetExtractionPoint();
            if (extraction == null) continue;
            if (Reachable(startHit.position, extraction.position, 1.8f)) continue;
            bool fixedPoint = false;
            for (int i = 0; i < 32 && !fixedPoint; i++)
            {
                float a = i * Mathf.PI / 16f;
                Vector2 p = new Vector2(point.transform.position.x, point.transform.position.z)
                    + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.65f;
                var candidate = Ground(p);
                if (!Reachable(startHit.position, candidate, .35f)) continue;
                Undo.RecordObject(extraction, "Accessible resource approach");
                extraction.position = candidate;
                PrefabUtility.RecordPrefabInstancePropertyModifications(extraction);
                fixedPoint = true;
            }
            if (!fixedPoint) Debug.LogError("Could not repair approach to " + point.name);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        EditorApplication.delayCall += () =>
        {
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Validate();
            Preview();
        };
    }
    static bool Reachable(Vector3 start, Vector3 target, float tolerance)
    {
        NavMeshHit hit;
        var path = new NavMeshPath();
        return NavMesh.SamplePosition(target, out hit, tolerance, 1) &&
            NavMesh.CalculatePath(start, hit.position, 1, path) && path.status == NavMeshPathStatus.PathComplete;
    }
    static int LandComponents()
    {
        const int n = 129;
        bool[,] land = new bool[n, n];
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
                foreach (var step in steps)
                {
                    var q = p + step;
                    if (q.x < 0 || q.y < 0 || q.x >= n || q.y >= n || !land[q.y, q.x]) continue;
                    land[q.y, q.x] = false; queue.Enqueue(q);
                }
            }
        }
        return count;
    }

    [MenuItem("Tools/Lumberjack/Island/Render Preview")]
    public static void Preview()
    {
        RequireScene();
        var camera = Camera.main;
        if (camera == null) throw new InvalidOperationException("No Main Camera.");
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
            File.WriteAllBytes("/private/tmp/lumberjack-island-preview.png", image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = oldTarget;
            RenderTexture.active = oldActive;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            if (image != null) UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
