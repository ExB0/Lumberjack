using UnityEngine;

namespace Controller
{
    public sealed class MoveInputReader
    {
        private readonly KeyboardInput _keyboardInput;
        private readonly Joystick _joystick;
        private readonly bool _isJoystick;
        private readonly float _inputThreshold;

        public MoveInputReader(
            KeyboardInput keyboardInput,
            Joystick joystick,
            bool isJoystick,
            float inputThreshold)
        {
            _keyboardInput = keyboardInput;
            _joystick = joystick;
            _isJoystick = isJoystick;
            _inputThreshold = inputThreshold;
        }

        public Vector2 Read()
        {
            Vector2 input = _isJoystick ? (_joystick != null ? _joystick.Value : Vector2.zero) : _keyboardInput.GetMoveInput();
            return input.magnitude < _inputThreshold ? Vector2.zero : input.normalized;
        }
    }
}
