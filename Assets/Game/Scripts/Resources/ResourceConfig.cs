using Loot;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameResources
{
    [CreateAssetMenu(fileName = "ResourceConfig", menuName = "Resources/Resource Config")]
    [MovedFrom("Trees")]
    public class ResourceConfig : ScriptableObject
    {
        [SerializeField]
        private LootType _lootType;
        [SerializeField]
        private int _maxHealth = 3;

        [Header("Loot per hit")]
        [SerializeField]
        private int _lootPerHit = 1;

        [Header("Hit Sound")]
        [SerializeField]
        private AudioClip _hitSound;

        [Header("Loot on destroy")]
        [SerializeField]
        private int _destroyLootMin = 2;
        [SerializeField]
        private int _destroyLootMax = 5;
        [SerializeField]
        private int _amountPerLoot = 1;
        [SerializeField]
        private float _dropRadius = 1.5f;
        [SerializeField]
        private float _dropHeight = 0.2f;

        [Header("Behaviour Flags")]
        [SerializeField]
        private bool _lootOnEachHit = false;
        [SerializeField]
        private bool _lootOnDestroy = true;
        [SerializeField]
        private bool _destroyWithAnimation = true;

        public LootType LootType => _lootType;

        public AudioClip HitSound => _hitSound;

        public int MaxHealth => _maxHealth;

        public int LootPerHit => _lootPerHit;

        public int DestroyLootMin => _destroyLootMin;

        public int DestroyLootMax => _destroyLootMax;

        public int AmountPerLoot => _amountPerLoot;

        public float DropRadius => _dropRadius;

        public float DropHeight => _dropHeight;

        public bool LootOnEachHit => _lootOnEachHit;

        public bool LootOnDestroy => _lootOnDestroy;

        public bool DestroyWithAnimation => _destroyWithAnimation;
    }
}