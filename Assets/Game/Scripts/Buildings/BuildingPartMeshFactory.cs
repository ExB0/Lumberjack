using System.Collections.Generic;
using UnityEngine;

namespace Buildings
{
    internal static class BuildingPartMeshFactory
    {
        internal static Mesh Create(Mesh source, int submesh, out Vector3 center)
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
