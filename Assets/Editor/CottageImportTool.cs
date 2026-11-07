using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class CottageImportTool
{
    private const string MeshDir = "Assets/ForgePulse/Meshes/Props/Structures";
    private const string PrefabDir = "Assets/ForgePulse/Prefabs/Props/Structures";

    private static readonly string[] Names =
    {
        "CottageSmall_Thatch",
        "CottageSmall_Plaster",
        "CottageSmall_Stone",
        "CottageSmall_Log",
    };

    [MenuItem("Tools/Lumberjack/Cottages/Import And Create Prefabs")]
    public static void Run()
    {
        string project = Directory.GetParent(Application.dataPath).FullName;
        string reportDir = Path.Combine(project, "Logs", "Cottages");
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
            bool zUp = raw.min.y < -0.05f && raw.min.z > -0.05f;

            var root = new GameObject(name);
            var pivot = new GameObject("Pivot");
            pivot.transform.SetParent(root.transform, false);
            model.transform.SetParent(pivot.transform, true);
            pivot.transform.localRotation = zUp
                ? Quaternion.Euler(-90f, 0f, 0f)
                : Quaternion.identity;

            pivot.transform.localScale = Vector3.one;

            Bounds bounds = ComputeMeshBounds(root);
            Vector3 doorCenter = ComputeDoorCenter(root);

            report.AppendLine("=== " + name + " ===");
            report.AppendLine("raw min=" + raw.min + " size=" + raw.size + " zUp=" + zUp);
            report.AppendLine("bounds center=" + bounds.center + " size=" + bounds.size +
                              " min=" + bounds.min + " max=" + bounds.max);
            report.AppendLine("doorCenter=" + doorCenter);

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

    [MenuItem("Tools/Lumberjack/Cottages/Validate Prefabs")]
    public static void ValidatePrefabs()
    {
        string project = Directory.GetParent(Application.dataPath).FullName;
        string reportDir = Path.Combine(project, "Logs", "Cottages");
        Directory.CreateDirectory(reportDir);
        var report = new StringBuilder();
        foreach (string name in Names)
        {
            string prefabPath = PrefabDir + "/" + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                report.AppendLine("MISSING " + prefabPath);
                continue;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Bounds b = ComputeMeshBounds(go);
            Vector3 door = ComputeDoorCenter(go);
            report.AppendLine("=== " + name + " ===");
            report.AppendLine("size=" + b.size + " min=" + b.min + " max=" + b.max +
                              " door=" + door);
            UnityEngine.Object.DestroyImmediate(go);
        }
        File.WriteAllText(Path.Combine(reportDir, "prefab_report.txt"), report.ToString());
        Debug.Log(report.ToString());
    }

    private static Bounds ComputeBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return default;
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static Bounds ComputeMeshBounds(GameObject go)
    {
        bool has = false;
        Bounds bounds = default;
        foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            Mesh mesh = null;
            if (renderer is MeshRenderer)
            {
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter != null) mesh = filter.sharedMesh;
            }
            else if (renderer is SkinnedMeshRenderer skinned)
            {
                mesh = skinned.sharedMesh;
            }
            if (mesh == null) continue;
            Vector3[] vertices = mesh.vertices;
            foreach (Vector3 vertex in vertices)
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
            Mesh mesh = null;
            if (renderer is MeshRenderer)
            {
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter != null) mesh = filter.sharedMesh;
            }
            else if (renderer is SkinnedMeshRenderer skinned)
            {
                mesh = skinned.sharedMesh;
            }
            if (mesh == null) continue;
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




