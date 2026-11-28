using UnityEngine;

namespace UnloadingArea
{
    [RequireComponent(typeof(Renderer))]
    public class UnloadZonePit : MonoBehaviour
    {
        public float fillSpeed = 0.1f;
        private Material _material;
        private float _currentFill = 0f;

        private void Start()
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