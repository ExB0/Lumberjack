using UnityEngine;
using DG.Tweening;

namespace Butterfly
{
    public class ButterflyWings : MonoBehaviour
    {
        [Header("Ссылки на крылья")]
        [Tooltip("Левое крыло")]
        public Transform leftWing;
        [Tooltip("Правое крыло (то, которое перевернуто на 180 по Y)")]
        public Transform rightWing;

        [Header("Настройки махания")]
        [Tooltip("Угол взмаха (в градусах)")]
        public float flapAngle = 45f;
        [Tooltip("Время одного взмаха (в секундах)")]
        public float flapDuration = 0.15f;

        private Tween leftWingTween;
        private Tween rightWingTween;

        private void Start()
        {
            // Если ссылки не заданы вручную, пробуем найти их по имени
            if (leftWing == null || rightWing == null)
            {
                foreach (Transform child in transform)
                {
                    if (child.name.ToLower().Contains("wing"))
                    {
                        // Здесь можно уточнить логику, если крылья называются по-другому
                    }
                }
            }

            if (leftWing == null || rightWing == null)
            {
                Debug.LogError("Не назначены крылья в инспекторе ButterflyWings!");
                return;
            }

            StartFlapping();
        }

        private void StartFlapping()
        {
            // Запоминаем начальные углы крыльев (чтобы вернуться в них)
            Vector3 leftStartRot = leftWing.localEulerAngles;
            Vector3 rightStartRot = rightWing.localEulerAngles;

            // Создаем последовательность (Sequence) для левого крыла
            leftWingTween = DOTween.Sequence()
                .Append(leftWing.DOLocalRotate(new Vector3(leftStartRot.x, leftStartRot.y + flapAngle, leftStartRot.z), flapDuration / 2).SetEase(Ease.InOutSine))
                .Append(leftWing.DOLocalRotate(leftStartRot, flapDuration / 2).SetEase(Ease.InOutSine))
                .SetLoops(-1, LoopType.Restart); // Бесконечный цикл

            // Создаем последовательность (Sequence) для правого крыла
            // Используем ОТРИЦАТЕЛЬНЫЙ угол, так как крыло перевернуто,
            // чтобы визуально махание было симметричным.
            // DOLocalRotate безопасно работает с перевернутыми объектами.
            rightWingTween = DOTween.Sequence()
                .Append(rightWing.DOLocalRotate(new Vector3(rightStartRot.x, rightStartRot.y - flapAngle, rightStartRot.z), flapDuration / 2).SetEase(Ease.InOutSine))
                .Append(rightWing.DOLocalRotate(rightStartRot, flapDuration / 2).SetEase(Ease.InOutSine))
                .SetLoops(-1, LoopType.Restart); // Бесконечный цикл
        }

        private void OnDestroy()
        {
            // Убиваем твины при уничтожении, чтобы не было утечек
            leftWingTween?.Kill();
            rightWingTween?.Kill();
        }
    }
}
