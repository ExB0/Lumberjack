using UnityEngine;

namespace Loot
{
    public class LootFactory : MonoBehaviour
    {
        public static LootFactory Instance { get; private set; }

        [Header("Configs")]
        [SerializeField]
        private LootSpawnConfig[] _configs;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Duplicate LootFactory found.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public LootItem Spawn(LootType lootType, Vector3 position, int amount = 1)
        {
            if (amount <= 0)
                return null;

            LootItem prefab = GetPrefab(lootType);

            if (prefab == null)
            {
                Debug.LogWarning($"No prefab for loot type: {lootType}", this);
                return null;
            }

            LootItem item =
                Instantiate(prefab, position, Quaternion.Euler(90f, Random.Range(0f, 360f), 0f));

            item.Init(lootType, amount);
            return item;
        }

        public void SpawnManyAround(LootType lootType, Vector3 center, int count, int amountPerItem,
                                    float radius, float height)
        {
            SpawnManyAround(lootType, center, count, amountPerItem, radius, height, null);
        }

        public void SpawnManyAround(LootType lootType, Vector3 center, int count, int amountPerItem,
                                    float radius, float height, ResourceLootBatch batch)
        {
            if (count <= 0 || amountPerItem <= 0)
                return;

            for (int i = 0; i < count; i++)
            {
                Vector2 offset = Random.insideUnitCircle * Mathf.Max(0f, radius);
                Vector3 position = center + new Vector3(offset.x, height, offset.y);

                LootItem item = Spawn(lootType, position, amountPerItem);
                batch?.Add(item);
            }
        }

        private LootItem GetPrefab(LootType lootType)
        {
            if (_configs == null)
                return null;

            for (int i = 0; i < _configs.Length; i++)
            {
                LootSpawnConfig config = _configs[i];

                if (config != null && config.LootType == lootType)
                    return config.Prefab;
            }

            return null;
        }
    }
}
