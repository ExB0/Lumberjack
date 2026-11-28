using Player;
using System;
using UnityEngine;

namespace Paths
{

    [RequireComponent(typeof(LandPurchaseData))]
    public class LandPurchaseZone : MonoBehaviour
    {
        [SerializeField] private LoadingCircleProgress _circleProgress;

        private float _elapsedTime;
        private bool _isPlayerInside;
        private LandPurchaseData _purchaseData;

        public event Action PresenceChanged;

        public bool IsPlayerInside => _isPlayerInside;
        public bool HasEnoughMoney => _purchaseData != null && _purchaseData.HasEnoughMoney;

        public float Progress =>
            Mathf.Clamp01(_elapsedTime / _purchaseData.LoadingDuration);

        private void Awake()
        {
            _purchaseData = GetComponent<LandPurchaseData>();

            if (_purchaseData == null || _purchaseData.LoadingDuration <= 0f)
            {
                Debug.LogError("LandPurchaseZone: назначь Purchase и проверь Hold Duration.", this);

                enabled = false;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out PlayerWallet _) == false || _isPlayerInside)
            {
                return;
            }

            _isPlayerInside = true;
            PresenceChanged?.Invoke();
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent(out PlayerWallet _) == false || !_isPlayerInside)
            {
                return;
            }

            _isPlayerInside = false;
            ResetProgress();
            PresenceChanged?.Invoke();
        }

        private void OnTriggerStay(Collider other)
        {
            if (!other.TryGetComponent(out PlayerWallet _))
            {
                return;
            }

            if (!_isPlayerInside || !_purchaseData.CanPurchase)
            {
                ResetProgress();  
                return;
            }

            _circleProgress.Begin(Progress);

            _elapsedTime += Time.fixedDeltaTime;

            if (_elapsedTime >= _purchaseData.LoadingDuration)
            {
                _purchaseData.TryPurchase();
                ResetProgress();
            }
        }

        private void ResetProgress()
        {
            if (_elapsedTime == 0f)
            {
                return;
            }

            _elapsedTime = 0f;
            _circleProgress.Cancel();
        }
    }
}