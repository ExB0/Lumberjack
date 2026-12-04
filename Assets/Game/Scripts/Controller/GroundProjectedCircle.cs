using UnityEngine;

namespace Controller
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GroundProjectedCircle : MonoBehaviour
    {
        private const int GroundLayerIndex = 3;
        private const int MinimumInspectorSegmentCount = 4;
        private const int MinimumSegmentCount = 8;
        private const int MaximumSegmentCount = 128;
        private const int VerticesPerSegment = 2;
        private const int TriangleIndicesPerSegment = 6;
        private const int OuterVertexOffset = 1;
        private const int SecondTriangleOffset = 3;
        private const float MinimumMovementDistance = 0.05f;
        private const float MovementDistanceSquared = MinimumMovementDistance * MinimumMovementDistance;
        private const float MinimumRefreshInterval = 0.08f;
        private const float FullCircleRadians = Mathf.PI * 2f;
        private const float UvCenter = 0.5f;
        private const float PlaneLocalZ = 0f;
        private const float MinimumRayStartHeight = 1f;
        private const float MinimumRayDistance = 0.1f;
        private const float MinimumSurfaceOffset = 0f;
        private const float MinimumInnerRadius = 0f;
        private const float MaximumInnerRadius = 0.49f;
        private const float MinimumOuterRadius = 0.01f;
        private const float MaximumOuterRadius = 0.5f;

        [SerializeField] private LayerMask _groundLayers = 1 << GroundLayerIndex;
        [SerializeField] private Vector2 _circleSize = Vector2.one;
        [SerializeField]
        [Min(MinimumRayStartHeight)]
        private float _rayStartHeight = 3f;
        [SerializeField]
        [Min(MinimumRayDistance)]
        private float _rayDistance = 8f;
        [SerializeField]
        [Min(MinimumSurfaceOffset)]
        private float _surfaceOffset = 0.025f;
        [SerializeField]
        [Range(MinimumInspectorSegmentCount, MaximumSegmentCount)]
        private int _segments;
        [SerializeField]
        [Range(MinimumInnerRadius, MaximumInnerRadius)]
        private float _innerRadius = 0.15f;
        [SerializeField]
        [Range(MinimumOuterRadius, MaximumOuterRadius)]
        private float _outerRadius = 0.5f;

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _mesh;
        private Vector3[] _vertices;
        private Vector2[] _uvs;
        private Vector3 _lastPosition;
        private float _nextRefresh;

        private static void SetSegmentTriangles(int[] triangles, int segment)
        {
            int inner = segment * VerticesPerSegment;
            int triangle = segment * TriangleIndicesPerSegment;
            int outer = inner + OuterVertexOffset;
            int nextInner = inner + VerticesPerSegment;
            int nextOuter = nextInner + OuterVertexOffset;
            int secondTriangle = triangle + SecondTriangleOffset;

            triangles[triangle] = inner;
            triangles[triangle + 1] = nextInner;
            triangles[triangle + 2] = outer;
            triangles[secondTriangle] = nextInner;
            triangles[secondTriangle + 1] = nextOuter;
            triangles[secondTriangle + 2] = outer;
        }

        private void Awake()
        {
            if (!TryInitializeComponents())
            {
                enabled = false;
                return;
            }

            CreateMesh();
            RefreshProjection();
            RecordRefresh();
        }

        private void LateUpdate()
        {
            if (!ShouldRefreshProjection())
            {
                return;
            }

            RefreshProjection();
            RecordRefresh();
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }

            if (_meshFilter != null && _meshFilter.sharedMesh == _mesh)
            {
                _meshFilter.sharedMesh = null;
            }
        }

        private bool TryInitializeComponents()
        {
            _meshFilter = GetComponent<MeshFilter>();
            _meshRenderer = GetComponent<MeshRenderer>();

            if (_meshFilter != null && _meshRenderer != null && _meshRenderer.sharedMaterial != null)
            {
                return true;
            }

            Debug.LogError(
                $"{nameof(GroundProjectedCircle)} requires assigned MeshFilter, MeshRenderer, and material.",
                this);
            return false;
        }

        private bool ShouldRefreshProjection()
        {
            bool moved = (transform.position - _lastPosition).sqrMagnitude > MovementDistanceSquared;
            return moved || Time.time >= _nextRefresh;
        }

        private void RecordRefresh()
        {
            _lastPosition = transform.position;
            _nextRefresh = Time.time + MinimumRefreshInterval;
        }

        private void CreateMesh()
        {
            _segments = Mathf.Max(MinimumSegmentCount, _segments);
            _vertices = new Vector3[(_segments + 1) * VerticesPerSegment];
            _uvs = new Vector2[_vertices.Length];

            for (int i = 0; i <= _segments; i++)
            {
                CreateRingSegment(i);
            }

            _mesh = new Mesh { name = "Ground Projected Player Circle" };
            _mesh.vertices = _vertices;
            _mesh.uv = _uvs;
            _mesh.triangles = CreateTriangles();

            _meshFilter.sharedMesh = _mesh;
        }

        private void CreateRingSegment(int segment)
        {
            float angle = segment * FullCircleRadians / _segments;
            float cosine = Mathf.Cos(angle);
            float sine = Mathf.Sin(angle);
            int inner = segment * VerticesPerSegment;

            SetRingVertex(inner, _innerRadius, cosine, sine);
            SetRingVertex(inner + OuterVertexOffset, _outerRadius, cosine, sine);
        }

        private void SetRingVertex(int index, float radius, float cosine, float sine)
        {
            float x = cosine * radius;
            float y = sine * radius;
            _vertices[index] = new Vector3(x * _circleSize.x, y * _circleSize.y, PlaneLocalZ);
            _uvs[index] = new Vector2(UvCenter + x, UvCenter + y);
        }

        private int[] CreateTriangles()
        {
            int[] triangles = new int[_segments * TriangleIndicesPerSegment];
            for (int segment = 0; segment < _segments; segment++)
            {
                SetSegmentTriangles(triangles, segment);
            }

            return triangles;
        }

        private void RefreshProjection()
        {
            for (int i = 0; i < _vertices.Length; i++)
            {
                _vertices[i] = ProjectVertex(_vertices[i]);
            }

            _mesh.vertices = _vertices;
            _mesh.RecalculateBounds();
        }

        private Vector3 ProjectVertex(Vector3 localVertex)
        {
            Vector3 flatVertex = new Vector3(localVertex.x, localVertex.y, PlaneLocalZ);
            Vector3 rayOrigin = transform.TransformPoint(flatVertex) + (Vector3.up * _rayStartHeight);

            if (!Physics.Raycast(
                rayOrigin,
                Vector3.down,
                out RaycastHit hit,
                _rayDistance,
                _groundLayers,
                QueryTriggerInteraction.Ignore))
            {
                return flatVertex;
            }

            Vector3 surfacePoint = hit.point + (hit.normal * _surfaceOffset);
            float localHeight = transform.InverseTransformPoint(surfacePoint).z;
            return new Vector3(localVertex.x, localVertex.y, localHeight);
        }
    }
}