using System;
using UnityEngine;

namespace Tutorial.TutorialUI
{
    public class TutorialUIController : MonoBehaviour
    {
        [SerializeField] private TutorialUIArrow _arrow;

        [SerializeField] private TutorialUIStep[] _steps;

        [SerializeField] private bool _startOnAwake = true;

        [SerializeField] private TutorialActivationCondition _activationCondition;

        private int _currentStepIndex = -1;
        private bool _currentTargetWasActive;

        public event Action Completed;

        public bool IsRunning => _steps != null &&
                                 _currentStepIndex >= 0 &&
                                 _currentStepIndex < _steps.Length;

        private void Awake()
        {
            if (_arrow == null)
            {
                _arrow = GetComponentInChildren<TutorialUIArrow>(true);
            }

            if (_arrow != null)
            {
                _arrow.Hide();
            }

            if (_activationCondition != null)
            {
                _activationCondition.Satisfied += OnActivationConditionSatisfied;
                _activationCondition.StartMonitoring();
            }
            else if (_startOnAwake)
            {
                Begin();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeFromCurrentButton();
            StopWaitingForActivation();
        }

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            UpdateArrowForStep(_steps[_currentStepIndex], false);
        }

        public void Begin()
        {
            StopWaitingForActivation();

            if (_steps == null || _steps.Length == 0)
            {
                Finish();
                return;
            }

            ShowStep(0);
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
            UnsubscribeFromCurrentButton();
            _currentStepIndex = index;

            TutorialUIStep step = _steps[index];
            UpdateArrowForStep(step, true);

            if (step == null || step.Button == null)
            {
                return;
            }

            if (step.Button.enabled == false)
            {
                step.Button.enabled = true;
            }

            step.Button.onClick.AddListener(CompleteCurrentStep);
        }

        private void CompleteCurrentStep()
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

        private void StopWaitingForActivation()
        {
            if (_activationCondition == null)
            {
                return;
            }

            _activationCondition.Satisfied -= OnActivationConditionSatisfied;
            _activationCondition.StopMonitoring();
        }

        private void UpdateArrowForStep(TutorialUIStep step, bool forceReposition)
        {
            RectTransform target = step != null ? step.Target : null;
            bool targetIsActive = target != null && target.gameObject.activeInHierarchy;

            if (!forceReposition && targetIsActive == _currentTargetWasActive)
            {
                return;
            }

            _currentTargetWasActive = targetIsActive;
            if (_arrow == null)
            {
                return;
            }

            if (targetIsActive)
            {
                _arrow.SetTarget(target);
            }
            else
            {
                _arrow.Hide();
            }
        }

        private void UnsubscribeFromCurrentButton()
        {
            if (_steps == null || _currentStepIndex < 0 || _currentStepIndex >= _steps.Length)
            {
                return;
            }

            TutorialUIStep step = _steps[_currentStepIndex];
            if (step != null && step.Button != null)
            {
                step.Button.onClick.RemoveListener(CompleteCurrentStep);
            }
        }

        private void Finish()
        {
            UnsubscribeFromCurrentButton();
            _currentStepIndex = -1;
            _currentTargetWasActive = false;

            if (_arrow != null)
            {
                _arrow.Hide();
            }

            Completed?.Invoke();
        }

        private void OnActivationConditionSatisfied()
        {
            Begin();
        }
    }
}
