using Controller;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class MovementIntroduction : MonoBehaviour
    {
        [SerializeField] private Mover _player;
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private CanvasGroup _group;
        [Header("Animated presentation")]
        [SerializeField] private RectTransform _card;
        [SerializeField] private KeyboardInstructionDemo _keyboardDemo;
        [SerializeField] private TouchInstructionDemo _touchDemo;
        [SerializeField] private RectTransform _success;
        [SerializeField] private CanvasGroup _successGroup;
        [SerializeField] private RectTransform _glint;
        [SerializeField] private CanvasGroup _glintGroup;
        [SerializeField] private Image _progress;
        private Vector3 _previous;
        private Vector2 _origin;
        private float _distance;
        private bool _finished;
        private float _elapsed;
        private float _completionTime;
        private bool _touchMode;
        public bool IsComplete => _finished;
        public bool IsVisible => _panel.activeSelf;

        private void Awake()
        {
            _origin = _card.anchoredPosition;
        }
        private void OnEnable()
        {
            _previous = _player.transform.position;
            _panel.SetActive(!_finished);
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _elapsed = 0;
            _group.alpha = 0;
            _success.gameObject.SetActive(false);
            RefreshDevice();
        }

        public void RefreshDevice()
        {
            _touchMode = DeviceDetector.IsTouchDevice;

            _keyboardDemo.gameObject.SetActive(!_touchMode && !_finished);
            _touchDemo.gameObject.SetActive(_touchMode && !_finished);
        }

        private void Update()
        {
            if (!_panel.activeSelf) return;
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            Vector3 position = _player.transform.position;
            Vector3 delta = position - _previous;
            delta.y = 0;
            _previous = position;
            // Count actual travel, not input against an obstacle or teleportation.
            if (!_finished && _player.IsMoving && delta.magnitude < 1f)
            {
                _distance += delta.magnitude;
                if (_distance >= 1.2f) Complete();
            }
            _progress.fillAmount = Mathf.MoveTowards(_progress.fillAmount, Mathf.Clamp01(_distance / 1.2f), dt * 3);
            if (_finished)
            {
                _completionTime += dt;
                _successGroup.alpha = Mathf.Clamp01(_completionTime * 5);
                _success.localScale = Vector3.one * Mathf.LerpUnclamped(.55f, 1, EaseOutBack(Mathf.Clamp01(_completionTime / .45f)));
                float exit = Mathf.Clamp01((_completionTime - 1.15f) / .4f);
                _group.alpha = 1 - exit;
                _card.anchoredPosition = _origin + Vector2.up * (exit * exit * 24);
                _card.localScale = Vector3.one * (1 - exit * .04f);
                if (exit >= 1) _panel.SetActive(false);
                return;
            }
            float enter = Mathf.Clamp01(_elapsed / .65f);
            _group.alpha = Mathf.Clamp01(_elapsed / .3f);
            _card.localScale = Vector3.one * Mathf.LerpUnclamped(.88f, 1, EaseOutBack(enter));
            _card.anchoredPosition = _origin + Vector2.up * (22 * (1 - enter) * (1 - enter));
            // A short sparkle at entrance, then one gentle glint every six seconds.
            float shine = Mathf.Repeat(_elapsed, 6);
            _glintGroup.alpha = shine < 1.1f ? Mathf.Sin(shine / 1.1f * Mathf.PI) * .85f : 0;
            _glint.localScale = Vector3.one * (.7f + _glintGroup.alpha * .4f);
            _glint.localRotation = Quaternion.Euler(0, 0, shine * 18);
        }
        private void Complete()
        {
            _finished = true;
            _keyboardDemo.gameObject.SetActive(false);
            _touchDemo.gameObject.SetActive(false);
            _success.gameObject.SetActive(true);
            _glintGroup.alpha = 0;
        }
        private static float EaseOutBack(float t)
        {
            float x = t - 1;
            return 1 + 2.70158f * x * x * x + 1.70158f * x * x;
        }
    }
}
