using System;
using GameManagers;
using UnityEngine;
using UnityEngine.SceneManagement;
using YG;

namespace Levels
{
    public class LevelFlowController : MonoBehaviour
    {
        private const int FirstPlayableLevelIndex = 1;

        [SerializeField] private LevelCatalog _catalog;
        [SerializeField] private AdsManager _adsManager;

        private bool _transitionPending;

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            _transitionPending = false;
        }

        public void RestartCurrentLevel()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            RequestLevelTransition(() => SceneManager.LoadScene(sceneName));
        }

        public void LoadNextLevel()
        {
            int currentIndex = LevelProgressService.GetCurrentLevelIndex();
            var next = _catalog.GetByIndex(currentIndex + 1) ??
                       _catalog.GetByIndex(FirstPlayableLevelIndex);

            if (next != null)
                RequestLevelTransition(() => LoadLevel(next));
        }

        public void LoadMainMenu()
        {
            if (_transitionPending)
                return;

            SceneManager.LoadScene("MainMenu");
        }

        public void LoadLevel(LevelDefinition level)
        {
            if (level == null) return;

            LevelProgressService.SetCurrentLevelIndex(level.Index);
            LevelSceneLoader.Load(level);
        }

        private void RequestLevelTransition(Action loadScene)
        {
            if (_transitionPending || YG2.nowAdsShow)
                return;

            _transitionPending = true;
            if (_adsManager != null && _adsManager.isActiveAndEnabled)
                _adsManager.RunAfterInterstitial(loadScene);
            else
                loadScene();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => _transitionPending = false;
    }
}
