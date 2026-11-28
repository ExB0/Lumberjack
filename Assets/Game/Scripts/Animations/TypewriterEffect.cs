using UnityEngine;
using DG.Tweening;
using TMPro;

namespace Animations
{
    public class TypewriterEffect : MonoBehaviour
    {
        [Header("Настройки")]
        [Tooltip("Компонент текста, в котором будет появляться текст")]
        [SerializeField] private TextMeshProUGUI textComponent;

        [SerializeField, Min(0f)] private float _typingDuration;

        private Tween _typingTween;

        public bool IsTyping { get; private set; }

        private void Awake()
        {
            if (textComponent == null)
            {
                textComponent = GetComponent<TextMeshProUGUI>();
            }
        }

        private void OnDisable()
        {
            CompleteTyping();
        }

        public void CompleteTyping()
        {
            _typingTween?.Kill();
            _typingTween = null;
            IsTyping = false;
            if (textComponent != null)
            {
                textComponent.maxVisibleCharacters = int.MaxValue;
            }
        }

        public void StartTyping(float showDuration, bool useUnscaledTime)
        {
            CompleteTyping();

            if (textComponent == null)
            {
                return;
            }

            float duration = _typingDuration > 0f ? _typingDuration : showDuration - 1f;
            duration = Mathf.Clamp(duration, 0f, showDuration);
            if (duration <= 0f)
            {
                textComponent.maxVisibleCharacters = int.MaxValue;
                return;
            }

            textComponent.maxVisibleCharacters = 0;
            textComponent.ForceMeshUpdate();
            IsTyping = true;
            _typingTween = DOTween.To(
                    () => textComponent.maxVisibleCharacters,
                    visibleCharacters => textComponent.maxVisibleCharacters = visibleCharacters,
                    textComponent.textInfo.characterCount,
                    duration)
                .SetEase(Ease.Linear)
                .SetUpdate(useUnscaledTime)
                .OnComplete(() => IsTyping = false);
        }
    }
}
