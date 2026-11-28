using UnityEngine;

namespace Room
{
    public class RoomCameraLook : MonoBehaviour
    {
        [SerializeField] private float _mouseSensitivity = 2f;
        [SerializeField] private float _maxLookAngle = 80f;

        private float _xRotation = 0f;

        private void Update()
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            float mouseX = Input.GetAxis("Mouse X") * _mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * _mouseSensitivity;

            _xRotation -= mouseY;
            _xRotation = Mathf.Clamp(_xRotation, -_maxLookAngle, _maxLookAngle);

            transform.localRotation = Quaternion.Euler(_xRotation, transform.localRotation.eulerAngles.y, 0f);

            transform.Rotate(Vector3.up * mouseX);
        }
    }
}
