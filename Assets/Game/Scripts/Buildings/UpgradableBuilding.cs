using System;
using System.Collections.Generic;
using UnityEngine;
using Loot;
using Player;
using Animations;

namespace Buildings
{
    [DisallowMultipleComponent]
    public sealed class UpgradableBuilding : MonoBehaviour
    {
        private const float MinimumScaleDivisor = 0.0001f;
        private const int FallbackFieldOfView = 55;
        private const int BoundsCornerCount = 8;
        private const int MaximumBoundsExpansionSteps = 30;
        private const int FramingSearchSteps = 25;

        [Tooltip("Контейнер, внутри которого живёт визуал дома.")]
        [SerializeField] private Transform _visualRoot;

        [Header("Уровни улучшения")]
        [Tooltip("Элемент 0 — улучшение с 1-го уровня на 2-й, и так далее.")]
        [SerializeField] private List<BuildingUpgradeStage> _stages = new List<BuildingUpgradeStage>();

        [Tooltip("Удалять предыдущий визуал. Если выключено — он просто выключается.")]
        [SerializeField] private bool _destroyPreviousVisual = true;

        [Header("Настройки превью (для картинки)")]
        [Tooltip("Точка, где будет создаваться новый визуал для камеры. Если пусто - создастся на месте старого.")]
        [SerializeField] private Transform _previewPoint;

        [Header("Подсказка")]
        [Tooltip("Ссылка на компонент подсказки (значок улучшения).")]
        [SerializeField] private BuildingUpgradeHint _hintAnchor;

        [Tooltip("Высота над верхней точкой здания.")]
        [SerializeField, Min(0f)] private float _hintHeight = 1f;

        private GameObject _currentVisual;
        private Renderer[] _cachedRenderers;
        private BackpackStacks _backpack;
        private AppearEffect _appearEffect;
        private bool _isUpgrading;
        private int _fOV;
        private float _positionY;

        public event Action Changed;
        public event Action Upgraded;

        public int Level { get; private set; }
        public int MaxLevel => _stages != null ? _stages.Count : 0;
        public bool IsMaxLevel => Level >= MaxLevel;
        public bool IsReady => _currentVisual != null;
        public BackpackStacks Backpack => _backpack;

        public BuildingUpgradeStage NextStage =>
            _stages != null && Level >= 0 && Level < _stages.Count
                ? _stages[Level]
                : null;

        public bool CanUpgrade
        {
            get
            {
                if (_isUpgrading || !IsReady || IsMaxLevel)
                {
                    return false;
                }

                BuildingUpgradeStage stage = NextStage;
                // Теперь мы проверяем, можно ли внести хотя бы часть ресурсов (или всё сразу)
                return stage != null && stage.CanDeposit(_backpack);
            }
        }

        private void Awake()
        {
            _appearEffect = GetComponent<AppearEffect>();

            if (_visualRoot == null)
            {
                _visualRoot = transform;
            }
        }

        private void OnEnable()
        {
            if (_appearEffect != null)
            {
                _appearEffect.Builted += SetBackpackStacks;
            }

            if (_backpack != null)
            {
                _backpack.ResourceChanged += OnResourceChanged;
            }
        }

        private void Start()
        {
            AdoptChildVisual();
        }

        private void LateUpdate()
        {
            if (_hintAnchor != null && _hintAnchor.gameObject.activeSelf)
            {
                _hintAnchor.SetWorldPosition(CalculateHintPosition());
            }
        }

        private void OnDisable()
        {
            if (_appearEffect != null)
            {
                _appearEffect.Builted -= SetBackpackStacks;
            }

            if (_backpack != null)
            {
                _backpack.ResourceChanged -= OnResourceChanged;
            }
        }

        public int GetFOV()
        {
            return _fOV;
        }

        public float GetPositionY()
        {
            return _positionY;
        }

        public bool TryUpgrade()
        {
            if (!CanUpgrade)
            {
                NotifyChanged();
                return false;
            }

            BuildingUpgradeStage stage = NextStage;

            // Вносим ресурсы. Метод Deposit вернет true, если ресурсов набралось на ПОЛНОЕ улучшение
            bool isFullyPaid = stage.Deposit(_backpack);

            if (isFullyPaid)
            {
                _fOV = stage.FOV;
                _positionY = stage.PositionY;
                _isUpgrading = true;

                try
                {
                    ApplyStage(stage);
                    Level++;
                    Upgraded?.Invoke();
                }
                finally
                {
                    _isUpgrading = false;
                    NotifyChanged();
                }
                return true;
            }
            else
            {
                NotifyChanged();
                return false;
            }
        }

        public int GetAvailableAmount(LootType lootType) => LootSpend.GetAvailableAmount(_backpack, lootType);

        public bool Owns(Transform candidate)
        {
            if (candidate == null)
            {
                return false;
            }

            if (_currentVisual != null && candidate.IsChildOf(_currentVisual.transform))
            {
                return true;
            }

            return _visualRoot != null && candidate.IsChildOf(_visualRoot);
        }

        public float CalculateFitFOV(Camera cam, float padding = 1.2f)
        {
            if (cam == null || _currentVisual == null)
            {
                return FallbackFieldOfView;
            }

            const float targetFOV = 55;

            Renderer[] renderers = _currentVisual.GetComponentsInChildren<Renderer>(true);

            Bounds bounds = default;
            bool hasBounds = false;

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            if (!hasBounds)
            {
                return targetFOV;
            }

            Transform camTransform = cam.transform;

            Vector3 originalPosition = camTransform.position;

            Vector3 forward = camTransform.forward;
            Vector3 right = camTransform.right;
            Vector3 up = camTransform.up;

            float halfFOV = targetFOV * 0.5f * Mathf.Deg2Rad;
            float tanVertical = Mathf.Tan(halfFOV) / padding;
            float tanHorizontal = tanVertical * cam.aspect;

            Vector3 center = bounds.center;
            Vector3 extents = bounds.extents;

            Vector3[] corners = new Vector3[BoundsCornerCount];
            int index = 0;

            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        corners[index++] = center + Vector3.Scale(
                            extents,
                            new Vector3(x, y, z));
                    }
                }
            }

            bool Fits(float cameraZ)
            {
                Vector3 cameraPosition = new Vector3(
                    originalPosition.x,
                    originalPosition.y,
                    cameraZ);

                foreach (Vector3 corner in corners)
                {
                    Vector3 offset = corner - cameraPosition;

                    float depth = Vector3.Dot(offset, forward);
                    float horizontal = Mathf.Abs(Vector3.Dot(offset, right));
                    float vertical = Mathf.Abs(Vector3.Dot(offset, up));

                    if (depth <= cam.nearClipPlane)
                    {
                        return false;
                    }

                    if (horizontal > depth * tanHorizontal ||
                        vertical > depth * tanVertical)
                    {
                        return false;
                    }
                }

                return true;
            }

            float direction = forward.z >= 0f ? -1f : 1f;

            float startZ = originalPosition.z;
            float step = 1f;

            float minZ = startZ;
            float maxZ = startZ;

            if (!Fits(startZ))
            {
                float testZ = startZ;

                for (int i = 0; i < MaximumBoundsExpansionSteps; i++)
                {
                    testZ += direction * step;

                    if (Fits(testZ))
                    {
                        if (direction < 0f)
                        {
                            minZ = testZ;
                        }
                        else
                        {
                            maxZ = testZ;
                        }

                        break;
                    }

                    if (direction < 0f)
                    {
                        minZ = testZ;
                    }
                    else
                    {
                        maxZ = testZ;
                    }

                    step *= 2f;
                }

                if (!Fits(direction < 0f ? minZ : maxZ))
                {
                    return targetFOV;
                }

                for (int i = 0; i < FramingSearchSteps; i++)
                {
                    float middle = (minZ + maxZ) * 0.5f;

                    if (Fits(middle))
                    {
                        if (direction < 0f)
                        {
                            minZ = middle;
                        }
                        else
                        {
                            maxZ = middle;
                        }
                    }
                    else
                    {
                        if (direction < 0f)
                        {
                            maxZ = middle;
                        }
                        else
                        {
                            minZ = middle;
                        }
                    }
                }

                camTransform.position = new Vector3(
                    originalPosition.x,
                    originalPosition.y,
                    direction < 0f ? minZ : maxZ);
            }

            return targetFOV;
        }

        private void SetBackpackStacks(BackpackStacks backpackStacks, BuildingUpgradeBoard _)
        {
            if (_backpack == backpackStacks)
            {
                return;
            }

            if (_backpack != null)
            {
                _backpack.ResourceChanged -= OnResourceChanged;
            }

            _backpack = backpackStacks;

            if (_backpack != null)
            {
                _backpack.ResourceChanged += OnResourceChanged;
            }

            NotifyChanged();
        }

        private void AdoptChildVisual()
        {
            if (_currentVisual == null && _visualRoot != null && _visualRoot.childCount > 0)
            {
                for (int i = 0; i < _visualRoot.childCount; i++)
                {
                    GameObject child = _visualRoot.GetChild(i).gameObject;
                    if (child.GetComponent<BuildingUpgradeHint>() != null)
                    {
                        continue;
                    }

                    _currentVisual = child;

                    EnsureClickCollider(_currentVisual);
                    CacheRenderers();
                    break;
                }
            }
            NotifyChanged();
        }

        private void ApplyStage(BuildingUpgradeStage stage)
        {
            GameObject previous = _currentVisual;
            if (stage.Prefab == null)
            {
                return;
            }

            Transform parent = _visualRoot != null ? _visualRoot : transform;

            Vector3 position = _previewPoint != null ? _previewPoint.position : (previous != null ? previous.transform.position : parent.position);
            Quaternion rotation = _previewPoint != null ? _previewPoint.rotation : (previous != null ? previous.transform.rotation : parent.rotation);
            Transform targetParent = _previewPoint != null ? _previewPoint : parent;

            if (previous != null)
            {
                if (_destroyPreviousVisual)
                {
                    Destroy(previous);
                }
                else
                {
                    previous.SetActive(false);
                }
            }

            _appearEffect.PlayWithPrefab(stage.Prefab, position, rotation, (createdObject) =>
            {
                if (createdObject != null)
                {
                    createdObject.name = stage.Prefab.name;

                    if (_previewPoint != null)
                    {
                        createdObject.transform.SetParent(_previewPoint, true);
                    }

                    EnsureClickCollider(createdObject);

                    _currentVisual = createdObject;
                    CacheRenderers();
                    NotifyChanged();
                }
            });
        }

        private void CacheRenderers()
        {
            if (_currentVisual != null)
            {
                _cachedRenderers = _currentVisual.GetComponentsInChildren<Renderer>(true);
            }
            else
            {
                _cachedRenderers = null;
            }
        }

        private static void EnsureClickCollider(GameObject instance)
        {
            if (instance == null || instance.GetComponentInChildren<Collider>(true) != null)
            {
                return;
            }

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = default;
            bool hasBounds = false;

            foreach (var r in renderers)
            {
                if (r == null)
                {
                    continue;
                }
                if (!hasBounds)
                {
                    bounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            if (!hasBounds)
            {
                return;
            }

            Transform target = instance.transform;
            Vector3 scale = target.lossyScale;
            BoxCollider box = instance.AddComponent<BoxCollider>();

            box.center = target.InverseTransformPoint(bounds.center);
            box.size = new Vector3(
                bounds.size.x / Mathf.Max(MinimumScaleDivisor, Mathf.Abs(scale.x)),
                bounds.size.y / Mathf.Max(MinimumScaleDivisor, Mathf.Abs(scale.y)),
                bounds.size.z / Mathf.Max(MinimumScaleDivisor, Mathf.Abs(scale.z)));
        }

        private void NotifyChanged()
        {
            Changed?.Invoke();
            UpdateHint();
        }

        private void UpdateHint()
        {
            if (_hintAnchor == null)
            {
                return;
            }

            bool shouldShow = IsReady && CanUpgrade;
            _hintAnchor.SetVisible(shouldShow);
        }

        private Vector3 CalculateHintPosition()
        {
            if (_currentVisual == null || _cachedRenderers == null || _cachedRenderers.Length == 0)
            {
                return transform.position + Vector3.up * _hintHeight;
            }

            Bounds bounds = default;
            bool hasBounds = false;

            foreach (Renderer renderer in _cachedRenderers)
            {
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            if (!hasBounds)
            {
                return _currentVisual.transform.position + Vector3.up * _hintHeight;
            }

            Vector3 hintPos = bounds.center;
            hintPos.y = bounds.max.y + _hintHeight;

            return hintPos;
        }

        private void OnResourceChanged(LootType lootType, int amount) => NotifyChanged();
    }
}