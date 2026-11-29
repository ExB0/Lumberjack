using System;
using UnityEngine;

namespace Tutorial.TutorialUI
{
    public abstract class TutorialActivationCondition : MonoBehaviour
    {
        private bool _isMonitoring;
        private bool _hasCompleted;

        public event Action Satisfied;

        public abstract bool IsSatisfied { get; }

        private void OnDisable()
        {
            StopMonitoring();
        }

        public void StartMonitoring()
        {
            if (_hasCompleted)
            {
                Satisfied?.Invoke();
                return;
            }

            if (_isMonitoring)
            {
                return;
            }

            _isMonitoring = true;

            if (IsSatisfied)
            {
                Complete();
                return;
            }

            OnStartMonitoring();
        }

        public void StopMonitoring()
        {
            if (!_isMonitoring)
            {
                return;
            }

            _isMonitoring = false;
            OnStopMonitoring();
        }

        protected void CheckCondition()
        {
            if (_isMonitoring && IsSatisfied)
            {
                Complete();
            }
        }

        private void Complete()
        {
            if (_hasCompleted)
            {
                return;
            }

            _hasCompleted = true;
            StopMonitoring();
            Satisfied?.Invoke();
        }

        protected virtual void OnStartMonitoring()
        {
        }

        protected virtual void OnStopMonitoring()
        {
        }
    }
}
