using Player;
using UnityEngine;

namespace Tutorial.TutorialUI
{
    public class TutorialMoneyCondition : TutorialActivationCondition
    {
        [SerializeField] private PlayerWallet _wallet;
        [SerializeField]
        [Min(0)]
        private int _requiredMoney;

        public override bool IsSatisfied => _wallet != null && _wallet.Money >= _requiredMoney;

        protected override void OnStartMonitoring()
        {
            if (_wallet == null)
            {
                Debug.LogError("Assign a PlayerWallet to TutorialMoneyCondition.", this);
                return;
            }

            _wallet.MoneyChanged += OnMoneyChanged;
        }

        protected override void OnStopMonitoring()
        {
            if (_wallet != null)
            {
                _wallet.MoneyChanged -= OnMoneyChanged;
            }
        }

        private void OnMoneyChanged(int amount)
        {
            CheckCondition();
        }
    }
}