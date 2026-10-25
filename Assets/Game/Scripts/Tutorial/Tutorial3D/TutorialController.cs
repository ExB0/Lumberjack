using System;
using Levels;
using UnityEngine;
using GameResources;
using Player;
using UnloadingArea;
using UnloadingArea.Trading;

namespace Tutorial.Tutorial3D
{
    public class TutorialController : MonoBehaviour
    {
        [SerializeField] private Harvester _harvester;
        [SerializeField] private LevelObjectivesTracker _objectivesTracker;
        [SerializeField] private ArrowLine _arrow;
        [SerializeField] private TutorialStep[] _steps;
        [SerializeField] private bool _startOnAwake = true;

        private int _currentStepIndex = -1;
        private ITutorialStepCondition _currentCondition;
        private LevelObjectiveState _collectionObjective;
        private Resource _guidedResource;
        private float _nextResourceSearch;

        public event Action Completed;

        public bool IsRunning => _steps != null &&
                                 _currentStepIndex >= 0 &&
                                 _currentStepIndex < _steps.Length;

        private void Awake()
        {
            if (_arrow != null)
                _arrow.Hide();

            if (_startOnAwake)
                Begin();
        }

        private void Update()
        {
            if (IsRunning == false)
                return;

            if (_currentCondition != null && _currentCondition.IsComplete)
                CompleteCurrentStep();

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
                return;

            int nextIndex = _currentStepIndex + 1;

            if (nextIndex >= _steps.Length)
                Finish();
            else
                ShowStep(nextIndex);
        }

        public void Skip()
        {
            if (IsRunning)
                Finish();
        }

        private void ShowStep(int index)
        {
            DisposeCurrentCondition();

            _currentStepIndex = index;
            TutorialStep step = _steps[index];
            _collectionObjective = null;
            _guidedResource = null;
            _nextResourceSearch = 0;
            _currentCondition = CreateCondition(step);

            if (_arrow != null)
                _arrow.SetTarget(step.Target);

            if (_collectionObjective != null)
            {
                _guidedResource = FindTargetComponent<Resource>(step.Target);
                if (_guidedResource != null && _guidedResource.IsAvailable)
                    _arrow?.SetTarget(_guidedResource.transform);
                RefreshResourceTarget();
            }
        }

        private void RefreshResourceTarget()
        {
            if (_collectionObjective == null || _arrow == null) return;
            if (_collectionObjective.IsComplete) { _arrow.Hide(); return; }
            if (_guidedResource != null && _guidedResource.IsAvailable) return;

            _arrow.Hide();
            _guidedResource = null;
            if (Time.unscaledTime < _nextResourceSearch) return;
            _nextResourceSearch = Time.unscaledTime + .25f;
            Vector3 origin = _harvester != null ? _harvester.transform.position : transform.position;
            float nearest = float.PositiveInfinity;
            foreach (var candidate in FindObjectsOfType<Resource>())
            {
                if (candidate.gameObject.scene != gameObject.scene || !candidate.IsAvailable ||
                    candidate.LootType != _collectionObjective.Definition.LootType) continue;
                float distance = (candidate.transform.position - origin).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                _guidedResource = candidate;
            }

            if (_guidedResource != null) _arrow.SetTarget(_guidedResource.transform);
        }

        private void Finish()
        {
            DisposeCurrentCondition();

            _currentStepIndex = -1;
            enabled = false;

            if (_arrow != null)
                _arrow.gameObject.SetActive(false);

            Completed?.Invoke();
        }

        private ITutorialStepCondition CreateCondition(TutorialStep step)
        {
            if (_objectivesTracker != null && !string.IsNullOrWhiteSpace(step.ObjectiveId))
            {
                _objectivesTracker.Initialize();
                foreach (LevelObjectiveState objective in _objectivesTracker.Objectives)
                {
                    if (objective.Definition.Id == step.ObjectiveId)
                    {
                        if (objective.Definition.Type == LevelObjectiveType.CollectResource)
                            _collectionObjective = objective;
                        return new ObjectiveCondition(objective);
                    }
                }

                Debug.LogError($"Tutorial objective '{step.ObjectiveId}' was not found.", this);
            }

            if (step.WaitForSale)
            {
                Trader trader = FindTargetComponent<Trader>(step.Target);
                Collector collector = _harvester != null
                    ? _harvester.GetComponentInChildren<Collector>(true)
                    : null;
                return new TutorialSaleCondition(
                    trader,
                    collector != null ? collector.BackpackStacks : null,
                    step.SaleLootType,
                    step.RequiredSaleAmount);
            }
            Resource resource = FindTargetComponent<Resource>(step.Target);

            if (resource != null)
            {
                return new TutorialResourceDestroyedCondition(resource);
            }

            UnloadZone unloadZone = FindTargetComponent<UnloadZone>(step.Target);

            if (unloadZone != null)
                return new TutorialUnloadZoneBuiltCondition(unloadZone);

            return new TutorialDistanceCondition(
                step.Target,
                step.completionDistance,
                _harvester);
        }

        private void OnDisable()
        {
            DisposeCurrentCondition();
            if (_arrow != null) _arrow.Hide();
        }

        private void OnEnable()
        {
            if (IsRunning && _currentCondition == null)
                ShowStep(_currentStepIndex);
        }

        // Reuses committed objective progress, including actions made before this step.
        private sealed class ObjectiveCondition : ITutorialStepCondition
        {
            private readonly LevelObjectiveState _objective;
            public ObjectiveCondition(LevelObjectiveState objective) => _objective = objective;
            public bool IsComplete => _objective.IsComplete;
            public void Dispose() { }
        }

        private void DisposeCurrentCondition()
        {
            _currentCondition?.Dispose();
            _currentCondition = null;
            _collectionObjective = null;
            _guidedResource = null;
        }

        private static T FindTargetComponent<T>(Transform target) where T : Component
        {
            if (target == null)
                return null;

            return target.GetComponentInChildren<T>();
        }
    }
}
