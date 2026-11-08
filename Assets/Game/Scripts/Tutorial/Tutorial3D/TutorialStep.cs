using System;
using UnityEngine;
using Loot;

namespace Tutorial.Tutorial3D
{
    public enum TutorialStepType
    {
        [InspectorName("Выберите тип шага")] NotConfigured = 0,
        [InspectorName("Подойти к точке")] ReachTarget = 1,
        [InspectorName("Собрать ресурс")] CollectResource = 2,
        [InspectorName("Набрать ресурс в рюкзак")] HaveResource = 3,
        [InspectorName("Построить здание")] BuildStructure = 4,
        [InspectorName("Продать ресурс")] SellResource = 5,
        [InspectorName("Нажать кнопку")] ClickButton = 6,
        [InspectorName("Выполнить цель уровня")] CompleteObjective = 7,
        [InspectorName("Уничтожить объект ресурса")] DestroyResource = 8,
        [InspectorName("Улучшить здание")] ImproveBuilding = 9,
        [InspectorName("Разжечь костер")] LightBonfire = 10,
        [InspectorName("Цель при нужном балансе")] ObjectiveWithBalance = 11
    }

    [Serializable]
    public class TutorialStep
    {
        [SerializeField] private TutorialStepType _type;
        [SerializeField] private Transform _target;
        [SerializeField] private string _objectiveId;
        [SerializeField] private Player.PlayerWallet _wallet;
        [SerializeField, Min(0)] private int _requiredMoney = 200;
        [SerializeField] private UnityEngine.UI.Button _button;
        [Min(0f)] public float completionDistance = 1f;
        [SerializeField] private LootType _saleLootType;
        [SerializeField, Min(1)] private int _requiredSaleAmount = 1;
        [SerializeField] private LootType _inventoryLootType;
        [SerializeField, Min(1)] private int _requiredInventoryAmount = 10;
        [SerializeField] private LootType _collectionLootType;
        [SerializeField, Min(1)] private int _requiredCollectionAmount = 10;
        [SerializeField, HideInInspector] private bool _waitForSale;
        [SerializeField, HideInInspector] private bool _waitForInventory;

        public TutorialStepType Type => _type;
        public Player.PlayerWallet Wallet => _wallet;
        public int RequiredMoney => Mathf.Max(0, _requiredMoney);
        public LootType InventoryLootType => _inventoryLootType;
        public int RequiredInventoryAmount => Mathf.Max(1, _requiredInventoryAmount);
        public LootType CollectionLootType => _collectionLootType;
        public int RequiredCollectionAmount => Mathf.Max(1, _requiredCollectionAmount);
        public Transform Target => _target;
        public UnityEngine.UI.Button Button => _button;
        public string ObjectiveId => _objectiveId;
        public LootType SaleLootType => _saleLootType;
        public int RequiredSaleAmount => Mathf.Max(1, _requiredSaleAmount);
    }
}