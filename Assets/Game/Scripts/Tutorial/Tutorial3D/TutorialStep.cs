using System;
using Loot;
using UnityEngine;

namespace Tutorial.Tutorial3D
{
    [Serializable]
    public class TutorialStep
    {
        [SerializeField]
        [Min(0f)] private float _completionDistance = 1f;
        [SerializeField] private TutorialStepType _type;
        [SerializeField] private Transform _target;
        [SerializeField] private string _objectiveId;
        [SerializeField] private Player.PlayerWallet _wallet;
        [SerializeField]
        [Min(0)]
        private int _requiredMoney = 200;
        [SerializeField] private UnityEngine.UI.Button _button;
        [SerializeField] private LootType _saleLootType;
        [SerializeField]
        [Min(1)]
        private int _requiredSaleAmount = 1;
        [SerializeField] private LootType _inventoryLootType;
        [SerializeField]
        [Min(1)]
        private int _requiredInventoryAmount = 10;
        [SerializeField] private LootType _collectionLootType;
        [SerializeField]
        [Min(1)]
        private int _requiredCollectionAmount = 10;
        [SerializeField]
        [HideInInspector]
        private bool _waitForSale;
        [SerializeField]
        [HideInInspector]
        private bool _waitForInventory;

        public float CompletionDistance => _completionDistance;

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

        internal T FindTargetComponent<T>()
            where T : Component
        {
            return _target != null ? _target.GetComponentInChildren<T>(true) : null;
        }
    }
}