using System;

namespace SaveSystem
{
    [Serializable]
    public sealed class LevelSaveEntry
    {
        public int LevelIndex;
        public bool Completed;
        public int Score;
    }
}