using Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class LevelObjectiveRowView : MonoBehaviour
    {
        private const float CompletedObjectiveAlpha = 0.72f;

        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private TMP_Text _progressText;
        [SerializeField] private Image _progressFill;
        [SerializeField] private GameObject _checkmark;
        [SerializeField] private CanvasGroup _canvasGroup;

        public void Bind(LevelObjectiveState objective)
        {
            if (objective == null)
            {
                return;
            }

            if (_icon != null)
            {
                _icon.sprite = objective.Definition.Icon;
                _icon.enabled = objective.Definition.Icon != null;
            }

            if (_descriptionText != null)
            {
                _descriptionText.text = objective.Definition.Description;
            }

            if (_progressText != null)
            {
                _progressText.text = $"{objective.CurrentAmount} / {objective.RequiredAmount}";
            }

            if (_progressFill != null)
            {
                _progressFill.fillAmount = Mathf.Clamp01(objective.Progress);
            }

            if (_checkmark != null)
            {
                _checkmark.SetActive(objective.IsComplete);
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = objective.IsComplete ? CompletedObjectiveAlpha : 1f;
            }
        }
    }
}
