using System;
using UnityEngine;

namespace SaveSystem
{
    [Serializable]
    public sealed class LevelSaveEntry
    {
#if NJSON_STORAGE_YG2
        [Newtonsoft.Json.JsonProperty]
#endif
        [SerializeField] private int LevelIndex;
#if NJSON_STORAGE_YG2
        [Newtonsoft.Json.JsonProperty]
#endif
        [SerializeField] private bool Completed;
#if NJSON_STORAGE_YG2
        [Newtonsoft.Json.JsonProperty]
#endif
        [SerializeField] private int Score;

        internal int Index
        {
            get => LevelIndex;
            set => LevelIndex = value;
        }

        internal bool IsCompleted
        {
            get => Completed;
            set => Completed = value;
        }

        internal int BestScore
        {
            get => Score;
            set => Score = value;
        }

    }
}