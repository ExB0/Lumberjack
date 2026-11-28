using Tutorial;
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

        private void OnEnable()
        {
            RefreshDeviceMode();
            YG.YG2.onGetSDKData += RefreshDeviceMode;
        }
        private void OnDisable()
        {
            YG.YG2.onGetSDKData -= RefreshDeviceMode;
            if (_joystick != null)
            {
                _joystick.ResetInput();
            }
        }
        public void RefreshDeviceMode()
        {
            var graphic = GetComponent<UnityEngine.UI.Graphic>();
            bool isTouchDevice = DeviceDetector.IsTouchDevice;
            if (graphic != null)
            {
                graphic.raycastTarget = isTouchDevice;
            }

            if (!isTouchDevice && _joystick != null)
            {
                _joystick.ResetInput();
            }
        }
        public void Init(Joystick joystick)
        {
            _joystick = joystick;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_joystick == null || !DeviceDetector.IsTouchDevice)
            {
                return;
            }

            _joystick.OnDown(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_joystick == null || !DeviceDetector.IsTouchDevice)
            {
                return;
            }

            _joystick.OnDrag(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_joystick == null || !DeviceDetector.IsTouchDevice)
            {
                return;
            }

            _joystick.OnUp(eventData);
        }
    }
}
