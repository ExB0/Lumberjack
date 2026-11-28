using UnityEngine;

namespace Animations
{
    [RequireComponent(typeof(MeshFilter))]
    public class FlagWaver : MonoBehaviour
    {
        [Header("Настройки волны")]
        public float speed = 2f;
        public float amplitude = 0.2f;
        public float frequency = 3f;
        public float horizontalOffset = 0f;

        private Mesh mesh;
        private Vector3[] baseVertices;
        private Vector3[] vertices;

        private void Start()
        {
            mesh = GetComponent<MeshFilter>().mesh;

            baseVertices = mesh.vertices;
            vertices = new Vector3[baseVertices.Length];
        }

        private void Update()
        {
            for (int i = 0; i < baseVertices.Length; i++)
            {
                Vector3 vertex = baseVertices[i];

                float wave = Mathf.Sin(vertex.x * frequency + Time.time * speed + horizontalOffset);
                vertex.z = wave * amplitude;
                vertices[i] = vertex;
            }


            mesh.vertices = vertices;
            mesh.RecalculateNormals();
        }
    }
}
