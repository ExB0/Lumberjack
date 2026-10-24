using System;
using System.IO;
using System.Linq;
using Levels;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Editor-only authoring: edits existing objects and preserves gameplay references.
[InitializeOnLoad]
public static class Level01ObjectivesStyle
{
    const string ScenePath = "Assets/Game/Scenes/Level01.unity";
    const string RowPath = "Assets/Game/Prefabs/UI/LevelObjectiveRow.prefab";
    const string Art = "Assets/Game/UI/Objectives/";
    const string Report = "Backups/ObjectivesRestyle-20261025/";
    static Color Cream = new Color(1f,.94f,.75f);
    static Color Gold = new Color(1f,.76f,.25f);

    static Level01ObjectivesStyle()
    {
        AssemblyReloadEvents.beforeAssemblyReload += ClearPreview;
        EditorApplication.playModeStateChanged += state => { if(state==PlayModeStateChange.ExitingEditMode) ClearPreview(); };
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Close Style Preview %#l")]
    public static void ClearPreview()
    {
        if(EditorApplication.isPlaying) return;
        foreach(var view in Object.FindObjectsOfType<UI.LevelObjectivesView>()) {
            var content=Ref<Transform>(view,"_content");if(!content) continue;
            bool hadPreview=false;
            foreach(var child in content.Cast<Transform>().ToArray())
                if((child.gameObject.hideFlags & HideFlags.DontSave)!=0) {Object.DestroyImmediate(child.gameObject);hadPreview=true;}
            if(hadPreview) Ref<GameObject>(view,"_window").SetActive(false);
        }
    }
    static RectTransform Rect(Transform parent, string name)
    {
        var found = parent.Find(name);
        if(found) return (RectTransform)found;
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }
    static void Bounds(RectTransform r, Vector2 min, Vector2 max, Vector2 lo, Vector2 hi)
    { r.anchorMin=min; r.anchorMax=max; r.pivot=new Vector2(.5f,.5f); r.offsetMin=lo; r.offsetMax=hi; }
    static UnityEngine.UI.Image Image(RectTransform r, Sprite sprite, Color color, bool raycast=false)
    {
        var image=r.GetComponent<UnityEngine.UI.Image>() ?? r.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite=sprite; image.color=color; image.raycastTarget=raycast;
        image.type=sprite && sprite.border.sqrMagnitude>0 ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
        return image;
    }
    static void Set(Object o,string field,Object value)
    { var so=new SerializedObject(o); so.FindProperty(field).objectReferenceValue=value; so.ApplyModifiedPropertiesWithoutUndo(); }
    static T Ref<T>(Object o,string field) where T:Object => (T)new SerializedObject(o).FindProperty(field).objectReferenceValue;
    static Sprite SpriteAt(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    static Sprite Import(string file, float border)
    {
        string path=Art+file;
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        // Slice out transparent padding without changing the source bitmap or shared art.
        var tex=new Texture2D(2,2); tex.LoadImage(File.ReadAllBytes(path));
        var pixels=tex.GetPixels32(); int left=tex.width, right=0, bottom=tex.height, top=0;
        for(int y=0;y<tex.height;y++) for(int x=0;x<tex.width;x++)
            if(pixels[y*tex.width+x].a>32) { left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y); }
        importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.mipmapEnabled=false; importer.alphaIsTransparency=true; importer.spritePixelsPerUnit=100;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.spritesheet=new[]{new SpriteMetaData { name=Path.GetFileNameWithoutExtension(file), rect=new Rect(left,bottom,right-left+1,top-bottom+1), pivot=new Vector2(.5f,.5f), alignment=(int)SpriteAlignment.Center, border=Vector4.one*border }};
        importer.SaveAndReimport(); Object.DestroyImmediate(tex);
        return SpriteAt(path);
    }
    static void TextStyle(TMP_Text t,float size,Color color)
    { t.fontSize=size;t.enableAutoSizing=false;t.color=color;t.raycastTarget=false;t.fontStyle=FontStyles.Bold; }

    [MenuItem("Tools/Lumberjack/Level01 Objectives/Apply Forest Style %#j")]
    public static void Apply()
    {
        if(EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring.");
        if(SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the current scene before authoring.");
        var scene=SceneManager.GetActiveScene().path==ScenePath ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(ScenePath);
        var canvas=scene.GetRootGameObjects().Single(g=>g.name=="Level Objectives Canvas");
        var view=canvas.GetComponent<UI.LevelObjectivesView>();
        var window=Ref<GameObject>(view,"_window").GetComponent<RectTransform>();
        var frame=Import("Window.png",130); var rowSprite=Import("Row.png",18); var closeSprite=Import("Close.png",0);
        var close=Ref<UnityEngine.UI.Button>(view,"_closeButton");
        Bounds(window,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-450,-450),new Vector2(450,370));
        Image(window,frame,Color.white,true).pixelsPerUnitMultiplier=2;
        var title=window.Find("Title").GetComponent<TMP_Text>();
        Bounds(title.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(142,-158),new Vector2(-140,-65));
        TextStyle(title,42,Cream);title.alignment=TextAlignmentOptions.MidlineLeft;
        var headerIcon=Rect(window,"Objectives Emblem");
        Bounds(headerIcon,new Vector2(0,1),new Vector2(0,1),new Vector2(64,-143),new Vector2(132,-75));
        Image(headerIcon,Ref<UnityEngine.UI.Button>(view,"_openButton").image.sprite,Color.white).preserveAspect=true;
        Bounds((RectTransform)close.transform,Vector2.one,Vector2.one,new Vector2(-140,-150),new Vector2(-52,-62));
        Image((RectTransform)close.transform,closeSprite,Color.white,true).preserveAspect=true;
        foreach(var label in close.GetComponentsInChildren<TMP_Text>(true)) label.gameObject.SetActive(false);
        var sr=Ref<ScrollRect>(view,"_scrollRect");
        Bounds((RectTransform)sr.transform,Vector2.zero,Vector2.one,new Vector2(64,125),new Vector2(-64,-180));
        Bounds(sr.viewport,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-22,0));
        var layout=sr.content.GetComponent<VerticalLayoutGroup>();layout.spacing=16;
        layout.padding=new RectOffset(0,0,0,0);layout.childControlHeight=true;layout.childControlWidth=true;layout.childForceExpandHeight=false;
        sr.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        Image((RectTransform)sr.verticalScrollbar.transform,null,new Color(.07f,.13f,.09f,.9f),true);
        sr.verticalScrollbar.targetGraphic.color=Gold;
        var counter=Ref<TMP_Text>(view,"_completionText");
        Bounds(counter.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(64,56),new Vector2(-64,106));
        TextStyle(counter,30,Gold); counter.alignment=TextAlignmentOptions.MidlineRight;
        var footer=Rect(window,"Completion Label");
        Bounds(footer,Vector2.zero,new Vector2(1,0),new Vector2(64,56),new Vector2(-220,106));
        var ft=footer.GetComponent<TextMeshProUGUI>() ?? footer.gameObject.AddComponent<TextMeshProUGUI>();
        ft.font=title.font;ft.text="ВЫПОЛНЕНО ЦЕЛЕЙ";TextStyle(ft,24,Cream);ft.alignment=TextAlignmentOptions.MidlineLeft;
        var rule=Rect(window,"Footer Divider");Bounds(rule,Vector2.zero,new Vector2(1,0),new Vector2(64,115),new Vector2(-64,117));
        Image(rule,null,new Color(.75f,.56f,.22f,.55f));
        StyleRow(rowSprite);
        var data=AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/Game/Levels/Level01.asset");
        var so=new SerializedObject(data);var objectives=so.FindProperty("_objectives");
        var icons=new[]{SpriteAt("Assets/Game/UI/Arrow.png"),SpriteAt("Assets/Game/UI/Resourse/W.png"),SpriteAt("Assets/Game/UI/Upgrader/08_coins.png")};
        for(int i=0;i<objectives.arraySize;i++) objectives.GetArrayElementAtIndex(i).FindPropertyRelative("_icon").objectReferenceValue=icons[i];
        so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(data);
        window.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        File.WriteAllText(Report+"style-result.txt","PASS: styled existing window, row prefab, close button, objective icons; scene saved.\n");
        ValidateStyle();
        Preview();
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Apply Honey Background %#h")]
    public static void ApplyHoney()
    {
        if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=ScenePath)
            throw new InvalidOperationException("Open Level01 outside Play Mode first.");
        if(SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save current changes first.");
        ClearPreview();
        var view=Object.FindObjectOfType<UI.LevelObjectivesView>();
        var window=Ref<GameObject>(view,"_window").GetComponent<RectTransform>();
        var sprite=Import("WindowHoney.png",0);
        var bg=Image(window,sprite,Color.white,true);bg.type=UnityEngine.UI.Image.Type.Simple;bg.preserveAspect=false;
        var title=window.Find("Title").GetComponent<TMP_Text>();
        Bounds(title.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(150,-135),new Vector2(-150,-22));
        title.text="ЦЕЛИ УРОВНЯ";TextStyle(title,44,Cream);title.alignment=TextAlignmentOptions.Midline;
        title.enableAutoSizing=true;title.fontSizeMin=28;title.fontSizeMax=44;
        var emblem=window.Find("Objectives Emblem");if(emblem) emblem.gameObject.SetActive(false);
        var close=Ref<UnityEngine.UI.Button>(view,"_closeButton");
        Bounds((RectTransform)close.transform,Vector2.one,Vector2.one,new Vector2(-96,-139),new Vector2(-8,-51));
        var brown=new Color(.24f,.10f,.035f,1);
        Ref<TMP_Text>(view,"_completionText").color=brown;
        window.Find("Completion Label").GetComponent<TMP_Text>().color=brown;
        window.Find("Footer Divider").GetComponent<UnityEngine.UI.Image>().color=new Color(.4f,.20f,.065f,.5f);
        window.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        ValidateStyle();
        File.WriteAllText(Report+"honey-result.txt","PASS: blank honey background assigned; separate TMP title fitted to plaque; close button and footer contrast adjusted; Level01 saved.\n");
        Preview();
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Polish Honey Window %#y")]
    public static void PolishHoney()
    {
        if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=ScenePath)
            throw new InvalidOperationException("Open Level01 outside Play Mode first.");
        ClearPreview();
        var view=Object.FindObjectOfType<UI.LevelObjectivesView>();
        var window=Ref<GameObject>(view,"_window").GetComponent<RectTransform>();
        var close=Ref<UnityEngine.UI.Button>(view,"_closeButton");
        Bounds((RectTransform)close.transform,Vector2.one,Vector2.one,new Vector2(-100,-124),new Vector2(8,-16));
        Image((RectTransform)close.transform,Import("CloseRound.png",0),Color.white,true).preserveAspect=true;
        var plate=Rect(window,"Completion Backplate");
        Bounds(plate,Vector2.zero,new Vector2(1,0),new Vector2(64,40),new Vector2(-64,115));
        Image(plate,Import("FooterPlaque.png",0),Color.white);plate.SetAsFirstSibling();
        var counter=Ref<TMP_Text>(view,"_completionText");
        Bounds(counter.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(100,50),new Vector2(-100,105));
        TextStyle(counter,30,Gold);
        var footer=window.Find("Completion Label").GetComponent<TMP_Text>();
        Bounds(footer.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(100,50),new Vector2(-225,105));
        TextStyle(footer,24,Cream);footer.enableAutoSizing=true;footer.fontSizeMin=18;footer.fontSizeMax=24;
        window.Find("Footer Divider").gameObject.SetActive(false);
        var sr=Ref<ScrollRect>(view,"_scrollRect");
        Bounds(sr.viewport,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-34,0));
        var bar=sr.verticalScrollbar;
        Bounds((RectTransform)bar.transform,new Vector2(1,0),Vector2.one,new Vector2(-24,8),new Vector2(0,-8));
        var rounded=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        Image((RectTransform)bar.transform,rounded,new Color(.22f,.095f,.025f),true);
        var sliding=Rect(bar.transform,"Sliding Area");
        Bounds(sliding,Vector2.zero,Vector2.one,new Vector2(4,4),new Vector2(-4,-4));
        bar.handleRect.SetParent(sliding,false);
        Bounds(bar.handleRect,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        bar.targetGraphic=Image(bar.handleRect,rounded,Gold,true);
        var colors=bar.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.94f,.74f);colors.pressedColor=new Color(.8f,.65f,.4f);bar.colors=colors;
        for(int i=0;i<3;i++) {
            var grip=Rect(bar.handleRect,"Grip "+i);
            Bounds(grip,new Vector2(0,.5f),new Vector2(1,.5f),new Vector2(3,-7+i*6),new Vector2(-3,-5+i*6));
            Image(grip,null,new Color(.37f,.16f,.025f));
        }
        sr.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        window.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        ValidateStyle();Preview();
        ValidateScrollPolish(view);
        File.WriteAllText(Report+"polish-result.txt","PASS: round close, framed footer, gold scroll thumb; saved Level01. Scroll overflow and position checks passed in Editor.\n");
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Refine Footer %#t")]
    public static void RefineFooter()
    {
        if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=ScenePath)
            throw new InvalidOperationException("Open Level01 outside Play Mode first.");
        ClearPreview();
        var view=Object.FindObjectOfType<UI.LevelObjectivesView>();
        var window=Ref<GameObject>(view,"_window").transform;
        var plate=Rect(window,"Completion Backplate");
        Bounds(plate,Vector2.zero,new Vector2(1,0),new Vector2(64,37),new Vector2(-98,119));
        Image(plate,SpriteAt(Art+"Row.png"),Color.white).pixelsPerUnitMultiplier=1;
        var label=window.Find("Completion Label").GetComponent<TMP_Text>();
        Bounds(label.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(116,51),new Vector2(-242,105));
        TextStyle(label,24,Cream);label.enableAutoSizing=true;label.fontSizeMin=18;label.fontSizeMax=24;
        var counter=Ref<TMP_Text>(view,"_completionText");
        Bounds(counter.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(640,51),new Vector2(-146,105));
        TextStyle(counter,32,Gold);counter.alignment=TextAlignmentOptions.MidlineRight;
        window.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        ValidateStyle();Preview();
        File.WriteAllText(Report+"footer-refine-result.txt","PASS: green footer matches objective cards; text and counter remain separate; scene saved.\n");
    }
    static void ValidateScrollPolish(UI.LevelObjectivesView view)
    {
        var sr=Ref<ScrollRect>(view,"_scrollRect");
        var content=sr.content;
        var extra=Object.Instantiate(content.GetChild(0).gameObject,content);
        extra.hideFlags=HideFlags.DontSave;
        try {
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);Canvas.ForceUpdateCanvases();
            sr.Rebuild(CanvasUpdate.PostLayout);
            if(content.rect.height<=sr.viewport.rect.height || sr.verticalScrollbar.size>=1) throw new Exception("Overflow thumb failed");
            sr.verticalNormalizedPosition=1;var top=content.anchoredPosition.y;
            sr.verticalNormalizedPosition=0;
            if(Mathf.Abs(content.anchoredPosition.y-top)<10) throw new Exception("Scroll movement failed");
        } finally {
            Object.DestroyImmediate(extra);LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            Canvas.ForceUpdateCanvases();sr.verticalNormalizedPosition=1;sr.Rebuild(CanvasUpdate.PostLayout);
        }
    }
    static void StyleRow(Sprite sprite)
    {
        var go=PrefabUtility.LoadPrefabContents(RowPath);
        try {
            var root=(RectTransform)go.transform;Image(root,sprite,Color.white);
            go.GetComponent<LayoutElement>().preferredHeight=150;
            var rv=go.GetComponent<UI.LevelObjectiveRowView>();
            var desc=Ref<TMP_Text>(rv,"_descriptionText");
            Bounds(desc.rectTransform,Vector2.zero,Vector2.one,new Vector2(116,59),new Vector2(-70,-20));
            TextStyle(desc,29,Cream);desc.alignment=TextAlignmentOptions.MidlineLeft;
            var progress=Ref<TMP_Text>(rv,"_progressText");
            Bounds(progress.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(116,18),new Vector2(-30,51));
            TextStyle(progress,23,Gold);progress.alignment=TextAlignmentOptions.MidlineRight;
            var icon=Rect(root,"Objective Icon");Bounds(icon,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(24,-39),new Vector2(102,39));
            var image=Image(icon,null,Color.white);image.preserveAspect=true;Set(rv,"_icon",image);
            var track=Rect(root,"Progress Track");Bounds(track,Vector2.zero,new Vector2(1,0),new Vector2(116,28),new Vector2(-150,40));
            Image(track,AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),new Color(.04f,.11f,.07f));
            var fill=Rect(track,"Fill");Bounds(fill,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var fi=Image(fill,Level01GuidanceRepair.SolidSprite(),new Color(.57f,.85f,.18f));
            fi.type=UnityEngine.UI.Image.Type.Filled;fi.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;fi.fillOrigin=0;fi.fillAmount=0;
            Set(rv,"_progressFill",fi);
            var check=Ref<GameObject>(rv,"_checkmark");
            Bounds((RectTransform)check.transform,new Vector2(1,1),Vector2.one,new Vector2(-58,-59),new Vector2(-26,-27));
            PrefabUtility.SaveAsPrefabAsset(go,RowPath);
        } finally { PrefabUtility.UnloadPrefabContents(go); }
    }
    static void ValidateStyle()
    {
        var view=Object.FindObjectOfType<UI.LevelObjectivesView>();
        foreach(var field in new[]{"_tracker","_openButton","_closeButton","_window","_scrollRect","_content","_rowPrefab","_completionText"})
            if(!Ref<Object>(view,field)) throw new Exception("Missing UI reference: "+field);
        var sr=Ref<ScrollRect>(view,"_scrollRect");
        if(sr.content.parent!=sr.viewport || !sr.viewport.GetComponent<Mask>()) throw new Exception("Scroll hierarchy invalid");
        var prefab=Ref<UI.LevelObjectiveRowView>(view,"_rowPrefab");
        var row=Object.Instantiate(prefab);
        try {
            var data=AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/Game/Levels/Level01.asset");
            foreach(var def in data.Objectives) {
                var state=new LevelObjectiveState(def); row.Bind(state);
                if(!Ref<UnityEngine.UI.Image>(row,"_icon").enabled || Ref<UnityEngine.UI.Image>(row,"_progressFill").fillAmount!=0) throw new Exception("Initial state failed");
                state.AddProgress(Math.Max(1,def.RequiredAmount/2));row.Bind(state);
                if(Mathf.Abs(Ref<UnityEngine.UI.Image>(row,"_progressFill").fillAmount-state.Progress)>.001f) throw new Exception("Partial progress failed");
                state.Complete();row.Bind(state);
                if(!Ref<GameObject>(row,"_checkmark").activeSelf || Ref<UnityEngine.UI.Image>(row,"_progressFill").fillAmount!=1) throw new Exception("Completed state failed");
            }
        } finally {Object.DestroyImmediate(row.gameObject);}
        File.AppendAllText(Report+"style-result.txt","PASS: required references, scroll hierarchy, icons and row binding at zero / partial / complete progress. Editor validation only.\n");
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Preview Forest Style %#k")]
    public static void Preview()
    {
        if(EditorApplication.isPlaying) return;
        var view=Object.FindObjectOfType<UI.LevelObjectivesView>();
        var window=Ref<GameObject>(view,"_window");var content=Ref<Transform>(view,"_content");
        foreach(var child in content.Cast<Transform>().ToArray()) if((child.gameObject.hideFlags & HideFlags.DontSave)!=0) Object.DestroyImmediate(child.gameObject);
        var data=AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/Game/Levels/Level01.asset");
        foreach(var def in data.Objectives) {
            var row=Object.Instantiate(Ref<UI.LevelObjectiveRowView>(view,"_rowPrefab"),content);
            row.gameObject.hideFlags=HideFlags.DontSave;row.Bind(new LevelObjectiveState(def));
        }
        window.SetActive(true);Canvas.ForceUpdateCanvases();
        Selection.activeGameObject=window;
        // Preview is deliberately not saved: actual runtime still opens through the existing button.
        Debug.Log("Objectives style preview ready. Preview rows are not saved.");
    }
}
