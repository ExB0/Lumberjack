using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Animations
{
    [RequireComponent(typeof(Image))]
    [RequireComponent(typeof(CanvasGroup))]
    public class LevelRevealPanel : MonoBehaviour
    {
        private const float FadeDurationFraction = 0.2f;

        [SerializeField] private float animationDuration = 0.5f;

        private Image _image;
        private CanvasGroup _canvasGroup;

        // ID параметра в шейдере (кэшируем для производительности)
        private static readonly int ProgressID = Shader.PropertyToID("_Progress");

        private void Awake()
        {
            _image = GetComponent<Image>();
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        private void OnEnable()
        {
            PlayRevealAnimation();
        }

        public void PlayRevealAnimation()
        {
            // 1. Настраиваем CanvasGroup на старте
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            // 2. Убеждаемся, что материал склонирован (чтобы не менять общий материал)
            // Иначе все панели с этим материалом будут анимироваться одновременно
            _image.material = new Material(_image.material);

            // 3. Ставим начальное значение прогресса в шейдере (0 = полностью скрыто)
            _image.material.SetFloat(ProgressID, 0f);

            // 4. Создаем последовательность DOTween
            Sequence sequence = DOTween.Sequence();

            // Сначала быстро проявляем альфу холста (чтобы не было черного экрана)
            sequence.Append(_canvasGroup.DOFade(1f, animationDuration * FadeDurationFraction));

            // Параллельно начинаем "раскрывать" шейдер из центра
            // Мы используем DOFloat, чтобы менять параметр материала от 0 до 1
            sequence.Join(DOTween.To(
                () => _image.material.GetFloat(ProgressID), // геттер
                x => _image.material.SetFloat(ProgressID, x), // сеттер
                1f, // конечное значение
                animationDuration // время
            ).SetEase(Ease.OutQuad));

            // Когда анимация закончится, включаем клики
            sequence.OnComplete(() =>
            {
                _canvasGroup.blocksRaycasts = true;
                _canvasGroup.interactable = true;
            });
        }
    }
}
