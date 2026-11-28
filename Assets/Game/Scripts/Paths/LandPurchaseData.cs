using System;
using DG.Tweening;
using Player;
using UnityEngine;

namespace Paths
{
    public class LandPurchaseData : MonoBehaviour
    {
        private const float MinimumLoadingDuration = 0.01f;

        [Header("Purchase")]
        [SerializeField] protected PlayerWallet _wallet;
        [SerializeField, Min(0.01f)] protected float _loadingDuration = 3f;

        protected Collider[] _blockerColliders;
        protected Vector3 _blockersStartPosition;
        protected Tween _sinkTween;
        protected bool _isProcessing;
        protected bool _isConfigured;
        protected PathSpawner _path;
        protected BridgeActivationAreaColor _activationAreaColor;

        public event Action StateChanged;

        public int CurrentMoney => _wallet != null ? _wallet.Money : 0;
        public bool IsPurchased { get; protected set; }
        public bool HasEnoughMoney =>
            _wallet != null &&
            _wallet.CanAfford(GetPrice());
        public float LoadingDuration => Mathf.Max(MinimumLoadingDuration, _loadingDuration);

        public virtual bool CanPurchase =>
            _isConfigured &&
            isActiveAndEnabled &&
            !_isProcessing &&
            !IsPurchased &&
            HasEnoughMoney &&
            _path != null &&
            !_path.IsBuilding &&
            !_path.IsBuilt;

        protected virtual void Awake()
        {
            _path = GetComponentInChildren<PathSpawner>(true);
            _activationAreaColor = GetComponentInChildren<BridgeActivationAreaColor>(true);

            _isConfigured =
                _wallet != null &&
                _path != null &&
                TryCacheBlockers();

            if (!_isConfigured)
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
            if (!_isConfigured)
            {
                return;
            }

            _wallet.MoneyChanged += OnMoneyChanged;
            _path.Built += OnPathBuilt;

            if (IsPurchased && _path.IsBuilt)
            {
                OnPathBuilt();
            }
        }

        protected virtual void OnDisable()
        {
            if (_wallet != null)
                _wallet.MoneyChanged -= OnMoneyChanged;

            if (_path != null)
                _path.Built -= OnPathBuilt;
        }

        protected virtual void OnDestroy()
        {
            _sinkTween?.Kill();
        }

        public virtual bool TryPurchase()
        {
            if (!CanPurchase)
            {
                return false;
            }

            _isProcessing = true;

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

            if (_activationAreaColor != null)
            {
                _activationAreaColor.DisableArea();
            }

            FinishProcessing();
            return true;
        }

        protected void RestorePathActivation(bool wasActive, bool wasEnabled)
        {
            _path.enabled = wasEnabled;
            _path.gameObject.SetActive(wasActive);
        }

        protected int GetPrice()
        {
            LandPurchaseView purchaseView = GetComponent<LandPurchaseView>();
            return purchaseView != null && purchaseView.enabled ? purchaseView.Price : int.MaxValue;
        }

        protected bool TryCacheBlockers()
        {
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

        protected void FinishProcessing()
        {
            _isProcessing = false;
            StateChanged?.Invoke();
        }

        protected virtual void OnMoneyChanged(int money)
        {
            StateChanged?.Invoke();
        }

        protected virtual void OnPathBuilt()
        {
            if (!IsPurchased)
            {
                return;
            }
        }
    }
}
