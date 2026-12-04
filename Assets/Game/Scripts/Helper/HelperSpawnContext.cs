using Environment;
using GameResources;
using Loot;
using Player;
using UnityEngine;
using UnityEngine.AI;
using UnloadingArea.Trading;

namespace Helper
{
    public readonly struct HelperSpawnContext
    {
        private readonly ResourceRegistry _registry;
        private readonly PlayerWallet _wallet;
        private readonly Transform _parent;
        private readonly int? _agentType;
        private readonly float _sampleRadius;

        public HelperSpawnContext(
            ResourceRegistry registry,
            PlayerWallet wallet,
            Transform parent,
            int? agentType,
            float sampleRadius)
        {
            _registry = registry;
            _wallet = wallet;
            _parent = parent;
            _agentType = agentType;
            _sampleRadius = sampleRadius;
        }

        public Helper Create(Helper prefab, Trader trader, LootType type)
        {
            if (prefab == null || trader == null || !trader.Supports(type) || trader.HelperSpawnPoint == null)
            {
                return null;
            }

            if (!prefab.TryGetComponent(out NavMeshAgent template) ||
                !template.enabled || !prefab.enabled || !prefab.gameObject.activeSelf)
            {
                Debug.LogError("Helper prefab configuration is invalid.", prefab);
                return null;
            }

            int agentType = _agentType ?? template.agentTypeID;
            NavMeshQueryFilter filter = new()
            {
                agentTypeID = agentType,
                areaMask = template.areaMask,
            };

            Transform spawn = trader.HelperSpawnPoint;
            if (!NavMesh.SamplePosition(spawn.position, out NavMeshHit hit, _sampleRadius, filter))
            {
                Debug.LogWarning("Helper spawn point is outside NavMesh.", trader);
                return null;
            }

            Helper helper = agentType == template.agentTypeID
                ? UnitSwitcher.Create(prefab, hit.position, spawn.rotation, _parent)
                : UnitSwitcher.Create(
                    prefab,
                    hit.position,
                    spawn.rotation,
                    _parent,
                    instance => instance.GetComponent<NavMeshAgent>().agentTypeID = agentType);

            helper.name = prefab.name;
            if (helper.GetComponent<NavMeshAgent>().isOnNavMesh && helper.Initialize(_registry, trader, _wallet, type))
            {
                return helper;
            }

            Debug.LogError("Helper prefab configuration is incomplete.", helper);
            Object.Destroy(helper.gameObject);
            return null;
        }
    }
}