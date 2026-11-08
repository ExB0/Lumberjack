using UnityEngine;

namespace UI
{
    // Keep the display independent of the construction zone's tilted, nonuniform scale.
    public sealed class ConstructionRequirementDisplay : MonoBehaviour
    {
        [SerializeField] private Transform _zone;
        [SerializeField, Min(0f)] private float _height = 1.6f;
        [SerializeField, Min(0.01f)] private float _scale = 0.65f;

        private Camera _camera;

        private void Awake()
        {
            if (_zone == null) _zone = transform.parent;
            transform.SetParent(null, true);
            Refresh();
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            if (_zone == null)
            {
                Destroy(gameObject);
                return;
            }

            transform.position = _zone.position + Vector3.up * _height;
            transform.localScale = Vector3.one * _scale;
            if (_camera == null) _camera = Camera.main;
            if (_camera != null)
                transform.rotation = Quaternion.LookRotation(_camera.transform.forward, _camera.transform.up);
        }
    }
}
