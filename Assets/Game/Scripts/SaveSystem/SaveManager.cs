using System;
using System.IO;
using Levels;
using UnityEngine;
using YG;

namespace SaveSystem
{
    [DefaultExecutionOrder(-1000)]
    public sealed class SaveManager : MonoBehaviour
    {
        private string _filePath;
        private string _playerKey;
        private bool _changedBeforeSync;

        public static SaveManager Instance { get; private set; }
        public GameSaveData Data { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            DontDestroyOnLoad(gameObject);

            _filePath = Path.Combine(Application.persistentDataPath, "save.json");

            Data = ReadLocal(_filePath) ?? new GameSaveData();

            LevelProgressService.Initialize(this);
        }

        private void OnEnable()
        {
            if (Instance != this)
            {
                return;
            }

            YG2.onGetSDKData += OnSdkDataReceived;

            OnSdkDataReceived();
        }

        private void OnDisable()
        {
            YG2.onGetSDKData -= OnSdkDataReceived;
        }

        public void Save()
        {
            File.WriteAllText(_filePath, JsonUtility.ToJson(Data));
            if (_playerKey == null || !YG2.isSDKEnabled)
            {
                _changedBeforeSync = true;
                return;
            }

            YG2.saves.LumberjackPlayerKey = _playerKey;
            YG2.saves.LumberjackProgress = Data;

            YG2.SaveProgress();
        }

        [ContextMenu("ResetProgress")]
        public void ResetProgress()
        {
            Data = new GameSaveData();
            Save();
            LevelProgressService.NotifyProgressChanged();
        }

        private static GameSaveData ReadLocal(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<GameSaveData>(File.ReadAllText(path));
            }
            catch (ArgumentException exception)
            {
                Debug.LogWarning($"Could not read level progress: {exception.Message}");
                return null;
            }
        }

        private void OnSdkDataReceived()
        {
            if (!YG2.isSDKEnabled || YG2.saves == null)
            {
                return;
            }

            string key = YG2.player.auth && !string.IsNullOrEmpty(YG2.player.id)
                ? "player-" + Uri.EscapeDataString(YG2.player.id)
                : "guest";
            string legacyPath = Path.Combine(Application.persistentDataPath, "save.json");
            bool migrate = _playerKey == null && File.Exists(legacyPath);
            _filePath = Path.Combine(Application.persistentDataPath, "progress-" + key + ".json");

            GameSaveData cloud = YG2.saves.LumberjackPlayerKey == key ? YG2.saves.LumberjackProgress : null;
            GameSaveData local = ReadLocal(_filePath);
            GameSaveData progress = cloud ?? local ?? (migrate ? Data : new GameSaveData());
            string previous = cloud == null ? null : JsonUtility.ToJson(cloud);
            progress.MergeCompletedLevels(local);
            if (migrate || _changedBeforeSync)
            {
                progress.MergeCompletedLevels(Data);
                if (_changedBeforeSync)
                {
                    progress.CurrentLevelIndex = Data.CurrentLevelIndex;
                }
            }

            _changedBeforeSync = false;
            _playerKey = key;
            Data = progress;
            string json = JsonUtility.ToJson(Data);
            File.WriteAllText(_filePath, json);
            if (json != previous && (cloud != null || migrate || local != null || Data.Levels.Count > 0))
            {
                YG2.saves.LumberjackPlayerKey = key;
                YG2.saves.LumberjackProgress = Data;
                YG2.SaveProgress();
            }

            if (migrate)
            {
                File.Copy(legacyPath, legacyPath + ".migrated", true);
                File.Delete(legacyPath);
            }

            LevelProgressService.NotifyProgressChanged();
        }
    }
}
