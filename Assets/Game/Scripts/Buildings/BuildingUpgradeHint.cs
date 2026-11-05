using UnityEngine;

namespace Buildings
{
    public sealed class BuildingUpgradeHint : MonoBehaviour
    {
        [Tooltip("Визуал значка. Если пусто — используется этот объект (тогда скрываются только рендереры).")]
        [SerializeField] private GameObject _icon;

        [Tooltip("Поворачивать значок к камере.")]
        [SerializeField] private bool _billboard = true;

        private Renderer[] _ownRenderers;

        private void Awake()
        {
            if (_icon == null || _icon == gameObject)
            {
                _icon = gameObject;
                _ownRenderers = GetComponentsInChildren<Renderer>(true);
            }
        }

        public void SetVisible(bool visible)
        {
            if (_icon == null) return;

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

        public void SetWorldPosition(Vector3 position)
        {
            transform.position = position;
        }
    }
}