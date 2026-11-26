using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using UnloadingArea;
using GameResources;

public class BalanceTool : EditorWindow
{
    private Vector2 _scrollPos;
    private Dictionary<string, int> _sceneResources = new Dictionary<string, int>();
    private List<UnloadZone> _zones = new List<UnloadZone>();

    private List<ResourceRespawnPoint> _respawnPoints = new List<ResourceRespawnPoint>();
    private Dictionary<Object, SerializedObject> _respawnSerializedObjects = new Dictionary<Object, SerializedObject>();

    private Dictionary<UnloadZone, SerializedObject> _zoneSerializedObjects = new Dictionary<UnloadZone, SerializedObject>();

    // === Группировка точек респавна по _config ресурса-ребёнка ===
    private class RespawnGroup
    {
        public ScriptableObject config;      // только ключ группировки, НЕ меняем его
        public string configName;
        public List<ResourceRespawnPoint> points = new List<ResourceRespawnPoint>();
        public float batchValue;             // новое значение, применяемое ко всей группе
    }
    private List<RespawnGroup> _respawnGroups = new List<RespawnGroup>();
    private const string RespawnDelayField = "_respawnDelay"; // поле времени на ResourceRespawnPoint

    [MenuItem("Tools/Balance Tool")]
    public static void ShowWindow()
    {
        GetWindow<BalanceTool>("Balance Tool");
    }

    private void OnGUI()
    {
        GUILayout.Space(10);
        if (GUILayout.Button("Сканировать сцену", GUILayout.Height(30)))
            ScanScene();

        GUILayout.Space(10);
        _scrollPos = GUILayout.BeginScrollView(_scrollPos);

        // 1. Ресурсы на сцене
        GUILayout.Label("1. Ресурсы на сцене (Всего объектов):", EditorStyles.boldLabel);
        if (_sceneResources.Count == 0)
            GUILayout.Label("Ресурсы не найдены. Нажмите 'Сканировать сцену'.");
        else
            foreach (var res in _sceneResources)
                GUILayout.Label($"- {res.Key}: {res.Value} шт.");

        GUILayout.Space(20);

        // 2. Зоны
        GUILayout.Label("2. Требования зон (UnloadZone):", EditorStyles.boldLabel);
        if (_zones.Count == 0)
        {
            GUILayout.Label("Зоны не найдены.");
        }
        else
        {
            foreach (var zone in _zones)
            {
                if (zone == null) continue;
                GUILayout.BeginVertical("box");
                GUILayout.Label($"Зона: {zone.name}", EditorStyles.boldLabel);

                var listSupplies = zone.GetComponent<ListNecessarySupplies>();
                if (listSupplies != null)
                {
                    if (!_zoneSerializedObjects.ContainsKey(zone))
                        _zoneSerializedObjects[zone] = new SerializedObject(listSupplies);
                    SerializedObject so = _zoneSerializedObjects[zone];
                    so.Update();
                    SerializedProperty reqsProp = so.FindProperty("_requirements");
                    if (reqsProp == null) reqsProp = so.FindProperty("Requirements");
                    if (reqsProp != null && reqsProp.isArray)
                    {
                        for (int i = 0; i < reqsProp.arraySize; i++)
                        {
                            SerializedProperty element = reqsProp.GetArrayElementAtIndex(i);
                            SerializedProperty lootTypeProp = element.FindPropertyRelative("_lootType");
                            SerializedProperty amountProp = element.FindPropertyRelative("_requiredAmount");
                            if (lootTypeProp != null && amountProp != null)
                            {
                                GUILayout.BeginHorizontal();
                                string lootName = lootTypeProp.enumDisplayNames[lootTypeProp.enumValueIndex];
                                GUILayout.Label($"Нужно {lootName}:", GUILayout.Width(120));
                                amountProp.intValue = EditorGUILayout.IntField(amountProp.intValue);
                                GUILayout.EndHorizontal();
                            }
                        }
                        so.ApplyModifiedProperties();
                    }
                }
                if (GUILayout.Button("Выделить зону в Hierarchy", GUILayout.Width(200)))
                    Selection.activeGameObject = zone.gameObject;
                GUILayout.EndVertical();
                GUILayout.Space(5);
            }
        }

        GUILayout.Space(20);

        // 3. Respawn Delay — индивидуально (как было)
        GUILayout.Label("3. Задержка возрождения (по точкам, индивидуально):", EditorStyles.boldLabel);
        if (_respawnPoints.Count == 0)
        {
            GUILayout.Label("Точки возрождения не найдены.");
        }
        else
        {
            foreach (var respawn in _respawnPoints)
            {
                if (respawn == null) continue;
                if (!_respawnSerializedObjects.ContainsKey(respawn))
                    _respawnSerializedObjects[respawn] = new SerializedObject(respawn);
                SerializedObject so = _respawnSerializedObjects[respawn];
                so.Update();
                SerializedProperty delayProp = so.FindProperty(RespawnDelayField);
                if (delayProp != null)
                {
                    GUILayout.BeginHorizontal("box");
                    GUILayout.Label($"{respawn.name}:", GUILayout.Width(150));
                    delayProp.floatValue = EditorGUILayout.FloatField(delayProp.floatValue);
                    if (GUILayout.Button("Выделить", GUILayout.Width(70)))
                        Selection.activeGameObject = respawn.gameObject;
                    GUILayout.EndHorizontal();
                    so.ApplyModifiedProperties();
                }
                else
                {
                    GUILayout.Label($"У {respawn.name} не найдено поле {RespawnDelayField}");
                }
            }
        }

        GUILayout.Space(20);

        // 4. Respawn Delay — по группам, сгруппировано по конфигу
        GUILayout.Label("4. Время спавна — группы по конфигу ресурса:", EditorStyles.boldLabel);
        if (_respawnGroups.Count == 0)
        {
            GUILayout.Label("Группы не найдены. Нажмите 'Сканировать сцену'.");
        }
        else
        {
            foreach (var group in _respawnGroups)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Label($"{group.configName}  —  {group.points.Count} точ(ки/ек)",
                    EditorStyles.boldLabel);

                var delays = group.points.Select(GetRespawnDelay).ToList();
                float first = delays.Count > 0 ? delays[0] : 0f;
                bool allSame = delays.All(d => Mathf.Approximately(d, first));

                if (allSame)
                    GUILayout.Label($"Текущее: {first}");
                else
                    GUILayout.Label($"Текущее: разные ({string.Join(", ", delays.Select(d => d.ToString()))})");

                GUILayout.BeginHorizontal();
                GUILayout.Label("Новое значение:", GUILayout.Width(120));
                group.batchValue = EditorGUILayout.FloatField(group.batchValue);
                if (GUILayout.Button("Применить ко всем в группе", GUILayout.Width(220)))
                {
                    foreach (var p in group.points)
                        SetRespawnDelay(p, group.batchValue);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Выделить все точки группы", GUILayout.Width(220)))
                {
                    Selection.objects = group.points
                        .Where(p => p != null)
                        .Select(p => (Object)p.gameObject)
                        .ToArray();
                }
                if (group.config != null && GUILayout.Button("Выделить конфиг", GUILayout.Width(150)))
                    Selection.activeObject = group.config;
                GUILayout.EndHorizontal();

                GUILayout.EndVertical();
                GUILayout.Space(5);
            }
        }

        GUILayout.EndScrollView();
    }

    private float GetRespawnDelay(ResourceRespawnPoint point)
    {
        if (point == null) return 0f;
        var so = new SerializedObject(point);
        var prop = so.FindProperty(RespawnDelayField);
        return prop != null ? prop.floatValue : 0f;
    }

    private void SetRespawnDelay(ResourceRespawnPoint point, float value)
    {
        if (point == null) return;
        var so = new SerializedObject(point);
        var prop = so.FindProperty(RespawnDelayField);
        if (prop != null)
        {
            prop.floatValue = value;
            so.ApplyModifiedProperties();
        }
    }

    private void ScanScene()
    {
        _sceneResources.Clear();
        _zones.Clear();
        _zoneSerializedObjects.Clear();
        _respawnPoints.Clear();
        _respawnSerializedObjects.Clear();
        _respawnGroups.Clear();

        // Ресурсы на сцене
        var allResources = FindObjectsOfType<Resource>(true);
        foreach (var res in allResources)
        {
            string lootName = res.Config.LootType.ToString();
            if (_sceneResources.ContainsKey(lootName))
                _sceneResources[lootName]++;
            else
                _sceneResources[lootName] = 1;
        }

        // Зоны
        _zones = FindObjectsOfType<UnloadZone>(true).ToList();

        // Все точки респавна
        var allRespawnPoints = FindObjectsOfType<ResourceRespawnPoint>(true);
        _respawnPoints.AddRange(allRespawnPoints);

        // Группируем точки по _config ресурса-ребёнка.
        // Сам _config НЕ трогаем — он ключ группировки.
        var byConfig = new Dictionary<ScriptableObject, RespawnGroup>();
        foreach (var point in allRespawnPoints)
        {
            if (point == null) continue;

            ScriptableObject config = null;
            var resources = point.GetComponentsInChildren<Resource>(true);
            foreach (var r in resources)
            {
                if (r == null) continue;
                var rso = new SerializedObject(r);
                var cp = rso.FindProperty("_config") ?? rso.FindProperty("Config");
                if (cp != null && cp.propertyType == SerializedPropertyType.ObjectReference)
                {
                    config = cp.objectReferenceValue as ScriptableObject;
                    if (config != null) break;
                }
            }

            if (config == null) continue; // без конфига — некуда отнести

            if (!byConfig.TryGetValue(config, out var group))
            {
                group = new RespawnGroup
                {
                    config = config,
                    configName = config.name,
                    batchValue = GetRespawnDelay(point) // стартовое значение = текущее у первой точки
                };
                byConfig[config] = group;
                _respawnGroups.Add(group);
            }
            group.points.Add(point);
        }

        // Сортируем по имени конфига — стабильный порядок в окне
        _respawnGroups = _respawnGroups.OrderBy(g => g.configName).ToList();
    }
}