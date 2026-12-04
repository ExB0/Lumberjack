using System;
using System.Collections.Generic;
using Animations;
using Loot;
using Player;
using UnityEngine;

namespace Buildings
{
    [DisallowMultipleComponent]
    public sealed class UpgradableBuilding : MonoBehaviour
    {
        private const float MinimumScaleDivisor = 0.0001f;

        [SerializeField] private Transform _visualRoot;
        [SerializeField] private List<BuildingUpgradeStage> _stages = new();
        [SerializeField] private bool _destroyPreviousVisual = true;
        [SerializeField] private Transform _previewPoint;
        [SerializeField] private BuildingUpgradeHint _hintAnchor;
        [SerializeField]
        [Min(0f)]
        private float _hintHeight = 1f;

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

        public BuildingUpgradeStage NextStage => HasStageAt(Level) ? _stages[Level] : null;

        public bool CanUpgrade
        {
            get
            {
                if (_isUpgrading || !IsReady || IsMaxLevel)
                {
                    return false;
                }

                BuildingUpgradeStage stage = NextStage;

                return stage != null && stage.CanDeposit(_backpack);
            }
        }

        public int GetFOV() => _fOV;

        public float GetPositionY() => _positionY;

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

        public bool TryUpgrade()
        {
            if (!CanUpgrade)
            {
                NotifyChanged();
                return false;
            }

            BuildingUpgradeStage stage = NextStage;

            if (!stage.Deposit(_backpack))
            {
                NotifyChanged();
                return false;
            }

            return PerformUpgrade(stage);
        }

        private static void EnsureClickCollider(GameObject instance)
        {
            if (instance == null || instance.GetComponentInChildren<Collider>(true) != null)
            {
                return;
            }

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);

            if (!TryCalculateBounds(renderers, activeOnly: false, out Bounds bounds))
            {
                return;
            }

            Transform target = instance.transform;
            Vector3 localSize = ToLocalSize(bounds.size, target.lossyScale);

            BoxCollider box = instance.AddComponent<BoxCollider>();
            box.center = target.InverseTransformPoint(bounds.center);
            box.size = localSize;
        }

        private static Vector3 ToLocalSize(Vector3 worldSize, Vector3 lossyScale)
        {
            return new Vector3(
                worldSize.x / SafeScaleAxis(lossyScale.x),
                worldSize.y / SafeScaleAxis(lossyScale.y),
                worldSize.z / SafeScaleAxis(lossyScale.z));
        }

        private static float SafeScaleAxis(float axisScale) => Mathf.Max(MinimumScaleDivisor, Mathf.Abs(axisScale));

        private static bool TryCalculateBounds(Renderer[] renderers, bool activeOnly, out Bounds bounds)
        {
            bounds = default;

            if (renderers == null || renderers.Length == 0)
            {
                return false;
            }

            bool hasBounds = false;

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                if (activeOnly && (!renderer.enabled || !renderer.gameObject.activeInHierarchy))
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

            return hasBounds;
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

            SubscribeBackpack();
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

            UnsubscribeBackpack();
        }

        private bool PerformUpgrade(BuildingUpgradeStage stage)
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

        private void SetBackpackStacks(BackpackStacks backpackStacks, BuildingUpgradeBoard buildingUpgradeBoard)
        {
            if (_backpack == backpackStacks)
            {
                return;
            }

            UnsubscribeBackpack();
            _backpack = backpackStacks;
            SubscribeBackpack();

            NotifyChanged();
        }

        private void SubscribeBackpack()
        {
            if (_backpack != null)
            {
                _backpack.ResourceChanged += OnResourceChanged;
            }
        }

        private void UnsubscribeBackpack()
        {
            if (_backpack != null)
            {
                _backpack.ResourceChanged -= OnResourceChanged;
            }
        }

        private void OnResourceChanged(LootType lootType, int amount) => NotifyChanged();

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

                    AdoptVisual(child);
                    break;
                }
            }

            NotifyChanged();
        }

        private void ApplyStage(BuildingUpgradeStage stage)
        {
            if (stage.Prefab == null)
            {
                return;
            }

            GameObject previous = _currentVisual;
            ResolveSpawnTransform(previous, out Vector3 position, out Quaternion rotation);

            HandlePreviousVisual(previous);

            _appearEffect.PlayWithPrefab(
                stage.Prefab,
                position,
                rotation,
                createdObject =>
            {
                if (createdObject == null)
                {
                    return;
                }

                createdObject.name = stage.Prefab.name;

                if (_previewPoint != null)
                {
                    createdObject.transform.SetParent(_previewPoint, true);
                }

                AdoptVisual(createdObject);
            });
        }

        private void AdoptVisual(GameObject visual)
        {
            EnsureClickCollider(visual);
            _currentVisual = visual;
            CacheRenderers();
            NotifyChanged();
        }

        private void ResolveSpawnTransform(GameObject previous, out Vector3 position, out Quaternion rotation)
        {
            if (_previewPoint != null)
            {
                position = _previewPoint.position;
                rotation = _previewPoint.rotation;
            }
            else if (previous != null)
            {
                Transform previousTransform = previous.transform;
                position = previousTransform.position;
                rotation = previousTransform.rotation;
            }
            else
            {
                position = _visualRoot.position;
                rotation = _visualRoot.rotation;
            }
        }

        private void HandlePreviousVisual(GameObject previous)
        {
            if (previous == null)
            {
                return;
            }

            if (_destroyPreviousVisual)
            {
                Destroy(previous);
            }
            else
            {
                previous.SetActive(false);
            }
        }

        private void CacheRenderers()
        {
            _cachedRenderers = _currentVisual != null ? _currentVisual.GetComponentsInChildren<Renderer>(true) : null;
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

            _hintAnchor.SetVisible(IsReady && CanUpgrade);
        }

        private Vector3 CalculateHintPosition()
        {
            if (_currentVisual == null || _cachedRenderers == null || _cachedRenderers.Length == 0)
            {
                return transform.position + (Vector3.up * _hintHeight);
            }

            if (!TryCalculateBounds(_cachedRenderers, activeOnly: true, out Bounds bounds))
            {
                return _currentVisual.transform.position + (Vector3.up * _hintHeight);
            }

            Vector3 hintPos = bounds.center;
            hintPos.y = bounds.max.y + _hintHeight;
            return hintPos;
        }

        private bool HasStageAt(int index) => _stages != null && index >= 0 && index < _stages.Count;
    }
}