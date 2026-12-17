using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CardDepth.TempleSample.Editor
{
    public static class TempleSampleValidation
    {
        [Serializable] private sealed class Report
        {
            public string scene;
            public bool passed;
            public int importedModels, uniqueTriangles, pieces, renderers;
            public List<string> checks = new List<string>();
            public List<string> failures = new List<string>();
        }

        public static string Validate()
        {
            var report = new Report { scene = SceneManager.GetActiveScene().path };
            Require(report, report.scene == TempleSampleBuilder.ScenePath, "New sample scene is active");
            string[] names = { "Base", "ShaftLower", "ShaftUpper", "Capital", "Beam", "Arch", "Steps", "Fragment" };
            Vector3[] sizes = { new Vector3(1.2f,.35f,1.2f), new Vector3(.8f,2.4f,.8f), new Vector3(.8f,2.4f,.8f), new Vector3(1.25f,.65f,1.25f), new Vector3(3.6f,.65f,.65f), new Vector3(3.2f,2.2f,.55f), new Vector3(2f,.75f,1.4f), new Vector3(1f,.6f,.7f) };
            for (int index = 0; index < names.Length; index++)
            {
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(TempleSampleBuilder.Root + "/Kit/Models/" + names[index] + ".fbx");
                Require(report, model != null, names[index] + " is imported");
                if (model == null) continue;
                report.importedModels++;
                var instance = UnityEngine.Object.Instantiate(model);
                try
                {
                    Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                    Bounds bounds = renderers[0].bounds;
                    foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    Require(report, Vector3.Distance(bounds.size, sizes[index]) < .01f, names[index] + " meter scale and Y-up");
                    MeshFilter[] filters = instance.GetComponentsInChildren<MeshFilter>();
                    Require(report, filters.Length == (names[index] == "Arch" ? 3 : 1), names[index] + " independent mesh count");
                    foreach (MeshFilter filter in filters)
                    {
                        Mesh mesh = filter.sharedMesh;
                        Require(report, mesh.uv.Length == mesh.vertexCount && mesh.vertexCount > 0, names[index] + " UVs");
                        for (int sub = 0; sub < mesh.subMeshCount; sub++) report.uniqueTriangles += (int)mesh.GetIndexCount(sub) / 3;
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(instance); }
            }
            foreach (string shaderName in new[] { "CardDepth/TempleSample/BoundlessBackground", "CardDepth/TempleSample/AtmosphericStone" })
            {
                Shader shader = Shader.Find(shaderName);
                Require(report, shader != null && shader.isSupported && !ShaderUtil.ShaderHasError(shader), shaderName + " compiles");
            }
            TempleDepthVisuals visuals = UnityEngine.Object.FindFirstObjectByType<TempleDepthVisuals>();
            Require(report, visuals != null, "Visual depth follower exists");
            if (visuals != null)
            {
                report.pieces = visuals.Pieces.Length;
                foreach (var piece in visuals.Pieces)
                {
                    Require(report, piece.target != null && piece.poses.Length == 4, "Piece has 4 poses");
                    Require(report, Vector3.Distance(piece.poses[0].position, piece.poses[3].position) > .1f, "Piece changes with depth");
                    foreach (Renderer renderer in piece.renderers)
                    {
                        report.renderers++;
                        Require(report, renderer != null && renderer.sharedMaterial != null && renderer.gameObject.layer == 2, "Stone material / Ignore Raycast");
                        if (renderer == null || renderer.sharedMaterial == null) continue;
                        Require(report, renderer.sharedMaterial.GetTexture("_BaseMap") != null && renderer.sharedMaterial.GetTexture("_NormalMap") != null && renderer.sharedMaterial.GetTexture("_RoughnessMap") != null, "Supplied 3 stone maps assigned");
                    }
                    Require(report, piece.target.GetComponentsInChildren<Collider>(true).Length == 0, "No ruin Collider");
                }
            }
            Color? tint = null;
            for (int depth = 1; depth <= 4; depth++)
            {
                var profile = AssetDatabase.LoadAssetAtPath<DepthEnvironmentProfile>(TempleSampleBuilder.Root + "/Profiles/TempleDepth_D" + depth + ".asset");
                Require(report, profile != null, "Depth profile " + depth);
                if (profile == null) continue;
                if (tint.HasValue) Require(report, profile.ShellColor == tint.Value, "Blue violet hue is constant");
                tint = profile.ShellColor;
                Require(report, Mathf.Abs(profile.ShellAmount - (depth - 1) / 3f) < .001f, "Depth profile progression");
            }
            Require(report, report.uniqueTriangles == 22068, "Supplied triangle count preserved");
            Require(report, UnityEngine.Object.FindFirstObjectByType<TempleSamplePreview>() != null, "Sample preview controls exist");
            report.passed = report.failures.Count == 0;
            string json = JsonUtility.ToJson(report, true);
            string output = Path.Combine(Application.dataPath, "../Captures/TempleSubspace_v001/scene-validation.json");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output, json);
            return json;
        }

        private static void Require(Report report, bool condition, string message)
        {
            if (condition) report.checks.Add(message);
            else report.failures.Add(message);
        }
    }
}
