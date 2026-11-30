using UnityEngine;
using UnloadingArea;

namespace Buildings
{
    public class BuildingPreview : MonoBehaviour
    {
        private const float PreviewYawDegrees = 180f;

        [Header("Ссылки")]
        [Tooltip("Зона разгрузки, которая строит дом")]
        [SerializeField] private UnloadZone _unloadZone;

        [Tooltip("Камера для превью (ModelCamera)")]
        [SerializeField] private Camera _modelCamera;

        [Tooltip("Точка спавна. Если пусто, будет использован transform этого объекта (Image)")]
        [SerializeField] private Transform _spawnPoint;

        [Tooltip("Объект-заглушка (Tent), который нужно скрыть")]
        [SerializeField] private GameObject _defaultVisual;

        private UpgradableBuilding _targetBuilding;
        private GameObject _currentPreviewInstance;

        private void Awake()
        {
            if (_spawnPoint == null)
            {
                _spawnPoint = transform;
            }

            if (_defaultVisual != null)
            {
                _defaultVisual.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (_unloadZone == null)
            {
                Debug.LogError("[BuildingPreview] UnloadZone не назначен в инспекторе!", this);
                return;
            }

            _unloadZone.Built += OnBuildingBuilt;

            if (_unloadZone.BuiltStructure != null)
            {
                OnBuildingBuilt(_unloadZone.BuiltStructure);
            }
        }

        private void OnDisable()
        {
            if (_unloadZone != null)
            {
                _unloadZone.Built -= OnBuildingBuilt;
            }

            if (_targetBuilding != null)
            {
                _targetBuilding.Upgraded -= OnBuildingUpgraded;
                _targetBuilding = null;
            }

            if (_currentPreviewInstance != null)
            {
                Destroy(_currentPreviewInstance);
                _currentPreviewInstance = null;
            }
        }

        private void SpawnNextLevelPreview()
        {
            if (_currentPreviewInstance != null)
            {
                Destroy(_currentPreviewInstance);
                _currentPreviewInstance = null;
            }

            if (_targetBuilding == null)
            {
                return;
            }

            if (_targetBuilding.IsMaxLevel)
            {
                return;
            }

            BuildingUpgradeStage nextStage = _targetBuilding.NextStage;

            if (nextStage == null || nextStage.Prefab == null)
            {
                Debug.LogError(
                    $"[BuildingPreview] Ошибка: У следующего уровня (индекс {_targetBuilding.Level}) " +
                    "не назначен Prefab в списке Stages!");
                return;
            }

            _currentPreviewInstance = Instantiate(nextStage.Prefab, _spawnPoint);

            _currentPreviewInstance.transform.SetLocalPositionAndRotation(Vector3.zero,
                Quaternion.Euler(0f, PreviewYawDegrees, 0f));
            _currentPreviewInstance.transform.localScale = Vector3.one;

            foreach (var col in _currentPreviewInstance.GetComponentsInChildren<Collider>())
            {
                col.enabled = false;
            }
        }

        private void OnBuildingBuilt(GameObject builtHouse)
        {
            if (builtHouse.TryGetComponent(out UpgradableBuilding upgradable))
            {
                _targetBuilding = upgradable;

                _targetBuilding.Upgraded += OnBuildingUpgraded;

                OnBuildingUpgraded();
            }
            else
            {
                Debug.LogError("[BuildingPreview] На построенном объекте нет компонента UpgradableBuilding!");
            }
        }

        private void OnBuildingUpgraded()
        {
            SpawnNextLevelPreview();
        }
    }
}