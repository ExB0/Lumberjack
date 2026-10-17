using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class BiomeAmbientAuthoring
{
    const string ScenePath = "Assets/Game/Scenes/TerrainThreeIslands.unity";
    const string Folder = "Assets/Game/Scenes/TerrainThreeIslands";
    const string ShaderName = "Lumberjack/Lightweight Biome Particles";

    [MenuItem("Tools/Lumberjack/Three Islands/Add Forest and Desert Ambience")]
    public static void Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || Application.isPlaying) throw new Exception("Open TerrainThreeIslands in Edit Mode.");
        if (UnityEngine.Object.FindObjectOfType<Weather.BiomeAmbientParticles>()) throw new Exception("Biome ambience already installed.");
        var forest = GameObject.Find("Terrain/Island Landscape");
        var desert = GameObject.Find("Terrain/Mineral Island");
        var player = GameObject.Find("Player");
        var shader = Shader.Find(ShaderName);
        if (!forest || !desert || !player || !shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Both islands, player and compiled particle shader required.");
        foreach (string name in new[] { "DriftingLeaves", "DesertDust" })
            if (AssetDatabase.LoadAssetAtPath<Material>(Folder + "/" + name + ".mat")) throw new Exception("Ambient material already exists: " + name);
        Directory.CreateDirectory("Backups/TerrainThreeIslands-Before-Biome-Ambience");
        if (!EditorSceneManager.SaveScene(scene, "Backups/TerrainThreeIslands-Before-Biome-Ambience/LiveScene.unity", true)) throw new Exception("Scene backup failed.");
        Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Add forest and desert ambience");
        var leafMaterial = new Material(shader) { name = "DriftingLeaves" }; leafMaterial.SetFloat("_Leaf", 1);
        var dustMaterial = new Material(shader) { name = "DesertDust" }; dustMaterial.SetFloat("_Leaf", 0);
        AssetDatabase.CreateAsset(leafMaterial, Folder + "/DriftingLeaves.mat");
        AssetDatabase.CreateAsset(dustMaterial, Folder + "/DesertDust.mat");
        var forestRoot = Root("Drifting Leaves - Near Player", forest.transform, player.transform.position);
        var leaves = MakeParticles(forestRoot, "Leaves", leafMaterial, new Vector3(0, 3.8f, 0), new Vector3(22, 2, 22), 32, 5, 7, .17f, .32f,
            new Color(.48f, .62f, .13f, .9f), new Color(.87f, .66f, .23f, .9f));
        Velocity(leaves, .3f, .7f, -.48f, -.28f, -.25f, .15f);
        var rotation = leaves.rotationOverLifetime; rotation.enabled = true; rotation.z = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);
        var noise = leaves.noise; noise.enabled = true; noise.quality = ParticleSystemNoiseQuality.Low; noise.strength = .35f; noise.frequency = .35f; noise.scrollSpeed = .15f; noise.octaveCount = 1;
        ConfigureZone(forestRoot, player.transform, new Vector2(50, 50), new Vector2(30, 31), false, new[] { leaves }, new[] { 3.5f });

        var desertRoot = Root("Sand Breezes - Near Player", desert.transform, player.transform.position);
        var grains = MakeParticles(desertRoot, "Fine Sand", dustMaterial, new Vector3(-3, 1.1f, 0), new Vector3(20, 1.1f, 20), 90, 2.6f, 4, .035f, .085f,
            new Color(.77f, .53f, .23f, .38f), new Color(1, .86f, .55f, .55f));
        Velocity(grains, 1.2f, 2.2f, .01f, .08f, .15f, .45f);
        var wisps = MakeParticles(desertRoot, "Low Dust Wisps", dustMaterial, new Vector3(-4, .65f, 0), new Vector3(21, .25f, 21), 10, 2, 3, 1, 1.6f,
            new Color(.83f, .62f, .34f, .10f), new Color(.98f, .8f, .5f, .16f));
        var wMain = wisps.main; wMain.startSize3D = true; wMain.startSizeX = new ParticleSystem.MinMaxCurve(1.5f, 2.8f); wMain.startSizeY = new ParticleSystem.MinMaxCurve(.3f, .55f); wMain.startSizeZ = 1;
        wMain.startRotation = 0;
        var wRenderer = wisps.GetComponent<ParticleSystemRenderer>(); wRenderer.maxParticleSize = .09f;
        Velocity(wisps, 1.3f, 1.9f, .01f, .05f, .15f, .35f);
        ConfigureZone(desertRoot, player.transform, new Vector2(144, 53), new Vector2(29, 28), true, new[] { grains, wisps }, new[] { 20f, 2f });
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Undo.CollapseUndoOperations(group); Selection.activeGameObject = forestRoot;
        Debug.Log("Forest leaves and desert sand installed. Caps: 32 leaves, 90 sand grains, 10 dust wisps. Backup saved.");
    }

    static GameObject Root(string name, Transform parent, Vector3 position)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = position;
        Undo.RegisterCreatedObjectUndo(go, "Add biome ambience"); return go;
    }
    static ParticleSystem MakeParticles(GameObject parent, string name, Material material, Vector3 offset, Vector3 volume,
        int cap, float lifeMin, float lifeMax, float sizeMin, float sizeMax, Color colorMin, Color colorMax)
    {
        var go = new GameObject(name); go.transform.SetParent(parent.transform, false); go.transform.localPosition = offset;
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.playOnAwake = false; main.duration = 8; main.startSpeed = 0;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax); main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2); main.startColor = new ParticleSystem.MinMaxGradient(colorMin, colorMax);
        main.maxParticles = cap; main.simulationSpace = ParticleSystemSimulationSpace.World; main.cullingMode = ParticleSystemCullingMode.Automatic;
        var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = volume;
        var emission = ps.emission; emission.enabled = true; emission.rateOverTime = 0;
        var fade = new Gradient(); fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .18f), new GradientAlphaKey(.9f, .65f), new GradientAlphaKey(0, 1) });
        var color = ps.colorOverLifetime; color.enabled = true; color.color = fade;
        var collision = ps.collision; collision.enabled = false; var lights = ps.lights; lights.enabled = false; var trails = ps.trails; trails.enabled = false;
        var renderer = ps.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard; renderer.alignment = ParticleSystemRenderSpace.View;
        renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off; renderer.reflectionProbeUsage = ReflectionProbeUsage.Off; renderer.maxParticleSize = .025f;
        return ps;
    }
    static void Velocity(ParticleSystem ps, float xMin, float xMax, float yMin, float yMax, float zMin, float zMax)
    {
        var velocity = ps.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(xMin, xMax); velocity.y = new ParticleSystem.MinMaxCurve(yMin, yMax); velocity.z = new ParticleSystem.MinMaxCurve(zMin, zMax);
    }
    static void ConfigureZone(GameObject go, Transform target, Vector2 center, Vector2 radii, bool gusts, ParticleSystem[] particles, float[] rates)
    {
        var zone = go.AddComponent<Weather.BiomeAmbientParticles>(); var so = new SerializedObject(zone);
        so.FindProperty("_target").objectReferenceValue = target; so.FindProperty("_center").vector2Value = center;
        so.FindProperty("_radii").vector2Value = radii; so.FindProperty("_gusts").boolValue = gusts;
        var layers = so.FindProperty("_layers"); layers.arraySize = particles.Length;
        for (int i = 0; i < particles.Length; i++) { var layer = layers.GetArrayElementAtIndex(i); layer.FindPropertyRelative("particles").objectReferenceValue = particles[i]; layer.FindPropertyRelative("rate").floatValue = rates[i]; }
        so.ApplyModifiedProperties();
    }

    static NavMeshAgent agent;
    static Controller.Mover mover;
    static bool oldEnabled;
    static Vector3 oldPosition;
    static Quaternion oldRotation;
    static Weather.BiomeAmbientParticles forestZone, desertZone;
    static ParticleSystem[] forestParticles, desertParticles;
    static ParticleSystem snow;
    static StringBuilder report;
    static int phase;
    static double nextCheck;

    [MenuItem("Tools/Lumberjack/Three Islands/Check All Biome Particles In Play Mode")]
    public static void Check()
    {
        if (!Application.isPlaying || SceneManager.GetActiveScene().path != ScenePath) throw new Exception("Enter Play Mode in TerrainThreeIslands.");
        if (agent) throw new Exception("Check already running.");
        forestZone = GameObject.Find("Terrain/Island Landscape/Drifting Leaves - Near Player").GetComponent<Weather.BiomeAmbientParticles>();
        desertZone = GameObject.Find("Terrain/Mineral Island/Sand Breezes - Near Player").GetComponent<Weather.BiomeAmbientParticles>();
        forestParticles = forestZone.GetComponentsInChildren<ParticleSystem>(); desertParticles = desertZone.GetComponentsInChildren<ParticleSystem>();
        snow = UnityEngine.Object.FindObjectOfType<Weather.SnowfallZone>().GetComponent<ParticleSystem>();
        agent = UnityEngine.Object.FindObjectsOfType<NavMeshAgent>().First(a => a.GetComponent<Controller.Mover>());
        mover = agent.GetComponent<Controller.Mover>(); oldEnabled = mover.enabled; oldPosition = agent.transform.position; oldRotation = agent.transform.rotation; mover.enabled = false;
        report = new StringBuilder(); phase = 0; Warp(new Vector3(50, 11.4f, 45)); nextCheck = EditorApplication.timeSinceStartup + 9;
        EditorApplication.update += Tick;
    }
    static void Warp(Vector3 point)
    {
        if (!NavMesh.SamplePosition(point, out var hit, 5f, agent.areaMask) || !agent.Warp(hit.position)) throw new Exception("Could not warp test player to " + point);
    }
    static int Count(ParticleSystem[] systems) { return systems.Sum(ps => ps.particleCount); }
    static bool Bounded(ParticleSystem[] systems) { return systems.All(ps => ps.particleCount <= ps.main.maxParticles); }
    static void Tick()
    {
        if (!Application.isPlaying || !agent) { Finish(); return; }
        if (EditorApplication.timeSinceStartup < nextCheck) return;
        try
        {
            switch (phase++)
            {
                case 0:
                    report.AppendLine("Forest: leaves=" + Count(forestParticles) + "; sand=" + Count(desertParticles) + "; snow=" + snow.particleCount);
                    report.AppendLine("Forest isolation and cap: " + (Count(forestParticles) > 5 && Bounded(forestParticles) && Count(desertParticles) == 0 && snow.particleCount == 0));
                    Capture("forest-ambience-preview"); Warp(new Vector3(144, 11.4f, 48)); nextCheck = EditorApplication.timeSinceStartup + 10; break;
                case 1:
                    report.AppendLine("Desert: leaves=" + Count(forestParticles) + "; sand=" + Count(desertParticles) + "; snow=" + snow.particleCount);
                    report.AppendLine("Desert isolation and cap: " + (Count(desertParticles) > 5 && Bounded(desertParticles) && Count(forestParticles) == 0 && snow.particleCount == 0));
                    Capture("desert-ambience-preview"); Warp(new Vector3(-45, 11.05f, 49)); nextCheck = EditorApplication.timeSinceStartup + 9; break;
                case 2:
                    report.AppendLine("Winter isolation: " + (snow.particleCount > 100 && Count(forestParticles) == 0 && Count(desertParticles) == 0));
                    Warp(new Vector3(50, 11.4f, 45)); nextCheck = EditorApplication.timeSinceStartup + 7; break;
                case 3:
                    report.AppendLine("Forest re-entry: " + (Count(forestParticles) > 5)); forestZone.enabled = false;
                    report.AppendLine("Disable clears forest: " + (Count(forestParticles) == 0)); forestZone.enabled = true;
                    nextCheck = EditorApplication.timeSinceStartup + 6; break;
                case 4:
                    report.AppendLine("Forest re-enable: " + (Count(forestParticles) > 5)); Warp(new Vector3(144, 11.4f, 48));
                    nextCheck = EditorApplication.timeSinceStartup + 8; break;
                case 5:
                    report.AppendLine("Desert re-entry: " + (Count(desertParticles) > 5)); desertZone.enabled = false;
                    report.AppendLine("Disable clears desert: " + (Count(desertParticles) == 0)); desertZone.enabled = true;
                    nextCheck = EditorApplication.timeSinceStartup + 8; break;
                default:
                    report.AppendLine("Desert re-enable: " + (Count(desertParticles) > 5));
                    report.AppendLine("No particle collision/lights/trails: " + forestParticles.Concat(desertParticles).All(ps => !ps.collision.enabled && !ps.lights.enabled && !ps.trails.enabled));
                    report.AppendLine("Shader errors: " + ShaderUtil.ShaderHasError(Shader.Find(ShaderName)));
                    report.AppendLine("WebGL browser performance not measured."); Finish(); break;
            }
        }
        catch (Exception e) { report.AppendLine("FAILED: " + e); Finish(); }
    }
    static void Finish()
    {
        EditorApplication.update -= Tick;
        if (agent && Application.isPlaying) { agent.Warp(oldPosition); agent.transform.rotation = oldRotation; if (mover) mover.enabled = oldEnabled; }
        if (report != null) { File.WriteAllText("/private/tmp/biome-ambience-validation.txt", report.ToString()); Debug.Log(report.ToString()); report = null; }
        agent = null;
    }
    static void Capture(string name)
    {
        var cam = Camera.main; var oldTarget = cam.targetTexture; var oldActive = RenderTexture.active; var rt = new RenderTexture(1100, 1100, 24); Texture2D image = null;
        try { cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; image = new Texture2D(1100, 1100, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1100, 1100), 0, 0); image.Apply(); File.WriteAllBytes("/private/tmp/" + name + ".png", image.EncodeToPNG()); }
        finally { cam.targetTexture = oldTarget; RenderTexture.active = oldActive; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); if (image) UnityEngine.Object.DestroyImmediate(image); }
    }
}
