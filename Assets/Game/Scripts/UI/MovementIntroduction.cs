using Controller;
using Interfaces;
using Tutorial;
using Tutorial.Glint;
using Tutorial.Succes;
using Tutorial.TravelTrack;
using UI.MainMenu;
using UnityEngine;

namespace UI
{
    [RequireComponent(typeof(CanvasGroup), typeof(RectTransform))]
    public sealed class MovementIntroduction : MonoBehaviour
    {
        [Header("Card entrance")]
        private const float EntranceOffset = 22f;
        private const float EntranceScale = 0.88f;
        private const float EntranceMoveDuration = 0.65f;
        private const float EntranceFadeDuration = 0.3f;

        [Header("Card exit")]
        private const float ExitOffset = 24f;
        private const float ExitScale = 0.04f;
        private const float ExitDelay = 1.15f;
        private const float ExitDuration = 0.4f;

        [Header("Easing")]
        private const float OvershootStrength = 1.70158f;
        private const float OvershootShift = OvershootStrength + 1f;

        [SerializeField] private Mover _player;
        [SerializeField] private MenuController _menuController;
        [SerializeField] private float _travelTargetDistance = 3f;
        [Header("Animated presentation")]
        [SerializeField] private KeyboardInstructionDemo _keyboardDemo;
        [SerializeField] private TouchInstructionDemo _touchDemo;

        [Header("Success / Glint")]
        [SerializeField] private SuccessPresentation _success;
        [SerializeField] private GlintPresentation _glint;

        [SerializeField] private TravelTrack _progress;

        private ITravelTrack _travelTrack;
        private IToggleable _keyboardToggle;
        private IToggleable _touchToggle;

        private Vector3 _previous;
        private Vector2 _origin;
        private float _distance;
        private bool _finished;
        private float _elapsed;
        private float _completionTime;
        private bool _touchMode;
        private CanvasGroup _group;
        private RectTransform _card;
        private SmoothCanvas _menuButton;

        public bool IsComplete => _finished;
        public bool IsVisible => gameObject.activeSelf;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _card = GetComponent<RectTransform>();

            _origin = _card.anchoredPosition;

            _keyboardToggle = _keyboardDemo;
            _touchToggle = _touchDemo;
            _travelTrack = _progress;

            _menuButton = _menuController.GetComponent<SmoothCanvas>();
        }

        private void Start()
        {
            _menuButton.Hide();
        }

        private void OnEnable()
        {
            _previous = _player.transform.position;

            _group.blocksRaycasts = false;
            _group.interactable = false;
            _elapsed = 0;
            _group.alpha = 0;
            _success.ResetState();
            _success.SetActive(false);

            RefreshDevice();
            
            gameObject.SetActive(!_finished);
        }

        private void OnDisable()
        {
            _menuButton.Show();
        }

        private void Update()
        {
            if (!gameObject.activeSelf)
                return;

            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;

            _travelTrack.SetTarget(_distance / _travelTargetDistance, dt);

            if (_finished)
            {
                UpdateCompletion(dt);
                return;
            }

            TrackTravel();
            UpdateEntrance();
            _glint.Tick(_elapsed);
        }

        public void RefreshDevice()
        {
            _touchMode = DeviceDetector.IsTouchDevice;

            SetTogglesVisible(!_finished);
        }

        private void TrackTravel()
        {
            Vector3 position = _player.transform.position;
            Vector3 delta = position - _previous;
            delta.y = 0;
            _previous = position;

            if (!_player.IsMoving || delta.magnitude >= 1f)
                return;

            _distance += delta.magnitude;

            if (_distance >= _travelTargetDistance)
                Complete();
        }

        private void UpdateCompletion(float dt)
        {
            _completionTime += dt;

            _success.PlayReveal(_completionTime);

            float exit = NormalizedTime(_completionTime - ExitDelay, ExitDuration);

            _group.alpha = 1 - exit;

            SetCardOffset(exit * exit * ExitOffset, 1 - exit * ExitScale);

            if (exit >= 1)
                gameObject.SetActive(false);
        }

        private void UpdateEntrance()
        {
            float enter = NormalizedTime(_elapsed, EntranceMoveDuration);
            _group.alpha = NormalizedTime(_elapsed, EntranceFadeDuration);

            SetCardOffset(EntranceOffset * (1 - enter) * (1 - enter),
                Mathf.LerpUnclamped(EntranceScale, 1f, EaseOutBack(enter)));
        }

        private void Complete()
        {
            _finished = true;

            SetTogglesVisible(false);

            _success.SetActive(true);
            _glint.SetAlpha(0);
        }

        private void SetTogglesVisible(bool visible)
        {
            _keyboardToggle.SetVisible(visible && !_touchMode);
            _touchToggle.SetVisible(visible && _touchMode);
        }

        private void SetCardOffset(float verticalOffset, float scale)
        {
            _card.anchoredPosition = _origin + Vector2.up * verticalOffset;
            _card.localScale = Vector3.one * scale;
        }

        private static float NormalizedTime(float time, float duration)
        {
            return Mathf.Clamp01(time / duration);
        }

        private static float EaseOutBack(float t)
        {
            float offset = t - 1f;

            return 1f
                 + OvershootShift * offset * offset * offset
                 + OvershootStrength * offset * offset;
        }
    }
}