using System.Collections.Generic;
using System.Text;
using Loot;
using TMPro;
using UnityEngine;
using UnloadingArea;
using UnloadingArea.Trading;

namespace UI
{
    [RequireComponent(typeof(TMP_Text))]
    public class RequirementText : MonoBehaviour
    {
        private const float PercentPerUnit = 100f;

        [Header("Sprite Scale")]
        [Tooltip("Множитель размера иконки относительно размера шрифта. 1 = 100%")]
        [SerializeField] private float _spriteScale = 1.2f;

        [Tooltip("Вертикальное смещение иконки в em. Обычно небольшое отрицательное значение.")]
        [SerializeField] private float _spriteVerticalOffset = -0.05f;

        [Tooltip("Отступ между иконкой и числом в em (считается от размера спрайта).")]
        [SerializeField] private float _spriteTextGap = 0.3f;

        private readonly StringBuilder _stringBuilder = new();
        private TMP_Text _textMeshPro;

        private void Awake()
        {
            EnsureTextComponent();
        }

        public void SetWhatNeed(IReadOnlyList<UnloadRequirement> requirements)
        {
            EnsureTextComponent();

            if (_textMeshPro == null)
            {
                return;
            }

            _stringBuilder.Clear();

            if (requirements != null)
            {
                for (int i = 0; i < requirements.Count; i++)
                {
                    UnloadRequirement requirement = requirements[i];

                    if (requirement == null)
                    {
                        continue;
                    }

                    AppendIcon(requirement.LootType, GetSizePercent());

                    _stringBuilder.Append(requirement.UnloadedAmount);
                    _stringBuilder.Append('/');
                    _stringBuilder.Append(requirement.RequiredAmount);

                    if (i < requirements.Count - 1)
                    {
                        _stringBuilder.Append('\n');
                    }
                }
            }

            _textMeshPro.text = _stringBuilder.ToString();
            _textMeshPro.ForceMeshUpdate();
        }

        public void SetText(string text)
        {
            EnsureTextComponent();

            if (_textMeshPro != null)
            {
                _textMeshPro.text = text;
            }
        }

        public void SetResourceAmount(LootType type, int currentAmount, int requiredAmount)
        {
            EnsureTextComponent();
            if (_textMeshPro == null)
            {
                return;
            }

            _stringBuilder.Clear();
            AppendIcon(type, GetSizePercent());
            _stringBuilder.Append(currentAmount);
            _stringBuilder.Append('/');
            _stringBuilder.Append(requiredAmount);
            _textMeshPro.text = _stringBuilder.ToString();
            _textMeshPro.ForceMeshUpdate();
        }

        public void SetPrice(IReadOnlyList<TraderRequirement> requirements)
        {
            EnsureTextComponent();
            if (_textMeshPro == null || requirements == null)
            {
                return;
            }

            _stringBuilder.Clear();

            for (int i = 0; i < requirements.Count; i++)
            {
                TraderRequirement traderRequirement = requirements[i];
                if (traderRequirement == null)
                {
                    continue;
                }

                AppendIcon(traderRequirement.LootType, GetSizePercent());

                _stringBuilder.Append(1);
                _stringBuilder.Append('=');
                _stringBuilder.Append(traderRequirement.PricePerUnit);
                _stringBuilder.Append(' ');

                if (i < requirements.Count - 1)
                {
                    _stringBuilder.Append('\n');
                }
            }

            _textMeshPro.text = _stringBuilder.ToString();

            _textMeshPro.ForceMeshUpdate();
        }

        private void EnsureTextComponent()
        {
            if (_textMeshPro == null)
            {
                _textMeshPro = GetComponent<TMP_Text>();
            }

            if (_textMeshPro == null)
            {
                Debug.LogError($"[{nameof(RequirementText)}] TextMeshPro not found.", this);
            }
        }

        private float GetSizePercent()
        {
            return Mathf.Max(1, Mathf.RoundToInt(_spriteScale * PercentPerUnit));
        }

        private void AppendIcon(LootType type, float sizePercent)
        {
            string spriteName = type.ToString();

            if (string.IsNullOrEmpty(spriteName))
            {
                _stringBuilder.Append(spriteName);
                return;
            }

            _stringBuilder.Append($"<voffset={_spriteVerticalOffset}em>");
            _stringBuilder.Append($"<size={sizePercent}%>");
            _stringBuilder.Append($"<sprite name=\"{spriteName}\">");
            _stringBuilder.Append($"<space={_spriteTextGap}em>");
            _stringBuilder.Append("</size>");
            _stringBuilder.Append("</voffset>");
        }
    }
}