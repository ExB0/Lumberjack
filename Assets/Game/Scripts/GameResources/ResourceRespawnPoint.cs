using UnityEngine;
using DG.Tweening;

namespace GameResources
{
    public sealed class ResourceRespawnPoint : MonoBehaviour
    {
        private const float MinimumAnimationDuration = 0.01f;

        [SerializeField] private Resource _initialResource;
        [SerializeField, Min(0f)] private float _respawnDelay = 15f;
        [SerializeField, Min(0f)] private float _emergeDepth = 1.5f;
        [SerializeField, Min(MinimumAnimationDuration)] private float _emergeDuration = 0.8f;
        [SerializeField] private Ease _emergeEase = Ease.OutCubic;
        [SerializeField] private GameObject _respawnVisualPrefab;
        [SerializeField] private bool _showDepletedVisual;

        private Resource _resourcePrefab;

        internal bool ShowDepletedVisual =>
            _showDepletedVisual;

        internal Resource Prefab =>
            _resourcePrefab;

        internal Resource InitialResource =>
            _initialResource;

        internal float RespawnDelay =>
            Mathf.Max(0f, _respawnDelay);

        internal float EmergeDepth =>
            Mathf.Max(0f, _emergeDepth);

        internal float EmergeDuration =>
            Mathf.Max(MinimumAnimationDuration, _emergeDuration);

        internal Ease EmergeEase =>
            _emergeEase;

        internal GameObject RespawnVisualPrefab =>
            _respawnVisualPrefab;

        private void Awake()
        {
            _resourcePrefab = GetComponentInChildren<Resource>();
        }

        public Transform GetExtractionPoint()
        {
            ResourceExtractionPoint point = GetComponentInChildren<ResourceExtractionPoint>(true);
            return point != null ? point.transform : null;
        }
    }
}