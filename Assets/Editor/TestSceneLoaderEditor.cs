using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

[CustomEditor(typeof(TestSceneLoader))]
public class TestSceneLoaderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // Обновляем данные инспектора
        serializedObject.Update();

        // Получаем список всех сцен, добавленных в Build Settings
        var buildScenes = EditorBuildSettings.scenes
            .Where(s => s.enabled) // Берем только включенные
            .Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path))
            .ToList();

        // Формируем список для выпадающего меню
        List<string> options = new List<string> { "--- Отключено (Играть как обычно) ---" };
        options.AddRange(buildScenes);

        // Получаем текущее значение из скрипта
        SerializedProperty sceneProp = serializedObject.FindProperty("_sceneToLoad");

        int currentIndex = options.IndexOf(sceneProp.stringValue);
        if (currentIndex == -1) currentIndex = 0; // Если сцены нет в списке, ставим "Отключено"

        // Рисуем выпадающий список
        EditorGUI.BeginChangeCheck();
        int newIndex = EditorGUILayout.Popup("Тестовая сцена", currentIndex, options.ToArray());

        if (EditorGUI.EndChangeCheck())
        {
            // Если выбрали "Отключено", пишем пустую строку, иначе - имя сцены
            sceneProp.stringValue = newIndex == 0 ? "" : options[newIndex];
        }

        // Рисуем поле задержки
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_delay"));

        // Применяем изменения
        serializedObject.ApplyModifiedProperties();
    }
}