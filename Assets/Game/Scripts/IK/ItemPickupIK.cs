using DG.Tweening;
using Room;
using UnityEngine;

namespace IK
{
    public class ItemPickupIK : MonoBehaviour
    {
        [SerializeField] private ProceduralIK _ik;
        [SerializeField] private float _pickupSpeed = 0.5f;
        [SerializeField] private GameObject _targetToEnable;

        private Transform _originalHandTarget;
        private Transform _currentItem;
        private float _currentWeight;
        private Tween _weightTween;

        private float PickupDuration => 1f / _pickupSpeed;

        private static bool TryGetItem(Collider other, out Item item) => other.TryGetComponent(out item);

        private void Awake()
        {
            if (_ik == null)
            {
                _ik = GetComponent<ProceduralIK>();
            }

            _originalHandTarget = _ik.RightHandTarget;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!TryGetItem(other, out Item item))
            {
                return;
            }

            if (_currentItem != null)
            {
                return;
            }

            _currentItem = item.transform;
            _ik.SetRightHandTarget(_currentItem);

            TweenWeightTo(1f, onComplete: PickupComplete);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!TryGetItem(other, out Item item))
            {
                return;
            }

            if (_currentItem != item.transform)
            {
                return;
            }

            _currentItem = null;
            _ik.SetRightHandTarget(_originalHandTarget);

            TweenWeightTo(0f);
        }

        private void OnDestroy()
        {
            KillWeightTween();
        }

        private void PickupComplete()
        {
            if (_currentItem != null)
            {
                Destroy(_currentItem.gameObject);
            }

            if (_targetToEnable != null)
            {
                _targetToEnable.SetActive(true);
            }

            ResetHand();
        }

        private void TweenWeightTo(float target, TweenCallback onComplete = null)
        {
            KillWeightTween();

            Tween tween = DOTween.To(() => _currentWeight, ApplyWeight, target, PickupDuration);

            if (onComplete != null)
            {
                tween.OnComplete(onComplete);
            }

            _weightTween = tween;
        }

        private void ApplyWeight(float weight)
        {
            _currentWeight = weight;
            _ik.SetRightHandPositionWeight(weight);
        }

        private void ResetHand()
        {
            ApplyWeight(0f);
            _ik.SetRightHandTarget(_originalHandTarget);
            _currentItem = null;
        }

        private void KillWeightTween()
        {
            _weightTween?.Kill();
            _weightTween = null;
        }
    }
}