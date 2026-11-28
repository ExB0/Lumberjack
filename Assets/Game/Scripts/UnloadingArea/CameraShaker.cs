using Controller;
using UnityEngine;

namespace UnloadingArea
{
    public class CameraShaker : MonoBehaviour
    {
        private Camera _camera;
        private ThirdPerson _thirdPerson;

        private void Awake()
        {
            _camera = Camera.main;
            _thirdPerson = _camera.GetComponent<ThirdPerson>();
        }

        public void Shake(float duration,
                          float positionStrength = 0.3f,
                          float rotationStrength = 5f,
                          int vibrato = 20)
        {
            if (_thirdPerson == null)
            {
                Debug.LogWarning("CameraShaker: ThirdPerson не найден.", this);
                return;
            }

            _thirdPerson.Shake(duration, positionStrength, rotationStrength, vibrato);
        }
    }
}