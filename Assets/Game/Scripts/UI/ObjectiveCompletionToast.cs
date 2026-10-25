using System.Collections;
using System.Collections.Generic;
using Levels;
using TMPro;
using UnityEngine;

namespace UI
{
    // Lives on the canvas, independently of the objectives window.
    public sealed class ObjectiveCompletionToast : MonoBehaviour
    {
        [SerializeField] private LevelObjectivesTracker _tracker;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private UnityEngine.UI.Image _icon;
        [SerializeField] private UnityEngine.UI.Image _fill;
        [SerializeField] private GameObject _check;
        [SerializeField] private TMP_Text _progress;
        [SerializeField, Min(1)] private float _holdSeconds = 2f;
        private readonly Queue<(LevelObjectiveState state, float from)> _pending = new();
        private readonly Dictionary<string, float> _lastProgress = new();
        private readonly HashSet<string> _seen = new();
        private Coroutine _routine;
        private Vector2 _rest;
        private LevelObjectiveState _current;

        private void Awake()
        {
            _rest = _panel.anchoredPosition;
            if (_heading != null) _heading.gameObject.SetActive(false);
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _panel.gameObject.SetActive(false);
        }
        private void OnEnable()
        {
            _tracker.Initialize();
            // Do not replay goals already complete when this HUD is enabled.
            foreach (var state in _tracker.Objectives)
                {
                _lastProgress[state.Definition.Id] = state.Progress;
                if (state.IsComplete) _seen.Add(state.Definition.Id);
            }
            _tracker.ProgressChanged += OnProgress;
        }
        private void OnDisable()
        {
            _tracker.ProgressChanged -= OnProgress;
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            _pending.Clear();
            _current = null;
            _panel.gameObject.SetActive(false);
        }
        private void OnProgress(LevelObjectiveState state)
        {
            _lastProgress.TryGetValue(state.Definition.Id, out float from);
            _lastProgress[state.Definition.Id] = state.Progress;
            if (!state.IsComplete || !_seen.Add(state.Definition.Id)) return;
            _pending.Enqueue((state, from));
            if (_routine == null) _routine = StartCoroutine(ShowQueue());
        }
        private IEnumerator ShowQueue()
        {
            while (_pending.Count > 0)
            {
                var next = _pending.Dequeue();
                _current = next.state;
                _fill.fillAmount = next.from;
                _check.SetActive(false);
                _progress.text = $"{Mathf.RoundToInt(next.from * _current.RequiredAmount)} / {_current.RequiredAmount}";
                _description.text = _current.Definition.Description;
                _icon.sprite = _current.Definition.Icon;
                _icon.enabled = _icon.sprite != null;
                _panel.gameObject.SetActive(true);
                yield return Fade(true);
                for (float time = 0; time < .8f; time += Time.unscaledDeltaTime)
                {
                    _fill.fillAmount = Mathf.Lerp(next.from, 1, Mathf.SmoothStep(0, 1, time / .8f));
                    _progress.text = $"{Mathf.RoundToInt(_fill.fillAmount * _current.RequiredAmount)} / {_current.RequiredAmount}";
                    yield return null;
                }
                _fill.fillAmount = 1;
                _progress.text = $"{_current.RequiredAmount} / {_current.RequiredAmount}";
                _check.SetActive(true);
                yield return new WaitForSecondsRealtime(_holdSeconds);
                yield return Fade(false);
                _panel.gameObject.SetActive(false);
                yield return new WaitForSecondsRealtime(.15f);
            }
            _current = null;
            _routine = null;
        }
        private IEnumerator Fade(bool entering)
        {
            float duration = entering ? .3f : .25f;
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                float value = Mathf.SmoothStep(0, 1, time / duration);
                float visibility = entering ? value : 1 - value;
                _group.alpha = visibility;
                _panel.anchoredPosition = _rest + Vector2.up * (28 * (1 - visibility));
                yield return null;
            }
            _group.alpha = entering ? 1 : 0;
            _panel.anchoredPosition = _rest;
        }
    }
}
