using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class KeyboardDemoButton : MonoBehaviour
    {
        [SerializeField] private MovementButtonDirection _direction;
        [SerializeField] private Image _face;

        public MovementButtonDirection Direction => _direction;
        public RectTransform RectTransform => (RectTransform)transform;
        public Image Face => _face;

        private void Awake()
        {
            if (_face == null)
            {
                Debug.LogError($"{nameof(KeyboardDemoButton)} on '{name}' requires an Image on its Face child.", this);
            }
        }

        private void OnEnable() =>
            GetComponentInParent<KeyboardInstructionDemo>()?.Register(this);

        private void OnDisable() => 
            GetComponentInParent<KeyboardInstructionDemo>()?.Unregister(this);
    }

    public enum MovementButtonDirection
    {
        Up,
        Left,
        Down,
        Right
    }
}