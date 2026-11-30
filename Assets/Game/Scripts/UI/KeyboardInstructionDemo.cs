using DG.Tweening;
using Interfaces;
using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    public sealed class KeyboardInstructionDemo : MonoBehaviour, IToggleable
    {
        private const float ManualPressDuration = .08f;
        private const float ManualReleaseDuration = .12f;
        private const int KeyPressOffset = 4;
        private const float PressedKeyScale = .95f;
        private const float DemoPressDuration = .45f;
        private const float DemoReleaseDuration = .5f;
        private const float ButtonHoldDuration = .35f;

        private static readonly Color s_idleColor = new (1, .93f, .71f);
        private static readonly Color s_pressedColor = new (.65f, 1,  .28f);

        private readonly List<KeyboardButtonAnimation> _buttons = new();

        private bool _isPlaying;
        private Sequence _demoSequence;

        private void Awake()
        {
            foreach (var button in GetComponentsInChildren<KeyboardDemoButton>(true))
            {
                Register(button);
            }
        }

        private void OnEnable()
        {
            _isPlaying = true;

            foreach (var animation in _buttons)
            {
                ResetButton(animation);
            }

            RebuildDemoSequence();
        }

        private void Update()
        {
            foreach (var animation in _buttons)
            {
                if (animation.Button == null || animation.Button.Face == null)
                {
                    continue;
                }

                bool pressed = IsPressed(animation.Button.Direction);

                if (pressed == animation.WasPressed)
                {
                    continue;
                }

                animation.WasPressed = pressed;
                animation.InputTween?.Kill();

                if (pressed)
                {
                    _demoSequence?.Pause();
                    animation.InputTween = DOTween.Sequence()
                        .Join(animation.Button.RectTransform.DOAnchorPos(
                            animation.StartPosition + Vector2.down * KeyPressOffset,
                            ManualPressDuration).SetEase(Ease.OutQuad))
                        .Join(animation.Button.RectTransform.DOScale(PressedKeyScale,
                            ManualPressDuration).SetEase(Ease.OutQuad))
                        .Join(animation.Button.Face.DOColor(s_pressedColor, ManualPressDuration))
                        .SetUpdate(true)
                        .SetLink(gameObject);
                }
                else
                {
                    animation.InputTween = DOTween.Sequence()
                        .Join(animation.Button.RectTransform.DOAnchorPos(animation.StartPosition,
                            ManualReleaseDuration).SetEase(Ease.OutQuad))
                        .Join(animation.Button.RectTransform.DOScale(1, ManualReleaseDuration).SetEase(Ease.OutQuad))
                        .Join(animation.Button.Face.DOColor(s_idleColor, ManualReleaseDuration))
                        .SetUpdate(true)
                        .SetLink(gameObject)
                        .OnComplete(() =>
                        {
                            if (!_buttons.Exists(item => item.WasPressed))
                            {
                                _demoSequence?.Play();
                            }
                        });
                }
            }
        }

        private void OnDisable()
        {
            _isPlaying = false;
            _demoSequence?.Kill();

            for (int i = _buttons.Count - 1; i >= 0; i--)
            {
                StopDemo(_buttons[i]);
            }
        }

        public void Register(KeyboardDemoButton button)
        {
            if (button == null || _buttons.Exists(item => item.Button == button))
            {
                return;
            }

            var animation = new KeyboardButtonAnimation
            {
                Button = button,
                StartPosition = button.RectTransform.anchoredPosition
            };

            _buttons.Add(animation);

            if (_isPlaying)
            {
                RebuildDemoSequence();
            }
        }

        public void Unregister(KeyboardDemoButton button)
        {
            int index = _buttons.FindIndex(item => item.Button == button);

            if (index < 0)
            {
                return;
            }

            StopDemo(_buttons[index]);
            _buttons.RemoveAt(index);

            if (_isPlaying)
            {
                RebuildDemoSequence();
            }
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        private void RebuildDemoSequence()
        {
            _demoSequence?.Kill();
            _demoSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

            foreach (var animation in _buttons)
            {
                if (animation.Button == null || animation.Button.Face == null)
                {
                    continue;
                }

                _demoSequence
                    .Append(
                        animation.Button.RectTransform.DOAnchorPos(
                        animation.StartPosition + Vector2.down * KeyPressOffset,
                        DemoPressDuration).SetEase(Ease.OutQuad))
                    .Join(animation.Button.RectTransform.DOScale(PressedKeyScale,
                        DemoPressDuration).SetEase(Ease.OutQuad))
                    .Join(animation.Button.Face.DOColor(s_pressedColor, DemoPressDuration).SetEase(Ease.OutQuad))
                    .Append(
                        animation.Button.RectTransform.DOAnchorPos(animation.StartPosition,
                        DemoReleaseDuration).SetEase(Ease.OutQuad))
                    .Join(animation.Button.RectTransform.DOScale(1, DemoReleaseDuration).SetEase(Ease.OutQuad))
                    .Join(animation.Button.Face.DOColor(s_idleColor, DemoReleaseDuration).SetEase(Ease.OutQuad))
                    .AppendInterval(ButtonHoldDuration);
            }

            if (_buttons.Count > 0)
            {
                _demoSequence.SetLoops(-1, LoopType.Restart);
            }
        }

        private static bool IsPressed(MovementButtonDirection direction)
        {
            return direction switch
            {
                MovementButtonDirection.Up => Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow),

                MovementButtonDirection.Left => Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow),

                MovementButtonDirection.Down => Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow),

                MovementButtonDirection.Right => Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow),

                _ => false,
            };
        }

        private static void ResetButton(KeyboardButtonAnimation animation)
        {
            if (animation.Button == null)
            {
                return;
            }

            animation.Button.RectTransform.anchoredPosition = animation.StartPosition;
            animation.Button.RectTransform.localScale = Vector3.one;

            if (animation.Button.Face != null)
            {
                animation.Button.Face.color = s_idleColor;
            }

            animation.WasPressed = false;
        }

        private static void StopDemo(KeyboardButtonAnimation animation)
        {
            animation.InputTween?.Kill();
            ResetButton(animation);
        }
    }
}