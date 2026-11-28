using System.Collections.Generic;
using UnityEngine;

namespace UnloadingArea
{
    [RequireComponent(typeof(MeshFilter))]
    public class BarycentricMeshGenerator : MonoBehaviour
    {
        private const int VerticesPerTriangle = 3;

        private void Awake()
        {
            Apply(GetComponent<MeshFilter>().sharedMesh);
        }

        public static void Apply(Mesh mesh)
        {
            if (mesh == null)
            {
                return;
            }

            var uv2 = new List<Vector4>();
            mesh.GetUVs(1, uv2);
            if (uv2.Count > 0)
            {
                return;
            }

            Vector3[] oldVerts = mesh.vertices;
            Vector3[] oldNormals = mesh.normals;
            Vector2[] oldUV = mesh.uv;
            int[] oldTris = mesh.triangles;

            Vector3[] barycentric = new Vector3[VerticesPerTriangle]
            {
            new Vector3(1, 0, 0),
            new Vector3(0, 1, 0),
            new Vector3(0, 0, 1)
            };

            List<Vector3> newVerts = new List<Vector3>();
            List<Vector3> newNormals = new List<Vector3>();
            List<Vector2> newUV = new List<Vector2>();
            List<Vector3> newBary = new List<Vector3>();
            List<int> newTris = new List<int>();

            for (int i = 0; i < oldTris.Length; i += VerticesPerTriangle)
            {
                for (int j = 0; j < VerticesPerTriangle; j++)
                {
                    int oldIndex = oldTris[i + j];

                    newVerts.Add(oldVerts[oldIndex]);
                    if (oldNormals.Length > 0)
                    {
                        newNormals.Add(oldNormals[oldIndex]);
                    }

                    if (oldUV.Length > 0)
                    {
                        newUV.Add(oldUV[oldIndex]);
                    }

                    newBary.Add(barycentric[j]);
                    newTris.Add(newVerts.Count - 1);
                }
            }

            mesh.SetVertices(newVerts);
            if (newNormals.Count == newVerts.Count)
            {
                mesh.SetNormals(newNormals);
            }

            if (newUV.Count == newVerts.Count)
            {
                mesh.SetUVs(0, newUV);
            }

            mesh.SetUVs(1, newBary);
            mesh.SetTriangles(newTris, 0);
            mesh.RecalculateBounds();
        }
    }
}