using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Levels;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class ObjectiveToastAuthoring
{
    static T Ensure<T>(GameObject go) where T:Component { var c=go.GetComponent<T>();return c ? c : go.AddComponent<T>(); }
    static void Set(Object target, string field, Object value) {
        var so=new SerializedObject(target);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();
    }
    static RectTransform Rect(Transform parent,string name,Vector2 min,Vector2 max) {
        var found=parent.Find(name);
        var r=found ? (RectTransform)found : (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        r.SetParent(parent,false);r.gameObject.layer=parent.gameObject.layer;
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=min;r.offsetMax=max;return r;
    }
    static TMP_Text Text(Transform parent,string name,TMP_FontAsset font,Vector2 min,Vector2 max,float size,Color color) {
        var r=Rect(parent,name,min,max);
        var t=Ensure<TextMeshProUGUI>(r.gameObject);
        t.font=font;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=18;t.fontSizeMax=size;
        t.color=color;t.fontStyle=FontStyles.Bold;t.alignment=TextAlignmentOptions.MidlineLeft;t.raycastTarget=false;return t;
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Install Movement Introduction %#F6")]
    public static void InstallMovement()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.path!="Assets/Game/Scenes/Level01.unity") throw new Exception("Open Level01 in Edit Mode");
        var view=Object.FindObjectOfType<UI.LevelObjectivesView>();
        var font=view.GetComponentsInChildren<TMP_Text>(true).First().font;
        var panel=Rect(view.transform,"Movement Introduction",Vector2.zero,Vector2.zero);
        panel.anchorMin=panel.anchorMax=new Vector2(.5f,1);panel.pivot=new Vector2(.5f,1);
        panel.sizeDelta=new Vector2(780,100);panel.anchoredPosition=new Vector2(0,-195);
        var image=Ensure<UnityEngine.UI.Image>(panel.gameObject);
        image.sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/Game/UI/Objectives/Row.png").OfType<Sprite>().First();image.type=UnityEngine.UI.Image.Type.Sliced;image.raycastTarget=false;
        var group=Ensure<CanvasGroup>(panel.gameObject);group.alpha=1;group.blocksRaycasts=false;group.interactable=false;
        var text=Text(panel,"Instruction",font,new Vector2(38,20),new Vector2(-38,-20),28,new Color(1,.94f,.75f));text.alignment=TextAlignmentOptions.Midline;
        text.text="Нажми WASD или стрелки, чтобы двигаться";
        var intro=Ensure<UI.MovementIntroduction>(view.gameObject);
        Set(intro,"_player",Object.FindObjectOfType<Controller.Mover>());Set(intro,"_panel",panel.gameObject);Set(intro,"_text",text);Set(intro,"_group",group);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        File.WriteAllText("Backups/ObjectivesRestyle-20261025/movement-install.txt","PASS: movement introduction installed and saved.\n");
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Test Movement Modes %#F7")]
    public static void TestMovement()
    {
        if(!EditorApplication.isPlaying) throw new Exception("Enter Play Mode");
        var mover=Object.FindObjectOfType<Controller.Mover>();
        var area=Object.FindObjectOfType<Controller.JoystickArea>();
        var intro=Object.FindObjectOfType<UI.MovementIntroduction>();
        if(mover.UsesJoystick || area.GetComponent<UnityEngine.UI.Graphic>().raycastTarget) throw new Exception("Desktop mode failed");
        Controller.MovementDevice.EditorTouchOverride=true;
        mover.RefreshInputMode();area.RefreshDeviceMode();intro.RefreshDevice();
        if(!mover.UsesJoystick || !area.GetComponent<UnityEngine.UI.Graphic>().raycastTarget) throw new Exception("Touch mode failed");
        var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        pointer.position=new Vector2(Screen.width*.35f,Screen.height*.35f);area.OnPointerDown(pointer);
        pointer.position+=Vector2.right*100;area.OnDrag(pointer);
        Vector3 start=mover.transform.position;
        double started=EditorApplication.timeSinceStartup;
        EditorApplication.CallbackFunction tick=null;
        tick=()=> {
            if(!EditorApplication.isPlaying || !mover) {EditorApplication.update-=tick;return;}
            if(EditorApplication.timeSinceStartup-started<2) return;
            EditorApplication.update-=tick;
            area.OnPointerUp(pointer);
            bool moved=Vector3.Distance(start,mover.transform.position)>1.2f;
            bool hidden=!intro.transform.Find("Movement Introduction").gameObject.activeSelf;
            Controller.MovementDevice.EditorTouchOverride=null;mover.RefreshInputMode();area.RefreshDeviceMode();intro.RefreshDevice();
            if(!moved || !hidden) {Debug.LogError("Movement test failed: moved="+moved+" hint hidden="+hidden);return;}
            File.WriteAllText("Backups/ObjectivesRestyle-20261025/movement-test.txt","PASS: desktop keyboard mode/touch raycast off; simulated mobile joystick mode/raycast on; joystick drives actual player; hint disappears after movement; restored desktop. Editor simulation only.\n");
        };
        EditorApplication.update+=tick;
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Install Completion Toast %#F8")]
    public static void Install() {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.path!="Assets/Game/Scenes/Level01.unity") throw new Exception("Open Level01 in Edit Mode.");
        Level01ObjectivesStyle.ClearPreview();
        if(!File.Exists("Backups/ObjectivesRestyle-20261025/Level01.before-toast.unity")) File.Copy(scene.path,"Backups/ObjectivesRestyle-20261025/Level01.before-toast.unity");
        var view=Object.FindObjectOfType<UI.LevelObjectivesView>();
        var canvas=view.transform;
        var font=view.GetComponentsInChildren<TMP_Text>(true).First().font;
        var panel=Rect(canvas,"Objective Completion Toast",Vector2.zero,Vector2.zero);
        panel.anchorMin=panel.anchorMax=new Vector2(.5f,1);panel.pivot=new Vector2(.5f,1);
        panel.sizeDelta=new Vector2(780,154);panel.anchoredPosition=new Vector2(0,-28);
        var image=Ensure<UnityEngine.UI.Image>(panel.gameObject);
        image.sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/Game/UI/Objectives/Row.png").OfType<Sprite>().First();
        image.type=UnityEngine.UI.Image.Type.Sliced;image.raycastTarget=false;
        var group=Ensure<CanvasGroup>(panel.gameObject);group.blocksRaycasts=false;group.interactable=false;group.alpha=0;
        var iconRect=Rect(panel,"Objective Icon",new Vector2(30,30),new Vector2(-674,-30));
        var icon=Ensure<UnityEngine.UI.Image>(iconRect.gameObject);icon.preserveAspect=true;icon.raycastTarget=false;
        var heading=Text(panel,"Heading",font,new Vector2(122,96),new Vector2(-80,-18),21,new Color(1,.8f,.28f));
        heading.text="";heading.gameObject.SetActive(false);
        var description=Text(panel,"Description",font,new Vector2(122,55),new Vector2(-90,-22),29,new Color(1,.94f,.75f));
        var check=Rect(panel,"Check",Vector2.zero,Vector2.zero);
        var oldLabel=check.GetComponent<TMP_Text>();if(oldLabel) {oldLabel.text="";oldLabel.enabled=false;}
        check.anchorMin=check.anchorMax=new Vector2(1,.5f);check.sizeDelta=new Vector2(38,38);check.anchoredPosition=new Vector2(-58,10);
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/UI/LevelObjectiveRow.prefab").transform.Find("Checkmark");
        foreach(Transform stroke in source) if(!check.Find(stroke.name)) {
            var copy=Object.Instantiate(stroke.gameObject,check);copy.name=stroke.name;
        }
        var trackRect=Rect(panel,"Progress Track",new Vector2(122,29),new Vector2(-180,-113));
        var track=Ensure<UnityEngine.UI.Image>(trackRect.gameObject);
        track.color=new Color(.035f,.09f,.045f);track.raycastTarget=false;
        var fillRect=Rect(trackRect,"Fill",Vector2.zero,Vector2.zero);
        var fill=Ensure<UnityEngine.UI.Image>(fillRect.gameObject);
        fill.sprite=Level01GuidanceRepair.SolidSprite();fill.type=UnityEngine.UI.Image.Type.Filled;
        fill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;fill.fillOrigin=0;fill.fillAmount=0;
        fill.color=new Color(.5f,.88f,.15f);fill.raycastTarget=false;
        var progress=Text(panel,"Progress",font,new Vector2(620,16),new Vector2(-55,-107),22,new Color(1,.8f,.28f));
        var toast=Ensure<UI.ObjectiveCompletionToast>(view.gameObject);
        Set(toast,"_tracker",Object.FindObjectOfType<LevelObjectivesTracker>());Set(toast,"_panel",panel);Set(toast,"_group",group);Set(toast,"_heading",heading);Set(toast,"_description",description);Set(toast,"_icon",icon);Set(toast,"_fill",fill);Set(toast,"_check",check.gameObject);Set(toast,"_progress",progress);
        panel.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        File.WriteAllText("Backups/ObjectivesRestyle-20261025/toast-install.txt","PASS: notification wired and scene saved.\n");
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Test Completion Toast %#F9")]
    public static void Test() {
        if(!EditorApplication.isPlaying) throw new Exception("Enter Play Mode first.");
        var tracker=Object.FindObjectOfType<LevelObjectivesTracker>();
        var first=tracker.Objectives.First(s=>s.Definition.Type==LevelObjectiveType.ReachTarget);
        tracker.ReportReached(first.Definition.Id);
        if(tracker.ReportReached(first.Definition.Id)) throw new Exception("Duplicate completion accepted");
        var panel=Object.FindObjectOfType<UI.ObjectiveCompletionToast>().transform.Find("Objective Completion Toast");
        if(!panel.gameObject.activeSelf) throw new Exception("Toast did not appear on real tracker event.");
        Selection.activeGameObject=panel.gameObject;
        double started=EditorApplication.timeSinceStartup;
        bool checkedFull=false;
        EditorApplication.CallbackFunction tick=null;
        tick=()=> {
            if(!EditorApplication.isPlaying || !panel) {EditorApplication.update-=tick;return;}
            double elapsed=EditorApplication.timeSinceStartup-started;
            if(!checkedFull && elapsed>1.4) {
                checkedFull=true;
                var fill=panel.Find("Progress Track/Fill").GetComponent<UnityEngine.UI.Image>();
                if(fill.fillAmount!=1 || !panel.Find("Check").gameObject.activeSelf)
                    Debug.LogError("Toast completion animation failed");
                else File.AppendAllText("Backups/ObjectivesRestyle-20261025/toast-test.txt","PASS: animated fill reaches 100 percent, check appears.\n");
            }
            if(elapsed>4.5) {
                EditorApplication.update-=tick;
                if(panel.gameObject.activeSelf) Debug.LogError("Toast failed to hide");
                else File.AppendAllText("Backups/ObjectivesRestyle-20261025/toast-test.txt","PASS: notification disappears automatically.\n");
            }
        };
        EditorApplication.update+=tick;
        File.WriteAllText("Backups/ObjectivesRestyle-20261025/toast-test.txt","PASS: real ReportReached event shows notification; repeated completion ignored.\n");
    }
}
