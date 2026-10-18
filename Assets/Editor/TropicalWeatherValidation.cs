using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class TropicalWeatherValidation {
 const string Key="Lumberjack.TropicalWeatherValidation",Temp="Assets/Editor/TropicalWeatherValidation.unity",Return="Assets/Game/Scenes/TerrainFourIslands.unity";
 static int phase;static double deadline;static StringBuilder report;static Transform target;static Weather.BiomeAmbientParticles[] zones;static ParticleSystem[] particles;static int[] peak;
 static TropicalWeatherValidation(){EditorApplication.playModeStateChanged+=Changed;}
 [MenuItem("Tools/Lumberjack/Four Islands/Test Weather And Collision")]
 public static void Run(){if(Application.isPlaying||SceneManager.GetActiveScene().path!=Return)throw new Exception("Open TerrainFourIslands in Edit Mode");var original=SceneManager.GetActiveScene();if(original.isDirty)EditorSceneManager.SaveScene(original);var sources=new[]{GameObject.Find("Terrain/Tropical Island/Tropical Weather - Near Player"),GameObject.Find("Terrain/Tropical Island/Waterfall Mist - Nearby Only"),GameObject.Find("Terrain/Tropical Island/Waterfall Safety Barrier")};var player=GameObject.Find("Player").GetComponent<NavMeshAgent>();float radius=player.radius,height=player.height,offset=player.baseOffset;var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);var marker=new GameObject("Test Player");marker.transform.position=new Vector3(50,11.5f,151);var agent=marker.AddComponent<NavMeshAgent>();agent.radius=radius;agent.height=height;agent.baseOffset=offset;agent.enabled=false;
 foreach(var source in sources){var copy=UnityEngine.Object.Instantiate(source);copy.name=source.name;foreach(var zone in copy.GetComponents<Weather.BiomeAmbientParticles>()){var so=new SerializedObject(zone);so.FindProperty("_target").objectReferenceValue=marker.transform;so.ApplyModifiedPropertiesWithoutUndo();}}
 EditorSceneManager.SaveScene(scene,Temp);EditorSceneManager.CloseScene(original,true);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
 static void Changed(PlayModeStateChange state){if(!SessionState.GetBool(Key,false))return;if(state==PlayModeStateChange.EnteredPlayMode){report=new StringBuilder();target=GameObject.Find("Test Player").transform;zones=UnityEngine.Object.FindObjectsOfType<Weather.BiomeAmbientParticles>();particles=zones.SelectMany(z=>z.GetComponentsInChildren<ParticleSystem>()).ToArray();peak=new int[particles.Length];phase=0;deadline=EditorApplication.timeSinceStartup+9;EditorApplication.update+=Tick;}if(state==PlayModeStateChange.EnteredEditMode){EditorApplication.update-=Tick;SessionState.SetBool(Key,false);EditorSceneManager.OpenScene(Return);AssetDatabase.DeleteAsset(Temp);}}
 static void Check(bool ok,string text){report.AppendLine((ok?"PASS: ":"FAIL: ")+text);if(!ok)throw new Exception(text);}
 static void Tick(){if(!Application.isPlaying)return;try{for(int i=0;i<particles.Length;i++)peak[i]=Mathf.Max(peak[i],particles[i].particleCount);if(EditorApplication.timeSinceStartup<deadline)return;
 if(phase==0){for(int i=0;i<particles.Length;i++){Check(peak[i]>0,particles[i].name+" emitted; peak="+peak[i]);Check(peak[i]<=particles[i].main.maxParticles,particles[i].name+" bounded");}var agent=target.GetComponent<NavMeshAgent>();var checker=new Controller.MovementCollisionChecker(agent,target);Physics.SyncTransforms();foreach(var pair in new[]{new[]{new Vector3(35,11.5f,165),new Vector3(5,0,0)},new[]{new Vector3(65,11.5f,165),new Vector3(-5,0,0)},new[]{new Vector3(50,11.5f,153),new Vector3(0,0,5)},new[]{new Vector3(50,11.5f,177),new Vector3(0,0,-5)}}){target.position=pair[0];Physics.SyncTransforms();Check(checker.IsBlocked(pair[1]),"Player collision blocks approach from "+pair[0]);}target.position=new Vector3(50,11.5f,50);phase=1;deadline=EditorApplication.timeSinceStartup+8;}
 else if(phase==1){Check(particles.All(p=>p.particleCount==0&&!p.isPlaying),"All tropical layers stop outside biome");target.position=new Vector3(50,11.5f,151);phase=2;deadline=EditorApplication.timeSinceStartup+5;}
 else{Check(particles.Any(p=>p.particleCount>0),"Weather resumes on re-entry");foreach(var z in zones)z.enabled=false;Check(particles.All(p=>p.particleCount==0),"Disable clears all particles");Finish(null);}
 }catch(Exception e){Finish(e);}}
 static void Finish(Exception e){EditorApplication.update-=Tick;report.AppendLine(e==null?"RESULT: PASS":"RESULT: FAIL "+e.Message);File.WriteAllText("Logs/Tropical/WeatherPlayValidation.txt",report.ToString());EditorApplication.isPlaying=false;}
}
