using UnityEngine;
using DG.Tweening;

namespace Butterfly
{
    public class ButterflyWingFlap : MonoBehaviour
    {
        [Header("Настройки махания")]
        [Tooltip("Угол взмаха. Если крыло машет не в ту сторону, сделай значение отрицательным")]
        public float flapAngle = 45f;

        [Tooltip("Время одного взмаха (в секундах)")]
        public float flapDuration = 0.15f;

        [Tooltip("Ось, вокруг которой происходит взмах. Обычно это Z или X")]
        public Vector3 rotationAxis = new Vector3(0, 0, 1);

        private Tween _wingTween;

        private void Start()
        {
            Vector3 startRot = transform.localEulerAngles;

            _wingTween = DOTween.Sequence()
                .Append(
                    transform.DOLocalRotate(startRot + (rotationAxis * flapAngle),
                    flapDuration / 2).SetEase(Ease.InOutSine))
                .Append(transform.DOLocalRotate(startRot, flapDuration / 2).SetEase(Ease.InOutSine))
                .SetLoops(-1, LoopType.Restart);
        }

        private void OnDestroy()
        {
            _wingTween?.Kill();
        }
    }
}