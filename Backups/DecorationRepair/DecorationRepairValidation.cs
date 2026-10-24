using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class DecorationRepairValidation
{
    const string Key="DecorationRepairValidation";
    static double since;
    static int phase;
    static string messages="";
    static DecorationRepairValidation()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false) && (t==LogType.Error || t==LogType.Exception || t==LogType.Warning || m.Contains("Set Default Saves"))) messages+=t+": "+m+"\n";};
    }
    [MenuItem("Tools/Lumberjack/Decorations/Validate Menu To Level")]
    static void Begin()
    {
        if(EditorApplication.isPlaying) return;
        if(SceneManager.GetActiveScene().name!="MainMenu") throw new System.Exception("Open MainMenu first.");
        SessionState.SetBool(Key,true);
        EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying) return;
        if(phase==0){since=EditorApplication.timeSinceStartup;phase=1;}
        if(phase==1 && EditorApplication.timeSinceStartup-since>3)
        {
            SceneManager.LoadScene("Level01"); phase=2; since=EditorApplication.timeSinceStartup;
        }
        if(phase==2 && EditorApplication.timeSinceStartup-since>7)
        {
            var scene=SceneManager.GetActiveScene();
            var terrain=Object.FindObjectOfType<Terrain>();
            var b=$"Scene={scene.name}\nTerrain prototypes={terrain.terrainData.treePrototypes.Length}\nLighting data={Lightmapping.lightingDataAsset!=null}\nMessages:\n{messages}";
            File.WriteAllText("Backups/DecorationRepair/runtime-validation.txt",b);
            SessionState.SetBool(Key,false);phase=0;
        }
    }
}
