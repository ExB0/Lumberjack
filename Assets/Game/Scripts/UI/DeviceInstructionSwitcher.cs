using Tutorial;
using UnityEngine;

namespace UI
{
    public sealed class DeviceInstructionSwitcher : MonoBehaviour
    {
        [SerializeField] private GameObject _desktopInstruction;
        [SerializeField] private GameObject _mobileInstruction;

        public void Refresh()
        {
            bool isMobile = DeviceDetector.IsTouchDevice;

            if (_desktopInstruction != null)
            {
                _desktopInstruction.SetActive(!isMobile);
            }

            if (_mobileInstruction != null)
            {
                _mobileInstruction.SetActive(isMobile);
            }
        }

        private void OnEnable()
        {
            Refresh();
        }
    }
}