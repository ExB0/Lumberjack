using Animations;
using UnityEngine;
using Crane;
using Carts;

namespace Movement
{
    [RequireComponent(typeof(CraneController))]
    public class CraneVisualController : MonoBehaviour
    {
        [SerializeField] private Cart _cart;
        [SerializeField] private ScaleDecreaser _stoneDecreaser;
        [Header("Ссылки на рендереры")]
        [Tooltip("Рендерер необработанного камня (для стандартного цикла)")]
        [SerializeField] private MeshRenderer _unprocessedRenderer;
        [SerializeField] private GameObject _unprocessed;

        [Tooltip("Рендерер обработанного камня (для альтернативного цикла)")]
        [SerializeField] private MeshRenderer _processedRenderer;

        private CraneController _craneController;
        private Block _block;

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
            {
                _unprocessedRenderer.enabled = true;
            }

            if (_stoneDecreaser != null)
            {
                _stoneDecreaser.ResetScale();
            }
        }

        private void OnEnableProcessedBlock()
        {
            if (_processedRenderer != null)
            {
                _processedRenderer.enabled = true;
            }

            HideUnprocessed();
        }

        private void OnDisableProcessedBlock()
        {
            if (_processedRenderer != null)
            {
                _processedRenderer.enabled = false;
            }

            ShowProcessed();
        }

        private void OnEnableProcessedBloc()
        {
            if (_cart != null && _cart.TryDequeue(out Block processedBlock))
            {
                _block = processedBlock;
                _block.gameObject.SetActive(true);
            }
        }

        private void HandleUnloadingStarted()
        {
            if (_unprocessedRenderer != null)
            {
                _unprocessedRenderer.enabled = false;
            }

            ShowUnprocessed();
        }

        private void ShowUnprocessed()
        {
            _unprocessed.SetActive(true);
        }

        private void ShowProcessed()
        {
            OnEnableProcessedBloc();
        }

        private void HideUnprocessed()
        {
            _unprocessed.SetActive(false);
        }
    }
}