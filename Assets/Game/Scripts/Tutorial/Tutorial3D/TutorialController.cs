using GameResources;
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

        private int _currentStepIndex = -1;
        private bool _isSaleStep;
        private float _nextResourceSearch;
        private Loot.LootType? _resourceLootType;
        private ITutorialStepCondition _currentCondition;
        private Resource _guidedResource;
        private PlayerWallet _balanceWallet;

        public event Action Completed;

        public bool IsRunning => _steps != null &&
                                 _currentStepIndex >= 0 &&
                                 _currentStepIndex < _steps.Length;

        private bool CanShowWorldArrow => _balanceWallet == null ||
            _balanceWallet.Money >= _steps[_currentStepIndex].RequiredMoney;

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

            var factory = new TutorialConditionFactory(_harvester, _objectivesTracker, _uiArrow != null, ReportInvalidStep);

            _currentCondition = factory.Create(step);

            if (_currentCondition == null)
            {
                _currentStepIndex = -1;
                enabled = false;
                return;
            }

            _resourceLootType = factory.ResourceLootType;
            _isSaleStep = factory.IsSaleStep;

            if (step.Type == TutorialStepType.ObjectiveWithBalance)
            {
                _balanceWallet = step.Wallet;
                _balanceWallet.MoneyChanged += OnGuidanceMoneyChanged;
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
                _guidedResource = step.FindTargetComponent<Resource>();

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

            TutorialStep step = _steps[_currentStepIndex];
            UnloadZone zone = step.FindTargetComponent<UnloadZone>();
            Trader trader = zone != null ? zone.BuiltTrader : step.FindTargetComponent<Trader>();
            _arrow.SetTarget(CanShowWorldArrow && trader != null ? trader.transform : null);
        }

        private void RefreshResourceTarget()
        {
            if (!_resourceLootType.HasValue || _arrow == null)
            {
                return;
            }

            if (!CanShowWorldArrow || (_currentCondition != null && _currentCondition.IsComplete))
            {
                _arrow.Hide();
                return;
            }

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

        private void ReportInvalidStep(string message)
        {
            Debug.LogError($"Tutorial step {_currentStepIndex + 1}: {message}", this);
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
    }
}