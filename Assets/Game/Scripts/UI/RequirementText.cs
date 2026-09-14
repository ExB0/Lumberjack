using System.Collections.Generic;
using System.Text;
using Loot;
using TMPro;
using UnityEngine;
using UnloadingArea;

namespace UI
{
    public class RequirementText : MonoBehaviour
    {
        [Header("Sprite Scale")]
        [Tooltip("ћножитель размера иконки относительно размера шрифта. 1 = 100%")]
        [SerializeField] private float _spriteScale = 1.2f;

        [Tooltip("¬ертикальное смещение иконки в em. ќбычно небольшое отрицательное значение.")]
        [SerializeField] private float _spriteVerticalOffset = -0.05f;

        [Tooltip("ќтступ между иконкой и числом в em.")]
        [SerializeField] private float _spriteTextGap = 0.3f;

        private readonly StringBuilder _sb = new();
        private TextMeshPro _textMeshPro;

        private void Awake()
        {
            _textMeshPro = GetComponent<TextMeshPro>();

            if (_textMeshPro == null)
                Debug.LogError($"[{nameof(RequirementText)}] TextMeshPro not found.", this);
        }

        public void SetData(IReadOnlyList<UnloadRequirement> requirements)
        {
            if (_textMeshPro == null || requirements == null)
                return;

            _sb.Clear();

            int sizePercent = Mathf.Max(1, Mathf.RoundToInt(_spriteScale * 100f));

            for (int i = 0; i < requirements.Count; i++)
            {
                var r = requirements[i];
                if (r == null)
                    continue;

                AppendIcon(r.LootType, sizePercent);

                _sb.Append($"<space={_spriteTextGap}em>");
                _sb.Append(r.UnloadedAmount);
                _sb.Append('/');
                _sb.Append(r.RequiredAmount);

                if (i < requirements.Count - 1)
                    _sb.Append('\n');
            }

            _textMeshPro.text = _sb.ToString();
        }

        private void AppendIcon(LootType type, int sizePercent)
        {
            string spriteName = GetSpriteName(type);

            if (string.IsNullOrEmpty(spriteName))
            {
                _sb.Append(type.ToString());
                return;
            }

            // <size=NN%> Ч масштаб относительно размера шрифта
            // <voffset=Xem> Ч вертикальное смещение иконки
            _sb.Append($"<size={sizePercent}%>");
            _sb.Append($"<voffset={_spriteVerticalOffset}em>");
            _sb.Append($"<sprite name=\"{spriteName}\">");
            _sb.Append("</voffset>");
            _sb.Append("</size>");
        }

        private static string GetSpriteName(LootType type)
        {
            return type switch
            {
                LootType.Wood => "wood",
                LootType.Stone => "stone",
                LootType.Crystal => "crystal",
                _ => null,
            };
        }
    }
}