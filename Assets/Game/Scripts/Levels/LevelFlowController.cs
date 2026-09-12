using UnityEngine;
using UnityEngine.SceneManagement;

namespace Levels
{
    public class LevelFlowController : MonoBehaviour
    {
        [SerializeField] private LevelCatalog _catalog;

        public void LoadNextLevel()
        {
            int currentIndex = LevelProgressService.GetCurrentLevelIndex();
            var next = _catalog.GetByIndex(currentIndex + 1);

            if (next == null)
            {
                Debug.Log("Следующего уровня нет — это был последний");
                return;
            }

            LevelProgressService.SetCurrentLevelIndex(next.Index);
            LevelSceneLoader.Load(next);
        }

        public void RestartCurrentLevel()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void ContinueCurrentLevel()
        {
            int currentIndex = LevelProgressService.GetCurrentLevelIndex();
            var level = _catalog.GetByIndex(currentIndex) ?? _catalog.First;
            LevelSceneLoader.Load(level);
        }
    }
}