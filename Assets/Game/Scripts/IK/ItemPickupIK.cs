using UnityEngine;
using DG.Tweening;
using YG;
using Room;

namespace IK
{
    public class ItemPickupIK : MonoBehaviour
    {
        [SerializeField] private ProceduralIK _ik;
        [SerializeField] private float _pickupSpeed = 0.5f;
        [SerializeField] private GameObject _targetToEnable;
        [SerializeField] private bool _allowBurningHay = true;

        private Transform _originalHandTarget;
        private Transform _currentItem;
        private float _currentWeight;
        private Tween _weightTween;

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
            if (other.TryGetComponent(out Item item))
            {
                if (_currentItem != null)
                {
                    return;
                }

                _currentItem = item.transform;

                _ik.SetRightHandTarget(_currentItem);

                _weightTween?.Kill();

                _weightTween = DOTween.To(() => _currentWeight, x =>
                {
                    _currentWeight = x;
                    _ik.SetRightHandPositionWeight(_currentWeight);
                }, 1f, 1f / _pickupSpeed).OnComplete(PickupComplete);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent(out Item item))
            {
                if (_currentItem == item.transform)
                {
                    _currentItem = null;
                    _ik.SetRightHandTarget(_originalHandTarget);

                    _weightTween?.Kill();

                    _weightTween = DOTween.To(() => _currentWeight, x =>
                    {
                        _currentWeight = x;
                        _ik.SetRightHandPositionWeight(_currentWeight);
                    }, 0f, 1f / _pickupSpeed);
                }
            }
        }

        private void OnDestroy()
        {
            _weightTween?.Kill();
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

            _currentWeight = 0f;
            _ik.SetRightHandPositionWeight(0f);
            _ik.SetRightHandTarget(_originalHandTarget);
            _currentItem = null;
        }
    }
}