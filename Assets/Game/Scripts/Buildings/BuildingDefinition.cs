using UnityEngine;

namespace Buildings
{
    // Данные о здании — стоимость и требования, без завязки на конкретную сцену
    [CreateAssetMenu(fileName = "BuildingDefinition", menuName = "Game/Buildings/Building Definition")]
    public class BuildingDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName;
        [SerializeField] private Loot.LootType _requiredResourceType;
        [SerializeField] private int _requiredAmount = 10;

        public string DisplayName => _displayName;
        public Loot.LootType RequiredResourceType => _requiredResourceType;
        public int RequiredAmount => _requiredAmount;
    }
}