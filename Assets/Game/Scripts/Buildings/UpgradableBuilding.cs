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
        [Tooltip("Контейнер, внутри которого живёт визуал дома.")]
        [SerializeField] private Transform _visualRoot;

        [Header("Уровни улучшения")]
        [Tooltip("Элемент 0 — улучшение с 1-го уровня на 2-й, и так далее.")]
        [SerializeField] private List<BuildingUpgradeStage> _stages = new List<BuildingUpgradeStage>();

        [Tooltip("Удалять предыдущий визуал. Если выключено — он просто выключается.")]
        [SerializeField] private bool _destroyPreviousVisual = true;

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

        public event Action Changed;
        public event Action<int> Upgraded;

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
                if (_isUpgrading || !IsReady || IsMaxLevel) return false;
                BuildingUpgradeStage stage = NextStage;
                return stage != null && LootSpend.CanAfford(_backpack, stage.LootType, stage.Amount);
            }
        }

        private void Awake()
        {
            _appearEffect = GetComponent<AppearEffect>();
            if (_visualRoot == null) _visualRoot = transform;
        }

        private void OnEnable()
        {
            if (_appearEffect != null) _appearEffect.Builted += SetBackpackStacks;
            if (_backpack != null) _backpack.ResourceChanged += OnResourceChanged;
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
            if (_appearEffect != null) _appearEffect.Builted -= SetBackpackStacks;
            if (_backpack != null) _backpack.ResourceChanged -= OnResourceChanged;
        }

        public bool TryUpgrade()
        {
            if (!CanUpgrade)
            {
                NotifyChanged();
                return false;
            }

            BuildingUpgradeStage stage = NextStage;
            if (!LootSpend.TrySpend(_backpack, stage.LootType, stage.Amount))
            {
                NotifyChanged();
                return false;
            }

            _isUpgrading = true;
            try
            {
                ApplyStage(stage);
                Level++;
                Upgraded?.Invoke(Level);
            }
            finally
            {
                _isUpgrading = false;
                NotifyChanged();
            }
            return true;
        }

        public int GetAvailableAmount(LootType lootType) => LootSpend.GetAvailableAmount(_backpack, lootType);

        public bool Owns(Transform candidate)
        {
            if (candidate == null) return false;
            if (_currentVisual != null && candidate.IsChildOf(_currentVisual.transform)) return true;
            return _visualRoot != null && candidate.IsChildOf(_visualRoot);
        }

        private void SetBackpackStacks(BackpackStacks backpackStacks, BuildingUpgradeBoard _)
        {
            if (_backpack == backpackStacks) return;
            if (_backpack != null) _backpack.ResourceChanged -= OnResourceChanged;

            _backpack = backpackStacks;
            if (_backpack != null) _backpack.ResourceChanged += OnResourceChanged;

            NotifyChanged();
        }

        private void AdoptChildVisual()
        {
            if (_currentVisual == null && _visualRoot != null && _visualRoot.childCount > 0)
            {
                for (int i = 0; i < _visualRoot.childCount; i++)
                {
                    GameObject child = _visualRoot.GetChild(i).gameObject;
                    if (child.GetComponent<BuildingUpgradeHint>() != null) continue;

                    _currentVisual = child;
                    Level++;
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
            if (stage.Prefab == null) return;

            Transform parent = _visualRoot != null ? _visualRoot : transform;
            Vector3 position = previous != null ? previous.transform.position : parent.position;
            Quaternion rotation = previous != null ? previous.transform.rotation : parent.rotation;

            if (previous != null)
            {
                if (_destroyPreviousVisual) Destroy(previous);
                else previous.SetActive(false);
            }

            _appearEffect.PlayWithPrefab(stage.Prefab, position, rotation, (createdObject) =>
            {
                if (createdObject != null)
                {
                    createdObject.name = stage.Prefab.name;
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
            if (instance == null || instance.GetComponentInChildren<Collider>(true) != null) return;

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0) return;

            Bounds bounds = default;
            bool hasBounds = false;

            foreach (var r in renderers)
            {
                if (r == null) continue;
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }

            if (!hasBounds) return;

            Transform target = instance.transform;
            Vector3 scale = target.lossyScale;
            BoxCollider box = instance.AddComponent<BoxCollider>();

            box.center = target.InverseTransformPoint(bounds.center);
            box.size = new Vector3(
                bounds.size.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
                bounds.size.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)),
                bounds.size.z / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));
        }

        private void OnResourceChanged(LootType lootType, int amount) => NotifyChanged();

        private void NotifyChanged()
        {
            Changed?.Invoke();
            UpdateHint();
        }

        private void UpdateHint()
        {
            if (_hintAnchor == null) return;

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
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;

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
    }
}