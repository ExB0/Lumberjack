using UnityEngine;
using UnityEngine.EventSystems;

namespace Controller
{
    public class Joystick : MonoBehaviour
    {
        private const float MinimumCanvasScale = 0.0001f;

        [SerializeField] private RectTransform _joystickRect;

        [SerializeField] private RectTransform _stickRect;

        private Vector2 _startPosition;
        private float _radius;
        private Camera _eventCamera;

        public Vector2 Value { get; private set; }

        private void Awake()
        {
            _radius = _joystickRect.sizeDelta.x * 0.5f;

            _joystickRect.gameObject.SetActive(false);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                ResetInput();
            }
        }

        public void ResetInput()
        {
            _joystickRect.gameObject.SetActive(false);
            _stickRect.localPosition = Vector3.zero;
            Value = Vector2.zero;
        }

        public void OnDown(PointerEventData eventData)
        {
            _eventCamera = eventData.pressEventCamera;
            _radius = Mathf.Max(1, _joystickRect.sizeDelta.x * .5f);
            _joystickRect.gameObject.SetActive(true);

            _startPosition = eventData.position;

            _joystickRect.position = _startPosition;
            _stickRect.position = _startPosition;
            
            Value = Vector2.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            Vector2 delta = eventData.position - _startPosition;
            float scaleFactor = _joystickRect.GetComponentInParent<Canvas>().scaleFactor;
            delta /= Mathf.Max(MinimumCanvasScale, scaleFactor);
            Vector2 clamped = Vector2.ClampMagnitude(delta, _radius);

            _stickRect.anchoredPosition = clamped;
            Value = clamped / _radius;
        }

        public void OnUp(PointerEventData eventData)
        {
            _joystickRect.gameObject.SetActive(false);

            _stickRect.anchoredPosition = Vector2.zero;
            Value = Vector2.zero;
        }
    }
}
