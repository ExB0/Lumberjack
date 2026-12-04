using System;
using System.Collections;
using System.Collections.Generic;
using Levels;
using TMPro;
using UnityEngine;

namespace UI
{
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class ObjectiveCompletionToast : MonoBehaviour
    {
        private const float FillAnimationDuration = .8f;
        private const float DelayAfterFill = .15f;
        private const float EnterDuration = .3f;
        private const float ExitDuration = .25f;
        private const int SlideOffset = 28;
        private readonly Queue<(LevelObjectiveState State, float From)> _pending = new();
        private readonly Dictionary<string, float> _lastProgress = new();
        private readonly HashSet<string> _seen = new();
        private readonly WaitForSecondsRealtime _holdWait = new(0f);
        private readonly WaitForSecondsRealtime _afterFillWait = new(DelayAfterFill);

        [SerializeField] private LevelObjectivesTracker _tracker;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private UnityEngine.UI.Image _icon;
        [SerializeField] private UnityEngine.UI.Image _fill;
        [SerializeField] private GameObject _check;
        [SerializeField] private TMP_Text _progress;
        [SerializeField]
        [Min(1)]
        private float _holdSeconds = 2f;

        private Coroutine _routine;
        private Vector2 _rest;
        private LevelObjectiveState _current;
        private RectTransform _panel;
        private CanvasGroup _group;

        public event Action Finished;

        private void Awake()
        {
            _panel = GetComponent<RectTransform>();
            _group = GetComponent<CanvasGroup>();

            _rest = _panel.anchoredPosition;

            if (_heading != null)
            {
                _heading.gameObject.SetActive(false);
            }

            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        private void OnEnable()
        {
            _tracker.Initialize();

            foreach (var state in _tracker.Objectives)
            {
                _lastProgress[state.Definition.Id] = state.Progress;
                if (state.IsComplete)
                {
                    _seen.Add(state.Definition.Id);
                }
            }

            _tracker.ProgressChanged += OnProgress;
        }

        private void OnDisable()
        {
            _tracker.ProgressChanged -= OnProgress;
            if (_routine != null)
            {
                StopCoroutine(_routine);
            }

            _routine = null;
            _pending.Clear();
            _current = null;
        }

        private IEnumerator ShowQueue()
        {
            while (_pending.Count > 0)
            {
                var (state, from) = _pending.Dequeue();

                _current = state;
                _fill.fillAmount = from;

                _check.SetActive(false);

                UpdateProgressText();
                _description.text = _current.Definition.Description;
                _icon.sprite = _current.Definition.Icon;
                _icon.enabled = _icon.sprite != null;

                yield return Fade(true);

                for (float time = 0; time < FillAnimationDuration; time += Time.unscaledDeltaTime)
                {
                    _fill.fillAmount = Mathf.Lerp(from, 1, Mathf.SmoothStep(0, 1, time / FillAnimationDuration));
                    UpdateProgressText();
                    yield return null;
                }

                _fill.fillAmount = 1;
                _progress.text = $"{_current.RequiredAmount} / {_current.RequiredAmount}";
                _check.SetActive(true);

                _holdWait.waitTime = _holdSeconds;
                _holdWait.Reset();
                yield return _holdWait;
                yield return Fade(false);
                _afterFillWait.Reset();
                yield return _afterFillWait;
            }

            Finished?.Invoke();

            _current = null;
            _routine = null;
        }

        private void UpdateProgressText()
        {
            int amount = Mathf.RoundToInt(_fill.fillAmount * _current.RequiredAmount);
            _progress.text = $"{amount} / {_current.RequiredAmount}";
        }

        private IEnumerator Fade(bool entering)
        {
            float duration = entering ? EnterDuration : ExitDuration;
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                float value = Mathf.SmoothStep(0, 1, time / duration);
                float visibility = entering ? value : 1 - value;
                _group.alpha = visibility;
                _panel.anchoredPosition = _rest + (Vector2.up * (SlideOffset * (1 - visibility)));
                yield return null;
            }

            _group.alpha = entering ? 1 : 0;
            _panel.anchoredPosition = _rest;
        }

        private void OnProgress(LevelObjectiveState state)
        {
            _lastProgress.TryGetValue(state.Definition.Id, out float from);
            _lastProgress[state.Definition.Id] = state.Progress;
            if (!state.IsComplete || !_seen.Add(state.Definition.Id))
            {
                return;
            }

            _pending.Enqueue((state, from));
            if (_routine == null)
            {
                _routine = StartCoroutine(ShowQueue());
            }
        }
    }
}