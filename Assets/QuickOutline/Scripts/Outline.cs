using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public sealed class Outline : MonoBehaviour
{
    public enum Mode
    {
        OutlineAll,
        OutlineVisible,
        OutlineHidden,
        OutlineAndSilhouette,
        SilhouetteOnly
    }

    [Serializable]
    private sealed class ListVector3
    {
        public List<Vector3> data = new();
    }

    private static readonly HashSet<Mesh> RegisteredMeshes = new();
    private static readonly HashSet<Mesh> UnreadableMeshes = new();
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
    private static readonly int ZTestId = Shader.PropertyToID("_ZTest");

    [FormerlySerializedAs("outlineMode"), SerializeField] private Mode _outlineMode;
    [FormerlySerializedAs("outlineColor"), SerializeField] private Color _outlineColor = Color.white;
    [FormerlySerializedAs("outlineWidth"), SerializeField, Range(0f, 10f)] private float _outlineWidth = 2f;
    [SerializeField, Tooltip("Precompute smooth normals in the editor instead of generating them at runtime.")]
    [FormerlySerializedAs("precomputeOutline")] private bool _precomputeOutline;
    [FormerlySerializedAs("bakeKeys"), SerializeField, HideInInspector] private List<Mesh> _bakeKeys = new();
    [FormerlySerializedAs("bakeValues"), SerializeField, HideInInspector] private List<ListVector3> _bakeValues = new();
    [SerializeField] private bool _playOnAwake = false;

    private Renderer[] _renderers = Array.Empty<Renderer>();
    private Material _outlineMaskMaterial;
    private Material _outlineFillMaterial;
    private bool _isInitialized;
    private bool _materialsApplied;

    public Mode OutlineMode
    {
        get => _outlineMode;
        set
        {
            _outlineMode = value;
            UpdateMaterialProperties();
        }
    }

    public Color OutlineColor
    {
        get => _outlineColor;
        set
        {
            _outlineColor = value;
            UpdateMaterialProperties();
        }
    }

    public float OutlineWidth
    {
        get => _outlineWidth;
        set
        {
            _outlineWidth = Mathf.Clamp(value, 0f, 10f);
            UpdateMaterialProperties();
        }
    }

    public bool PrecomputeOutline
    {
        get => _precomputeOutline;
        set => _precomputeOutline = value;
    }

    private void Awake()
    {
        if (_playOnAwake)
            Show();
    }

    private void OnEnable()
    {
        if (!_isInitialized)
            Initialize();

        UpdateMaterialProperties();
    }

    public void Show()
    {
        if (!isActiveAndEnabled)
            return;

        Initialize();
        UpdateMaterialProperties();
        ApplyOutlineMaterials();
    }

    public void Hide()
    {
        RemoveOutlineMaterials();
    }

    private void OnDisable()
    {
        RemoveOutlineMaterials();
    }

    private void OnDestroy()
    {
        Destroy(_outlineMaskMaterial);
        Destroy(_outlineFillMaterial);
    }

    private void OnValidate()
    {
        _outlineWidth = Mathf.Clamp(_outlineWidth, 0f, 10f);

        if (!_precomputeOutline && (_bakeKeys.Count > 0 || _bakeKeys.Count != _bakeValues.Count))
        {
            _bakeKeys.Clear();
            _bakeValues.Clear();
        }

        if (_precomputeOutline && _bakeKeys.Count == 0)
            Bake();

        UpdateMaterialProperties();
    }

    private void Initialize()
    {
        if (_isInitialized)
            return;

        _renderers = GetComponentsInChildren<Renderer>(true);
        _outlineMaskMaterial = CreateMaterial("Materials/OutlineMask", "OutlineMask (Instance)");
        _outlineFillMaterial = CreateMaterial("Materials/OutlineFill", "OutlineFill (Instance)");
        LoadSmoothNormals();
        _isInitialized = true;
    }

    private static Material CreateMaterial(string resourcePath, string instanceName)
    {
        Material source = Resources.Load<Material>(resourcePath);
        if (source == null)
        {
            Debug.LogError($"{nameof(Outline)}: Could not load material at Resources/{resourcePath}.");
            return null;
        }

        Material instance = Instantiate(source);
        instance.name = instanceName;
        return instance;
    }

    private void ApplyOutlineMaterials()
    {
        if (_materialsApplied || _outlineMaskMaterial == null || _outlineFillMaterial == null)
            return;

        foreach (Renderer renderer in _renderers)
        {
            if (renderer == null)
                continue;

            Material[] currentMaterials = renderer.sharedMaterials;
            if (currentMaterials.Contains(_outlineMaskMaterial) || currentMaterials.Contains(_outlineFillMaterial))
                continue;

            Material[] materials = new Material[currentMaterials.Length + 2];
            Array.Copy(currentMaterials, materials, currentMaterials.Length);
            materials[materials.Length - 2] = _outlineMaskMaterial;
            materials[materials.Length - 1] = _outlineFillMaterial;
            renderer.materials = materials;
        }

        _materialsApplied = true;
    }

    private void RemoveOutlineMaterials()
    {
        if (!_materialsApplied)
            return;

        foreach (Renderer renderer in _renderers)
        {
            if (renderer == null)
                continue;

            renderer.materials = renderer.sharedMaterials
                .Where(material => material != _outlineMaskMaterial && material != _outlineFillMaterial)
                .ToArray();
        }

        _materialsApplied = false;
    }

    private void Bake()
    {
        HashSet<Mesh> bakedMeshes = new();
        foreach (MeshFilter meshFilter in GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null || !bakedMeshes.Add(mesh))
                continue;

            if (!mesh.isReadable)
                continue;

            _bakeKeys.Add(mesh);
            _bakeValues.Add(new ListVector3 { data = SmoothNormals(mesh) });
        }
    }

    private void LoadSmoothNormals()
    {
        foreach (MeshFilter meshFilter in GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null || !mesh.isReadable)
            {
                if (mesh != null && UnreadableMeshes.Add(mesh))
                    Debug.LogWarning($"Outline cannot process unreadable mesh '{mesh.name}'. Enable Read/Write in the model import settings to show its outline.", this);
                continue;
            }

            if (!RegisteredMeshes.Add(mesh))
                continue;

            int index = _bakeKeys.IndexOf(mesh);
            List<Vector3> smoothNormals = index >= 0 ? _bakeValues[index].data : SmoothNormals(mesh);
            mesh.SetUVs(3, smoothNormals);
            CombineSubmeshes(mesh, meshFilter.GetComponent<Renderer>()?.sharedMaterials);
        }

        foreach (SkinnedMeshRenderer skinnedRenderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Mesh mesh = skinnedRenderer.sharedMesh;
            if (mesh == null || !mesh.isReadable)
            {
                if (mesh != null && UnreadableMeshes.Add(mesh))
                    Debug.LogWarning($"Outline cannot process unreadable mesh '{mesh.name}'. Enable Read/Write in the model import settings to show its outline.", this);
                continue;
            }

            if (!RegisteredMeshes.Add(mesh))
                continue;

            mesh.uv4 = new Vector2[mesh.vertexCount];
            CombineSubmeshes(mesh, skinnedRenderer.sharedMaterials);
        }
    }

    private static List<Vector3> SmoothNormals(Mesh mesh)
    {
        var groups = mesh.vertices
            .Select((vertex, index) => new KeyValuePair<Vector3, int>(vertex, index))
            .GroupBy(pair => pair.Key);
        List<Vector3> smoothNormals = new(mesh.normals);

        foreach (var group in groups)
        {
            if (group.Count() == 1)
                continue;

            Vector3 normal = Vector3.zero;
            foreach (var pair in group)
                normal += smoothNormals[pair.Value];

            normal.Normalize();
            foreach (var pair in group)
                smoothNormals[pair.Value] = normal;
        }

        return smoothNormals;
    }

    private static void CombineSubmeshes(Mesh mesh, Material[] materials)
    {
        if (materials == null || mesh.subMeshCount <= 1 || mesh.subMeshCount > materials.Length)
            return;

        mesh.subMeshCount++;
        mesh.SetTriangles(mesh.triangles, mesh.subMeshCount - 1);
    }

    private void UpdateMaterialProperties()
    {
        if (_outlineMaskMaterial == null || _outlineFillMaterial == null)
            return;

        _outlineFillMaterial.SetColor(OutlineColorId, _outlineColor);

        switch (_outlineMode)
        {
            case Mode.OutlineAll:
                SetMode(UnityEngine.Rendering.CompareFunction.Always, UnityEngine.Rendering.CompareFunction.Always, _outlineWidth);
                break;
            case Mode.OutlineVisible:
                SetMode(UnityEngine.Rendering.CompareFunction.Always, UnityEngine.Rendering.CompareFunction.LessEqual, _outlineWidth);
                break;
            case Mode.OutlineHidden:
                SetMode(UnityEngine.Rendering.CompareFunction.Always, UnityEngine.Rendering.CompareFunction.Greater, _outlineWidth);
                break;
            case Mode.OutlineAndSilhouette:
                SetMode(UnityEngine.Rendering.CompareFunction.LessEqual, UnityEngine.Rendering.CompareFunction.Always, _outlineWidth);
                break;
            case Mode.SilhouetteOnly:
                SetMode(UnityEngine.Rendering.CompareFunction.LessEqual, UnityEngine.Rendering.CompareFunction.Greater, 0f);
                break;
        }
    }

    private void SetMode(UnityEngine.Rendering.CompareFunction maskTest, UnityEngine.Rendering.CompareFunction fillTest, float width)
    {
        _outlineMaskMaterial.SetFloat(ZTestId, (float)maskTest);
        _outlineFillMaterial.SetFloat(ZTestId, (float)fillTest);
        _outlineFillMaterial.SetFloat(OutlineWidthId, width);
    }
}
