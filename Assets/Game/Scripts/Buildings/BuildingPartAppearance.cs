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

        [Serializable]
        private sealed class PartGroup
        {
            public string Name;
            public string[] MaterialPrefixes;
        }

        private static readonly PartGroup[] DefaultGroups =
        {
            new PartGroup { Name = "Stone", MaterialPrefixes = new[] { "Stone" } },
            new PartGroup { Name = "Walls", MaterialPrefixes = new[] { "Plaster", "Log" } },
            new PartGroup { Name = "Timber", MaterialPrefixes = new[] { "Timber" } },
            new PartGroup
            {
                Name = "Roof",
                MaterialPrefixes = new[] { "Thatch", "Tile", "Slate", "Shingle" }
            },
            new PartGroup
            {
                Name = "Openings",
                MaterialPrefixes = new[] { "Glass", "Door", "Metal", "Shadow" }
            },
            new PartGroup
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

        private readonly List<PartRuntime> _parts = new();
        private readonly List<MeshRenderer> _sourceRenderers = new();
        private Sequence _sequence;
        private bool _built;

        public event Action Completed;

        public bool IsPlaying => _sequence != null && _sequence.IsActive();

        private sealed class PartRuntime
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public Vector3 BasePosition;
            public Vector3 BaseScale;
            public int GroupIndex;
            public int OrderInGroup;
            public float CenterY;
            public float Delay;
        }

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

            foreach (PartRuntime part in _parts)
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
                foreach (PartRuntime part in _parts)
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

            foreach (PartRuntime part in _parts)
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

            foreach (PartRuntime part in _parts)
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

                    Mesh partMesh = CreatePartMesh(mesh, submesh, out Vector3 center);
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

                    _parts.Add(new PartRuntime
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
            foreach (PartRuntime part in _parts)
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
            //PartGroup[] groups = _groups != null && _groups.Length > 0
            //    ? _groups
            //    : DefaultGroups;

            string materialName = material != null ? material.name : string.Empty;

            for (int i = 0; i < DefaultGroups.Length; i++)
            {
                PartGroup group = DefaultGroups[i];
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

            groupIndex = DefaultGroups.Length;
            return "Other";
        }

        private static Mesh CreatePartMesh(Mesh source, int submesh, out Vector3 center)
        {
            if (!source.isReadable)
            {
                center = Vector3.zero;
                return null;
            }

            int[] triangles = source.GetTriangles(submesh);
            if (triangles == null || triangles.Length == 0)
            {
                center = Vector3.zero;
                return null;
            }

            Vector3[] sourceVertices = source.vertices;
            Vector3[] sourceNormals = source.normals;
            Vector2[] sourceUv = source.uv;
            Vector4[] sourceTangents = source.tangents;
            Color[] sourceColors = source.colors;

            bool hasNormals = sourceNormals != null &&
                              sourceNormals.Length == sourceVertices.Length;
            bool hasUv = sourceUv != null && sourceUv.Length == sourceVertices.Length;
            bool hasTangents = sourceTangents != null &&
                               sourceTangents.Length == sourceVertices.Length;
            bool hasColors = sourceColors != null &&
                             sourceColors.Length == sourceVertices.Length;

            Dictionary<int, int> map = new Dictionary<int, int>(triangles.Length);
            List<Vector3> vertices = new List<Vector3>(triangles.Length);
            List<Vector3> normals = hasNormals ? new List<Vector3>(triangles.Length) : null;
            List<Vector2> uvs = hasUv ? new List<Vector2>(triangles.Length) : null;
            List<Vector4> tangents = hasTangents
                ? new List<Vector4>(triangles.Length)
                : null;
            List<Color> colors = hasColors ? new List<Color>(triangles.Length) : null;
            int[] newTriangles = new int[triangles.Length];

            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            for (int i = 0; i < triangles.Length; i++)
            {
                int index = triangles[i];
                if (!map.TryGetValue(index, out int newIndex))
                {
                    newIndex = vertices.Count;
                    map.Add(index, newIndex);

                    Vector3 vertex = sourceVertices[index];
                    vertices.Add(vertex);
                    min = Vector3.Min(min, vertex);
                    max = Vector3.Max(max, vertex);

                    if (hasNormals)
                    {
                        normals.Add(sourceNormals[index]);
                    }

                    if (hasUv)
                    {
                        uvs.Add(sourceUv[index]);
                    }

                    if (hasTangents)
                    {
                        tangents.Add(sourceTangents[index]);
                    }

                    if (hasColors)
                    {
                        colors.Add(sourceColors[index]);
                    }
                }

                newTriangles[i] = newIndex;
            }

            center = (min + max) * 0.5f;
            for (int i = 0; i < vertices.Count; i++)
            {
                vertices[i] -= center;
            }

            Mesh partMesh = new Mesh
            {
                name = source.name + "_part_" + submesh
            };

            partMesh.SetVertices(vertices);
            if (hasNormals)
            {
                partMesh.SetNormals(normals);
            }

            if (hasUv)
            {
                partMesh.SetUVs(0, uvs);
            }

            if (hasTangents)
            {
                partMesh.SetTangents(tangents);
            }

            if (hasColors)
            {
                partMesh.SetColors(colors);
            }

            partMesh.SetTriangles(newTriangles, 0);

            if (!hasNormals)
            {
                partMesh.RecalculateNormals();
            }

            partMesh.RecalculateBounds();
            return partMesh;
        }
    }
}