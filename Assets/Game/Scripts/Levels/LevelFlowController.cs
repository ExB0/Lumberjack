using UnityEngine;
using UnityEngine.SceneManagement;
using YG;

namespace Levels
{
    public class LevelFlowController : MonoBehaviour
    {
        [SerializeField] private LevelCatalog _catalog;

        public void RestartCurrentLevel()
        {
            YG2.PauseGame(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void LoadNextLevel()
        {
            int currentIndex = LevelProgressService.GetCurrentLevelIndex();
            var next = _catalog.GetByIndex(currentIndex + 1);

            if (next == null)
            {
                Debug.Log("Следующего уровня нет — это был последний");
                return;
            }

            YG2.PauseGame(false);
            LevelProgressService.SetCurrentLevelIndex(next.Index);
            LevelSceneLoader.Load(next);
        }

        public void LoadMainMenu()
        {
            YG2.PauseGame(false);
            SceneManager.LoadScene("MainMenu");
        }

        public void LoadLevel(LevelDefinition level)
        {
            if (level == null) return;

            YG2.PauseGame(false);
            LevelProgressService.SetCurrentLevelIndex(level.Index);
            LevelSceneLoader.Load(level);
        }
    }
}
