using System.Collections.Generic;

using Buildings;
using Loot;
using Player;

using TMPro;

using UnityEditor;
using UnityEditor.SceneManagement;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Lumberjack.EditorTools
{
    /// <summary>
    /// Собирает тестовую обвязку улучшения дома вокруг объекта SM_Bld_Tent_Single_01
    /// в открытой сцене: организатор, значок, панель «Home Improvement Board»
    /// и обработчик клика.
    ///
    /// Меню: Tools/Lumberjack/Building Upgrade.
    /// </summary>
    public static class BuildingUpgradeTestSetup
    {
        private const string TentName = "SM_Bld_Tent_Single_01";
        private const string OrganizerName = "House Upgrade (Test)";
        private const string CanvasName = "Home Improvement Board (Test)";
        private const string SelectorName = "Building Upgrade Selector (Test)";

        private const string FontPath =
            "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";

        private const string IconPath =
            "Assets/Hyper_Casual_UI/Sprites/Icons/upgrade.png";

        private const string PresetHouses =
            "Assets/Game/Prefabs/PolygonFantasyKingdom/Prefabs/Buildings/Preset_Houses/";

        private static readonly string[] StagePrefabPaths =
        {
            PresetHouses + "SM_Bld_Preset_Shelter_01_Optimized.prefab",
            PresetHouses + "SM_Bld_Preset_Hut_01_Optimized.prefab",
            PresetHouses + "SM_Bld_Preset_House_01_A_Optimized.prefab"
        };

        private static readonly int[] StageCosts = { 2, 4, 6 };

        [MenuItem("Tools/Lumberjack/Building Upgrade/1. Setup Test On Tent", priority = 40)]
        public static void Setup()
        {
            Scene scene = SceneManager.GetActiveScene();

            if (!scene.IsValid())
            {
                Debug.LogError("Building upgrade: нет открытой сцены.");

                return;
            }

            if (FindInScene(scene, OrganizerName) != null)
            {
                Debug.LogWarning(
                    "Building upgrade: тестовая обвязка уже есть в сцене. " +
                    "Сначала удали её пунктом «2. Remove Test Setup».");

                return;
            }

            GameObject tent = FindInScene(scene, TentName);

            if (tent == null)
            {
                Debug.LogError(
                    $"Building upgrade: в сцене «{scene.name}» не найден объект " +
                    $"«{TentName}». Добавь его в сцену и повтори.");

                return;
            }

            BackpackStacks backpack = Object.FindObjectOfType<BackpackStacks>(true);

            if (backpack == null)
            {
                Debug.LogError(
                    "Building upgrade: на сцене нет BackpackStacks. " +
                    "Дом нельзя будет улучшать — стоимость не с чего списывать.");
            }

            Camera camera = Object.FindObjectOfType<Camera>(true);

            int undoGroup = Undo.GetCurrentGroup();

            Undo.IncrementCurrentGroup();

            // 1. Организатор с контейнером визуала.
            Transform buildingsRoot = FindInScene(scene, "LevelSystems/Buildings")?.transform
                                      ?? scene.GetRootGameObjects()[0].transform;

            GameObject organizer = CreateChild(
                buildingsRoot,
                OrganizerName);

            GameObject visualObject = CreateChild(
                organizer.transform,
                "Visual");

            visualObject.transform.SetPositionAndRotation(
                tent.transform.position,
                tent.transform.rotation);

            // 2. Тент переезжает внутрь контейнера и становится первым уровнем.
            Vector3 tentPosition = tent.transform.position;
            Quaternion tentRotation = tent.transform.rotation;

            Undo.SetTransformParent(
                tent.transform,
                visualObject.transform,
                "Reparent tent to upgrade visual");

            tent.transform.SetPositionAndRotation(tentPosition, tentRotation);

            EnsureCollider(tent);

            // 3. Сам апгрейд.
            UpgradableBuilding building = Undo.AddComponent<UpgradableBuilding>(organizer);

            float hintHeight = GetHeight(tent) + 1.5f;

            SerializedObject buildingObject = new SerializedObject(building);
            buildingObject.FindProperty("_backpack").objectReferenceValue = backpack;
            buildingObject.FindProperty("_buildZone").objectReferenceValue = null;
            buildingObject.FindProperty("_visualRoot").objectReferenceValue = visualObject.transform;
            buildingObject.FindProperty("_destroyPreviousVisual").boolValue = true;

            SerializedProperty stages = buildingObject.FindProperty("_stages");
            stages.arraySize = StagePrefabPaths.Length;

            for (int i = 0; i < StagePrefabPaths.Length; i++)
            {
                SerializedProperty stage = stages.GetArrayElementAtIndex(i);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StagePrefabPaths[i]);

                if (prefab == null)
                {
                    Debug.LogWarning($"Building upgrade: не найден префаб {StagePrefabPaths[i]}");
                }

                stage.FindPropertyRelative("_lootType").enumValueIndex = (int)LootType.Wood;
                stage.FindPropertyRelative("_amount").intValue = StageCosts[i];
                stage.FindPropertyRelative("_prefab").objectReferenceValue = prefab;
            }

            buildingObject.ApplyModifiedPropertiesWithoutUndo();

            // 4. Значок над домом.
            GameObject hintObject = CreateChild(organizer.transform, "Upgrade Hint");
            hintObject.transform.position = tentPosition + Vector3.up * hintHeight;
            hintObject.transform.localScale = Vector3.one * 0.7f;

            SpriteRenderer hintRenderer = Undo.AddComponent<SpriteRenderer>(hintObject);
            hintRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);

            if (hintRenderer.sprite == null)
            {
                Debug.LogWarning($"Building upgrade: не удалось загрузить спрайт {IconPath}");
            }

            BuildingUpgradeHint hint = Undo.AddComponent<BuildingUpgradeHint>(hintObject);

            SerializedObject hintObjectSerialized = new SerializedObject(hint);
            hintObjectSerialized.FindProperty("_building").objectReferenceValue = building;
            hintObjectSerialized.FindProperty("_icon").objectReferenceValue = hintObject;
            hintObjectSerialized.FindProperty("_camera").objectReferenceValue = camera;
            hintObjectSerialized.ApplyModifiedPropertiesWithoutUndo();

            // 5. Панель.
            BuildingUpgradeBoard board = CreateBoard(scene, camera);

            // 6. Обработчик клика по дому.
            GameObject selectorObject = new GameObject(SelectorName);
            Undo.RegisterCreatedObjectUndo(selectorObject, "Create upgrade selector");
            selectorObject.transform.SetParent(organizer.transform, false);

            BuildingUpgradeSelector selector =
                Undo.AddComponent<BuildingUpgradeSelector>(selectorObject);

            SerializedObject selectorSerialized = new SerializedObject(selector);
            selectorSerialized.FindProperty("_board").objectReferenceValue = board;
            selectorSerialized.FindProperty("_camera").objectReferenceValue = camera;
            selectorSerialized.FindProperty("_raycastMask").intValue = ~0;
            selectorSerialized.ApplyModifiedPropertiesWithoutUndo();

            Undo.CollapseUndoOperations(undoGroup);

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeObject = organizer;

            Debug.Log(
                "Building upgrade: тест собран. " +
                $"Тент — 1-й уровень, дальше {StagePrefabPaths.Length} улучшения " +
                $"({string.Join(", ", StageCosts)} дерева). " +
                "Сохрани сцену (Ctrl+S) и нажми Play: собери дерево, появится значок, " +
                "клик по тенту откроет панель.");
        }

        [MenuItem("Tools/Lumberjack/Building Upgrade/2. Remove Test Setup", priority = 41)]
        public static void RemoveSetup()
        {
            Scene scene = SceneManager.GetActiveScene();

            if (!scene.IsValid())
            {
                return;
            }

            int undoGroup = Undo.GetCurrentGroup();

            Undo.IncrementCurrentGroup();

            GameObject organizer = FindInScene(scene, OrganizerName);

            if (organizer != null)
            {
                Transform visual = organizer.transform.Find("Visual");
                Transform tent = visual != null ? visual.Find(TentName) : null;

                if (tent != null)
                {
                    Transform buildingsRoot =
                        FindInScene(scene, "LevelSystems/Buildings")?.transform
                        ?? scene.GetRootGameObjects()[0].transform;

                    Undo.SetTransformParent(
                        tent,
                        buildingsRoot,
                        "Restore tent");
                }

                Undo.DestroyObjectImmediate(organizer);
            }

            DestroyByName(scene, CanvasName);
            DestroyByName(scene, SelectorName);

            Undo.CollapseUndoOperations(undoGroup);

            EditorSceneManager.MarkSceneDirty(scene);

            Debug.Log("Building upgrade: тестовая обвязка удалена, тент возвращён на место.");
        }

        private static BuildingUpgradeBoard CreateBoard(
            Scene scene,
            Camera camera)
        {
            if (Object.FindObjectOfType<EventSystem>(true) == null)
            {
                GameObject eventSystem = new GameObject(
                    "EventSystem",
                    typeof(EventSystem),
                    typeof(StandaloneInputModule));

                Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");
            }

            GameObject canvasObject = new GameObject(
                CanvasName,
                typeof(RectTransform));

            Undo.RegisterCreatedObjectUndo(canvasObject, "Create upgrade board");

            Canvas canvas = Undo.AddComponent<Canvas>(canvasObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = Undo.AddComponent<CanvasScaler>(canvasObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Undo.AddComponent<GraphicRaycaster>(canvasObject);

            RectTransform panel = CreatePanel(canvasObject.transform);

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            TextMeshProUGUI title = CreateText(
                panel, "Title", "Улучшение дома", 52f, font,
                new Vector2(0f, -44f), new Vector2(640f, 70f),
                TextAlignmentOptions.Center);

            TextMeshProUGUI level = CreateText(
                panel, "Level", "Уровень: 1 / 4", 34f, font,
                new Vector2(0f, -128f), new Vector2(640f, 50f),
                TextAlignmentOptions.Center);

            TextMeshProUGUI cost = CreateText(
                panel, "Cost", "Дерево: 0 / 2", 32f, font,
                new Vector2(0f, -186f), new Vector2(640f, 50f),
                TextAlignmentOptions.Center);

            Button upgradeButton = CreateButton(
                panel, "Upgrade", "Улучшить", 36f, font,
                new Vector2(0.5f, 0f), new Vector2(0f, 96f),
                new Vector2(320f, 84f),
                new Color(0.36f, 0.62f, 0.26f, 1f),
                out TextMeshProUGUI upgradeLabel);

            Button closeButton = CreateButton(
                panel, "Close", "X", 34f, font,
                new Vector2(1f, 1f), new Vector2(-52f, -52f),
                new Vector2(64f, 64f),
                new Color(0.55f, 0.25f, 0.22f, 1f),
                out _);

            BuildingUpgradeBoard board = Undo.AddComponent<BuildingUpgradeBoard>(canvasObject);

            SerializedObject serialized = new SerializedObject(board);
            serialized.FindProperty("_root").objectReferenceValue = panel.gameObject;
            serialized.FindProperty("_titleText").objectReferenceValue = title;
            serialized.FindProperty("_levelText").objectReferenceValue = level;
            serialized.FindProperty("_costText").objectReferenceValue = cost;
            serialized.FindProperty("_upgradeLabel").objectReferenceValue = upgradeLabel;
            serialized.FindProperty("_upgradeButton").objectReferenceValue = upgradeButton;
            serialized.FindProperty("_closeButton").objectReferenceValue = closeButton;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            panel.gameObject.SetActive(false);

            return board;
        }

        private static RectTransform CreatePanel(Transform parent)
        {
            GameObject panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(parent, false);

            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(720f, 460f);
            rect.anchoredPosition = Vector2.zero;

            Image image = panel.AddComponent<Image>();
            Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }

            image.color = new Color(0.11f, 0.10f, 0.09f, 0.95f);

            return rect;
        }

        private static TextMeshProUGUI CreateText(
            RectTransform parent,
            string name,
            string content,
            float size,
            TMP_FontAsset font,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);

            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = sizeDelta;
            rect.anchoredPosition = anchoredPosition;

            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();

            if (font != null)
            {
                text.font = font;
            }

            text.text = content;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;

            return text;
        }

        private static Button CreateButton(
            RectTransform parent,
            string name,
            string label,
            float fontSize,
            TMP_FontAsset font,
            Vector2 anchor,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Color color,
            out TextMeshProUGUI labelText)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform));
            buttonObject.transform.SetParent(parent, false);

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = sizeDelta;
            rect.anchoredPosition = anchoredPosition;

            Image image = buttonObject.AddComponent<Image>();
            Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }

            image.color = color;

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;

            GameObject labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(buttonObject.transform, false);

            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            labelText = labelObject.AddComponent<TextMeshProUGUI>();

            if (font != null)
            {
                labelText.font = font;
            }

            labelText.text = label;
            labelText.fontSize = fontSize;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.color = Color.white;
            labelText.raycastTarget = false;

            return button;
        }

        private static GameObject CreateChild(
            Transform parent,
            string name)
        {
            GameObject child = new GameObject(name);

            Undo.RegisterCreatedObjectUndo(child, "Create " + name);

            child.transform.SetParent(parent, false);

            return child;
        }

        private static void EnsureCollider(GameObject target)
        {
            if (target == null ||
                target.GetComponentInChildren<Collider>(true) != null)
            {
                return;
            }

            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);

            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;

            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }

            Transform transform = target.transform;
            Vector3 scale = transform.lossyScale;

            BoxCollider box = Undo.AddComponent<BoxCollider>(target);

            box.center = transform.InverseTransformPoint(bounds.center);
            box.size = new Vector3(
                bounds.size.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
                bounds.size.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)),
                bounds.size.z / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));

            Debug.Log($"Building upgrade: на «{target.name}» добавлен BoxCollider для клика.");
        }

        private static float GetHeight(GameObject target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);

            if (renderers.Length == 0)
            {
                return 2f;
            }

            Bounds bounds = renderers[0].bounds;

            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }

            return bounds.size.y;
        }

        private static void DestroyByName(
            Scene scene,
            string name)
        {
            GameObject target = FindInScene(scene, name);

            if (target != null)
            {
                Undo.DestroyObjectImmediate(target);
            }
        }

        /// <summary>
        /// Ищет объект по имени (или по пути через «/») во всей сцене,
        /// включая выключенные объекты.
        /// </summary>
        private static GameObject FindInScene(
            Scene scene,
            string name)
        {
            if (!scene.IsValid())
            {
                return null;
            }

            bool isPath = name.Contains("/");

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!isPath)
                    {
                        if (transform.name == name)
                        {
                            return transform.gameObject;
                        }

                        continue;
                    }

                    string path = GetPath(transform, scene);

                    if (path != null &&
                        (path == name || path.EndsWith("/" + name, System.StringComparison.Ordinal)))
                    {
                        return transform.gameObject;
                    }
                }
            }

            return null;
        }

        private static string GetPath(
            Transform transform,
            Scene scene)
        {
            List<string> parts = new List<string>();

            Transform current = transform;

            while (current != null)
            {
                parts.Insert(0, current.name);

                if (current.parent == null)
                {
                    break;
                }

                current = current.parent;
            }

            string path = string.Join("/", parts);

            // Отрезаем имя корневой сцены, если Unity добавила его.
            return scene.name != null && path.StartsWith(scene.name + "/")
                ? path.Substring(scene.name.Length + 1)
                : path;
        }
    }
}
