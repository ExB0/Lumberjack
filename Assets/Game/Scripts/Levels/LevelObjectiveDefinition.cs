using System;
using Loot;
using UnityEngine;
using YG;

namespace Levels
{
    public enum LevelObjectiveType
    {
        ReachTarget,
        CollectResource,
        SellResource,
        EarnMoneyFromSales,
        BuildStructure,
        BuyHelper
    }

    [Serializable]
    public sealed class LevelObjectiveDefinition
    {
        [SerializeField] private string _id;
        [SerializeField] private string _description;
        [SerializeField] private string _descriptionRu;
        [SerializeField] private string _descriptionEn;
        [SerializeField] private string _descriptionTr;
        [SerializeField] private Sprite _icon;
        [SerializeField] private LevelObjectiveType _type;
        [SerializeField] private LootType _lootType;
        [SerializeField, Min(1)] private int _requiredAmount = 1;

        public string Id => _id;
        public string Description
        {
            get
            {
                Translate();
                return _description;
            }
        }
        public Sprite Icon => _icon;
        public LevelObjectiveType Type => _type;
        public LootType LootType => _lootType;
        public int RequiredAmount => _type == LevelObjectiveType.ReachTarget
            ? 1
            : Mathf.Max(1, _requiredAmount);

        public void Translate()
        {
            string localizedDescription = YG2.lang switch
            {
                "ru" => _descriptionRu,
                "en" => _descriptionEn,
                "tr" => _descriptionTr,
                _ => null
            };

            if (!string.IsNullOrWhiteSpace(localizedDescription))
                _description = localizedDescription;
        }

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(_id) &&
            !string.IsNullOrWhiteSpace(_description);
    }
}
