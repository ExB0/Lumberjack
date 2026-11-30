using Controller;
using UnityEngine;
using DG.Tweening;

namespace Animations
{
    public class TriggerTalk : MonoBehaviour
    {
        private const string IsPlayTalk = nameof(IsPlayTalk);

        [Header("Настройки поворота и возврата")]
        [SerializeField] private float _rotationSpeed = 5f;
        [SerializeField] private float _returnDuration = 1.5f; 

        private Animator _npcAnimator;
        private Transform _playerTransform;

        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private Tween _returnTween;
        private bool _isInZone = false;

        private void Awake()
        {
            _npcAnimator = GetComponent<Animator>();
            _startPosition = transform.position;
            _startRotation = transform.rotation;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out Mover component) && _npcAnimator != null)
            {
                _npcAnimator.SetBool(IsPlayTalk, true);
                _playerTransform = other.transform;
                _isInZone = true;

                _returnTween?.Kill();

                StartCoroutine(LookAtPlayerRoutine());
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent(out Mover component) && _npcAnimator != null)
            {
                _npcAnimator.SetBool(IsPlayTalk, false);
                _playerTransform = null;
                _isInZone = false;

                ReturnToStart();
            }
        }

        private System.Collections.IEnumerator LookAtPlayerRoutine()
        {
            while (_isInZone && _playerTransform != null)
            {
                Vector3 direction = _playerTransform.position - transform.position;
                direction.y = 0; 

                if (direction != Vector3.zero)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(direction);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation,
                        _rotationSpeed * Time.deltaTime);
                }
                yield return null; 
            }
        }

        private void ReturnToStart()
        {
            _returnTween?.Kill();

            Sequence returnSequence = DOTween.Sequence();

            returnSequence.Join(transform.DORotateQuaternion(_startRotation, _returnDuration).SetEase(Ease.OutQuad));

            returnSequence.Join(transform.DOMove(_startPosition, _returnDuration).SetEase(Ease.OutQuad));

            _returnTween = returnSequence;
        }
    }
}