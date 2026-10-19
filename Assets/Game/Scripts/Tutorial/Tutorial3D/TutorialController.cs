using System;
using UnityEngine;
using GameResources;
using Player;
using UnloadingArea;\nusing UnloadingArea.Trading;

namespace Tutorial.Tutorial3D
{
    public class TutorialController : MonoBehaviour
    {
        [SerializeField] private Harvester _harvester;
        [SerializeField] private ArrowLine _arrow;
        [SerializeField] private TutorialStep[] _steps;
        [SerializeField] private bool _startOnAwake = true;

        private int _currentStepIndex = -1;
        private ITutorialStepCondition _currentCondition;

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
        }

        public void Begin()
        {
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
            _currentCondition = CreateCondition(step);

            if (_arrow != null)
                _arrow.SetTarget(step.Target);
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
        {\n            if (step.WaitForSale)\n            {\n                Trader trader = FindTargetComponent<Trader>(step.Target);\n                Collector collector = _harvester != null\n                    ? _harvester.GetComponentInChildren<Collector>(true)\n                    : null;\n                return new TutorialSaleCondition(\n                    trader,\n                    collector != null ? collector.BackpackStacks : null,\n                    step.SaleLootType,\n                    step.RequiredSaleAmount);\n            }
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

        private void DisposeCurrentCondition()
        {
            _currentCondition?.Dispose();
            _currentCondition = null;
        }

        private static T FindTargetComponent<T>(Transform target) where T : Component
        {
            if (target == null)
                return null;

            return target.GetComponentInChildren<T>();
        }
    }
}
