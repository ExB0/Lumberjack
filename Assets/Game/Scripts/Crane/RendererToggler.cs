using UnityEngine;

namespace Visuals
{
    [RequireComponent(typeof(MeshRenderer))]
    public class RendererToggler : MonoBehaviour
    {
        private MeshRenderer _meshRenderer;

        private void Awake()
        {
            // Кэшируем компонент для оптимизации
            _meshRenderer = GetComponent<MeshRenderer>();
        }

        /// <summary>
        /// Включает отображение меша.
        /// </summary>
        public void EnableRenderer()
        {
            if (_meshRenderer != null)
            {
                _meshRenderer.enabled = true;
            }
        }

        /// <summary>
        /// Отключает отображение меша (объект становится невидимым, но остается в сцене).
        /// </summary>
        public void DisableRenderer()
        {
            if (_meshRenderer != null)
            {
                _meshRenderer.enabled = false;
            }
        }

        /// <summary>
        /// Переключает видимость: если был включен — выключит, и наоборот.
        /// Удобно для тестов или вызова по одной кнопке.
        /// </summary>
        public void ToggleRenderer()
        {
            if (_meshRenderer != null)
            {
                _meshRenderer.enabled = !_meshRenderer.enabled;
            }
        }
    }
}