using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Animations
{
    public class TypewriterEffect : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _textComponent;
        [SerializeField]
        [Min(0f)]
        private float _typingDuration;

        private Tween _typingTween;

        public bool IsTyping { get; private set; }

        public void CompleteTyping()
        {
            _typingTween?.Kill();

            _typingTween = null;
            IsTyping = false;

            if (_textComponent != null)
            {
                _textComponent.maxVisibleCharacters = int.MaxValue;
            }
        }

        public void StartTyping(float showDuration, bool useUnscaledTime)
        {
            CompleteTyping();

            if (_textComponent == null)
            {
                return;
            }

            float duration = _typingDuration > 0f ? _typingDuration : showDuration - 1f;
            duration = Mathf.Clamp(duration, 0f, showDuration);

            if (duration <= 0f)
            {
                _textComponent.maxVisibleCharacters = int.MaxValue;
                return;
            }

            _textComponent.maxVisibleCharacters = 0;
            _textComponent.ForceMeshUpdate();
            IsTyping = true;

            _typingTween = DOTween.To(
                () => _textComponent.maxVisibleCharacters,
                visibleCharacters =>
                    _textComponent.maxVisibleCharacters = visibleCharacters,
                _textComponent.textInfo.characterCount,
                duration)
                .SetEase(Ease.Linear).SetUpdate(useUnscaledTime).OnComplete(() => IsTyping = false);
        }

        private void Awake()
        {
            if (_textComponent == null)
            {
                _textComponent = GetComponent<TextMeshProUGUI>();
            }
        }

        private void OnDisable()
        {
            CompleteTyping();
        }
    }
}