using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class ProgressionImportTool
{
    private const string MeshDir = "Assets/ForgePulse/Meshes/Props/Structures";
    private const string PrefabDir = "Assets/ForgePulse/Prefabs/Props/Structures";

    private static readonly string[] Names =
    {
        "HouseTier1_Shack",
        "HouseTier2_Hut",
        "HouseTier3_Cottage",
        "HouseTier4_House",
    };

    [MenuItem("Tools/Lumberjack/Progression/Import And Create Prefabs")]
    public static void Run()
    {
        string project = Directory.GetParent(Application.dataPath).FullName;
        string reportDir = Path.Combine(project, "Logs", "Progression");
        Directory.CreateDirectory(reportDir);
        Directory.CreateDirectory(Path.Combine(project, PrefabDir));

        var report = new StringBuilder();
        foreach (string name in Names)
        {
            string fbxPath = MeshDir + "/" + name + ".fbx";
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                report.AppendLine("MISSING " + fbxPath);
                continue;
            }

            importer.globalScale = 0.01f;
            importer.useFileScale = false;
            importer.bakeAxisConversion = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.addCollider = false;
            importer.isReadable = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();

            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (asset == null)
            {
                report.AppendLine("LOAD FAILED " + fbxPath);
                continue;
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            Bounds raw = ComputeMeshBounds(model);

            var root = new GameObject(name);
            var pivot = new GameObject("Pivot");
            pivot.transform.SetParent(root.transform, false);
            model.transform.SetParent(pivot.transform, true);

            Bounds bounds = ComputeMeshBounds(root);
            Vector3 door = ComputeDoorCenter(root);

            report.AppendLine("=== " + name + " ===");
            report.AppendLine("raw size=" + raw.size + " min=" + raw.min);
            report.AppendLine("bounds size=" + bounds.size + " min=" + bounds.min +
                              " door=" + door);

            string prefabPath = PrefabDir + "/" + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            report.AppendLine("prefab=" + prefabPath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        File.WriteAllText(Path.Combine(reportDir, "import_report.txt"), report.ToString());
        Debug.Log(report.ToString());
    }

    private static Bounds ComputeMeshBounds(GameObject go)
    {
        bool has = false;
        Bounds bounds = default;
        foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) continue;
            foreach (Vector3 vertex in filter.sharedMesh.vertices)
            {
                Vector3 world = renderer.transform.TransformPoint(vertex);
                if (!has)
                {
                    bounds = new Bounds(world, Vector3.zero);
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(world);
                }
            }
        }
        return bounds;
    }

    private static Vector3 ComputeDoorCenter(GameObject go)
    {
        Vector3 sum = Vector3.zero;
        int count = 0;
        foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) continue;
            Mesh mesh = filter.sharedMesh;
            for (int sub = 0; sub < mesh.subMeshCount && sub < renderer.sharedMaterials.Length; sub++)
            {
                Material material = renderer.sharedMaterials[sub];
                if (material == null ||
                    material.name.IndexOf("Door", StringComparison.OrdinalIgnoreCase) < 0) continue;
                int[] triangles = mesh.GetTriangles(sub);
                Vector3[] vertices = mesh.vertices;
                foreach (int index in triangles)
                {
                    sum += renderer.transform.TransformPoint(vertices[index]);
                    count++;
                }
            }
        }
        return count > 0 ? sum / count : Vector3.zero;
    }
}

