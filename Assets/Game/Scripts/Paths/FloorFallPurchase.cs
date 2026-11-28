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
            IsConfigured &&
            isActiveAndEnabled &&
            !IsProcessing &&
            !IsPurchased &&
            Wallet != null &&
            _purchaseView != null &&
            _purchaseView.enabled &&
            Wallet.CanAfford(_price) &&
            _fallController != null;

        protected override void Awake()
        {
            _purchaseView = GetComponent<LandPurchaseView>();

            ActivationAreaColor = GetComponentInChildren<BridgeActivationAreaColor>(true);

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

            IsConfigured = true;
        }

        protected override void OnEnable()
        {
            if (!IsConfigured)
            {
                return;
            }
            if (Wallet != null)
            {
                Wallet.MoneyChanged += OnMoneyChanged;
            }
        }

        protected override void OnDisable()
        {
            if (Wallet != null)
            {
                Wallet.MoneyChanged -= OnMoneyChanged;
            }
        }

        public override bool TryPurchase()
        {
            if (!CanPurchase)
            {
                return false;
            }

            IsProcessing = true;

            if (!Wallet.TrySpend(_price))
            {
                FinishProcessing();
                return false;
            }

            IsPurchased = true;

            _fallController.gameObject.SetActive(true);
            _fallController.StartFall();

            if (ActivationAreaColor != null)
            {
                ActivationAreaColor.DisableArea();
            }

            FinishProcessing();
            return true;
        }

        private bool ValidateConfiguration()
        {
            if (Wallet == null)
            {
                Debug.LogError($"{nameof(FloorFallPurchase)}: Не назначен PlayerWallet.", this);
                return false;
            }

            if (_fallController == null)
            {
                Debug.LogError($"{nameof(FloorFallPurchase)}: Не назначен FloorFallController.", this);
                return false;
            }

            return true;
        }
    }
}