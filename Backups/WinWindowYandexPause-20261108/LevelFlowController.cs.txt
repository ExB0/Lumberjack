using UnityEngine;
using UnityEngine.SceneManagement;

namespace Levels
{
    public class LevelFlowController : MonoBehaviour
    {
        [SerializeField] private LevelCatalog _catalog;

        public void RestartCurrentLevel()
        {
            Time.timeScale = 1f;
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

            Time.timeScale = 1f;
            LevelProgressService.SetCurrentLevelIndex(next.Index);
            LevelSceneLoader.Load(next);
        }

        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        public void LoadLevel(LevelDefinition level)
        {
            if (level == null) return;

            Time.timeScale = 1f;
            LevelProgressService.SetCurrentLevelIndex(level.Index);
            LevelSceneLoader.Load(level);
        }
    }
}