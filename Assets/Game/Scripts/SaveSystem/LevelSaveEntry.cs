using System;

namespace SaveSystem
{
    [Serializable]
    public class LevelSaveEntry
    {
        public int LevelIndex;
        public bool Completed;
        public int Score;
    }
}