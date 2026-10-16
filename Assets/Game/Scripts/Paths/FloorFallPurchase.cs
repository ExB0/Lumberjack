using Player;
using UnityEngine;

namespace Paths
{
    public class FloorFallPurchase : LandPurchaseData
    {
        [Header("Fall Controller")]
        [SerializeField] private FloorFallController _fallController;

        public override bool CanPurchase =>
            !_isProcessing &&
            !IsPurchased &&
            HasEnoughMoney &&
            _fallController != null;

        protected override void Awake()
        {
            _activationAreaColor = GetComponentInChildren<BridgeActivationAreaColor>(true);

            if (!ValidateConfiguration())
            {
                enabled = false;
                return;
            }

            _isConfigured = true;
        }

        protected override void OnEnable()
        {
            if (!_isConfigured)
                return;

            if (_wallet != null)
                _wallet.MoneyChanged += OnMoneyChanged;
        }

        protected override void OnDisable()
        {
            if (_wallet != null)
                _wallet.MoneyChanged -= OnMoneyChanged;
        }

        protected override void OnDestroy()
        {
        }

        public override bool TryPurchase()
        {
            if (!CanPurchase)
                return false;

            _isProcessing = true;

            if (!_wallet.TrySpend(_price))
            {
                FinishProcessing();
                return false;
            }

            IsPurchased = true;

            _fallController.gameObject.SetActive(true);
            _fallController.StartFall();

            if (_activationAreaColor != null)
                _activationAreaColor.DisableArea();

            FinishProcessing();
            return true;
        }

        private bool ValidateConfiguration()
        {
            if (_wallet == null)
            {
                Debug.LogError($"{nameof(FloorFallPurchase)}: не назначен PlayerWallet.", this);
                return false;
            }

            if (_fallController == null)
            {
                Debug.LogError($"{nameof(FloorFallPurchase)}: не назначен FloorFallController.", this);
                return false;
            }

            if (_price < 0)
            {
                Debug.LogError($"{nameof(FloorFallPurchase)}: цена не может быть отрицательной.", this);
                return false;
            }

            return true;
        }
    }
}