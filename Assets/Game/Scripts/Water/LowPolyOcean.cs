using UnityEngine;

namespace Water
{
    [RequireComponent(typeof(MeshFilter))]
    public class LowPolyOcean : MonoBehaviour
    {
        [SerializeField] private float _waveHeight = 0.5f;

        [SerializeField] private float _waveFrequency = 0.5f;

        [SerializeField] private float _waveLength = 0.75f;

        private MeshFilter _meshFilter;
        private Mesh _sourceMesh;
        private Vector3 _waveOriginPosition;
        private Mesh _mesh;
        private Vector3[] _vertices;

        private void Awake()
        {
            _meshFilter = GetComponent<MeshFilter>();

            _waveOriginPosition = new(0.0f, 0.0f, 0.0f);
        }

        private void Start()
        {
            if (_meshFilter == null || _meshFilter.sharedMesh == null)
            {
                return;
            }

            _sourceMesh = _meshFilter.sharedMesh;
            _mesh = Instantiate(_sourceMesh);
            _mesh.name = $"{_sourceMesh.name} (Low Poly Ocean Runtime)";
            _mesh.MarkDynamic();
            _meshFilter.sharedMesh = _mesh;

            CreateMeshLowPoly(_mesh);
        }

        private void Update()
        {
            if (_mesh == null || _vertices == null)
            {
                return;
            }

            GenerateWaves();
        }

        private void OnDestroy()
        {
            if (_meshFilter != null && _meshFilter.sharedMesh == _mesh)
            {
                _meshFilter.sharedMesh = _sourceMesh;
            }

            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }

        private void CreateMeshLowPoly(Mesh mesh)
        {
            Vector3[] originalVertices = mesh.vertices;

            int[] triangles = mesh.triangles;
 
            Vector3[] vertices = new Vector3[triangles.Length];
            
            for (int i = 0; i < triangles.Length; i++)
            {
                vertices[i] = originalVertices[triangles[i]];
                triangles[i] = i;
            }

            mesh.vertices = vertices;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();

            _vertices = mesh.vertices;
        }

        private void GenerateWaves()
        {
            for (int i = 0; i < _vertices.Length; i++)
            {
                Vector3 v = _vertices[i];

                v.y = 0.0f;

                float distance = Vector3.Distance(v, _waveOriginPosition);
                distance = (distance % _waveLength) / _waveLength;

                v.y = _waveHeight * Mathf.Sin(Time.time * Mathf.PI * 2.0f * _waveFrequency
                + (Mathf.PI * 2.0f * distance));
                
                _vertices[i] = v;
            }

            _mesh.vertices = _vertices;
            _mesh.RecalculateNormals();
        }
    }
}
