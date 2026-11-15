using System;
using System.Collections;
using UnityEngine;
using Levels;
using UnityEngine.UI;
using UnityEngine.Events;

namespace UI
{
    public sealed class LevelNotificationView : MonoBehaviour
    {
        [Header("Event source")]
        [SerializeField] private LevelObjectiveTarget _target;

        [Header("View")]
        [SerializeField] private GameObject _panel;           
        [SerializeField] private Image _messageText;

        [Header("Settings")]
        [SerializeField] private float _showDuration = 2f;
        [SerializeField] private bool _useUnscaledTime = true;

        [SerializeField] private UnityEvent _onHidden = new UnityEvent();

        private TypewriterEffect _typewriterEffect;

        public event Action Hidden;

        private Coroutine _routine;

        private void Awake()
        {
            if (_target == null)
            {
                Debug.LogError("LevelNotificationView: Target не назначен.", this);
                enabled = false;
                return;
            }
            if (_messageText != null)
            {
                _typewriterEffect = _messageText.GetComponent<TypewriterEffect>();
            }
           
            SetVisible(false);
        }

        private void OnEnable()
        {
            if (_target != null)
                _target.Reached += OnReached;
        }

        private void OnDisable()
        {
            if (_target != null)
                _target.Reached -= OnReached;

            if (_routine != null) { StopCoroutine(_routine); _routine = null; }
            SetVisible(false);
        }

        private void OnReached()
        {
            if (_routine != null) 
                StopCoroutine(_routine);

            _routine = StartCoroutine(ShowRoutine());

            if (_typewriterEffect != null)
            {
                _typewriterEffect.StartTyping(_showDuration, _useUnscaledTime);
            }
        }

        private IEnumerator ShowRoutine()
        {
            SetVisible(true);

            if (_useUnscaledTime)
                yield return new WaitForSecondsRealtime(_showDuration);
            else
                yield return new WaitForSeconds(_showDuration);

            SetVisible(false);
            _routine = null;

            Hidden?.Invoke();
            _onHidden?.Invoke();
        }

        private void SetVisible(bool visible)
        {
            if (_panel != null)
                _panel.SetActive(visible);

            if (_messageText != null)
                _messageText.gameObject.SetActive(visible);
        }
    }
}