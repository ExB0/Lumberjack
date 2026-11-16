using UnityEngine;

namespace Movement
{
    [RequireComponent(typeof(CraneController))]
    public class CraneVisualController : MonoBehaviour
    {
        [SerializeField] private Cart _cart; 
        [Header("Ссылки на рендереры")]
        [Tooltip("Рендерер необработанного камня (для стандартного цикла)")]
        [SerializeField] private MeshRenderer _unprocessedRenderer;
        [SerializeField] private GameObject _unprocessed;

        [Tooltip("Рендерер обработанного камня (для альтернативного цикла)")]
        [SerializeField] private MeshRenderer _processedRenderer;
        [SerializeField] private GameObject _processed;

        private CraneController _craneController;

        private void Awake()
        {
            _craneController = GetComponent<CraneController>();
        }

        private void OnEnable()
        {
            _craneController.OnUnprocessedLoaded += HandleLoadingStarted;
            _craneController.OnUnprocessedUnloaded += HandleUnloadingStarted;
            _craneController.OnProcessedLoaded += OnEnableProcessedBlock;
            _craneController.OnProcessedUnloaded += OnDisableProcessedBlock;
        }

        private void OnDisable()
        {
            _craneController.OnUnprocessedLoaded -= HandleLoadingStarted;
            _craneController.OnUnprocessedUnloaded -= HandleUnloadingStarted;
            _craneController.OnProcessedLoaded -= OnEnableProcessedBlock;
            _craneController.OnProcessedUnloaded -= OnDisableProcessedBlock;
        }

        private void HandleLoadingStarted()
        {
            if (_unprocessedRenderer != null)
                _unprocessedRenderer.enabled = true;
        }

        private void OnEnableProcessedBlock()
        {
            if (_processedRenderer != null)
                _processedRenderer.enabled = true;

            HideUnprocessed();
        }

        private void OnDisableProcessedBlock()
        {
            if (_processedRenderer != null)
                _processedRenderer.enabled = false;
            _processed.SetActive(true);
            ShowProcessed();
        }

        private void HandleUnloadingStarted()
        {
            if (_unprocessedRenderer != null)
                _unprocessedRenderer.enabled = false;

            ShowUnprocessed();
        }

        private void ShowUnprocessed()
        {
            _unprocessed.SetActive(true);
        }

        private void ShowProcessed()
        {
            _processed.SetActive(true);
        }

        private void HideUnprocessed()
        {
            _unprocessed.SetActive(false);
        }
    }
}