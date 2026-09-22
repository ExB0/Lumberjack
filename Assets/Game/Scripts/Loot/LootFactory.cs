using UnityEngine;

namespace Loot
{
    public class LootFactory : MonoBehaviour
    {
        private const int DefaultAmount = 1;
        private const float SpawnRotationX = 90f;
        private const float FullRotation = 360f;

        [Header("Configs")]
        [SerializeField] private LootSpawnConfig[] _configs;

        public LootItem Spawn(
            LootType lootType,
            Vector3 position,
            int amount = DefaultAmount)
        {
            if (amount <= 0)
            {
                return null;
            }

            LootItem prefab = GetPrefab(lootType);

            if (prefab == null)
            {
                Debug.LogWarning(
                    $"LootFactory: prefab for {lootType} was not found.",
                    this);

                return null;
            }

            Quaternion rotation = Quaternion.Euler(
                SpawnRotationX,
                Random.Range(0f, FullRotation),
                0f);

            LootItem lootItem =
                Instantiate(prefab, position, rotation);

            lootItem.Initialize(lootType, amount);

            return lootItem;
        }

        public void SpawnManyAround(
            LootType lootType,
            Vector3 center,
            int count,
            int amountPerItem,
            float radius,
            float height)
        {
            SpawnManyAround(
                lootType,
                center,
                count,
                amountPerItem,
                radius,
                height,
                null);
        }

        public void SpawnManyAround(
            LootType lootType,
            Vector3 center,
            int count,
            int amountPerItem,
            float radius,
            float height,
            ResourceLootBatch batch)
        {
            if (count <= 0 || amountPerItem <= 0)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                Vector3 position =
                    GetRandomPositionAround(center, radius, height);

                LootItem lootItem =
                    Spawn(lootType, position, amountPerItem);

                batch?.Add(lootItem);
            }
        }

        private LootItem GetPrefab(LootType lootType)
        {
            if (_configs == null)
            {
                return null;
            }

            for (int i = 0; i < _configs.Length; i++)
            {
                LootSpawnConfig config = _configs[i];

                if (config == null)
                {
                    continue;
                }

                if (config.LootType == lootType)
                {
                    return config.Prefab;
                }
            }

            return null;
        }

        private Vector3 GetRandomPositionAround(
            Vector3 center,
            float radius,
            float height)
        {
            float spawnRadius = Mathf.Max(0f, radius);

            Vector2 randomCircle =
                Random.insideUnitCircle * spawnRadius;

            return center + new Vector3(
                randomCircle.x,
                height,
                randomCircle.y);
        }
    }
}