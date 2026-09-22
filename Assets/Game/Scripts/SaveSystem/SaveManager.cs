using System.IO;

using UnityEngine;

namespace SaveSystem
{
    public sealed class SaveManager : MonoBehaviour
    {
        private const string SaveFileName = "save.json";

        private GameSaveData _data;

        public static SaveManager Instance { get; private set; }

        public GameSaveData Data => _data;

        private string FilePath =>
            Path.Combine(
                Application.persistentDataPath,
                SaveFileName);

        private void Awake()
        {
            if (Instance != null &&
                Instance != this)
            {
                Destroy(gameObject);

                return;
            }

            Instance = this;

            DontDestroyOnLoad(
                gameObject);

            Load();
        }

        public void Save()
        {
            string json =
                JsonUtility.ToJson(
                    _data,
                    prettyPrint: true);

            File.WriteAllText(
                FilePath,
                json);
        }

        [ContextMenu("ResetProgress")]
        public void ResetProgress()
        {
            _data =
                new GameSaveData();

            Save();
        }

        private void Load()
        {
            if (File.Exists(FilePath))
            {
                string json =
                    File.ReadAllText(
                        FilePath);

                _data =
                    JsonUtility.FromJson<GameSaveData>(
                        json);
            }

            _data ??=
                new GameSaveData();
        }
    }
}