using System;
using Loot;
using UnityEngine;

namespace Levels
{
    public enum LevelObjectiveType
    {
        ReachTarget,
        CollectResource,
        SellResource,
        EarnMoneyFromSales,
        BuildStructure
    }

    [Serializable]
    public sealed class LevelObjectiveDefinition
    {
        [SerializeField] private string _id;
        [SerializeField] private string _description;
        [SerializeField] private Sprite _icon;
        [SerializeField] private LevelObjectiveType _type;
        [SerializeField] private LootType _lootType;
        [SerializeField, Min(1)] private int _requiredAmount = 1;

        public string Id => _id;
        public string Description => _description;
        public Sprite Icon => _icon;
        public LevelObjectiveType Type => _type;
        public LootType LootType => _lootType;
        public int RequiredAmount => _type == LevelObjectiveType.ReachTarget
            ? 1
            : Mathf.Max(1, _requiredAmount);

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(_id) &&
            !string.IsNullOrWhiteSpace(_description);
    }
}
