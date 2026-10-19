using System;
using UnityEngine;\nusing Loot;

namespace Tutorial.Tutorial3D
{
    [Serializable]
    public class TutorialStep
    {
        [SerializeField] private Transform _target;

        [Min(0f)] public float completionDistance = 1f;\n        [SerializeField] private bool _waitForSale;\n        [SerializeField] private LootType _saleLootType;\n        [SerializeField, Min(1)] private int _requiredSaleAmount = 1;

        public Transform Target => _target;\n        public bool WaitForSale => _waitForSale;\n        public LootType SaleLootType => _saleLootType;\n        public int RequiredSaleAmount => Mathf.Max(1, _requiredSaleAmount);
    }
}
