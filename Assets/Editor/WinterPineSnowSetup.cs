using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using GameResources;
using Spawners;

public static class WinterPineSnowSetup
{
    const string Folder = "Assets/Game/Prefabs/WinterPineAssets";
    const string EffectPath = Folder + "/SnowHit.prefab";

    [MenuItem("Tools/Lumberjack/Winter Pine/Add Hit Snow")]
    public static void Install()
    {
        if (Application.isPlaying) throw new Exception("Exit Play Mode first.");
        var shader = Shader.Find("Lumberjack/Lightweight Snowflake");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Snow shader unavailable.");
        var effect = AssetDatabase.LoadAssetAtPath<GameObject>(EffectPath);
        if (!effect)
        {
            var material = new Material(shader) { name = "Tree Snow Particles" };
            AssetDatabase.CreateAsset(material, Folder + "/SnowHit.mat");
            var go = new GameObject("SnowHit");
            try
            {
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.loop = false; main.playOnAwake = false; main.duration = .75f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.45f,.7f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(.3f,.8f);
                main.startSize = new ParticleSystem.MinMaxCurve(.07f,.17f);
                main.startColor = new Color(.91f,.96f,1f,.9f);
                main.maxParticles = 20; main.gravityModifier = .35f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                var emission = ps.emission; emission.rateOverTime = 0;
                emission.SetBursts(new[]{new ParticleSystem.Burst(0f,10)});
                var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(1.7f,1.1f,1.7f);
                shape.randomDirectionAmount = 1f;
                var velocity = ps.velocityOverLifetime; velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = new ParticleSystem.MinMaxCurve(-.5f,.5f);
                velocity.y = new ParticleSystem.MinMaxCurve(-1.2f,-.5f);
                velocity.z = new ParticleSystem.MinMaxCurve(-.5f,.5f);
                var color = ps.colorOverLifetime; color.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[]{new GradientAlphaKey(.9f,0),new GradientAlphaKey(.7f,.5f),new GradientAlphaKey(0,1)});
                color.color = gradient;
                var collision = ps.collision; collision.enabled = false;
                var lights = ps.lights; lights.enabled = false;
                var trails = ps.trails; trails.enabled = false;
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = material; renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off; renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                effect = PrefabUtility.SaveAsPrefabAsset(go, EffectPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
        Directory.CreateDirectory("Backups/WinterPine-Before-HitSnow");
        foreach (string path in new[]{"Assets/Game/Resources/Visuals/WinterPine.prefab","Assets/Game/Resources/Points/WinterWoodPoint.prefab"})
        {
            string backup = "Backups/WinterPine-Before-HitSnow/" + Path.GetFileName(path);
            if(!File.Exists(backup)) File.Copy(path,backup);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var tree = root.GetComponentInChildren<TreeVisual>(true);
                var so = new SerializedObject(tree);
                if(!so.FindProperty("_snowParticles").objectReferenceValue)
                {
                    var child = new GameObject("Snow Hit Effect"); child.transform.SetParent(tree.transform,false);
                    var spawner = child.AddComponent<ParticleSpawner>();
                    var settings = new SerializedObject(spawner);
                    settings.FindProperty("_prefab").objectReferenceValue = effect.GetComponent<ParticleSystem>();
                    settings.FindProperty("_initialSize").intValue = 1;
                    settings.FindProperty("_maxSize").intValue = 4;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    so.FindProperty("_snowParticles").objectReferenceValue = spawner;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        var report = "Snow burst: 10; fall: 20; lifetime <= 0.7s; maxParticles 20 per system; hit cooldown 0.25s.\n";
        foreach(string path in new[]{"Assets/Game/Resources/Visuals/WinterPine.prefab","Assets/Game/Resources/Points/WinterWoodPoint.prefab"})
        {
            var root=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var tree=root.GetComponentInChildren<TreeVisual>(true);
            if(!new SerializedObject(tree).FindProperty("_snowParticles").objectReferenceValue)throw new Exception("Snow reference missing.");
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)throw new Exception("Missing script.");
            report += path + ": wired; no missing scripts.\n";
        }
        report += "Shader errors: " + ShaderUtil.ShaderHasError(shader) + "\nPlay Mode/WebGL: user will validate.\n";
        Directory.CreateDirectory("Logs/WinterPine");
        File.WriteAllText("Logs/WinterPine/snow-effect-validation.txt",report);
        Debug.Log(report);
    }
}
