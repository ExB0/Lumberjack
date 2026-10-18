using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BambooIconSizing
{
    [MenuItem("Tools/Lumberjack/Bamboo/Match HUD Icon Size")]
    public static void Apply()
    {
        var scene=SceneManager.GetActiveScene();
        if(Application.isPlaying||scene.path!="Assets/Game/Scenes/TerrainFourIslands.unity")throw new Exception("Open TerrainFourIslands in Edit Mode.");
        var root=GameObject.Find("UI/CanvasLootIcons/CounterBackpackUI/Bamboo");
        if(!root)throw new Exception("Bamboo counter missing.");
        var source=root.GetComponent<Image>();
        if(!source)throw new Exception("Counter image missing.");
        var child=root.transform.Find("Bamboo Icon");
        if(!child)
        {
            var go=new GameObject("Bamboo Icon",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            Undo.RegisterCreatedObjectUndo(go,"Resize bamboo icon");go.transform.SetParent(root.transform,false);go.transform.SetAsFirstSibling();child=go.transform;
        }
        var image=child.GetComponent<Image>();Undo.RecordObject(image,"Resize bamboo icon");
        image.sprite=source.sprite;image.color=source.color;image.material=source.material;image.preserveAspect=true;image.raycastTarget=false;
        var rect=(RectTransform)child;Undo.RecordObject(rect,"Resize bamboo icon");
        rect.anchorMin=new Vector2(.15f,.15f);rect.anchorMax=new Vector2(.85f,.85f);rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;rect.localScale=Vector3.one;
        Undo.RecordObject(source,"Resize bamboo icon");source.enabled=false;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("Bamboo HUD icon set to 70%; counter layout and number unchanged.");
    }
}
