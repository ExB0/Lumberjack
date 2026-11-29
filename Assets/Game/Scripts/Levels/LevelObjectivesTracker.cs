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
        private readonly LevelObjectiveProgress _progress = new();
        private readonly HashSet<Trader> _subscribedTraders = new();
        private readonly HashSet<Collector> _registeredCollectors = new();
        private readonly HashSet<Collector> _subscribedCollectors = new();
        private readonly Dictionary<UnloadZone, Action<GameObject>> _subscribedZones = new();

        [SerializeField] private LevelDefinition _levelDefinition;
        [SerializeField] private Collector _playerCollector;
        [SerializeField] private CampfireResourceTaker _campfireResourceTaker;
        [SerializeField] private Trader[] _traders;
        [SerializeField] private UnloadZone[] _buildZones;

        private bool _isInitialized;
        private SoundEffecter _finalSoundEffect;

        public event Action<LevelObjectiveState> ProgressChanged
        {
            add => 
                _progress.ProgressChanged += value;

            remove => 
                _progress.ProgressChanged -= value;
        }

        public event Action AllObjectivesCompleted
        {
            add => 
                _progress.AllObjectivesCompleted += value;

            remove => 
                _progress.AllObjectivesCompleted -= value;
        }

        public IReadOnlyList<LevelObjectiveState> Objectives => 
            _progress.Objectives;

        public bool HasObjectives => 
            _progress.HasObjectives;

        public bool AreAllObjectivesCompleted => 
            _progress.AreAllObjectivesCompleted;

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
                _campfireResourceTaker.Fired += OnBonfireLit;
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
                _campfireResourceTaker.Fired -= OnBonfireLit;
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

                if (!_progress.TryRegister(definition))
                {
                    Debug.LogError($"LevelObjectivesTracker: Duplicate objective ID '{definition.Id}'.", this);
                }
            }

            if (!HasObjectives)
            {
                Debug.LogError("LevelObjectivesTracker: Level has no valid objectives.", this);
            }
        }

        public bool ReportReached(string objectiveId)
        {
            return _progress.ReportReached(objectiveId);
        }

        public bool ReportBuilt(string objectiveId, int amount = 1)
        {
            return _progress.AddProgress(objectiveId, LevelObjectiveType.BuildStructure, amount);
        }

        public bool ReportIslandUnlocked(string objectiveId)
        {
            Initialize();
            return _progress.AddProgress(objectiveId, LevelObjectiveType.UnlockIsland, 1);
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

        public void ReportHelperPurchased(Loot.LootType lootType)
        {
            Initialize();

            foreach (LevelObjectiveState objective in Objectives)
            {
                if (objective.Definition.Type == LevelObjectiveType.BuyHelper &&
                    (objective.Definition.AnyLootType || objective.Definition.LootType == lootType))
                {
                    _progress.AddProgress(objective, 1);
                }
            }
        }

        public void ReportHelperUpgraded(int skillLevel, int lowestSkillLevel)
        {
            Initialize();

            foreach (LevelObjectiveState objective in Objectives)
            {
                if (objective.Definition.Type == LevelObjectiveType.UpgradeHelper)
                {
                    _progress.AddProgress(objective, 1);
                }
                else if (objective.Definition.Type == LevelObjectiveType.ReachHelperSkillLevel)
                {
                    _progress.AddProgress(objective, skillLevel - objective.CurrentAmount);
                }
                else if (objective.Definition.Type == LevelObjectiveType.ReachAllHelperSkillsLevel)
                {
                    _progress.AddProgress(objective, lowestSkillLevel - objective.CurrentAmount);
                }
            }
        }

        private void SubscribeToCollector(Collector collector)
        {
            if (collector != null && _subscribedCollectors.Add(collector))
            {
                collector.ItemCollected += OnItemCollected;
            }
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

        private void OnItemCollected(Loot.LootType lootType, int amount)
        {
            foreach (LevelObjectiveState objective in Objectives)
            {
                if (objective.Definition.Type == LevelObjectiveType.CollectResource &&
                    objective.Definition.LootType == lootType)
                {
                    _progress.AddProgress(objective, amount);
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

            foreach (LevelObjectiveState objective in Objectives)
            {
                LevelObjectiveDefinition definition = objective.Definition;

                if (definition.Type == LevelObjectiveType.SellResource &&
                    definition.LootType == lootType)
                {
                    _progress.AddProgress(objective, amount);
                }
                else if (definition.Type == LevelObjectiveType.EarnMoneyFromSales)
                {
                    _progress.AddProgress(objective, earnings);
                }
            }
        }

        private void OnBuildZoneBuilt(UnloadZone zone)
        {
            ReportBuilt(zone.ObjectiveId);
        }

        private void OnBonfireLit(CampfireResourceTaker campfire)
        {
            Initialize();

            foreach (LevelObjectiveState objective in Objectives)
            {
                if (objective.Definition.Type == LevelObjectiveType.LightBonfire)
                {
                    _progress.AddProgress(objective, 1);
                }
            }
        }
    }
}
