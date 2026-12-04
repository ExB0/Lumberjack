using SaveSystem;
using UnityEngine;

namespace YG
{
    public partial class SavesYG
    {
#if NJSON_STORAGE_YG2
        [Newtonsoft.Json.JsonProperty]
#endif
        [SerializeField] private string LumberjackPlayerKey;
#if NJSON_STORAGE_YG2
        [Newtonsoft.Json.JsonProperty]
#endif
        [SerializeField] private GameSaveData LumberjackProgress;

        internal string PlayerSaveKey
        {
            get => LumberjackPlayerKey;
            set => LumberjackPlayerKey = value;
        }

        internal GameSaveData PlayerProgress
        {
            get => LumberjackProgress;
            set => LumberjackProgress = value;
        }

    }
}