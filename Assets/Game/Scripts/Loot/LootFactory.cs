using UnityEngine;

namespace Loot
{
    public class LootFactory : MonoBehaviour
    {
        public static LootFactory Instance { get; private set; }

        [Header("Configs")]
        [SerializeField] private LootSpawnConfig[] _configs;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Duplicate LootFactory found. Destroying duplicate.");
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

        public LootItem Spawn(
            LootType lootType,
            Vector3 position,
            int amount = 1
        )
        {
            LootItem prefab = GetPrefab(lootType);

            if (prefab == null)
            {
                Debug.LogWarning($"No prefab found for loot type: {lootType}");
                return null;
            }

            LootItem lootItem = Instantiate(
                prefab,
                position,
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)
            );

            lootItem.Init(lootType, amount);

            return lootItem;
        }

        public void SpawnManyAround(
            LootType lootType,
            Vector3 center,
            int count,
            int amountPerItem,
            float radius,
            float height
        )
        {
            if (count <= 0)
                return;

            for (int i = 0; i < count; i++)
            {
                Vector3 position = GetRandomPositionAround(center, radius, height);

                Spawn(
                    lootType,
                    position,
                    amountPerItem
                );
            }
        }

        private LootItem GetPrefab(LootType lootType)
        {
            if (_configs == null)
                return null;

            for (int i = 0; i < _configs.Length; i++)
            {
                LootSpawnConfig config = _configs[i];

                if (config == null)
                    continue;

                if (config.LootType == lootType)
                    return config.Prefab;
            }

            return null;
        }

        private Vector3 GetRandomPositionAround(Vector3 center, float radius, float height)
        {
            Vector2 randomCircle = Random.insideUnitCircle * radius;

            return center + new Vector3(
                randomCircle.x,
                height,
                randomCircle.y
            );
        }
    }
}
