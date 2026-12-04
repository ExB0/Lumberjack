using UnityEngine.SceneManagement;

namespace Levels
{
    public static class LevelSceneLoader
    {
        public static void Load(LevelDefinition level)
        {
            if (level == null)
            {
                return;
            }

            SceneManager.LoadScene(level.SceneName);
        }
    }
}