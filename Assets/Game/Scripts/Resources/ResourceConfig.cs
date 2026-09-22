using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

using Loot;

namespace GameResources
{
    [CreateAssetMenu(
        fileName = "ResourceConfig",
        menuName = "Resources/Resource Config")]
    [MovedFrom("Trees")]
    public class ResourceConfig : ScriptableObject
    {
        [Header("Resource")]
        [SerializeField] private LootType _lootType;
        [SerializeField, Min(1)] private int _maxHealth = 3;

        [Header("Loot Per Hit")]
        [SerializeField, Min(0)] private int _lootPerHit = 1;

        [Header("Hit Sound")]
        [SerializeField] private AudioClip _hitSound;

        [Header("Loot On Destroy")]
        [SerializeField, Min(0)] private int _destroyLootMin = 2;
        [SerializeField, Min(0)] private int _destroyLootMax = 5;
        [SerializeField, Min(1)] private int _amountPerLoot = 1;
        [SerializeField, Min(0f)] private float _dropRadius = 1.5f;
        [SerializeField, Min(0f)] private float _dropHeight = 0.2f;

        [Header("Behaviour")]
        [SerializeField] private bool _lootOnEachHit;
        [SerializeField] private bool _lootOnDestroy = true;
        [SerializeField] private bool _destroyWithAnimation = true;

        public LootType LootType => _lootType;
        public int MaxHealth => _maxHealth;
        public int LootPerHit => _lootPerHit;
        public AudioClip HitSound => _hitSound;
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