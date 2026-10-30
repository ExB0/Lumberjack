using System;
using System.Collections.Generic;
using System.Linq;
using Player;
using UnloadingArea;
using UnloadingArea.Trading;
using UnityEngine;

namespace Levels
{
    public sealed class LevelObjectivesTracker : MonoBehaviour
    {
        [Header("Level data")]
        [SerializeField] private LevelDefinition _levelDefinition;

        [Header("Player actions")]
        [SerializeField] private Collector _playerCollector;

        [Header("Level sources")]
        [SerializeField] private Trader[] _traders;
        [SerializeField] private UnloadZone[] _buildZones;

        private readonly List<LevelObjectiveState> _objectives = new();
        private readonly Dictionary<string, LevelObjectiveState> _objectivesById = new(StringComparer.Ordinal);
        private readonly HashSet<Trader> _subscribedTraders = new();
        private readonly Dictionary<UnloadZone, Action<GameObject>> _subscribedZones = new();
        private IReadOnlyList<LevelObjectiveState> _readOnlyObjectives;
        private bool _isInitialized;
        private bool _completionWasReported;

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
        }

        private void OnEnable()
        {
            Initialize();

            if (_playerCollector != null)
                _playerCollector.ItemCollected += OnItemCollected;
            else
                Debug.LogError("LevelObjectivesTracker: Player Collector is not assigned.", this);

            if (_traders != null)
            {
                foreach (Trader trader in _traders)
                    SubscribeToTrader(trader);
            }

            if (_buildZones == null || _buildZones.Length == 0)
                _buildZones = GetComponentsInChildren<UnloadZone>(true);

            foreach (UnloadZone zone in _buildZones)
                SubscribeToBuildZone(zone);
        }

        private void OnDisable()
        {
            if (_playerCollector != null)
                _playerCollector.ItemCollected -= OnItemCollected;

            foreach (Trader trader in _subscribedTraders)
            {
                if (trader != null)
                    trader.SaleCommitted -= OnSaleCommitted;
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

            _subscribedZones.Clear();
        }

        public void Initialize()
        {
            if (_isInitialized)
                return;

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
                _objectives.Add(state);
                _objectivesById.Add(definition.Id, state);
            }

            _readOnlyObjectives = _objectives.AsReadOnly();

            if (_objectives.Count == 0)
                Debug.LogError("LevelObjectivesTracker: Level has no valid objectives.", this);
        }

        public bool ReportReached(string objectiveId)
        {
            if (!TryGetObjective(objectiveId, LevelObjectiveType.ReachTarget, out LevelObjectiveState objective))
                return false;

            if (!objective.Complete())
                return false;

            NotifyProgressChanged(objective);
            return true;
        }

        public bool ReportBuilt(string objectiveId, int amount = 1)
        {
            return AddProgress(objectiveId, LevelObjectiveType.BuildStructure, amount);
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
            if (_playerCollector == null ||
                sourceBackpack == null ||
                sourceBackpack != _playerCollector.BackpackStacks)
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
                return;

            trader.SaleCommitted += OnSaleCommitted;
        }

        private void SubscribeToBuildZone(UnloadZone zone)
        {
            if (zone == null || _subscribedZones.ContainsKey(zone))
                return;

            Action<GameObject> onBuilt = _ => OnBuildZoneBuilt(zone);
            _subscribedZones.Add(zone, onBuilt);
            zone.Built += onBuilt;
            zone.Loaded += SubscribeToTrader;

            if (zone.BuiltTrader != null)
                SubscribeToTrader(zone.BuiltTrader);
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
                return false;

            NotifyProgressChanged(objective);
            return true;
        }

        private void NotifyProgressChanged(LevelObjectiveState objective)
        {
            ProgressChanged?.Invoke(objective);

            if (_completionWasReported || !AreAllObjectivesCompleted)
                return;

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
    }
}
