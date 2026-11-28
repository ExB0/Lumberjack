using System;
using Player;
using UnityEngine;

namespace Paths
{
    public class LandPurchaseData : MonoBehaviour
    {
        private const float MinimumLoadingDuration = 0.01f;

        [Header("Purchase")]
        [SerializeField] private PlayerWallet _wallet;

        [SerializeField, Min(MinimumLoadingDuration)] private float _loadingDuration = 3f;

        [SerializeField] private Transform _passageBlockersRoot;

        private Collider[] _blockerColliders;
        private PathSpawner _path;

        public event Action StateChanged;

        public int CurrentMoney => _wallet != null ? _wallet.Money : 0;
        public bool IsPurchased { get; protected set; }

        public bool HasEnoughMoney =>
            _wallet != null &&
            _wallet.CanAfford(GetPrice());

        public float LoadingDuration => Mathf.Max(MinimumLoadingDuration, _loadingDuration);

        public virtual bool CanPurchase =>
            IsConfigured &&
            isActiveAndEnabled &&
            !IsProcessing &&
            !IsPurchased &&
            HasEnoughMoney &&
            _path != null &&
            !_path.IsBuilding &&
            !_path.IsBuilt;

        protected bool IsConfigured { get; set; }
        protected bool IsProcessing { get; set; }
        protected BridgeActivationAreaColor ActivationAreaColor { get; set; }
        protected PlayerWallet Wallet => _wallet;

        protected virtual void Awake()
        {
            _path = GetComponentInChildren<PathSpawner>(true);
            ActivationAreaColor = GetComponentInChildren<BridgeActivationAreaColor>(true);

            IsConfigured =
                _wallet != null &&
                _path != null &&
                TryCacheBlockers();

            if (!IsConfigured)
            {
                Debug.LogError(
                    "LandPurchaseData: проверь Wallet, PathSpawner и PassageBlockers. " +
                    "PassageBlockers должен содержать хотя бы один обычный Collider.",
                    this);

                enabled = false;
                return;
            }

            foreach (Collider blocker in _blockerColliders)
            {
                blocker.enabled = true;
            }
        }

        protected virtual void OnEnable()
        {
            if (!IsConfigured)
            {
                return;
            }

            _wallet.MoneyChanged += OnMoneyChanged;
        }

        protected virtual void OnDisable()
        {
            if (_wallet != null)
            {
                _wallet.MoneyChanged -= OnMoneyChanged;
            }
        }

        public virtual bool TryPurchase()
        {
            if (!CanPurchase)
            {
                return false;
            }

            IsProcessing = true;

            bool pathWasActive = _path.gameObject.activeSelf;
            bool pathWasEnabled = _path.enabled;

            int price = GetPrice();
            if (!_wallet.TrySpend(price))
            {
                FinishProcessing();
                return false;
            }

            _path.gameObject.SetActive(true);
            _path.enabled = true;

            IsPurchased = true;

            if (!_path.TryPlay())
            {
                IsPurchased = false;
                _wallet.AddMoney(price);
                RestorePathActivation(pathWasActive, pathWasEnabled);

                FinishProcessing();
                return false;
            }

            if (ActivationAreaColor != null)
            {
                ActivationAreaColor.DisableArea();
            }

            FinishProcessing();
            return true;
        }

        protected void FinishProcessing()
        {
            IsProcessing = false;
            StateChanged?.Invoke();
        }

        private void RestorePathActivation(bool wasActive, bool wasEnabled)
        {
            _path.enabled = wasEnabled;
            _path.gameObject.SetActive(wasActive);
        }

        private int GetPrice()
        {
            LandPurchaseView purchaseView = GetComponent<LandPurchaseView>();
            return purchaseView != null && purchaseView.enabled ? purchaseView.Price : int.MaxValue;
        }

        private bool TryCacheBlockers()
        {
            if (_passageBlockersRoot == null)
            {
                return false;
            }

            _blockerColliders = _passageBlockersRoot.GetComponentsInChildren<Collider>(true);

            if (_blockerColliders.Length == 0)
            {
                return false;
            }

            foreach (Collider blocker in _blockerColliders)
            {
                if (blocker == null || blocker.isTrigger)
                {
                    return false;
                }
            }

            return true;
        }

        protected virtual void OnMoneyChanged(int money)
        {
            StateChanged?.Invoke();
        }
    }
}
