using System.Collections.Generic;
using Animations;
using UnityEngine;
using UnloadingArea;

namespace UI
{
    [RequireComponent(typeof(ListNecessarySupplies))]
    public class UnloadRequirementView : MonoBehaviour
    {
        [SerializeField] private RequirementText _requirementText;
        [SerializeField] private Placeholder _placeholder;
        [SerializeField] private float _placeholderDuration = 0.75f;

        private IReadOnlyList<UnloadRequirement> _requirements;
        private ListNecessarySupplies _listNecessarySupplies;
        private int _totalRequired;
        private int _totalUnloaded;

        private void Awake()
        {
            _listNecessarySupplies = GetComponent<ListNecessarySupplies>();

            if (_listNecessarySupplies == null)
            {
                return;
            }

            _requirements = _listNecessarySupplies.Requirements;

            Bind();
        }

        private void OnDisable()
        {
            TurnOffText();
        }

        public void SetResourceAmount(Loot.LootType type, int currentAmount, int requiredAmount)
        {
            if (_requirementText != null)
            {
                _requirementText.SetResourceAmount(type, currentAmount, requiredAmount);
            }
        }

        public void Bind()
        {
            RecalculateTotals();
            RefreshText();

            if (_placeholder != null)
            {
                _placeholder.SetProgress(_totalUnloaded, _totalRequired);
            }
        }

        public void ShowText()
        {
            if (_requirementText != null)
            {
                _requirementText.gameObject.SetActive(true);
            }
        }

        public void TurnOffText()
        {
            if (_requirementText != null)
            {
                _requirementText.gameObject.SetActive(false);
            }
        }

        private void RefreshText()
        {
            if (_requirementText == null || _requirements == null)
            {
                return;
            }

            _requirementText.SetWhatNeed(_requirements);
        }

        private void RecalculateTotals()
        {
            _totalRequired = 0;
            _totalUnloaded = 0;

            foreach (var requirement in _requirements)
            {
                if (requirement == null)
                {
                    continue;
                }

                _totalRequired += requirement.RequiredAmount;
                _totalUnloaded += requirement.UnloadedAmount;
            }
        }

        public void OnItemUnloaded(int amount, float animationDuration)
        {
            _totalUnloaded += amount;

            if (_totalUnloaded > _totalRequired)
            {
                _totalUnloaded = _totalRequired;
            }

            RefreshText();

            if (_placeholder != null)
            {
                _placeholder.AddAmountSmooth(amount, animationDuration * _placeholderDuration);
            }
        }
    }
}