using UnityEngine;

namespace Buildings
{
    public sealed class BuildingUpgradeHint : MonoBehaviour
    {
        [SerializeField] private UpgradableBuilding _building;

        [Tooltip("Визуал значка. Если пусто — используется этот объект (тогда скрываются только рендереры).")]
        [SerializeField] private GameObject _icon;

        [Tooltip("Поворачивать значок к камере.")]
        [SerializeField] private bool _billboard = true;

        private Renderer[] _ownRenderers;
        private Camera _camera;
        private bool _isVisible;

        private void Awake()
        {
            _camera = Camera.main;

            if (_icon == null || _icon == gameObject)
            {
                _icon = gameObject;
                _ownRenderers = GetComponentsInChildren<Renderer>(true);
            }
        }

        private void OnEnable()
        {
            if (_building != null)
            {
                _building.Changed += Refresh;
            }
        }

        private void OnDisable()
        {
            if (_building != null)
            {
                _building.Changed -= Refresh;
            }
        }

        private void Start()
        {
            Refresh();
        }

        private void LateUpdate()
        {
            if (!_isVisible || !_billboard || _camera == null)
            {
                return;
            }

            Vector3 toCamera = transform.position - _camera.transform.position;

            if (toCamera.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(toCamera);
            }
        }

        public void Refresh()
        {
            bool shouldShow =
                _building != null &&
                _building.IsReady &&
                _building.CanUpgrade;

            _isVisible = shouldShow;

            SetIconVisible(shouldShow);
        }

        private void SetIconVisible(bool visible)
        {
            if (_icon == null)
            {
                return;
            }

            if (_ownRenderers != null)
            {
                foreach (Renderer renderer in _ownRenderers)
                {
                    if (renderer != null)
                    {
                        renderer.enabled = visible;
                    }
                }

                return;
            }

            if (_icon.activeSelf != visible)
            {
                _icon.SetActive(visible);
            }
        }
    }
}
