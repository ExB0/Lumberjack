using System;
using System.Collections.Generic;
using System.IO;

using UnityEngine;

namespace SaveSystem
{
    [DefaultExecutionOrder(-1000)]
    public class SaveManager : MonoBehaviour
    {
        private const string SaveKey = "Lumberjack.Progress.v1";

        private static SaveManager _instance;

        private GameSaveData _data;

        public static SaveManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindObjectOfType<SaveManager>();

                if (_instance == null)
                {
                    GameObject saveObject = new(nameof(SaveManager));
                    _instance = saveObject.AddComponent<SaveManager>();
                }

                _instance.Load();

                return _instance;
            }
        }

        public GameSaveData Data
        {
            get
            {
                Load();
                return _data;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;

            DontDestroyOnLoad(gameObject);
            Load();
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        public void Save()
        {
            Load();

            try
            {
                string json = JsonUtility.ToJson(_data);

                UnityEngine.PlayerPrefs.SetString(SaveKey, json);
                UnityEngine.PlayerPrefs.Save();
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"Ошибка сохранения прогресса: {exception.Message}");
            }
        }

        [ContextMenu("Reset Progress")]
        public void ResetProgress()
        {
            _data = new GameSaveData();

            Save();

            Levels.LevelProgressService.NotifyProgressChanged();
            Debug.Log("Прогресс полностью сброшен.");
        }

        private void Load()
        {
            if (_data != null)
                return;

            try
            {
                string json = UnityEngine.PlayerPrefs.GetString(
                    SaveKey, string.Empty);

                if (string.IsNullOrWhiteSpace(json))
                {
                    string oldSavePath = Path.Combine(
                        Application.persistentDataPath, "save.json");

                    if (File.Exists(oldSavePath))
                        json = File.ReadAllText(oldSavePath);
                }

                if (!string.IsNullOrWhiteSpace(json))
                    _data = JsonUtility.FromJson<GameSaveData>(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Ошибка загрузки прогресса: {exception.Message}");
            }

            _data ??= new GameSaveData();
            _data.Levels ??= new List<LevelSaveEntry>();

            _data.Levels.RemoveAll(entry =>
                entry == null || entry.LevelIndex < 1);

            _data.CurrentLevelIndex = Mathf.Max(
                1, _data.CurrentLevelIndex);
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
        }
    }
}