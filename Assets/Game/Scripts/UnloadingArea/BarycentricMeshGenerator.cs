using System.Collections.Generic;
using UnityEngine;

public class BarycentricMeshGenerator : MonoBehaviour
{
    private void Awake()
    {
        Apply(GetComponent<MeshFilter>().sharedMesh);
    }

    /// <summary>
    /// Разбивает меш и записывает barycentric-координаты в UV2 (TEXCOORD1).
    /// </summary>
    public static void Apply(Mesh mesh)
    {
        if (mesh == null) return;

        // Проверка: если UV2 уже заполнен — меш обработан
        var uv2 = new List<Vector4>();
        mesh.GetUVs(1, uv2);
        if (uv2.Count > 0) return;

        Vector3[] oldVerts = mesh.vertices;
        Vector3[] oldNormals = mesh.normals;
        Vector2[] oldUV = mesh.uv;
        int[] oldTris = mesh.triangles;

        // Barycentric-координаты для 3 вершин треугольника
        Vector3[] barycentric = new Vector3[3]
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

        for (int i = 0; i < oldTris.Length; i += 3)
        {
            for (int j = 0; j < 3; j++)
            {
                int oldIndex = oldTris[i + j];

                newVerts.Add(oldVerts[oldIndex]);
                if (oldNormals.Length > 0) newNormals.Add(oldNormals[oldIndex]);
                if (oldUV.Length > 0) newUV.Add(oldUV[oldIndex]);

                newBary.Add(barycentric[j]);
                newTris.Add(newVerts.Count - 1);
            }
        }

        mesh.SetVertices(newVerts);
        if (newNormals.Count == newVerts.Count) mesh.SetNormals(newNormals);
        if (newUV.Count == newVerts.Count) mesh.SetUVs(0, newUV);

        mesh.SetUVs(1, newBary);       // barycentric → TEXCOORD1
        mesh.SetTriangles(newTris, 0);
        mesh.RecalculateBounds();
    }
}