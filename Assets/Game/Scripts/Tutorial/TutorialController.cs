using System;
using TMPro;
using UnityEngine;

namespace Tutorial
{
    public class TutorialController : MonoBehaviour
    {
        [Serializable]
        private class Step
        {
            [TextArea]
            public string instruction;
            public Transform target;
        }

        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _instructionText;
        [SerializeField] private TutorialArrow _arrow;
        [SerializeField] private Step[] _steps;
        [SerializeField] private bool _startOnAwake = true;

        private int _currentStepIndex = -1;

        public event Action<int> StepStarted;
        public event Action Completed;

        public int CurrentStepIndex => _currentStepIndex;
        public bool IsRunning => _steps != null &&
                                 _currentStepIndex >= 0 &&
                                 _currentStepIndex < _steps.Length;

        private void Awake()
        {
            if (_panel != null)
                _panel.SetActive(false);

            if (_arrow != null)
                _arrow.Hide();

            if (_startOnAwake)
                Begin();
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
            _currentStepIndex = index;
            Step step = _steps[index];

            if (_panel != null)
                _panel.SetActive(true);

            if (_instructionText != null)
                _instructionText.text = step.instruction;

            if (_arrow != null)
                _arrow.SetTarget(step.target);

            StepStarted?.Invoke(index);
        }

        private void Finish()
        {
            _currentStepIndex = -1;

            if (_panel != null)
                _panel.SetActive(false);

            if (_arrow != null)
                _arrow.Hide();

            Completed?.Invoke();
        }
    }
}
