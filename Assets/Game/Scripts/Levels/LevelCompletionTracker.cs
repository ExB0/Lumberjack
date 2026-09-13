using Buildings;
using GameManagers; // добавить
using UnityEngine;

namespace Levels
{
    public class LevelCompletionTracker : MonoBehaviour
    {
        [SerializeField] private int _levelIndex;
        [SerializeField] private Building[] _requiredBuildings;

        private bool _isCompleted;

        private void Start()
        {

            foreach (var building in _requiredBuildings)
                if (building != null)
                    building.OnBuilt += CheckCompletion;
        }

        private void OnDestroy()
        {
            foreach (var building in _requiredBuildings)
                if (building != null)
                    building.OnBuilt -= CheckCompletion;
        }

        private void CheckCompletion()
        {
            if (_isCompleted) return;

            foreach (var building in _requiredBuildings)
            {
                if (building == null || !building.IsBuilt)
                    return;
            }

            _isCompleted = true;

            LevelProgressService.CompleteLevel(_levelIndex, score: 0);

            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayWinSound();
            
        }
    }
}