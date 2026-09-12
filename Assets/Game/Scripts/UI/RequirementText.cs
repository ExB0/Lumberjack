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

            for (int i = 0; i < requirements.Count; i++)
            {
                var r = requirements[i];

                if (r == null)
                    continue;

                _sb.Append(GetResourceName(r.LootType));
                _sb.Append(": ");
                _sb.Append(r.UnloadedAmount);
                _sb.Append('/');
                _sb.Append(r.RequiredAmount);

                if (i < requirements.Count - 1)
                    _sb.Append("   ");
            }

            _textMeshPro.text = _sb.ToString();
        }

        private static string GetResourceName(LootType type)
        {
            return type switch
            {
                LootType.Wood => "Дерево",
                LootType.Stone => "Камень",
                LootType.Crystal => "Кристалл",
                _ => type.ToString(),
            };
        }
    }
}