using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace Buildings
{
    [DisallowMultipleComponent]
    public sealed class BuildingPartAppearance : MonoBehaviour
    {
        private const float MinimumScaleDivisor = 0.0001f;

        private const float MinimumDuration = 0.01f;

        private static readonly BuildingPartGroup[] s_defaultGroups =
        {
            new BuildingPartGroup { Name = "Stone", MaterialPrefixes = new[] { "Stone" } },
            new BuildingPartGroup { Name = "Walls", MaterialPrefixes = new[] { "Plaster", "Log" } },
            new BuildingPartGroup { Name = "Timber", MaterialPrefixes = new[] { "Timber" } },
            new BuildingPartGroup
            {
                Name = "Roof",
                MaterialPrefixes = new[] { "Thatch", "Tile", "Slate", "Shingle" }
            },
            new BuildingPartGroup
            {
                Name = "Openings",
                MaterialPrefixes = new[] { "Glass", "Door", "Metal", "Shadow" }
            },
            new BuildingPartGroup
            {
                Name = "Decor",
                MaterialPrefixes = new[] { "Foliage", "Flower", "Lantern" }
            },
        };

        [Header("Playback")]
        [SerializeField] private bool _playOnStart = true;
        [SerializeField, Min(MinimumDuration)] private float _duration = 0.35f;
        [SerializeField, Min(0f)] private float _groupDelay = 0.14f;
        [SerializeField, Min(0f)] private float _partDelay = 0.05f;
        [SerializeField] private Ease _ease = Ease.OutBack;

        [Header("Start state")]
        [SerializeField, Min(0f)] private float _startScale = 0.01f;
        [SerializeField, Min(0f)] private float _startHeight = 0.55f;

        private readonly List<BuildingPart> _parts = new();
        private readonly List<MeshRenderer> _sourceRenderers = new();
        private Sequence _sequence;
        private bool _built;

        public event Action Completed;

        public bool IsPlaying => _sequence != null && _sequence.IsActive();

        private void OnEnable()
        {
            if (_playOnStart)
            {
                Play();
            }
        }

        private void OnDisable()
        {
            StopSequence();
        }

        private void OnDestroy()
        {
            StopSequence();
        }

        [ContextMenu("Play Part Appearance")]
        public void Play()
        {
            BuildIfNeeded();
            StopSequence();
            ResetToHidden();

            if (_parts.Count == 0)
            {
                Completed?.Invoke();
                return;
            }

            _sequence = DOTween.Sequence();

            foreach (BuildingPart part in _parts)
            {
                Transform target = part.Transform;
                if (target == null)
                {
                    continue;
                }

                target.gameObject.SetActive(true);
                target.localScale = Vector3.one * _startScale;

                Transform parent = target.parent;
                Vector3 up = parent != null
                    ? parent.InverseTransformDirection(Vector3.up)
                    : Vector3.up;

                // Use the local scale chain up to this component's root, not
                // lossyScale: an AppearEffect may currently have the root at scale 0.
                float parentScale = 1f;
                for (Transform t = parent; t != null && t != transform; t = t.parent)
                {
                    parentScale *= t.localScale.y;
                }

                parentScale = Mathf.Max(MinimumScaleDivisor, Mathf.Abs(parentScale));

                target.localPosition =
                    part.BasePosition + up * (_startHeight / parentScale);

                MeshRenderer renderer = part.Renderer;
                if (renderer != null)
                {
                    renderer.enabled = false;
                }

                _sequence.InsertCallback(part.Delay, () =>
                {
                    if (renderer != null)
                    {
                        renderer.enabled = true;
                    }
                });
                _sequence.Insert(part.Delay,
                    target.DOScale(part.BaseScale, _duration).SetEase(_ease));
                _sequence.Insert(part.Delay,
                    target.DOLocalMove(part.BasePosition, _duration).SetEase(_ease));
            }

            _sequence.OnComplete(() =>
            {
                foreach (BuildingPart part in _parts)
                {
                    if (part.Renderer != null)
                    {
                        part.Renderer.enabled = true;
                    }

                    if (part.Transform != null)
                    {
                        part.Transform.localScale = part.BaseScale;
                        part.Transform.localPosition = part.BasePosition;
                    }
                }

                Completed?.Invoke();
            });
        }

        [ContextMenu("Show Instantly")]
        public void ShowInstantly()
        {
            BuildIfNeeded();
            StopSequence();

            foreach (BuildingPart part in _parts)
            {
                if (part.Transform == null)
                {
                    continue;
                }
                part.Transform.gameObject.SetActive(true);
                part.Transform.localScale = part.BaseScale;
                part.Transform.localPosition = part.BasePosition;
                if (part.Renderer != null)
                {
                    part.Renderer.enabled = true;
                }
            }

            foreach (MeshRenderer source in _sourceRenderers)
            {
                if (source != null)
                {
                    source.enabled = false;
                }
            }
        }

        [ContextMenu("Reset To Hidden")]
        public void ResetToHidden()
        {
            StopSequence();

            foreach (BuildingPart part in _parts)
            {
                if (part.Transform == null)
                {
                    continue;
                }
                part.Transform.gameObject.SetActive(true);
                part.Transform.localScale = Vector3.one * _startScale;
                part.Transform.localPosition = part.BasePosition;
                if (part.Renderer != null)
                {
                    part.Renderer.enabled = false;
                }
            }
        }

        private void StopSequence()
        {
            if (_sequence != null)
            {
                _sequence.Kill();
                _sequence = null;
            }
        }

        private void BuildIfNeeded()
        {
            if (_built)
            {
                return;
            }
            _built = true;

            MeshFilter[] filters = GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter filter in filters)
            {
                if (filter == null || filter.sharedMesh == null)
                {
                    continue;
                }

                MeshRenderer source = filter.GetComponent<MeshRenderer>();
                if (source == null)
                {
                    continue;
                }

                Mesh mesh = filter.sharedMesh;
                Material[] materials = source.sharedMaterials;
                if (mesh.subMeshCount == 0 || materials == null || materials.Length == 0)
                {
                    continue;
                }

                if (!mesh.isReadable)
                {
                    Debug.LogWarning(
                        "BuildingPartAppearance: '" + mesh.name +
                        "' has Read/Write disabled; part appearance is skipped and " +
                        "the whole mesh is shown. Enable Read/Write in the FBX import settings.",
                        mesh);
                    continue;
                }

                GameObject partsRoot = new GameObject("__Parts");
                partsRoot.transform.SetParent(filter.transform, false);
                partsRoot.transform.localPosition = Vector3.zero;
                partsRoot.transform.localRotation = Quaternion.identity;
                partsRoot.transform.localScale = Vector3.one;

                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                {
                    Material material = submesh < materials.Length
                        ? materials[submesh]
                        : materials[0];

                    if (material == null)
                    {
                        continue;
                    }

                    Mesh partMesh = BuildingPartMeshFactory.Create(mesh, submesh, out Vector3 center);
                    if (partMesh == null)
                    {
                        continue;
                    }

                    string groupName = ResolveGroup(material, out int groupIndex);

                    GameObject part = new GameObject(
                        groupName + "_" + material.name);
                    part.transform.SetParent(partsRoot.transform, false);
                    part.transform.localPosition = center;
                    part.transform.localRotation = Quaternion.identity;
                    part.transform.localScale = Vector3.one;

                    MeshFilter partFilter = part.AddComponent<MeshFilter>();
                    partFilter.sharedMesh = partMesh;

                    MeshRenderer partRenderer = part.AddComponent<MeshRenderer>();
                    partRenderer.sharedMaterial = material;
                    partRenderer.shadowCastingMode = source.shadowCastingMode;
                    partRenderer.receiveShadows = source.receiveShadows;
                    partRenderer.lightProbeUsage = source.lightProbeUsage;
                    partRenderer.reflectionProbeUsage = source.reflectionProbeUsage;
                    partRenderer.motionVectorGenerationMode =
                        source.motionVectorGenerationMode;
                    partRenderer.allowOcclusionWhenDynamic =
                        source.allowOcclusionWhenDynamic;
                    partRenderer.enabled = false;

                    _parts.Add(new BuildingPart
                    {
                        Transform = part.transform,
                        Renderer = partRenderer,
                        BasePosition = center,
                        BaseScale = Vector3.one,
                        GroupIndex = groupIndex,
                        CenterY = center.y,
                    });
                }

                source.enabled = false;
                _sourceRenderers.Add(source);
            }

            _parts.Sort((a, b) =>
            {
                int byGroup = a.GroupIndex.CompareTo(b.GroupIndex);
                return byGroup != 0 ? byGroup : a.CenterY.CompareTo(b.CenterY);
            });

            int lastGroup = -1;
            int order = 0;
            foreach (BuildingPart part in _parts)
            {
                if (part.GroupIndex != lastGroup)
                {
                    lastGroup = part.GroupIndex;
                    order = 0;
                }

                part.OrderInGroup = order++;
                part.Delay = part.GroupIndex * _groupDelay + part.OrderInGroup * _partDelay;
            }

            if (_parts.Count == 0)
            {
                Debug.LogWarning("BuildingPartAppearance: no mesh parts found.", this);
            }
        }

        private string ResolveGroup(Material material, out int groupIndex)
        {
            string materialName = material != null ? material.name : string.Empty;

            for (int i = 0; i < s_defaultGroups.Length; i++)
            {
                BuildingPartGroup group = s_defaultGroups[i];
                string[] prefixes = group.MaterialPrefixes;
                if (prefixes == null)
                {
                    continue;
                }

                foreach (string prefix in prefixes)
                {
                    if (!string.IsNullOrEmpty(prefix) &&
                        materialName.IndexOf(prefix, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        groupIndex = i;
                        return group.Name;
                    }
                }
            }

            groupIndex = s_defaultGroups.Length;
            return "Other";
        }
    }
}
