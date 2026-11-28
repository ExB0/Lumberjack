using Buildings;
using GameResources;
using Interactables;
using Levels;
using Player;
using System;
using Tutorial.TutorialUI;
using UnityEngine;
using UnloadingArea;
using UnloadingArea.Trading;

namespace Tutorial.Tutorial3D
{
    public class TutorialController : MonoBehaviour
    {
        private const float ResourceSearchInterval = .25f;

        [SerializeField] private Harvester _harvester;
        [SerializeField] private LevelObjectivesTracker _objectivesTracker;
        [SerializeField] private ArrowLine _arrow;
        [SerializeField] private TutorialUIArrow _uiArrow;
        [SerializeField] private TutorialButtonFocus _buttonFocus;
        [SerializeField] private TutorialStep[] _steps;
        [SerializeField] private bool _startOnAwake = true;

        private PlayerWallet _balanceWallet;
        private bool CanShowWorldArrow => _balanceWallet == null ||
            _balanceWallet.Money >= _steps[_currentStepIndex].RequiredMoney;

        private int _currentStepIndex = -1;
        private ITutorialStepCondition _currentCondition;
        private Loot.LootType? _resourceLootType;
        private bool _isSaleStep;
        private Resource _guidedResource;
        private float _nextResourceSearch;

        public event Action Completed;

        public bool IsRunning => _steps != null &&
                                 _currentStepIndex >= 0 &&
                                 _currentStepIndex < _steps.Length;

        private void Awake()
        {
            if (_arrow != null)
            {
                _arrow.Hide();
            }
            if (_uiArrow != null)
            {
                _uiArrow.Hide();
            }
            if (_buttonFocus != null)
            {
                _buttonFocus.Hide();
            }

            gameObject.SetActive(_startOnAwake);
        }

        private void Start()
        {
            if (_startOnAwake)
            {
                Begin();
            }
        }

        private void Update()
        {
            if (IsRunning == false)
            {
                return;
            }

            if (_currentCondition != null && _currentCondition.IsComplete)
            {
                CompleteCurrentStep();
            }

            RefreshSaleTarget();
            RefreshResourceTarget();
        }

        public void Begin()
        {
            enabled = true;
            if (_steps == null || _steps.Length == 0)
            {
                Finish();
                return;
            }

            ShowStep(0);
        }

        public void CompleteCurrentStep()
        {
            if (!IsRunning)
            {
                return;
            }

            int nextIndex = _currentStepIndex + 1;

            if (nextIndex >= _steps.Length)
            {
                Finish();
            }
            else
            {
                ShowStep(nextIndex);
            }
        }

        public void Skip()
        {
            if (IsRunning)
            {
                Finish();
            }
        }

        private void ShowStep(int index)
        {
            DisposeCurrentCondition();

            _currentStepIndex = index;
            TutorialStep step = _steps[index];
            _resourceLootType = null;
            _guidedResource = null;
            _nextResourceSearch = 0;
            _currentCondition = CreateCondition(step);
            if (_currentCondition == null)
            {
                _currentStepIndex = -1;
                enabled = false;
                return;
            }

            if (step.Type == TutorialStepType.ClickButton)
            {
                if (_arrow != null)
                {
                    _arrow.Hide();
                }

                if (_buttonFocus != null)
                {
                    _buttonFocus.Show(step.Button.transform as RectTransform);
                }
                if (_uiArrow != null)
                {
                    _uiArrow.SetTarget(step.Button.transform as RectTransform);
                }
                else
                {
                    Debug.LogError("TutorialController: UI Arrow is not assigned for a button step.", this);
                }
            }
            else
            {
                if (_uiArrow != null)
                {
                    _uiArrow.Hide();
                }

                if (_arrow != null)
                {
                    _arrow.gameObject.SetActive(true);
                    _arrow.SetTarget(CanShowWorldArrow ? step.Target : null);
                }
            }

            if (_resourceLootType.HasValue && CanShowWorldArrow)
            {
                _guidedResource = FindTargetComponent<Resource>(step.Target);
                if (_guidedResource != null && _guidedResource.IsAvailable)
                {
                    _arrow?.SetTarget(_guidedResource.transform);
                }

                RefreshResourceTarget();
            }
        }

        private void RefreshSaleTarget()
        {
            if (!_isSaleStep || _arrow == null || !IsRunning)
            {
                return;
            }
            Transform target = _steps[_currentStepIndex].Target;
            UnloadZone zone = FindTargetComponent<UnloadZone>(target);
            Trader trader = zone != null ? zone.BuiltTrader : FindTargetComponent<Trader>(target);
            _arrow.SetTarget(CanShowWorldArrow && trader != null ? trader.transform : null);
        }

        private void RefreshResourceTarget()
        {
            if (!_resourceLootType.HasValue || _arrow == null)
            {
                return;
            }
            if (!CanShowWorldArrow) { _arrow.Hide(); return; }
            if (_currentCondition != null && _currentCondition.IsComplete) { _arrow.Hide(); return; }
            if (_guidedResource != null && _guidedResource.IsAvailable)
            {
                return;
            }

            _arrow.Hide();
            _guidedResource = null;
            if (Time.unscaledTime < _nextResourceSearch)
            {
                return;
            }
            _nextResourceSearch = Time.unscaledTime + ResourceSearchInterval;
            Vector3 origin = _harvester != null ? _harvester.transform.position : transform.position;
            float nearest = float.PositiveInfinity;
            foreach (var candidate in FindObjectsOfType<Resource>())
            {
                if (candidate.gameObject.scene != gameObject.scene || !candidate.IsAvailable ||
                    candidate.LootType != _resourceLootType.Value)
                {
                    continue;
                }

                float distance = (candidate.transform.position - origin).sqrMagnitude;
                if (distance >= nearest)
                {
                    continue;
                }
                nearest = distance;
                _guidedResource = candidate;
            }

            if (_guidedResource != null)
            {
                _arrow.SetTarget(_guidedResource.transform);
            }
        }

        private void Finish()
        {
            DisposeCurrentCondition();

            _currentStepIndex = -1;
            enabled = false;

            if (_arrow != null)
            {
                _arrow.gameObject.SetActive(false);
            }
            if (_uiArrow != null)
            {
                _uiArrow.Hide();
            }

            Completed?.Invoke();
        }

        private ITutorialStepCondition CreateCondition(TutorialStep step)
        {
            if (step == null)
            {
                return InvalidStep("Step is empty.");
            }

            switch (step.Type)
            {
                case TutorialStepType.ClickButton:
                    if (step.Button == null || _uiArrow == null)
                    {
                        return InvalidStep("Assign Button and UI Arrow.");
                    }
                    return new TutorialButtonClickCondition(step.Button);

                case TutorialStepType.ReachTarget:
                    if (step.Target == null || _harvester == null)
                    {
                        return InvalidStep("Assign a target Transform and Harvester.");
                    }
                    return new TutorialDistanceCondition(step.Target, step.completionDistance, _harvester);

                case TutorialStepType.CollectResource:
                    {
                        Collector collector = GetCollector();
                        if (collector == null)
                        {
                            return InvalidStep("Player Collector is missing.");
                        }

                        _resourceLootType = step.CollectionLootType;
                        return new TutorialCollectionCondition(collector, step.CollectionLootType, step.RequiredCollectionAmount);
                    }

                case TutorialStepType.HaveResource:
                    {
                        Collector collector = GetCollector();
                        if (collector == null || collector.BackpackStacks == null)
                        {
                            return InvalidStep("Player Backpack is missing.");
                        }
                        _resourceLootType = step.InventoryLootType;
                        return new TutorialInventoryCondition(collector.BackpackStacks, step.InventoryLootType,
                            step.RequiredInventoryAmount);
                    }

                case TutorialStepType.BuildStructure:
                    {
                        UnloadZone zone = FindTargetComponent<UnloadZone>(step.Target);
                        return zone != null ? new TutorialUnloadZoneBuiltCondition(zone)
                            : InvalidStep("Target must reference the building UnloadZone.");
                    }

                case TutorialStepType.SellResource:
                    {
                        UnloadZone zone = FindTargetComponent<UnloadZone>(step.Target);
                        Trader trader = zone != null ? zone.BuiltTrader : FindTargetComponent<Trader>(step.Target);
                        Collector collector = GetCollector();
                        if (zone == null && trader == null)
                        {
                            return InvalidStep("Target must reference a Trader or its building UnloadZone.");
                        }
                        if (collector == null || collector.BackpackStacks == null)
                        {
                            return InvalidStep("Player Backpack is missing.");
                        }
                        _isSaleStep = true;
                        return new TutorialSaleCondition(trader, collector.BackpackStacks,
                            step.SaleLootType, step.RequiredSaleAmount, zone);
                    }

                case TutorialStepType.ObjectiveWithBalance:
                    {
                        if (step.Wallet == null || step.Target == null)
                        {
                            return InvalidStep("Assign Wallet and an arrow Target for the balance step.");
                        }
                        ITutorialStepCondition condition = CreateObjectiveCondition(step);
                        if (condition != null)
                        {
                            _balanceWallet = step.Wallet;
                            _balanceWallet.MoneyChanged += OnGuidanceMoneyChanged;
                        }
                        return condition;
                    }

                case TutorialStepType.CompleteObjective:
                    return CreateObjectiveCondition(step);

                case TutorialStepType.DestroyResource:
                    {
                        Resource resource = FindTargetComponent<Resource>(step.Target);
                        return resource != null ? new TutorialResourceDestroyedCondition(resource)
                            : InvalidStep("Target must reference a Resource.");
                    }

                case TutorialStepType.ImproveBuilding:
                    {
                        if (!string.IsNullOrWhiteSpace(step.ObjectiveId))
                        {
                            return CreateObjectiveCondition(step);
                        }

                        UpgradableBuilding building = FindTargetComponent<UpgradableBuilding>(step.Target);
                        if (building != null)
                        {
                            return new TutorialBuildingImproved(building);
                        }

                        return InvalidStep("Assign a Target with UpgradableBuilding or an Objective ID.");
                    }
                case TutorialStepType.LightBonfire:
                    {
                        if (!string.IsNullOrWhiteSpace(step.ObjectiveId))
                        {
                            return CreateObjectiveCondition(step);
                        }

                        CampfireResourceTaker campfire = FindTargetComponent<CampfireResourceTaker>(step.Target);
                        if (campfire != null)
                        {
                            return new TutorialBonfireLitCondition(campfire);
                        }

                        return InvalidStep("Assign a Target with CampfireResourceTaker or an Objective ID.");
                    }

                default:
                    return InvalidStep("Choose a step type in the Inspector.");
            }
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
                            _resourceLootType = objective.Definition.LootType;
                        }
                        _isSaleStep = objective.Definition.Type == LevelObjectiveType.SellResource;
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
            Debug.LogError($"Tutorial step {_currentStepIndex + 1}: {message}", this);
            return null;
        }

        private void OnDisable()
        {
            DisposeCurrentCondition();
            if (_arrow != null)
            {
                _arrow.Hide();
            }

            if (_uiArrow != null)
            {
                _uiArrow.Hide();
            }
        }

        private void OnEnable()
        {
            if (IsRunning && _currentCondition == null)
            {
                ShowStep(_currentStepIndex);
            }
        }

        private void OnGuidanceMoneyChanged(int money)
        {
            if (!IsRunning || _arrow == null || _steps[_currentStepIndex].Type == TutorialStepType.ClickButton)
            {
                return;
            }

            if (!CanShowWorldArrow)
            {
                _arrow.Hide();
            }
            else if (_resourceLootType.HasValue)
            {
                if (_guidedResource != null && _guidedResource.IsAvailable)
                {
                    _arrow.SetTarget(_guidedResource.transform);
                }
                else
                {
                    RefreshResourceTarget();
                }
            }
            else if (_isSaleStep)
            {
                RefreshSaleTarget();
            }
            else
            {
                _arrow.SetTarget(_steps[_currentStepIndex].Target);
            }
        }

        private void DisposeCurrentCondition()
        {
            if (_balanceWallet != null)
            {
                _balanceWallet.MoneyChanged -= OnGuidanceMoneyChanged;
            }

            _balanceWallet = null;
            if (_buttonFocus != null)
            {
                _buttonFocus.Hide();
            }

            _currentCondition?.Dispose();
            _currentCondition = null;
            _isSaleStep = false;
            _resourceLootType = null;
            _guidedResource = null;
        }

        private static T FindTargetComponent<T>(Transform target) where T : Component
        {
            if (target == null)
            {
                return null;
            }

            return target.GetComponentInChildren<T>(true);
        }
    }
}