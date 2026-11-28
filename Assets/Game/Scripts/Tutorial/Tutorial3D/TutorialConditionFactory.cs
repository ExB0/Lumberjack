using System;
using Buildings;
using GameResources;
using Interactables;
using Levels;
using Player;
using UnloadingArea;
using UnloadingArea.Trading;

namespace Tutorial.Tutorial3D
{
    internal sealed class TutorialConditionFactory
    {
        private readonly Harvester _harvester;
        private readonly LevelObjectivesTracker _objectivesTracker;
        private readonly bool _hasUiArrow;
        private readonly Action<string> _reportError;

        internal TutorialConditionFactory(Harvester harvester, LevelObjectivesTracker objectivesTracker, bool hasUiArrow, Action<string> reportError)
        {
            _harvester = harvester;
            _objectivesTracker = objectivesTracker;
            _hasUiArrow = hasUiArrow;
            _reportError = reportError;
        }

        internal Loot.LootType? ResourceLootType { get; private set; }
        internal bool IsSaleStep { get; private set; }

        internal ITutorialStepCondition Create(TutorialStep step)
        {
            ResourceLootType = null;
            IsSaleStep = false;

            if (step == null)
            {
                return InvalidStep("Step is empty.");
            }

            switch (step.Type)
            {
                case TutorialStepType.ClickButton when step.Button != null && _hasUiArrow:
                    return new TutorialButtonClickCondition(step.Button);

                case TutorialStepType.ClickButton:
                    return InvalidStep("Assign Button and UI Arrow.");

                case TutorialStepType.ReachTarget when step.Target != null && _harvester != null:
                    return new TutorialDistanceCondition(step.Target, step.completionDistance, _harvester);

                case TutorialStepType.ReachTarget:
                    return InvalidStep("Assign a target Transform and Harvester.");

                case TutorialStepType.CollectResource:
                    return CreateCollectionCondition(step);

                case TutorialStepType.HaveResource:
                    return CreateInventoryCondition(step);

                case TutorialStepType.BuildStructure when step.FindTargetComponent<UnloadZone>() is UnloadZone zone:
                    return new TutorialUnloadZoneBuiltCondition(zone);

                case TutorialStepType.BuildStructure:
                    return InvalidStep("Target must reference the building UnloadZone.");

                case TutorialStepType.SellResource:
                    return CreateSaleCondition(step);

                case TutorialStepType.ObjectiveWithBalance:
                    return CreateBalanceCondition(step);

                case TutorialStepType.CompleteObjective:
                    return CreateObjectiveCondition(step);

                case TutorialStepType.DestroyResource when step.FindTargetComponent<Resource>() is Resource resource:
                    return new TutorialResourceDestroyedCondition(resource);

                case TutorialStepType.DestroyResource:
                    return InvalidStep("Target must reference a Resource.");

                case TutorialStepType.ImproveBuilding:
                    return CreateImprovementCondition(step);

                case TutorialStepType.LightBonfire:
                    return CreateBonfireCondition(step);

                default:
                    return InvalidStep("Choose a step type in the Inspector.");
            }
        }

        private ITutorialStepCondition CreateCollectionCondition(TutorialStep step)
        {
            Collector collector = GetCollector();
            if (collector == null)
            {
                return InvalidStep("Player Collector is missing.");
            }

            ResourceLootType = step.CollectionLootType;
            return new TutorialCollectionCondition(collector, step.CollectionLootType, step.RequiredCollectionAmount);
        }

        private ITutorialStepCondition CreateInventoryCondition(TutorialStep step)
        {
            Collector collector = GetCollector();
            if (collector == null || collector.BackpackStacks == null)
            {
                return InvalidStep("Player Backpack is missing.");
            }

            ResourceLootType = step.InventoryLootType;
            return new TutorialInventoryCondition(collector.BackpackStacks, step.InventoryLootType, step.RequiredInventoryAmount);
        }

        private ITutorialStepCondition CreateSaleCondition(TutorialStep step)
        {
            UnloadZone zone = step.FindTargetComponent<UnloadZone>();
            Trader trader = zone != null ? zone.BuiltTrader : step.FindTargetComponent<Trader>();
            Collector collector = GetCollector();
            if (zone == null && trader == null)
            {
                return InvalidStep("Target must reference a Trader or its building UnloadZone.");
            }

            if (collector == null || collector.BackpackStacks == null)
            {
                return InvalidStep("Player Backpack is missing.");
            }

            IsSaleStep = true;
            return new TutorialSaleCondition(trader, collector.BackpackStacks, step.SaleLootType, step.RequiredSaleAmount, zone);
        }

        private ITutorialStepCondition CreateBalanceCondition(TutorialStep step)
        {
            if (step.Wallet == null || step.Target == null)
            {
                return InvalidStep("Assign Wallet and an arrow Target for the balance step.");
            }

            return CreateObjectiveCondition(step);
        }

        private ITutorialStepCondition CreateImprovementCondition(TutorialStep step)
        {
            if (!string.IsNullOrWhiteSpace(step.ObjectiveId))
            {
                return CreateObjectiveCondition(step);
            }

            UpgradableBuilding building = step.FindTargetComponent<UpgradableBuilding>();
            if (building != null)
            {
                return new TutorialBuildingImproved(building);
            }

            return InvalidStep("Assign a Target with UpgradableBuilding or an Objective ID.");
        }

        private ITutorialStepCondition CreateBonfireCondition(TutorialStep step)
        {
            if (!string.IsNullOrWhiteSpace(step.ObjectiveId))
            {
                return CreateObjectiveCondition(step);
            }

            CampfireResourceTaker campfire = step.FindTargetComponent<CampfireResourceTaker>();
            if (campfire != null)
            {
                return new TutorialBonfireLitCondition(campfire);
            }

            return InvalidStep("Assign a Target with CampfireResourceTaker or an Objective ID.");
        }

        private ITutorialStepCondition CreateObjectiveCondition(TutorialStep step)
        {
            if (_objectivesTracker != null && !string.IsNullOrWhiteSpace(step.ObjectiveId))
            {
                _objectivesTracker.Initialize();
                foreach (LevelObjectiveState objective in _objectivesTracker.Objectives)
                {
                    if (objective.Definition.Id == step.ObjectiveId)
                    {
                        if (objective.Definition.Type == LevelObjectiveType.CollectResource)
                        {
                            ResourceLootType = objective.Definition.LootType;
                        }
                        IsSaleStep = objective.Definition.Type == LevelObjectiveType.SellResource;
                        return new TutorialObjectiveCondition(objective);
                    }
                }
            }

            return InvalidStep($"Level objective '{step.ObjectiveId}' was not found. Check Tracker and Objective ID.");
        }

        private Collector GetCollector()
        {
            return _harvester != null ? _harvester.GetComponentInChildren<Collector>(true) : null;
        }

        private ITutorialStepCondition InvalidStep(string message)
        {
            _reportError(message);
            return null;
        }
    }
}
