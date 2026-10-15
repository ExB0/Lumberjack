using System;
using DG.Tweening;
using Player;
using UnityEngine;

namespace Paths
{
    public class LandPurchaseData : MonoBehaviour
    {
        [Header("Purchase")]
        [SerializeField] private PlayerWallet _wallet;
        [SerializeField, Min(0)] private int _price = 300;
        [SerializeField, Min(0.01f)] private float _loadingDuration = 3f;

        [Header("Passage blockers")]
        [SerializeField] private Transform _passageBlockersRoot;
        [SerializeField, Min(0f)] private float _sinkDistance = 2f;
        [SerializeField, Min(0.01f)] private float _sinkDuration = 0.7f;

        private Collider[] _blockerColliders;
        private Vector3 _blockersStartPosition;
        private Tween _sinkTween;
        private bool _isProcessing;
        private bool _isConfigured;
        private PathSpawner _path;
        private BridgeActivationAreaColor _activationAreaColor;

        public event Action StateChanged;

        public int Price => _price;
        public int CurrentMoney => _wallet != null ? _wallet.Money : 0;
        public bool IsPurchased { get; private set; }
        public bool HasEnoughMoney => _wallet != null && _wallet.Money >= _price;
        public float LoadingDuration => Mathf.Max(0.01f, _loadingDuration);

        public int MissingMoney => _wallet == null
            ? _price
            : Mathf.Max(0, _price - _wallet.Money);

        public bool CanPurchase =>
            _isConfigured &&
            isActiveAndEnabled &&
            !_isProcessing &&
            !IsPurchased &&
            HasEnoughMoney &&
            _path != null &&
            !_path.IsBuilding &&
            !_path.IsBuilt;

        private void Awake()
        {
            _path = GetComponentInChildren<PathSpawner>(true);
            _activationAreaColor = GetComponentInChildren<BridgeActivationAreaColor>(true);

            _isConfigured =
                _wallet != null &&
                _path != null &&
                _price >= 0 &&
                _sinkDistance >= 0f &&
                _sinkDuration > 0f &&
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

            _blockersStartPosition = _passageBlockersRoot.localPosition;

            foreach (Collider blocker in _blockerColliders)
                blocker.enabled = true;
        }

        private void OnEnable()
        {
            if (!_isConfigured)
                return;

            _wallet.MoneyChanged += OnMoneyChanged;
            _path.Built += OnPathBuilt;

            if (IsPurchased && _path.IsBuilt)
                OnPathBuilt();
        }

        private void OnDisable()
        {
            if (_wallet != null)
                _wallet.MoneyChanged -= OnMoneyChanged;

            if (_path != null)
                _path.Built -= OnPathBuilt;
        }

        private void OnDestroy()
        {
            _sinkTween?.Kill();
        }

        public bool TryPurchase()
        {
            if (!CanPurchase)
                return false;

            _isProcessing = true;

            bool pathWasActive = _path.gameObject.activeSelf;
            bool pathWasEnabled = _path.enabled;
            _path.gameObject.SetActive(true);
            _path.enabled = true;

            if (!_wallet.TrySpend(_price))
            {
                RestorePathActivation(pathWasActive, pathWasEnabled);
                FinishProcessing();
                return false;
            }

            IsPurchased = true;
            if (!_path.TryPlay())
            {
                IsPurchased = false;
                _wallet.AddMoney(_price);
                RestorePathActivation(pathWasActive, pathWasEnabled);
                FinishProcessing();
                return false;
            }

            if (_activationAreaColor != null)
                _activationAreaColor.DisableArea();

            FinishProcessing();
            return true;
        }

        private void RestorePathActivation(bool wasActive, bool wasEnabled)
        {
            _path.enabled = wasEnabled;
            _path.gameObject.SetActive(wasActive);
        }

        private bool TryCacheBlockers()
        {
            if (_passageBlockersRoot == null ||
                !_passageBlockersRoot.gameObject.activeInHierarchy)
            {
                return false;
            }

            _blockerColliders =
                _passageBlockersRoot.GetComponentsInChildren<Collider>(true);

            if (_blockerColliders.Length == 0)
                return false;

            foreach (Collider blocker in _blockerColliders)
            {
                if (blocker == null || blocker.isTrigger)
                    return false;
            }

            return true;
        }

        private void FinishProcessing()
        {
            _isProcessing = false;
            StateChanged?.Invoke();
        }

        private void OnMoneyChanged(int money)
        {
            StateChanged?.Invoke();
        }

        private void OnPathBuilt()
        {
            if (!IsPurchased)
                return;

            foreach (Collider blocker in _blockerColliders)
            {
                if (blocker != null)
                    blocker.enabled = false;
            }

            if (!_passageBlockersRoot.gameObject.activeInHierarchy)
                return;

            _sinkTween?.Kill();

            _sinkTween = _passageBlockersRoot
                .DOLocalMoveY(
                    _blockersStartPosition.y - _sinkDistance,
                    _sinkDuration)
                .SetEase(Ease.InQuad)
                .OnComplete(() =>
                {
                    if (_passageBlockersRoot != null)
                        _passageBlockersRoot.gameObject.SetActive(false);
                });
        }

    }
}
