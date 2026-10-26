using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class MovementTutorialAuthoring
{
    const string Art = "Assets/Game/UI/MovementTutorial/";
    static Sprite Round => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    static Sprite Circle => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
    static readonly Color Gold = new Color(1, .75f, .26f);
    static readonly Color Cream = new Color(1, .94f, .75f);
    static T Ensure<T>(GameObject go) where T : Component { var c = go.GetComponent<T>(); return c ? c : go.AddComponent<T>(); }
    static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var existing = parent.Find(name);
        var r = existing ? (RectTransform)existing : (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false); r.gameObject.layer = parent.gameObject.layer;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
        r.sizeDelta = size; r.anchoredPosition = position; r.localScale = Vector3.one;
        return r;
    }
    static UnityEngine.UI.Image Image(Transform parent, string name, Vector2 position, Vector2 size, Sprite sprite, Color color)
    {
        var r = Rect(parent, name, position, size);
        var image = Ensure<UnityEngine.UI.Image>(r.gameObject);
        image.sprite = sprite; image.color = color; image.raycastTarget = false;
        image.type = sprite == Round ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
        return image;
    }
    static TMP_Text Label(Transform parent, string name, Vector2 position, Vector2 size, TMP_FontAsset font, string value, float fontSize, Color color)
    {
        var t = Ensure<TextMeshProUGUI>(Rect(parent, name, position, size).gameObject);
        t.font = font; t.text = value; t.fontSize = fontSize; t.fontStyle = FontStyles.Bold;
        t.enableAutoSizing = true; t.fontSizeMin = 22; t.fontSizeMax = fontSize;
        t.color = color; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        return t;
    }
    static CanvasGroup Group(GameObject go)
    {
        var g = Ensure<CanvasGroup>(go); g.alpha = 1; g.blocksRaycasts = false; g.interactable = false; return g;
    }
    static Sprite Import(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (!importer) throw new Exception("Missing tutorial art: " + path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100; importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false; importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Style Movement Tutorial %#F5")]
    public static void Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Game/Scenes/Level01.unity") throw new Exception("Open Level01 in Edit Mode");
        var intro = Object.FindObjectOfType<UI.MovementIntroduction>();
        if (!intro) throw new Exception("Movement introduction must already be installed");
        var panel = (RectTransform)intro.transform.Find("Movement Introduction");
        var font = panel.GetComponentInChildren<TMP_Text>(true).font;
        Undo.RegisterFullObjectHierarchyUndo(intro.gameObject, "Style movement tutorial");
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, 1);
        panel.sizeDelta = new Vector2(760, 272); panel.anchoredPosition = new Vector2(0, -195);
        var background = panel.GetComponent<UnityEngine.UI.Image>();
        background.sprite = Import(Art + "Card.png"); background.type = UnityEngine.UI.Image.Type.Simple;
        background.color = Color.white; background.raycastTarget = false;
        var group = Group(panel.gameObject);
        var instruction = Label(panel, "Instruction", new Vector2(115, 8), new Vector2(350, 100), font, "Нажми WASD\nили стрелки", 32, Cream);
        var keyboard = Rect(panel, "Keyboard", new Vector2(-215, 5), new Vector2(220, 160));
        var keyboardDemo = Ensure<UI.KeyboardInstructionDemo>(keyboard.gameObject);
        var keys = new RectTransform[4];
        string[] labels = { "W", "A", "S", "D" };
        Vector2[] positions = { new Vector2(0, 42), new Vector2(-65, -24), new Vector2(0, -24), new Vector2(65, -24) };
        for (int i = 0; i < 4; i++)
        {
            Image(keyboard, labels[i] + " Shadow", positions[i] + Vector2.down * 6, new Vector2(60, 60), Round, new Color(.19f, .12f, .035f));
            keys[i] = Rect(keyboard, labels[i], positions[i], new Vector2(60, 60));
            Image(keys[i], "Gold Rim", Vector2.zero, new Vector2(60, 60), Round, Gold);
            Image(keys[i], "Face", new Vector2(0, 2), new Vector2(52, 51), Round, new Color(1, .93f, .71f));
            Image(keys[i], "Top Highlight", new Vector2(0, 23), new Vector2(39, 2), Round, new Color(1, 1, .9f, .8f));
            Label(keys[i], "Letter", new Vector2(0, 1), new Vector2(49, 49), font, labels[i], 32, new Color(.25f, .19f, .09f));
            var button = Ensure<UI.KeyboardDemoButton>(keys[i].gameObject);
            var buttonSo = new SerializedObject(button);
            buttonSo.FindProperty("_direction").enumValueIndex = i;
            buttonSo.FindProperty("_face").objectReferenceValue = keys[i].Find("Face").GetComponent<UnityEngine.UI.Image>();
            buttonSo.ApplyModifiedPropertiesWithoutUndo();
        }
        var touch = Rect(panel, "Touch Demo", new Vector2(-215, 0), new Vector2(180, 180));
        var touchDemo = Ensure<UI.TouchInstructionDemo>(touch.gameObject);
        Image(touch, "Shadow", new Vector2(0, -5), new Vector2(164, 164), Circle, new Color(0, 0, 0, .4f));
        Image(touch, "Gold Ring", Vector2.zero, new Vector2(164, 164), Circle, Gold);
        Image(touch, "Inner Rim", Vector2.zero, new Vector2(150, 150), Circle, new Color(.48f, .31f, .08f));
        Image(touch, "Green Well", Vector2.zero, new Vector2(143, 143), Circle, new Color(.055f, .24f, .14f));
        var ripple = Rect(touch, "Touch Ripple", Vector2.zero, new Vector2(125, 125));
        Image(ripple, "Ring", Vector2.zero, new Vector2(125, 125), Circle, new Color(.7f, 1, .48f));
        Image(ripple, "Interior", Vector2.zero, new Vector2(119, 119), Circle, new Color(.055f, .24f, .14f));
        var rippleGroup = Group(ripple.gameObject);
        var knob = Rect(touch, "Knob", Vector2.zero, new Vector2(73, 73));
        Image(knob, "Depth", new Vector2(0, -5), new Vector2(75, 75), Circle, new Color(.3f, .16f, .04f));
        Image(knob, "Rim", Vector2.zero, new Vector2(73, 73), Circle, Gold);
        Image(knob, "Face", new Vector2(0, 2), new Vector2(62, 62), Circle, new Color(.86f, .55f, .22f));
        Image(knob, "Highlight", new Vector2(-9, 16), new Vector2(22, 9), Circle, new Color(1, .85f, .5f, .6f));
        var finger = Image(touch, "Finger", new Vector2(22, -32), new Vector2(86, 86), Import(Art + "Finger.png"), new Color(1, 1, 1, .8f)).rectTransform;
        var success = Rect(panel, "Success", new Vector2(-215, 0), new Vector2(145, 145));
        StyleSuccess(success);
        var successGroup = Group(success.gameObject); success.gameObject.SetActive(false);
        var track = Image(panel, "Travel Track", new Vector2(115, -69), new Vector2(315, 8), Round, new Color(.015f, .07f, .035f));
        var progress = Image(track.transform, "Fill", Vector2.zero, new Vector2(315, 8), Level01GuidanceRepair.SolidSprite(), new Color(.55f, .92f, .2f));
        progress.type = UnityEngine.UI.Image.Type.Filled; progress.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal; progress.fillAmount = 0;
        var glint = Rect(panel, "Frame Glint", new Vector2(-326, 94), new Vector2(32, 32));
        Image(glint, "Horizontal", Vector2.zero, new Vector2(35, 3), Round, Cream);
        Image(glint, "Vertical", Vector2.zero, new Vector2(3, 35), Round, Cream);
        Image(glint, "Core", Vector2.zero, new Vector2(8, 8), Circle, Color.white);
        var glintGroup = Group(glint.gameObject);
        var so = new SerializedObject(intro);
        Set(so, "_card", panel); Set(so, "_keyboard", keyboard.gameObject); Set(so, "_touch", touch.gameObject);
        Set(so, "_text", instruction); Set(so, "_group", group);
        Set(so, "_keyboardDemo", keyboardDemo); Set(so, "_touchDemo", touchDemo);
        Set(so, "_success", success); Set(so, "_successGroup", successGroup);
        Set(so, "_glint", glint); Set(so, "_glintGroup", glintGroup); Set(so, "_progress", progress);
        var touchSo = new SerializedObject(touchDemo);
        Set(touchSo, "_knob", knob); Set(touchSo, "_finger", finger);
        Set(touchSo, "_ripple", ripple); Set(touchSo, "_rippleGroup", rippleGroup);
        touchSo.ApplyModifiedPropertiesWithoutUndo();
        so.ApplyModifiedPropertiesWithoutUndo();
        touch.gameObject.SetActive(false); keyboard.gameObject.SetActive(true); panel.gameObject.SetActive(true);
        foreach (var graphic in panel.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) graphic.raycastTarget = false;
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("Movement tutorial artwork and animation references installed in Level01.");
    }
    static void StyleSuccess(RectTransform success)
    {
        // Keep legacy objects for serialized compatibility, but render a single seamless badge.
        foreach (Transform child in success) child.gameObject.SetActive(false);
        var badge = Image(success, "Badge", Vector2.zero, new Vector2(145, 145), Import(Art + "SuccessBadge.png"), Color.white);
        badge.preserveAspect = true;
        badge.gameObject.SetActive(true);
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Repair Tutorial Success Badge %#F3")]
    public static void RepairSuccessBadge()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Game/Scenes/Level01.unity") throw new Exception("Open Level01 in Edit Mode");
        var intro = Object.FindObjectOfType<UI.MovementIntroduction>();
        var success = (RectTransform)intro.transform.Find("Movement Introduction/Success");
        Undo.RegisterFullObjectHierarchyUndo(success.gameObject, "Repair tutorial success badge");
        StyleSuccess(success);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Tutorial success badge repaired and Level01 saved.");
    }
    [MenuItem("Tools/Lumberjack/Level01 Objectives/Validate Animated Movement Tutorial %#F4")]
    public static void Validate()
    {
        if (!EditorApplication.isPlaying) throw new Exception("Enter Play Mode first");
        var intro = Object.FindObjectOfType<UI.MovementIntroduction>();
        var mover = Object.FindObjectOfType<Controller.Mover>();
        var area = Object.FindObjectOfType<Controller.JoystickArea>();
        var panel = intro.transform.Find("Movement Introduction");
        var keys = new[] { "W", "A", "S", "D" }.Select(n => (RectTransform)panel.Find("Keyboard/" + n)).ToArray();
        var knob = (RectTransform)panel.Find("Touch Demo/Knob");
        Vector2[] initialKeys = keys.Select(k => k.anchoredPosition).ToArray();
        Vector2 initialKnob = knob.anchoredPosition;
        bool keyAnimated = false, knobAnimated = false, completed = false;
        string folder = "Temp/MovementTutorialValidation";
        Directory.CreateDirectory(folder);
        if (panel.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).Any(g => g.raycastTarget)) throw new Exception("Tutorial blocks input");
        if (mover.UsesJoystick || !panel.Find("Keyboard").gameObject.activeSelf) throw new Exception("Desktop presentation failed");
        ScreenCapture.CaptureScreenshot(folder + "/desktop.png");
        var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        double started = EditorApplication.timeSinceStartup;
        int phase = 0;
        EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            if (!EditorApplication.isPlaying || !intro)
            {
                EditorApplication.update -= tick;
                Controller.MovementDevice.EditorTouchOverride = null;
                return;
            }
            double elapsed = EditorApplication.timeSinceStartup - started;
            if (phase == 0)
            {
                for (int i = 0; i < keys.Length; i++) keyAnimated |= Vector2.Distance(keys[i].anchoredPosition, initialKeys[i]) > .1f;
                if (elapsed < 1) return;
                Controller.MovementDevice.EditorTouchOverride = true;
                mover.RefreshInputMode(); area.RefreshDeviceMode(); intro.RefreshDevice();
                phase = 1;
            }
            if (phase == 1)
            {
                knobAnimated |= Vector2.Distance(knob.anchoredPosition, initialKnob) > 1;
                if (elapsed < 2.2) return;
                ScreenCapture.CaptureScreenshot(folder + "/mobile.png");
                pointer.position = new Vector2(Screen.width * .35f, Screen.height * .35f);
                area.OnPointerDown(pointer); pointer.position += Vector2.right * 100; area.OnDrag(pointer);
                phase = 2;
            }
            if (phase == 2 && intro.IsComplete)
            {
                area.OnPointerUp(pointer);
                completed = panel.Find("Success").gameObject.activeSelf;
                if (elapsed > 2.9) { ScreenCapture.CaptureScreenshot(folder + "/complete.png"); phase = 3; }
            }
            if (elapsed < 6.5) return;
            EditorApplication.update -= tick;
            area.OnPointerUp(pointer);
            bool touch = mover.UsesJoystick && area.GetComponent<UnityEngine.UI.Graphic>().raycastTarget;
            Controller.MovementDevice.EditorTouchOverride = null;
            mover.RefreshInputMode(); area.RefreshDeviceMode(); intro.RefreshDevice();
            string result = $"key animation={keyAnimated}; joystick animation={knobAnimated}; touch mode={touch}; completed with check={completed}; hidden={!intro.IsVisible}; nonblocking=true";
            File.WriteAllText(folder + "/result.txt", result);
            if (!keyAnimated || !knobAnimated || !touch || !completed || intro.IsVisible) Debug.LogError("Movement tutorial validation FAILED: " + result);
            else Debug.Log("Movement tutorial validation PASS: " + result);
        };
        EditorApplication.update += tick;
    }
    static void Set(SerializedObject so, string name, Object value) => so.FindProperty(name).objectReferenceValue = value;
    static void Array(SerializedObject so, string name, Object[] values)
    {
        var p = so.FindProperty(name); p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
