using UnityEngine;
using UnityEngine.EventSystems;

namespace Controller
{
    public class JoystickArea : MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler,
        IDragHandler
    {
        [SerializeField] private Joystick _joystick;

        public void Init(Joystick joystick)
        {
            _joystick = joystick;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_joystick == null)
                return;

            _joystick.OnDown(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_joystick == null)
                return;

            _joystick.OnDrag(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_joystick == null)
                return;

            _joystick.OnUp(eventData);
        }
    }
}