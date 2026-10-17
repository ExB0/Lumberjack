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

public static class WinterSnowfallAuthoring
{
    const string ScenePath="Assets/Game/Scenes/TerrainThreeIslands.unity";
    const string Folder="Assets/Game/Scenes/TerrainThreeIslands";
    [MenuItem("Tools/Lumberjack/Three Islands/Add Gentle Snowfall")]
    public static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath||Application.isPlaying)throw new Exception("Open TerrainThreeIslands in Edit Mode.");
        if(UnityEngine.Object.FindObjectOfType<Weather.SnowfallZone>())throw new Exception("Snowfall is already installed.");
        var winter=GameObject.Find("Terrain/Winter Island");var player=GameObject.Find("Player");var shader=Shader.Find("Lumberjack/Lightweight Snowflake");
        if(!winter||!player||!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Winter island, player and compiled snow shader are required.");
        Directory.CreateDirectory("Backups/TerrainThreeIslands-Before-Snowfall");
        EditorSceneManager.SaveScene(scene,"Backups/TerrainThreeIslands-Before-Snowfall/LiveScene.unity",true);
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Add gentle snowfall");
        var go=new GameObject("Gentle Snowfall - Near Player");go.transform.SetParent(winter.transform,false);go.transform.position=player.transform.position+Vector3.up*12;
        Undo.RegisterCreatedObjectUndo(go,"Add gentle snowfall");
        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.loop=true;main.playOnAwake=false;main.duration=8;main.startLifetime=new ParticleSystem.MinMaxCurve(6f,7.5f);main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.065f,.17f);main.startColor=new Color(.94f,.97f,1,.8f);main.maxParticles=380;main.simulationSpace=ParticleSystemSimulationSpace.World;main.cullingMode=ParticleSystemCullingMode.Automatic;
        var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(30,.7f,30);
        var emission=ps.emission;emission.enabled=true;emission.rateOverTime=0;
        var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=new ParticleSystem.MinMaxCurve(.15f,.5f);velocity.y=new ParticleSystem.MinMaxCurve(-2.2f,-1.6f);velocity.z=new ParticleSystem.MinMaxCurve(-.12f,.2f);
        var noise=ps.noise;noise.enabled=true;noise.quality=ParticleSystemNoiseQuality.Low;noise.strength=.22f;noise.frequency=.32f;noise.scrollSpeed=.2f;noise.octaveCount=1;
        var color=ps.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.85f,.12f),new GradientAlphaKey(.8f,.72f),new GradientAlphaKey(0,1)});color.color=gradient;
        var collision=ps.collision;collision.enabled=false;var trails=ps.trails;trails.enabled=false;var lights=ps.lights;lights.enabled=false;
        var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.alignment=ParticleSystemRenderSpace.View;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;renderer.maxParticleSize=.018f;
        var mat=new Material(shader){name="GentleSnowflakes"};AssetDatabase.CreateAsset(mat,Folder+"/GentleSnowflakes.mat");renderer.sharedMaterial=mat;
        var weather=go.AddComponent<Weather.SnowfallZone>();var so=new SerializedObject(weather);so.FindProperty("_target").objectReferenceValue=player.transform;so.FindProperty("_particles").objectReferenceValue=ps;so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Undo.CollapseUndoOperations(group);Selection.activeGameObject=go;
        Debug.Log("Gentle snowfall installed: winter biome only, 380 particle cap, no physics or shadows.");
    }

    static NavMeshAgent agent;
    static Controller.Mover mover;
    static bool moverEnabled;
    static Vector3 oldPosition;
    static Quaternion oldRotation;
    static Weather.SnowfallZone weather;
    static ParticleSystem particles;
    static int phase;
    static double nextCheck;
    static StringBuilder report;
    [MenuItem("Tools/Lumberjack/Three Islands/Check Snowfall In Play Mode")]
    public static void Check()
    {
        if(!Application.isPlaying||SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Enter Play Mode in TerrainThreeIslands.");
        if(agent)throw new Exception("Snowfall check already running.");
        agent=UnityEngine.Object.FindObjectsOfType<NavMeshAgent>().First(a=>a.GetComponent<Controller.Mover>());mover=agent.GetComponent<Controller.Mover>();moverEnabled=mover.enabled;oldPosition=agent.transform.position;oldRotation=agent.transform.rotation;
        weather=UnityEngine.Object.FindObjectOfType<Weather.SnowfallZone>();particles=weather.GetComponent<ParticleSystem>();mover.enabled=false;agent.Warp(new Vector3(52,11.4f,35));
        report=new StringBuilder();phase=0;nextCheck=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        if(!Application.isPlaying||!agent){EditorApplication.update-=Tick;agent=null;return;}
        if(EditorApplication.timeSinceStartup<nextCheck)return;
        if(phase==0){report.AppendLine("No snow on meadow: "+(particles.particleCount==0));agent.Warp(new Vector3(-45,11.05f,49));nextCheck=EditorApplication.timeSinceStartup+9;phase=1;}
        else if(phase==1){report.AppendLine("Snow on winter island: "+particles.particleCount+" particles; bounded: "+(particles.particleCount>100&&particles.particleCount<=380));Capture();agent.Warp(new Vector3(52,11.4f,35));nextCheck=EditorApplication.timeSinceStartup+3;phase=2;}
        else if(phase==2){report.AppendLine("Snow cleared after leaving biome: "+(particles.particleCount==0));agent.Warp(new Vector3(-45,11.05f,49));nextCheck=EditorApplication.timeSinceStartup+5;phase=3;}
        else if(phase==3){report.AppendLine("Snow restarts after re-entry: "+(particles.particleCount>50));weather.enabled=false;report.AppendLine("Disabling clears particles: "+(particles.particleCount==0));weather.enabled=true;nextCheck=EditorApplication.timeSinceStartup+4;phase=4;}
        else {report.AppendLine("Re-enabling restarts effect: "+(particles.particleCount>50));report.AppendLine("Shader errors: "+ShaderUtil.ShaderHasError(Shader.Find("Lumberjack/Lightweight Snowflake")));report.AppendLine("Collision disabled: "+!particles.collision.enabled);report.AppendLine("WebGL browser performance not yet measured.");File.WriteAllText("/private/tmp/winter-snowfall-validation.txt",report.ToString());agent.Warp(oldPosition);agent.transform.rotation=oldRotation;mover.enabled=moverEnabled;agent=null;EditorApplication.update-=Tick;Debug.Log(report.ToString());}
    }
    static void Capture()
    {
        var cam=Camera.main;var oldTarget=cam.targetTexture;var active=RenderTexture.active;var rt=new RenderTexture(1100,1100,24);Texture2D image=null;
        try {cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;image=new Texture2D(1100,1100,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1100,1100),0,0);image.Apply();File.WriteAllBytes("/private/tmp/winter-snowfall-preview.png",image.EncodeToPNG());}
        finally {cam.targetTexture=oldTarget;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);if(image)UnityEngine.Object.DestroyImmediate(image);}
    }
}
