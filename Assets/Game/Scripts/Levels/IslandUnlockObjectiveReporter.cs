using Paths;
using UnityEngine;

namespace Levels
{
    public sealed class IslandUnlockObjectiveReporter : MonoBehaviour
    {
        [SerializeField] private LandPurchaseData _purchase;
        [SerializeField] private LevelObjectivesTracker _objectivesTracker;
        [SerializeField] private string _objectiveId = "unlock_island";

        private bool _reported;

        private void OnEnable()
        {
            if (_purchase == null)
            {
                return;
            }

            _purchase.StateChanged += OnPurchaseStateChanged;
            OnPurchaseStateChanged();
        }

        private void OnDisable()
        {
            if (_purchase != null)
            {
                _purchase.StateChanged -= OnPurchaseStateChanged;
            }
        }

        private void OnPurchaseStateChanged()
        {
            if (_reported || _purchase == null || !_purchase.IsPurchased || _objectivesTracker == null)
            {
                return;
            }

            _reported = _objectivesTracker.ReportIslandUnlocked(_objectiveId);
        }
    }
}
