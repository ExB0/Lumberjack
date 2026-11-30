using UnityEngine;
using DG.Tweening;

namespace Butterfly
{
    public class ButterflyWingFlap : MonoBehaviour
    {
        [SerializeField] private float _flapAngle = 45f;
        [SerializeField] private float _flapDuration = 0.15f;
        [SerializeField] private Vector3 _rotationAxis = new(0, 0, 1);

        private Tween _wingTween;

        private void Start()
        {
            Vector3 startRot = transform.localEulerAngles;

            _wingTween = DOTween.Sequence()
                .Append(
                    transform.DOLocalRotate(startRot + (_rotationAxis * _flapAngle),
                    _flapDuration / 2).SetEase(Ease.InOutSine))
                .Append(transform.DOLocalRotate(startRot, _flapDuration / 2).SetEase(Ease.InOutSine))
                .SetLoops(-1, LoopType.Restart);
        }

        private void OnDestroy()
        {
            _wingTween?.Kill();
        }
    }
}