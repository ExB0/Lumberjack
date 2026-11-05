using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GameResources.Editor
{
    // Authoring only: create closed, three-piece versions of the existing rock models.
    public static class RockFractureBaker
    {
        private const string Output = "Assets/Game/Prefabs/ResourceFractures";
        private const float Epsilon = 0.00001f;

        private struct Vertex
        {
            internal Vector3 Position, Normal;
            internal Vector2 Uv;
            internal Color Color;

            internal static Vertex Lerp(Vertex a, Vertex b, float t)
            {
                return new Vertex { Position = Vector3.Lerp(a.Position, b.Position, t),
                    Normal = Vector3.Lerp(a.Normal, b.Normal, t).normalized,
                    Uv = Vector2.Lerp(a.Uv, b.Uv, t), Color = UnityEngine.Color.Lerp(a.Color, b.Color, t) };
            }
        }

        private struct Face
        {
            internal Vertex A, B, C;
            internal bool Cap;
            internal Face(Vertex a, Vertex b, Vertex c, bool cap = false) { A = a; B = b; C = c; Cap = cap; }
        }

        [MenuItem("Tools/Lumberjack/Bake Three Piece Rocks")]
        public static void BakeAll()
        {
            if (!AssetDatabase.IsValidFolder(Output))
                AssetDatabase.CreateFolder("Assets/Game/Prefabs", "ResourceFractures");
            foreach (string name in new[] { "Rock", "RockGold", "RockCrystal" }) Bake(name);
        }

        private static void Bake(string name)
        {
            string sourcePath = "Assets/Game/Resources/Visuals/" + name + ".prefab";
            GameObject source = PrefabUtility.LoadPrefabContents(sourcePath);
            GameObject output = new GameObject(name + "Fractured");
            try
            {
                MeshFilter rock = Array.Find(source.GetComponentsInChildren<MeshFilter>(), m => m.name == "RockMedium");
                if (rock == null || !rock.sharedMesh.isReadable) throw new InvalidOperationException("Readable rock mesh missing: " + name);
                Mesh mesh = rock.sharedMesh;
                Vector3 center = mesh.bounds.center;
                Vector3[] seeds = new Vector3[3];
                for (int i = 0; i < 3; i++)
                {
                    float angle = (i * 120f + 17f) * Mathf.Deg2Rad;
                    seeds[i] = center + new Vector3(Mathf.Cos(angle) * 0.35f, 0f, Mathf.Sin(angle) * 0.35f);
                }
                Material original = rock.GetComponent<MeshRenderer>().sharedMaterial;
                string materialPath = Output + "/RockInterior.mat";
                Material interior = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (interior == null)
                {
                    interior = new Material(original) { name = "RockInterior" };
                    if (interior.HasProperty("_BaseColor")) interior.SetColor("_BaseColor", new Color(0.31f, 0.33f, 0.36f));
                    if (interior.HasProperty("_Color")) interior.color = new Color(0.31f, 0.33f, 0.36f);
                    AssetDatabase.CreateAsset(interior, materialPath);
                }
                var chunks = new Transform[3];
                Matrix4x4 matrix = source.transform.worldToLocalMatrix * rock.transform.localToWorldMatrix;
                for (int i = 0; i < 3; i++)
                {
                    List<Face> faces = ReadFaces(mesh);
                    for (int j = 0; j < 3; j++)
                    {
                        if (i == j) continue;
                        Plane plane = new Plane((seeds[i] - seeds[j]).normalized, (seeds[i] + seeds[j]) * 0.5f);
                        faces = Clip(faces, plane);
                    }
                    Vector3 pivot;
                    Mesh chunkMesh = BuildMesh(faces, matrix, name + "Chunk" + (i + 1), out pivot);
                    string meshPath = Output + "/" + chunkMesh.name + ".asset";
                    Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    if (existing != null)
                    {
                        EditorUtility.CopySerialized(chunkMesh, existing);
                        UnityEngine.Object.DestroyImmediate(chunkMesh);
                        chunkMesh = existing;
                        EditorUtility.SetDirty(existing);
                        AssetDatabase.SaveAssetIfDirty(existing);
                    }
                    else AssetDatabase.CreateAsset(chunkMesh, meshPath);
                    GameObject chunk = new GameObject("Chunk" + (i + 1));
                    chunk.transform.SetParent(output.transform, false);
                    chunk.transform.localPosition = pivot;
                    chunk.AddComponent<MeshFilter>().sharedMesh = chunkMesh;
                    chunk.AddComponent<MeshRenderer>().sharedMaterials = new[] { original, interior };
                    chunks[i] = chunk.transform;
                }

                // Keep each ore inclusion intact and attach it to the nearest large chunk.
                foreach (MeshFilter decoration in source.GetComponentsInChildren<MeshFilter>())
                {
                    if (decoration == rock) continue;
                    MeshRenderer renderer = decoration.GetComponent<MeshRenderer>();
                    if (renderer == null || !renderer.enabled) continue;
                    Vector3 position = source.transform.InverseTransformPoint(renderer.bounds.center);
                    int closest = 0;
                    for (int i = 1; i < 3; i++)
                        if ((position - chunks[i].localPosition).sqrMagnitude < (position - chunks[closest].localPosition).sqrMagnitude) closest = i;
                    GameObject child = new GameObject(decoration.name);
                    child.transform.SetParent(output.transform, false);
                    child.transform.localPosition = source.transform.InverseTransformPoint(decoration.transform.position);
                    child.transform.localRotation = Quaternion.Inverse(source.transform.rotation) * decoration.transform.rotation;
                    child.transform.localScale = new Vector3(decoration.transform.lossyScale.x / source.transform.lossyScale.x,
                        decoration.transform.lossyScale.y / source.transform.lossyScale.y, decoration.transform.lossyScale.z / source.transform.lossyScale.z);
                    child.AddComponent<MeshFilter>().sharedMesh = decoration.sharedMesh;
                    child.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                    child.transform.SetParent(chunks[closest], true);
                }
                ConfigureDust(output);
                GameObject fractured = PrefabUtility.SaveAsPrefabAsset(output, Output + "/" + name + "Fractured.prefab");
                Component visual = name == "Rock" ? (Component)source.GetComponent<RockVisual>() :
                    name == "RockGold" ? (Component)source.GetComponent<GoldVisual>() : source.GetComponent<CrystalVisual>();
                SerializedObject serialized = new SerializedObject(visual);
                serialized.FindProperty("_fracturedPrefab").objectReferenceValue = fractured;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(source, sourcePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(source);
                UnityEngine.Object.DestroyImmediate(output);
            }
        }

        [MenuItem("Tools/Lumberjack/Update Rock Fracture Dust")]
        public static void UpdateDust()
        {
            foreach (string name in new[] { "Rock", "RockGold", "RockCrystal" })
            {
                string path = Output + "/" + name + "Fractured.prefab";
                GameObject prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    ConfigureDust(prefab);
                    PrefabUtility.SaveAsPrefabAsset(prefab, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
        }

        private static void ConfigureDust(GameObject root)
        {
            // Keep the emitter on the root so the three child transforms remain the chunks.
            ParticleSystem dust = root.GetComponent<ParticleSystem>();
            if (dust == null) dust = root.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = dust.main;
            main.duration = 0.85f;
            main.loop = false;
            main.playOnAwake = false;
            main.stopAction = ParticleSystemStopAction.None;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 24;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.68f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = Color.white;
            main.gravityModifier = 0f;
            var emission = dust.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)12), new ParticleSystem.Burst(0.28f, (short)5) });
            var shape = dust.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.4f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            shape.position = new Vector3(0f, 0.23f, 0f);
            var velocity = dust.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = 0.35f;
            var size = dust.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.65f, 1f, 1.8f));
            var color = dust.colorOverLifetime;
            color.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(new Color(0.76f, 0.72f, 0.63f), 0f),
                    new GradientColorKey(new Color(0.66f, 0.63f, 0.56f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.1f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(gradient);
            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            string materialPath = Output + "/RockDust.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                GameObject reference = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ParticleSystem/FootstepDust.prefab");
                material = new Material(reference.GetComponent<ParticleSystemRenderer>().sharedMaterial) { name = "RockDust" };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr smoke cloud x4 blurred.png");
            material.color = Color.white;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            renderer.sharedMaterial = material;
            var sheet = dust.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 2;
            sheet.numTilesY = 2;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = 0f;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 3.99f);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = 0.3f;
            renderer.sortMode = ParticleSystemSortMode.Distance;
        }

        private static List<Face> ReadFaces(Mesh mesh)
        {
            Vector3[] p = mesh.vertices, n = mesh.normals;
            Vector2[] uv = mesh.uv;
            Color[] colors = mesh.colors;
            int[] indices = mesh.triangles;
            var faces = new List<Face>();
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vertex[] v = new Vertex[3];
                for (int j = 0; j < 3; j++)
                {
                    int k = indices[i + j];
                    v[j] = new Vertex { Position = p[k], Normal = n.Length == p.Length ? n[k] : Vector3.up,
                        Uv = uv.Length == p.Length ? uv[k] : Vector2.zero, Color = colors.Length == p.Length ? colors[k] : Color.white };
                }
                faces.Add(new Face(v[0], v[1], v[2]));
            }
            return faces;
        }

        private static List<Face> Clip(List<Face> faces, Plane plane)
        {
            var result = new List<Face>();
            var boundary = new List<Vector3>();
            foreach (Face face in faces)
            {
                Vertex[] triangle = { face.A, face.B, face.C };
                var polygon = new List<Vertex>();
                for (int i = 0; i < 3; i++)
                {
                    Vertex a = triangle[i], b = triangle[(i + 1) % 3];
                    float da = plane.GetDistanceToPoint(a.Position), db = plane.GetDistanceToPoint(b.Position);
                    bool insideA = da >= -Epsilon, insideB = db >= -Epsilon;
                    if (insideA) polygon.Add(a);
                    if (insideA == insideB) continue;
                    Vertex intersection = Vertex.Lerp(a, b, da / (da - db));
                    polygon.Add(intersection);
                    if (!boundary.Exists(p => (p - intersection.Position).sqrMagnitude < Epsilon * Epsilon)) boundary.Add(intersection.Position);
                }
                for (int i = 1; i + 1 < polygon.Count; i++) result.Add(new Face(polygon[0], polygon[i], polygon[i + 1], face.Cap));
            }
            if (boundary.Count >= 3)
            {
                Vector3 center = Vector3.zero;
                foreach (Vector3 p in boundary) center += p;
                center /= boundary.Count;
                Vector3 normal = -plane.normal;
                Vector3 u = Vector3.Cross(normal, Vector3.up).normalized;
                if (u.sqrMagnitude < 0.01f) u = Vector3.Cross(normal, Vector3.right).normalized;
                Vector3 v = Vector3.Cross(normal, u);
                boundary.Sort((a, b) => Mathf.Atan2(Vector3.Dot(a - center, v), Vector3.Dot(a - center, u)).CompareTo(
                    Mathf.Atan2(Vector3.Dot(b - center, v), Vector3.Dot(b - center, u))));
                Vertex middle = new Vertex { Position = center, Normal = normal, Uv = Vector2.one * 0.5f, Color = Color.white };
                for (int i = 0; i < boundary.Count; i++)
                {
                    Vertex a = middle, b = middle;
                    a.Position = boundary[i]; b.Position = boundary[(i + 1) % boundary.Count];
                    result.Add(new Face(middle, a, b, true));
                }
            }
            return result;
        }

        private static Mesh BuildMesh(List<Face> faces, Matrix4x4 matrix, string name, out Vector3 pivot)
        {
            var positions = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>(); var colors = new List<Color>();
            var outer = new List<int>(); var caps = new List<int>();
            Bounds bounds = new Bounds(matrix.MultiplyPoint3x4(faces[0].A.Position), Vector3.zero);
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            foreach (Face face in faces)
            {
                foreach (Vertex vertex in new[] { face.A, face.B, face.C })
                {
                    Vector3 p = matrix.MultiplyPoint3x4(vertex.Position);
                    bounds.Encapsulate(p);
                    (face.Cap ? caps : outer).Add(positions.Count);
                    positions.Add(p); normals.Add(normalMatrix.MultiplyVector(vertex.Normal).normalized); uv.Add(vertex.Uv); colors.Add(vertex.Color);
                }
            }
            pivot = bounds.center;
            for (int i = 0; i < positions.Count; i++) positions[i] -= pivot;
            Mesh mesh = new Mesh { name = name, subMeshCount = 2 };
            mesh.SetVertices(positions); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetColors(colors);
            mesh.SetTriangles(outer, 0); mesh.SetTriangles(caps, 1);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
