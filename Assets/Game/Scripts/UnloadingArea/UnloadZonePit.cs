using UnityEngine;

namespace UnloadingArea
{
    public class UnloadZonePit : MonoBehaviour
    {
        public float fillSpeed = 0.1f;
        private Material _material;
        private float _currentFill = 0f;

        void Start()
        {
            _material = GetComponent<Renderer>().material;
        }

        public void AddResource()
        {
            _currentFill += fillSpeed;
            _currentFill = Mathf.Clamp01(_currentFill);
            _material.SetFloat("_FillAmount", _currentFill);
        }
    }
}