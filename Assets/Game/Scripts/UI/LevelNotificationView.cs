using System;
using System.Collections;
using UnityEngine;
using Levels;
using UnityEngine.UI;
using UnityEngine.Events;
using Animations;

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

        private WaitForSeconds _showDurationWait;
        private WaitForSecondsRealtime _unscaledShowDurationWait;
        private TypewriterEffect _typewriterEffect;
        private Coroutine _routine;
        private int _openedFrame;

        public event Action Hidden;

        public bool IsVisible { get; private set; }

        private void Update()
        {
            if (!IsVisible || Time.frameCount == _openedFrame)
            {
                return;
            }

            int touchCount = Input.touchCount;
            bool pressed = touchCount == 0 && Input.GetMouseButtonDown(0);
            for (int i = 0; i < touchCount && !pressed; i++)
            {
                pressed = Input.GetTouch(i).phase == TouchPhase.Began;
            }

            if (pressed || Input.GetKeyDown(KeyCode.Space) ||
                Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                (_typewriterEffect != null && Input.anyKeyDown))
            {
                Advance();
            }
        }

        private void Awake()
        {
            _showDurationWait = new WaitForSeconds(_showDuration);
            _unscaledShowDurationWait = new WaitForSecondsRealtime(_showDuration);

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
            {
                _target.Reached += OnReached;
            }
        }

        private void OnDisable()
        {
            if (_target != null)
            {
                _target.Reached -= OnReached;
            }

            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
            SetVisible(false);
        }

        public void Advance()
        {
            if (!IsVisible)
            {
                return;
            }

            if (_typewriterEffect != null && _typewriterEffect.IsTyping)
            {
                _typewriterEffect.CompleteTyping();
            }
            else
            {
                Close();
            }
        }

        private void Close()
        {
            if (!IsVisible)
            {
                return;
            }

            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            SetVisible(false);
            Hidden?.Invoke();
            _onHidden?.Invoke();
        }

        private IEnumerator ShowRoutine()
        {
            SetVisible(true);

            if (_useUnscaledTime)
            {
                _unscaledShowDurationWait.waitTime = _showDuration;
                _unscaledShowDurationWait.Reset();
                yield return _unscaledShowDurationWait;
            }
            else
            {
                yield return _showDurationWait;
            }

            _routine = null;
            Close();
        }

        private void SetVisible(bool visible)
        {
            IsVisible = visible;
            if (_panel != null)
            {
                _panel.SetActive(visible);
            }

            if (_messageText != null)
            {
                _messageText.gameObject.SetActive(visible);
            }
        }

        private void OnReached()
        {
            _openedFrame = Time.frameCount;
            if (_routine != null)
            {
                StopCoroutine(_routine);
            }

            _routine = StartCoroutine(ShowRoutine());

            if (_typewriterEffect != null)
            {
                _typewriterEffect.StartTyping(_showDuration, _useUnscaledTime);
            }
        }
    }
}
