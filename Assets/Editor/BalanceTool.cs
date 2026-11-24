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

    private List<MonoBehaviour> _respawnPoints = new List<MonoBehaviour>();
    private Dictionary<MonoBehaviour, SerializedObject> _respawnSerializedObjects = new Dictionary<MonoBehaviour, SerializedObject>();

    private Dictionary<UnloadZone, SerializedObject> _zoneSerializedObjects = new Dictionary<UnloadZone, SerializedObject>();

    [MenuItem("Tools/Balance Tool")]
    public static void ShowWindow()
    {
        GetWindow<BalanceTool>("Balance Tool");
    }

    private void OnGUI()
    {
        GUILayout.Space(10);

        if (GUILayout.Button("Сканировать сцену", GUILayout.Height(30)))
        {
            ScanScene();
        }

        GUILayout.Space(10);

        _scrollPos = GUILayout.BeginScrollView(_scrollPos);

        GUILayout.Label("1. Ресурсы на сцене (Всего объектов):", EditorStyles.boldLabel);
        if (_sceneResources.Count == 0)
        {
            GUILayout.Label("Ресурсы не найдены. Нажмите 'Сканировать сцену'.");
        }
        else
        {
            foreach (var res in _sceneResources)
            {
                GUILayout.Label($"- {res.Key}: {res.Value} шт.");
            }
        }

        GUILayout.Space(20);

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

        GUILayout.Label("3. Задержка возрождения (Respawn Delay):", EditorStyles.boldLabel);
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

                SerializedProperty delayProp = so.FindProperty("_respawnDelay");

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
                    GUILayout.Label($"У {respawn.name} не найдено поле _respawnDelay");
                }
            }
        }

        GUILayout.EndScrollView();
    }

    private void ScanScene()
    {
        _sceneResources.Clear();
        _zones.Clear();
        _zoneSerializedObjects.Clear();
        _respawnPoints.Clear();
        _respawnSerializedObjects.Clear();

        var allResources = FindObjectsOfType<Resource>(true);
        foreach (var res in allResources)
        {
            string lootName = res.Config.LootType.ToString();

            if (_sceneResources.ContainsKey(lootName))
                _sceneResources[lootName]++;
            else
                _sceneResources[lootName] = 1;
        }

        _zones = FindObjectsOfType<UnloadZone>(true).ToList();

        var allRespawnPoints = FindObjectsOfType<ResourceRespawnPoint>(true);
        _respawnPoints.AddRange(allRespawnPoints);
    }
}