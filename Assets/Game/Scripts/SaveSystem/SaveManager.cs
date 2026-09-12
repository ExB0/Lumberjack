using System.IO;
using UnityEngine;

namespace SaveSystem
{
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        private const string FileName = "save.json";

        private GameSaveData _data;
        public GameSaveData Data => _data;

        private string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Load();
        }

        public void Save()
        {
            string json = JsonUtility.ToJson(_data, prettyPrint: true);
            File.WriteAllText(FilePath, json);
        }

        private void Load()
        {
            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                _data = JsonUtility.FromJson<GameSaveData>(json);
            }

            _data ??= new GameSaveData();
        }

        public void ResetProgress()
        {
            _data = new GameSaveData();
            Save();
        }
    }
}