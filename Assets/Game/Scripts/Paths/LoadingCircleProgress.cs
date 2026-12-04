using UnityEngine;

namespace Paths
{
    public sealed class LoadingCircleProgress : MonoBehaviour
    {
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");

        [SerializeField] private Renderer _circleRenderer;

        private Material _materialInstance;
        private float _currentProgress;

        public void Begin(float fillDuration)
        {
            SetProgress(fillDuration);
        }

        public void Cancel()
        {
            SetProgress(0f);
        }

        public void SetProgress(float progress)
        {
            if (_materialInstance == null)
            {
                return;
            }

            _currentProgress = Mathf.Clamp01(progress);
            _materialInstance.SetFloat(ProgressId, _currentProgress);
        }

        private void Awake()
        {
            if (_circleRenderer == null)
            {
                _circleRenderer = GetComponent<Renderer>();
            }

            if (_circleRenderer == null)
            {
                Debug.LogError("LoadingCircleProgress: у Circle нет Renderer.", this);
                enabled = false;
                return;
            }

            _materialInstance = _circleRenderer.material;

            if (_materialInstance == null || !_materialInstance.HasProperty("_Progress"))
            {
                Debug.LogError(
                    "LoadingCircleProgress: материал не содержит _Progress. " +
                    "Проверь, что используется шейдер Custom/LoadingCircle.",
                    this);
                enabled = false;
                return;
            }

            SetProgress(0f);
        }

        private void OnDestroy()
        {
            if (_materialInstance != null)
            {
                Destroy(_materialInstance);
            }
        }
    }
}