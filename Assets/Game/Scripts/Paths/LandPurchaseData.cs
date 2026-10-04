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
        [SerializeField] private PathSpawner _path;
        [SerializeField, Min(0)] private int _price = 300;

        [Header("Passage blockers")]
        [SerializeField] private Transform _passageBlockersRoot;
        [SerializeField, Min(0f)] private float _sinkDistance = 2f;
        [SerializeField, Min(0.01f)] private float _sinkDuration = 0.7f;

        private Collider[] _blockerColliders;
        private Vector3 _blockersStartPosition;
        private Tween _sinkTween;
        private bool _isProcessing;
        private bool _isConfigured;

        public event Action StateChanged;

        public int Price => _price;
        public bool IsPurchased { get; private set; }

        public int MissingMoney => _wallet == null
            ? _price
            : Mathf.Max(0, _price - _wallet.Money);

        public bool CanPurchase =>
            _isConfigured &&
            isActiveAndEnabled &&
            !_isProcessing &&
            !IsPurchased &&
            MissingMoney == 0 &&
            _path.CanBuild;

        private void Awake()
        {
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
                    "LandPurchaseData: проверь Wallet, Path и объект PassageBlockers.",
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

            if (!_wallet.TrySpend(_price))
            {
                FinishProcessing();
                return false;
            }

            if (!_path.TryPlay())
            {
                _wallet.AddMoney(_price);
                FinishProcessing();
                return false;
            }

            IsPurchased = true;
            FinishProcessing();
            return true;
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