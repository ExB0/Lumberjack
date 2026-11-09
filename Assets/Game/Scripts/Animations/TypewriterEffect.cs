using UnityEngine;
using DG.Tweening;
using TMPro;

public class TypewriterEffect : MonoBehaviour
{
    [Header("Настройки")]
    [Tooltip("Компонент текста, в котором будет появляться текст")]
    [SerializeField] private TextMeshProUGUI textComponent;

    private Tween typeTween;
    private string _fullText;
    private float _offsetDuration = 1f;

    private void Awake()
    {
        if (textComponent == null)
        {
            textComponent = GetComponent<TextMeshProUGUI>();
        }
    }

    public void StartTyping(float duration)
    {
        if (typeTween != null && typeTween.IsActive())
        {
            typeTween.Kill();
        }

        _fullText = textComponent.text;

        textComponent.text = "";

        typeTween = DOTween.To(() => 0, x =>
        {
            int charCount = Mathf.Clamp(x, 0, _fullText.Length);
            textComponent.text = _fullText.Substring(0, charCount);
        }, _fullText.Length, duration - _offsetDuration)
        .SetEase(Ease.Linear);
    }
}