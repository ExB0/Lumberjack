using Audio;
using Interactables;
using Player;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnloadingArea;
using UnloadingArea.Trading;

namespace Levels
{
    public sealed class LevelObjectivesTracker : MonoBehaviour
    {
        [Header("Level data")]
        [SerializeField] private LevelDefinition _levelDefinition;

        [Header("Player actions")]
        [SerializeField] private Collector _playerCollector;
        [SerializeField] private CampfireResourceTaker _campfireResourceTaker;

        [Header("Level sources")]
        [SerializeField] private Trader[] _traders;
        [SerializeField] private UnloadZone[] _buildZones;

        private readonly List<LevelObjectiveState> _objectives = new();
        private readonly Dictionary<string, LevelObjectiveState> _objectivesById = new(StringComparer.Ordinal);
        private readonly HashSet<Trader> _subscribedTraders = new();
        private readonly HashSet<Collector> _registeredCollectors = new();
        private readonly HashSet<Collector> _subscribedCollectors = new();
        private readonly Dictionary<UnloadZone, Action<GameObject>> _subscribedZones = new();
        private IReadOnlyList<LevelObjectiveState> _readOnlyObjectives;
        private bool _isInitialized;
        private bool _completionWasReported;
        private SoundEffecter _finalSoundEffect;

        public event Action<LevelObjectiveState> ProgressChanged;
        public event Action AllObjectivesCompleted;

        public IReadOnlyList<LevelObjectiveState> Objectives =>
            _readOnlyObjectives ?? Array.Empty<LevelObjectiveState>();

        public bool HasObjectives => _objectives.Count > 0;

        public bool AreAllObjectivesCompleted =>
            HasObjectives && _objectives.All(objective => objective.IsComplete);

        private void Awake()
        {
            Initialize();

            _finalSoundEffect = GetComponentInChildren<SoundEffecter>(true);
        }

        private void OnEnable()
        {
            Initialize();

            if (_playerCollector != null)
            {
                RegisterCollector(_playerCollector);
            }
            else
            {
                Debug.LogError("LevelObjectivesTracker: Player Collector is not assigned.", this);
            }

            foreach (Collector collector in _registeredCollectors)
            {
                SubscribeToCollector(collector);
            }

            if (_traders != null)
            {
                foreach (Trader trader in _traders)
                {
                    SubscribeToTrader(trader);
                }
            }

            if (_buildZones == null || _buildZones.Length == 0)
            {
                _buildZones = GetComponentsInChildren<UnloadZone>(true);
            }

            foreach (UnloadZone zone in _buildZones)
            {
                SubscribeToBuildZone(zone);
            }

            if (_campfireResourceTaker != null)
            {
                _campfireResourceTaker.Fired += HandleBonfireLit;
            }
        }

        private void OnDisable()
        {
            foreach (Collector collector in _subscribedCollectors)
            {
                if (collector != null)
                {
                    collector.ItemCollected -= OnItemCollected;
                }
            }

            _subscribedCollectors.Clear();

            foreach (Trader trader in _subscribedTraders)
            {
                if (trader != null)
                {
                    trader.SaleCommitted -= OnSaleCommitted;
                }
            }

            _subscribedTraders.Clear();

            foreach (var subscription in _subscribedZones)
            {
                UnloadZone zone = subscription.Key;

                if (zone != null)
                {
                    zone.Built -= subscription.Value;
                    zone.Loaded -= SubscribeToTrader;
                }
            }

            if (_campfireResourceTaker != null)
            {
                _campfireResourceTaker.Fired -= HandleBonfireLit;
            }

            _subscribedZones.Clear();
        }

        public void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }

            _isInitialized = true;

            if (_levelDefinition == null)
            {
                Debug.LogError("LevelObjectivesTracker: Level Definition is not assigned.", this);
                return;
            }

            foreach (LevelObjectiveDefinition definition in _levelDefinition.Objectives)
            {
                if (definition == null || !definition.IsValid)
                {
                    Debug.LogError("LevelObjectivesTracker: Objective has an empty ID or description.", this);
                    continue;
                }

                if (_objectivesById.ContainsKey(definition.Id))
                {
                    Debug.LogError($"LevelObjectivesTracker: Duplicate objective ID '{definition.Id}'.", this);
                    continue;
                }

                LevelObjectiveState state = new(definition);
                if (definition.Type == LevelObjectiveType.ReachHelperSkillLevel ||
                    definition.Type == LevelObjectiveType.ReachAllHelperSkillsLevel)
                {
                    state.AddProgress(1);
                }

                _objectives.Add(state);
                _objectivesById.Add(definition.Id, state);
            }

            _readOnlyObjectives = _objectives.AsReadOnly();

            if (_objectives.Count == 0)
            {
                Debug.LogError("LevelObjectivesTracker: Level has no valid objectives.", this);
            }
        }

        public bool ReportReached(string objectiveId)
        {
            if (!TryGetObjective(objectiveId, LevelObjectiveType.ReachTarget, out LevelObjectiveState objective))
            {
                return false;
            }

            if (!objective.Complete())
            {
                return false;
            }

            NotifyProgressChanged(objective);
            return true;
        }

        public bool ReportBuilt(string objectiveId, int amount = 1)
        {
            return AddProgress(objectiveId, LevelObjectiveType.BuildStructure, amount);
        }

        public bool ReportIslandUnlocked(string objectiveId)
        {
            Initialize();
            return AddProgress(objectiveId, LevelObjectiveType.UnlockIsland, 1);
        }

        public void RegisterCollector(Collector collector)
        {
            if (collector == null || collector.gameObject.scene != gameObject.scene)
            {
                return;
            }

            _registeredCollectors.Add(collector);

            if (isActiveAndEnabled)
            {
                SubscribeToCollector(collector);
            }
        }

        public void UnregisterCollector(Collector collector)
        {
            _registeredCollectors.Remove(collector);

            if (_subscribedCollectors.Remove(collector) && collector != null)
            {
                collector.ItemCollected -= OnItemCollected;
            }
        }

        private void SubscribeToCollector(Collector collector)
        {
            if (collector != null && _subscribedCollectors.Add(collector))
            {
                collector.ItemCollected += OnItemCollected;
            }
        }

        public void ReportHelperPurchased(Loot.LootType lootType)
        {
            Initialize();

            foreach (LevelObjectiveState objective in _objectives)
            {
                if (objective.Definition.Type == LevelObjectiveType.BuyHelper &&
                    (objective.Definition.AnyLootType || objective.Definition.LootType == lootType))
                {
                    AddProgress(objective, 1);
                }
            }
        }

        public void ReportHelperUpgraded(int skillLevel, int lowestSkillLevel)
        {
            Initialize();

            foreach (LevelObjectiveState objective in _objectives)
            {
                if (objective.Definition.Type == LevelObjectiveType.UpgradeHelper)
                {
                    AddProgress(objective, 1);
                }
                else if (objective.Definition.Type == LevelObjectiveType.ReachHelperSkillLevel)
                {
                    AddProgress(objective, skillLevel - objective.CurrentAmount);
                }
                else if (objective.Definition.Type == LevelObjectiveType.ReachAllHelperSkillsLevel)
                {
                    AddProgress(objective, lowestSkillLevel - objective.CurrentAmount);
                }
            }
        }

        private void OnItemCollected(Loot.LootType lootType, int amount)
        {
            foreach (LevelObjectiveState objective in _objectives)
            {
                if (objective.Definition.Type == LevelObjectiveType.CollectResource &&
                    objective.Definition.LootType == lootType)
                {
                    AddProgress(objective, amount);
                }
            }
        }

        private void OnSaleCommitted(
            BackpackStacks sourceBackpack,
            Loot.LootType lootType,
            int amount,
            int earnings)
        {
            if (sourceBackpack == null ||
                !_registeredCollectors.Any(collector =>
                    collector != null && collector.BackpackStacks == sourceBackpack))
            {
                return;
            }

            foreach (LevelObjectiveState objective in _objectives)
            {
                LevelObjectiveDefinition definition = objective.Definition;

                if (definition.Type == LevelObjectiveType.SellResource &&
                    definition.LootType == lootType)
                {
                    AddProgress(objective, amount);
                }
                else if (definition.Type == LevelObjectiveType.EarnMoneyFromSales)
                {
                    AddProgress(objective, earnings);
                }
            }
        }

        private void OnBuildZoneBuilt(UnloadZone zone)
        {
            ReportBuilt(zone.ObjectiveId);
        }

        private void SubscribeToTrader(Trader trader)
        {
            if (trader == null || !_subscribedTraders.Add(trader))
            {
                return;
            }

            trader.SaleCommitted += OnSaleCommitted;
        }

        private void SubscribeToBuildZone(UnloadZone zone)
        {
            if (zone == null || _subscribedZones.ContainsKey(zone))
            {
                return;
            }

            zone.SetSoundEffects(_finalSoundEffect);

            Action<GameObject> onBuilt = _ => OnBuildZoneBuilt(zone);

            _subscribedZones.Add(zone, onBuilt);

            zone.Built += onBuilt;

            zone.Loaded += SubscribeToTrader;

            if (zone.BuiltTrader != null)
            {
                SubscribeToTrader(zone.BuiltTrader);
            }
        }

        private bool AddProgress(
            string objectiveId,
            LevelObjectiveType expectedType,
            int amount)
        {
            return TryGetObjective(objectiveId, expectedType, out LevelObjectiveState objective) &&
                   AddProgress(objective, amount);
        }

        private bool AddProgress(LevelObjectiveState objective, int amount)
        {
            if (!objective.AddProgress(amount))
            {
                return false;
            }

            NotifyProgressChanged(objective);
            return true;
        }

        private void NotifyProgressChanged(LevelObjectiveState objective)
        {
            ProgressChanged?.Invoke(objective);

            if (_completionWasReported || !AreAllObjectivesCompleted)
            {
                return;
            }

            _completionWasReported = true;
            AllObjectivesCompleted?.Invoke();
        }

        private bool TryGetObjective(
            string objectiveId,
            LevelObjectiveType expectedType,
            out LevelObjectiveState objective)
        {
            if (!string.IsNullOrWhiteSpace(objectiveId) &&
                _objectivesById.TryGetValue(objectiveId, out objective) &&
                objective.Definition.Type == expectedType)
            {
                return true;
            }

            objective = null;
            return false;
        }

        private void HandleBonfireLit(CampfireResourceTaker campfire)
        {
            Initialize();

            foreach (LevelObjectiveState objective in _objectives)
            {
                if (objective.Definition.Type == LevelObjectiveType.LightBonfire)
                {
                    AddProgress(objective, 1);
                }
            }
        }
    }
}
