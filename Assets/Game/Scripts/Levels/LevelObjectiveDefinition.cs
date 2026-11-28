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
        BuyHelper,
        UpgradeHelper,
        UnlockIsland,
        LightBonfire,
        ReachHelperSkillLevel,
        ReachAllHelperSkillsLevel,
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
        [SerializeField] private bool _anyLootType;
        [SerializeField, Min(1)] private int _requiredAmount = 1;

        public string Description
        {
            get
            {
                Translate();
                return _description;
            }
        }

        public string Id => _id;

        public Sprite Icon => _icon;

        public LevelObjectiveType Type => _type;

        public LootType LootType => _lootType;
        public bool AnyLootType => _anyLootType;

        public int RequiredAmount => GetRequiredAmount();

        public void Translate()
        {
            string localizedDescription = YG2.lang switch
            {
                "ru" => _descriptionRu,
                "en" => _descriptionEn,
                "tr" => _descriptionTr,
                _ => null
            };

            if (!GetIsValid(localizedDescription))
            {
                _description = localizedDescription;
            }
        }

        public bool IsValid =>
            !GetIsValid(_id) &&
            !GetIsValid(_description);

        private bool GetIsValid(string value)
        {
            return string.IsNullOrWhiteSpace(value);
        }

        private int GetRequiredAmount()
        {
            return _type == LevelObjectiveType.ReachTarget
            ? 1
            : Mathf.Max(1, _requiredAmount);
        }
    }
}
