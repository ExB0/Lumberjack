using Controller;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YG;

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
        [SerializeField] private GameObject _keyboard;
        [SerializeField] private GameObject _touch;
        [SerializeField] private RectTransform[] _keys;
        [SerializeField] private Image[] _keyFaces;
        [SerializeField] private RectTransform _knob;
        [SerializeField] private RectTransform _finger;
        [SerializeField] private RectTransform _ripple;
        [SerializeField] private CanvasGroup _rippleGroup;
        [SerializeField] private RectTransform _success;
        [SerializeField] private CanvasGroup _successGroup;
        [SerializeField] private RectTransform _glint;
        [SerializeField] private CanvasGroup _glintGroup;
        [SerializeField] private Image _progress;
        private readonly KeyCode[] _keyCodes = { KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D };
        private readonly KeyCode[] _arrowCodes = { KeyCode.UpArrow, KeyCode.LeftArrow, KeyCode.DownArrow, KeyCode.RightArrow };
        private Vector2[] _keyPositions;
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
            _keyPositions = new Vector2[_keys.Length];
            for (int i = 0; i < _keys.Length; i++) _keyPositions[i] = _keys[i].anchoredPosition;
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
            YG2.onGetSDKData += RefreshDevice;
            YG2.onSwitchLang += RefreshText;
        }
        private void OnDisable()
        {
            YG2.onGetSDKData -= RefreshDevice;
            YG2.onSwitchLang -= RefreshText;
        }
        public void RefreshDevice()
        {
            _touchMode = MovementDevice.UseTouch;
            _keyboard.SetActive(!_touchMode && !_finished);
            _touch.SetActive(_touchMode && !_finished);
            RefreshText(YG2.lang);
        }
        private void RefreshText(string language)
        {
            if (_finished)
            {
                _text.text = language == "ru" ? "Отлично!" : language == "tr" ? "Harika!" : "Well done!";
                return;
            }
            _text.text = language == "ru"
                ? (_touchMode ? "Коснись и тяни,\nчтобы идти" : "Нажми WASD\nили стрелки")
                : language == "tr"
                    ? (_touchMode ? "Dokun ve sürükle" : "WASD veya\nyön tuşlarını kullan")
                    : (_touchMode ? "Touch and drag\nto move" : "Use WASD\nor arrow keys");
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
            AnimateControls();
            // A short sparkle at entrance, then one gentle glint every six seconds.
            float shine = Mathf.Repeat(_elapsed, 6);
            _glintGroup.alpha = shine < 1.1f ? Mathf.Sin(shine / 1.1f * Mathf.PI) * .85f : 0;
            _glint.localScale = Vector3.one * (.7f + _glintGroup.alpha * .4f);
            _glint.localRotation = Quaternion.Euler(0, 0, shine * 18);
        }
        private void Complete()
        {
            _finished = true;
            _keyboard.SetActive(false);
            _touch.SetActive(false);
            _success.gameObject.SetActive(true);
            _glintGroup.alpha = 0;
            RefreshText(YG2.lang);
        }
        private void AnimateControls()
        {
            if (_touchMode)
            {
                float cycle = Mathf.Repeat(_elapsed, 2.8f);
                float drag = Mathf.SmoothStep(0, 1, Mathf.Clamp01((cycle - .45f) / .85f));
                float release = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((cycle - 1.8f) / .6f));
                Vector2 offset = new Vector2(28, 24) * drag * release;
                _knob.anchoredPosition = offset;
                _finger.anchoredPosition = offset + new Vector2(22, -32);
                _finger.localScale = Vector3.one * (cycle < .45f ? Mathf.Lerp(1.1f, 1, cycle / .45f) : 1);
                float wave = Mathf.Repeat(cycle, 1.4f) / 1.4f;
                _ripple.localScale = Vector3.one * Mathf.Lerp(.65f, 1.25f, wave);
                _rippleGroup.alpha = (1 - wave) * .4f;
            }
            else
            {
                int demoKey = (int)(_elapsed / .85f) % _keys.Length;
                float pulse = Mathf.Sin(Mathf.Repeat(_elapsed, .85f) / .85f * Mathf.PI);
                for (int i = 0; i < _keys.Length; i++)
                {
                    float amount = Input.GetKey(_keyCodes[i]) || Input.GetKey(_arrowCodes[i]) ? 1 : i == demoKey ? pulse : 0;
                    _keys[i].anchoredPosition = _keyPositions[i] + Vector2.down * (amount * 4);
                    _keys[i].localScale = Vector3.one * (1 - .05f * amount);
                    _keyFaces[i].color = Color.Lerp(new Color(1, .93f, .71f), new Color(.65f, 1, .28f), amount);
                }
            }
        }
        private static float EaseOutBack(float t)
        {
            float x = t - 1;
            return 1 + 2.70158f * x * x * x + 1.70158f * x * x;
        }
    }
}
