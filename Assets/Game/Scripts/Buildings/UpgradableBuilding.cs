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
        [Tooltip("Точка, над которой показывается значок улучшения. По умолчанию — над домом.")]
        [SerializeField] private Transform _hintAnchor;

        [SerializeField, Min(0f)] private float _hintHeight = 3f;

        private GameObject _currentVisual;
        private BackpackStacks _backpack;
        private AppearEffect _appearEffect;
        private bool _isUpgrading;

        public event Action Changed;

        public event Action<int> Upgraded;

        public int Level { get; private set; }

        public int MaxLevel =>
            _stages != null ? _stages.Count : 0;

        public bool IsMaxLevel =>
            Level >= MaxLevel;

        public bool IsReady =>
            _currentVisual != null;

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

                return stage != null &&
                       LootSpend.CanAfford(
                           _backpack,
                           stage.LootType,
                           stage.Amount);
            }
        }

        public Vector3 HintPosition =>
            _hintAnchor != null
                ? _hintAnchor.position
                : GetVisualCenter() + Vector3.up * _hintHeight;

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
            _appearEffect.Builted += SetBackpackStacks;


            if (_backpack != null)
            {
                _backpack.ResourceChanged += OnResourceChanged;
            }
        }

        private void Start()
        {
            AdoptChildVisual();
        }

        private void OnDisable()
        {
            _appearEffect.Builted -= SetBackpackStacks;

            if (_backpack != null)
            {
                _backpack.ResourceChanged -= OnResourceChanged;
            }
        }

        public bool TryUpgrade()
        {
            if (!CanUpgrade)
            {
                NotifyChanged();

                return false;
            }

            BuildingUpgradeStage stage = NextStage;

            if (!LootSpend.TrySpend(
                    _backpack,
                    stage.LootType,
                    stage.Amount))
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

        public int GetAvailableAmount(LootType lootType)
        {
            return LootSpend.GetAvailableAmount(_backpack, lootType);
        }

        public bool Owns(Transform candidate)
        {
            if (candidate == null)
            {
                return false;
            }

            if (_currentVisual != null &&
                candidate.IsChildOf(_currentVisual.transform))
            {
                return true;
            }

            return _visualRoot != null &&
                   candidate.IsChildOf(_visualRoot);
        }

        private void OnStructureBuilt(GameObject structure)
        {
            if (structure == null)
            {
                return;
            }

            _currentVisual = structure;

            if (_visualRoot != null &&
                structure.transform.parent != _visualRoot)
            {
                structure.transform.SetParent(
                    _visualRoot,
                    worldPositionStays: true);
            }

            EnsureClickCollider(structure);

            NotifyChanged();
        }

        private void SetBackpackStacks(BackpackStacks backpackStacks, BuildingUpgradeBoard _)
        {
            if (_backpack != null) 
                return;
            
            _backpack = backpackStacks;
        }

        private void AdoptChildVisual()
        {
            if (_currentVisual == null &&
                _visualRoot != null &&
                _visualRoot.childCount > 0)
            {
                _currentVisual = _visualRoot.GetChild(0).gameObject;

                EnsureClickCollider(_currentVisual);
            }

            NotifyChanged();
        }

        private void ApplyStage(BuildingUpgradeStage stage)
        {
            GameObject previous = _currentVisual;

            if (stage.Prefab == null)
            {
                // Level counts up, the visual stays as it is.
                return;
            }

            Transform parent = _visualRoot != null
                ? _visualRoot
                : transform;

            Vector3 position = previous != null
                ? previous.transform.position
                : parent.position;

            Quaternion rotation = previous != null
                ? previous.transform.rotation
                : parent.rotation;

            GameObject instance = Instantiate(
                stage.Prefab,
                position,
                rotation,
                parent);

            instance.name = stage.Prefab.name;

            EnsureClickCollider(instance);

            _currentVisual = instance;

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

        /// <summary>
        /// Model prefabs often have no colliders, so the house could not be
        /// clicked. Adds a box around the renderers when nothing catches rays.
        /// </summary>
        private static void EnsureClickCollider(GameObject instance)
        {
            if (instance == null ||
                instance.GetComponentInChildren<Collider>(true) != null)
            {
                return;
            }

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);

            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;

            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }

            Transform target = instance.transform;
            Vector3 scale = target.lossyScale;

            BoxCollider box = instance.AddComponent<BoxCollider>();

            box.center = target.InverseTransformPoint(bounds.center);
            box.size = new Vector3(
                bounds.size.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
                bounds.size.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)),
                bounds.size.z / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));
        }

        private Vector3 GetVisualCenter()
        {
            if (_currentVisual == null)
            {
                return transform.position;
            }

            Renderer renderer = _currentVisual.GetComponentInChildren<Renderer>();

            return renderer != null
                ? renderer.bounds.center
                : _currentVisual.transform.position;
        }

        private void OnResourceChanged(
            LootType lootType,
            int amount)
        {
            NotifyChanged();
        }

        private void NotifyChanged()
        {
            Changed?.Invoke();
        }
    }
}
