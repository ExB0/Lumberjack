using Player.Toolkit;
using UnityEngine;

namespace Helper
{
    [RequireComponent(typeof(ResourceToolSelector))]
    public sealed class HelperToolHolder : MonoBehaviour
    {
        [SerializeField] private GameObject _woodToolPrefab;
        [SerializeField] private GameObject _stoneToolPrefab;
        [SerializeField] private GameObject _crystalToolPrefab;

        private ResourceToolSelector _selector;
        private bool _isInitialized;

        public ResourceToolSelector Selector => _selector;

        public void InitializeHolder()
        {
            if (_isInitialized)
            {
                return;
            }

            _isInitialized = true;
            _selector = GetComponent<ResourceToolSelector>();
            if (_selector == null)
            {
                _selector = gameObject.AddComponent<ResourceToolSelector>();
            }

            Transform woodTool = InstantiateTool(_woodToolPrefab, transform);
            Transform stoneTool = InstantiateTool(_stoneToolPrefab, transform);
            Transform crystalTool = InstantiateTool(_crystalToolPrefab, transform);

            _selector.Configure(woodTool, stoneTool, crystalTool);
        }

        private void Awake()
        {
            InitializeHolder();
        }

        private Transform InstantiateTool(GameObject prefab, Transform parent)
        {
            if (prefab == null)
            {
                return null;
            }

            GameObject instance = Instantiate(prefab, parent, false);
            instance.SetActive(false);
            return instance.transform;
        }
    }
}