using UnityEngine;

namespace Paths
{
    public class FloorFallPurchase : LandPurchaseData
    {
        [Header("Fall Controller")]
        [SerializeField] private FloorFallController _fallController;

        private LandPurchaseView _purchaseView;
        private int _price;

        public override bool CanPurchase =>
            _isConfigured &&
            isActiveAndEnabled &&
            !_isProcessing &&
            !IsPurchased &&
            _wallet != null &&
            _purchaseView != null &&
            _purchaseView.enabled &&
            _wallet.CanAfford(_price) &&
            _fallController != null;

        protected override void Awake()
        {
            _purchaseView = GetComponent<LandPurchaseView>();

            _activationAreaColor = GetComponentInChildren<BridgeActivationAreaColor>(true);

            if (!ValidateConfiguration())
            {
                enabled = false;
                return;
            }

            if (_purchaseView == null || !_purchaseView.enabled)
            {
                Debug.LogError($"{nameof(FloorFallPurchase)}: LandPurchaseView не настроен, покупка отключена.", this);
                enabled = false;
                return;
            }

            _price = _purchaseView.Price;

            _isConfigured = true;
        }

        protected override void OnEnable()
        {
            if (!_isConfigured)
            {
                return;
            }
            if (_wallet != null) _wallet.MoneyChanged += OnMoneyChanged;
        }

        protected override void OnDisable()
        {
            if (_wallet != null) _wallet.MoneyChanged -= OnMoneyChanged;
        }

        public override bool TryPurchase()
        {
            if (!CanPurchase)
            {
                return false;
            }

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
            {
                _activationAreaColor.DisableArea();
            }

            FinishProcessing();
            return true;
        }

        private bool ValidateConfiguration()
        {
            if (_wallet == null)
            {
                Debug.LogError($"{nameof(FloorFallPurchase)}: �� �������� PlayerWallet.", this);
                return false;
            }

            if (_fallController == null)
            {
                Debug.LogError($"{nameof(FloorFallPurchase)}: �� �������� FloorFallController.", this);
                return false;
            }

            return true;
        }
    }
}