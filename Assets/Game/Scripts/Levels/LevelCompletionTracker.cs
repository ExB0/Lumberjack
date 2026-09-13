using UnityEngine;

using GameManagers;

namespace Levels
{
    public class LevelCompletionTracker : MonoBehaviour
    {
        [SerializeField] private int _levelIndex;
        [SerializeField] private int _requiredCount;

        private int _completedCount;
        private bool _isCompleted;

        public void NotifyZoneCompleted()
        {
            if (_isCompleted)
                return;

            _completedCount++;

            if (_completedCount < _requiredCount)
                return;

            _isCompleted = true;

            LevelProgressService.CompleteLevel(_levelIndex, score: 0);

            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayWinSound();
            Debug.Log(("ura pobeda"));
        }
    }
}