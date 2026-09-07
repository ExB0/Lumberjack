using Loot;
using TMPro;
using UnityEngine;

namespace UI
{
    public class RequirementText : MonoBehaviour
    {
        private const string Wood = "Дерева";
        private const string Stone = "Камня";
        private const string Crystal = "Кристалла";

        [Header("Настройки")]
        [SerializeField] private string _resourceName = "дерева";
        [SerializeField] private int _requiredAmount = 10;

        private TextMeshPro _textMeshPro;

        private void Awake()
        {
            _textMeshPro = GetComponent<TextMeshPro>();
        }

        public void SetResourceName(LootType type)
        {
            _resourceName = ToResourceName(type);
        }

        public void SetStartRequiredAmount(int requiredAmount)
        {
            _requiredAmount = requiredAmount;
        }

        public void UpdateDisplay(int currentAmount)
        {
            int remainingAmount = Mathf.Max(0, _requiredAmount - currentAmount);

            _textMeshPro.text = $"Нужно {remainingAmount} {_resourceName}";
        }

        private string ToResourceName(LootType type)
        {
            return type switch
            {
                LootType.Wood => Wood,
                LootType.Stone => Stone,
                LootType.Crystal => Crystal,
                _ => type.ToString(),
            };
        }
    }
}