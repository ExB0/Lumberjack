using System;
using UnityEngine;
using Loot;

namespace Tutorial.Tutorial3D
{
    [Serializable]
    public class TutorialStep
    {
        [SerializeField] private Transform _target;
        [SerializeField] private string _objectiveId;

        [Min(0f)] public float completionDistance = 1f;
        [SerializeField] private bool _waitForSale;
        [SerializeField] private LootType _saleLootType;
        [SerializeField, Min(1)] private int _requiredSaleAmount = 1;

        public Transform Target => _target;
        public string ObjectiveId => _objectiveId;
        public bool WaitForSale => _waitForSale;
        public LootType SaleLootType => _saleLootType;
        public int RequiredSaleAmount => Mathf.Max(1, _requiredSaleAmount);
    }
}
