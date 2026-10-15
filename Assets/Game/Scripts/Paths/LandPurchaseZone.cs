using System;
using UnityEngine;

namespace Paths
{
    [RequireComponent(typeof(BoxCollider))]
    public class LandPurchaseZone : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float _holdDuration = 1f;

        private float _elapsedTime;
        private bool _isPlayerInside;
        private LandPurchaseData _purchaseData;

        public event Action<float> ProgressChanged;
        public event Action PresenceChanged;

        public bool IsPlayerInside => _isPlayerInside;

        public float Progress =>
            Mathf.Clamp01(_elapsedTime / _holdDuration);

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            _purchaseData = GetComponentInParent<LandPurchaseData>();

            if (_purchaseData == null || _holdDuration <= 0f)
            {
                Debug.LogError(
                    "LandPurchaseZone: назначь Purchase и проверь Hold Duration.",
                    this);

                enabled = false;
            }
        }

        private void Update()
        {
            if (!_isPlayerInside || !_purchaseData.CanPurchase)
            {
                ResetProgress();
                return;
            }

            _elapsedTime += Time.deltaTime;
            ProgressChanged?.Invoke(Progress);

            if (_elapsedTime >= _holdDuration)
            {
                _purchaseData.TryPurchase();
                ResetProgress();
            }
        }

        private void OnDisable()
        {
            _isPlayerInside = false;
            ResetProgress();
            PresenceChanged?.Invoke();
        }

        private void OnTriggerEnter(Collider other)
        {
            TrackPlayer(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TrackPlayer(other);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.attachedRigidbody == null || !_isPlayerInside)
                return;

            _isPlayerInside = false;
            ResetProgress();
            PresenceChanged?.Invoke();
        }

        private void TrackPlayer(Collider other)
        {
            if (!isActiveAndEnabled ||
                other.attachedRigidbody == null ||
                _isPlayerInside)
            {
                return;
            }

            _isPlayerInside = true;
            PresenceChanged?.Invoke();
        }

        private void ResetProgress()
        {
            if (_elapsedTime == 0f)
                return;

            _elapsedTime = 0f;
            ProgressChanged?.Invoke(Progress);
        }
    }
}