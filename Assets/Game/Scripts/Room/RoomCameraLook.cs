using UnityEngine;

public class RoomCameraLook : MonoBehaviour
{
    [SerializeField] private float _mouseSensitivity = 2f;
    [SerializeField] private float _maxLookAngle = 80f; // Ограничение по вертикали

    private float _xRotation = 0f;

    void Update()
    {
        // Если курсор не заблокирован (или наоборот разблокирован для UI), не крутим камеру
        if (Cursor.lockState != CursorLockMode.Locked) return;

        float mouseX = Input.GetAxis("Mouse X") * _mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * _mouseSensitivity;

        _xRotation -= mouseY;
        _xRotation = Mathf.Clamp(_xRotation, -_maxLookAngle, _maxLookAngle);

        // Крутим камеру вверх/вниз
        transform.localRotation = Quaternion.Euler(_xRotation, transform.localRotation.eulerAngles.y, 0f);

        // Крутим камеру влево/вправо
        transform.Rotate(Vector3.up * mouseX);
    }
}