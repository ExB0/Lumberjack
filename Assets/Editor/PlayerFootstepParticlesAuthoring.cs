using System.Linq;
using Player;
using Spawners;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class PlayerFootstepParticlesAuthoring
{
    private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";
    private const string ParticlePrefabPath = "Assets/Game/Prefabs/ParticleSystem/FootstepDust.prefab";
    private const string MaterialPath = "Assets/Game/Materials/FootstepDust.mat";
    private const string RunModelPath = "Assets/Game/Animations/Character/Run.fbx";

    [MenuItem("Tools/Lumberjack/Level01 Objectives/Install Player Footstep Particles")]
    public static void Install()
    {
        ParticleSystem particlePrefab = CreateParticlePrefab();
        InstallOnPlayerPrefab(particlePrefab);
        AddRunAnimationEvents();
        AssetDatabase.SaveAssets();
        Debug.Log("Player footstep dust pool installed. Run animation now emits two footstep events per cycle.");
    }

    private static ParticleSystem CreateParticlePrefab()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            material = new Material(shader) { name = "FootstepDust" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        var root = new GameObject("FootstepDust");
        var particles = root.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.duration = .35f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.28f, .48f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.35f, .75f);
        main.startSize = new ParticleSystem.MinMaxCurve(.18f, .34f);
        main.startColor = new Color(.72f, .62f, .46f, .42f);
        main.maxParticles = 12;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = .05f;

        var emission = particles.emission;
        emission.enabled = true;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 4, 7) });

        var shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 18f;
        shape.radius = .16f;

        var color = particles.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(new Color(.78f, .68f, .52f), 0f), new GradientColorKey(new Color(.62f, .53f, .4f), 1f) },
            new[] { new GradientAlphaKey(.42f, 0f), new GradientAlphaKey(.18f, .55f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;

        var renderer = root.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.material = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        ParticleSystem saved = PrefabUtility.SaveAsPrefabAsset(root, ParticlePrefabPath).GetComponent<ParticleSystem>();
        Object.DestroyImmediate(root);
        return saved;
    }

    private static void InstallOnPlayerPrefab(ParticleSystem particlePrefab)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            Animator animator = root.GetComponentInChildren<Animator>(true);
            PlayerAnimationEvents events = root.GetComponentInChildren<PlayerAnimationEvents>(true);
            if (animator == null || events == null)
                throw new System.InvalidOperationException("Player prefab must contain an Animator and PlayerAnimationEvents.");

            Transform poolTransform = root.transform.Find("Footstep Particle Pool");
            if (poolTransform == null)
            {
                var poolObject = new GameObject("Footstep Particle Pool");
                poolTransform = poolObject.transform;
                poolTransform.SetParent(root.transform, false);
            }

            ParticleSpawner spawner = poolTransform.GetComponent<ParticleSpawner>();
            if (spawner == null) spawner = poolTransform.gameObject.AddComponent<ParticleSpawner>();
            var spawnerData = new SerializedObject(spawner);
            spawnerData.FindProperty("_prefab").objectReferenceValue = particlePrefab;
            spawnerData.FindProperty("_initialSize").intValue = 4;
            spawnerData.FindProperty("_maxSize").intValue = 12;
            spawnerData.ApplyModifiedPropertiesWithoutUndo();

            var eventData = new SerializedObject(events);
            eventData.FindProperty("_footstepParticles").objectReferenceValue = spawner;
            eventData.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void AddRunAnimationEvents()
    {
        var importer = AssetImporter.GetAtPath(RunModelPath) as ModelImporter;
        if (importer == null)
            throw new System.InvalidOperationException("Could not load Run.fbx ModelImporter.");

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
            clips = importer.defaultClipAnimations;

        ModelImporterClipAnimation run = clips.FirstOrDefault(clip => clip.name == "Run");
        if (run == null)
            throw new System.InvalidOperationException("Run clip was not found in Run.fbx.");

        AnimationEvent[] events = run.events ?? System.Array.Empty<AnimationEvent>();
        run.events = events
            .Where(animationEvent => animationEvent.functionName != "AnimationFootstep")
            .Concat(new[]
            {
                new AnimationEvent { time = .12f, functionName = "AnimationFootstep" },
                new AnimationEvent { time = .39f, functionName = "AnimationFootstep" }
            })
            .ToArray();

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }
}
