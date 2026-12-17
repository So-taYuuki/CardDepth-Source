using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

namespace CardDepth.TempleSample.Editor
{
    /// <summary>Creates a new versioned scene. Never overwrites the source scene or existing sample.</summary>
    public static class TempleSampleBuilder
    {
        public const string Root = "Assets/TempleSubspaceSample_v001";
        public const string ScenePath = Root + "/Scenes/TempleSubspace_Sample_v001.unity";
        private static readonly Color Tint = new Color(.15f, .09f, .48f, 1);
        private static Material _stone;
        private static readonly List<TempleDepthVisuals.Piece> Pieces = new List<TempleDepthVisuals.Piece>();

        [MenuItem("CardDepth/Temple sample/Create new sample v001")]
        public static void Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before building.");
            if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("The active scene has unsaved changes; preserve them before building.");
            if (File.Exists(ScenePath)) throw new InvalidOperationException("The sample already exists. Open it; this builder will not overwrite it.");
            foreach (string folder in new[] { "Materials", "Profiles", "Prefabs", "Scenes" }) Directory.CreateDirectory(Root + "/" + folder);
            AssetDatabase.Refresh();
            ConfigureImports();
            _stone = CreateStone();
            Material background = new Material(Shader.Find("CardDepth/TempleSample/BoundlessBackground"));
            background.name = "TempleBoundlessBackground";
            background.SetColor("_Tint", Tint);
            AssetDatabase.CreateAsset(background, Root + "/Materials/TempleBoundlessBackground.mat");

            if (!AssetDatabase.CopyAsset("Assets/Scenes/Battle_No8v005.unity", ScenePath)) throw new IOException("Could not copy source scene.");
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Camera camera = Camera.main;
            DepthEnvironment environment = UnityEngine.Object.FindFirstObjectByType<DepthEnvironment>();
            if (camera == null || environment == null) throw new InvalidOperationException("Source scene has no main camera / DepthEnvironment.");
            var environmentProperties = new SerializedObject(environment);
            Renderer shell = environmentProperties.FindProperty("_shell").objectReferenceValue as Renderer;
            if (shell == null) throw new InvalidOperationException("Source environment has no shell renderer.");
            shell.sharedMaterial = background;
            shell.transform.position = camera.transform.position;
            shell.gameObject.layer = 2;
            shell.shadowCastingMode = ShadowCastingMode.Off;
            shell.receiveShadows = false;
            environmentProperties.FindProperty("_shellColorProperty").stringValue = "_Tint";
            environmentProperties.FindProperty("_shellAmountProperty").stringValue = "_Depth";
            environmentProperties.FindProperty("_driveFog").boolValue = false;
            environmentProperties.FindProperty("_light").objectReferenceValue = null;
            environmentProperties.FindProperty("_blendSeconds").floatValue = 1.2f;
            environmentProperties.FindProperty("_dressings").arraySize = 0;
            environmentProperties.FindProperty("_arrivalEffects").arraySize = 0;
            var profiles = environmentProperties.FindProperty("_profiles");
            profiles.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                var profile = ScriptableObject.CreateInstance<DepthEnvironmentProfile>();
                var values = new SerializedObject(profile);
                values.FindProperty("_shellColor").colorValue = Tint;
                values.FindProperty("_shellAmount").floatValue = i / 3f;
                values.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(profile, Root + "/Profiles/TempleDepth_D" + (i + 1) + ".asset");
                profiles.GetArrayElementAtIndex(i).objectReferenceValue = profile;
            }
            environmentProperties.ApplyModifiedPropertiesWithoutUndo();

            var visualRoot = new GameObject("TempleRuins");
            visualRoot.transform.SetParent(environment.transform, false);
            Pieces.Clear();
            BuildColumn(visualRoot.transform, camera, "NearLeft", .045f, .60f, 7.5f, 1f, -1, false);
            BuildColumn(visualRoot.transform, camera, "NearRight", .965f, .63f, 8.3f, 1.05f, 1, false);
            BuildColumn(visualRoot.transform, camera, "FarLeft", .19f, .66f, 17f, 1.1f, -1, true);
            BuildColumn(visualRoot.transform, camera, "FarRight", .82f, .70f, 23f, 1.8f, 1, true);
            MakePiece(visualRoot.transform, "UpperBeam", "Beam", camera.ViewportToWorldPoint(new Vector3(.97f,.98f,8.3f)), 1f, 1, 4, false);
            MakePiece(visualRoot.transform, "FarArch", "Arch", camera.ViewportToWorldPoint(new Vector3(.83f,.86f,16f)), 1.5f, 1, 2, true);
            MakePiece(visualRoot.transform, "FloatingSteps", "Steps", camera.ViewportToWorldPoint(new Vector3(.12f,.51f,11f)), .65f, -1, 1, true);
            for (int i = 0; i < 5; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float x = side < 0 ? .10f + .035f * i : .94f - .024f * i;
                MakePiece(visualRoot.transform, "StoneFragment_" + i, "Fragment", camera.ViewportToWorldPoint(new Vector3(x,.77f+.036f*i,10f+2f*i)), .35f+.04f*i, side, 1+i%3, true);
            }
            var visuals = environment.gameObject.AddComponent<TempleDepthVisuals>();
            visuals.Configure(shell, Tint, Pieces.ToArray());
            environment.Render(1);
            visuals.Refresh();
            PrefabUtility.SaveAsPrefabAssetAndConnect(environment.gameObject, Root + "/Prefabs/TempleSubspaceEnvironment_v001.prefab", InteractionMode.AutomatedAction);

            BattleDriver battle = UnityEngine.Object.FindFirstObjectByType<BattleDriver>();
            battle.enabled = false;
            var controls = new GameObject("TempleSamplePreview").AddComponent<TempleSamplePreview>();
            controls.Configure(environment, battle, UnityEngine.Object.FindFirstObjectByType<UIDocument>());
            Selection.activeGameObject = environment.gameObject;
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("TEMPLE_SAMPLE_CREATED " + ScenePath + " pieces=" + Pieces.Count);
        }

        private static void ConfigureImports()
        {
            foreach (string file in Directory.GetFiles(Root + "/Kit/Models", "*.fbx"))
            {
                var importer = AssetImporter.GetAtPath(file.Replace('\\','/')) as ModelImporter;
                importer.importAnimation = false;
                importer.addCollider = false;
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            foreach (string file in Directory.GetFiles(Root + "/Kit/Textures", "*.png"))
            {
                var importer = AssetImporter.GetAtPath(file.Replace('\\','/')) as TextureImporter;
                bool normal = file.Contains("Normal");
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = file.Contains("BaseColor");
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }

        private static Material CreateStone()
        {
            Material material = new Material(Shader.Find("CardDepth/TempleSample/AtmosphericStone")) { name = "TempleAtmosphericStone" };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Kit/Textures/TempleStone_BaseColor.png"));
            material.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Kit/Textures/TempleStone_Normal.png"));
            material.SetTexture("_RoughnessMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Kit/Textures/TempleStone_Roughness.png"));
            material.SetColor("_Tint", Tint);
            material.SetColor("_StoneTint", new Color(.70f,.67f,.88f,1));
            AssetDatabase.CreateAsset(material, Root + "/Materials/TempleAtmosphericStone.mat");
            return material;
        }

        private static void BuildColumn(Transform parent, Camera camera, string name, float x, float y, float distance, float scale, int side, bool distant)
        {
            Vector3 center = camera.ViewportToWorldPoint(new Vector3(x,y,distance));
            Vector3 foot = center - Vector3.up * 2.9f * scale;
            string[] names = { "Base", "ShaftLower", "ShaftUpper", "Capital" };
            float[] heights = { 0, 1.55f, 3.95f, 5.475f };
            for (int i = 0; i < names.Length; i++) MakePiece(parent, name + "_" + names[i], names[i], foot + Vector3.up * heights[i] * scale, scale, side, i, distant);
        }

        private static void MakePiece(Transform parent, string name, string asset, Vector3 world, float scale, int side, int order, bool distant)
        {
            var wrapper = new GameObject(name);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.position = world;
            wrapper.transform.localScale = Vector3.one * scale;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Kit/Models/" + asset + ".fbx");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.transform.SetParent(wrapper.transform, false);
            instance.transform.localPosition = Vector3.zero;
            // Preserve the imported FBX rotation (270 degrees); it performs the Blender-to-Unity axis conversion.
            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
            wrapper.layer = 2;
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            foreach (Renderer renderer in renderers)
            {
                renderer.sharedMaterial = _stone;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            var piece = new TempleDepthVisuals.Piece { target = wrapper.transform, renderers = renderers, phase = Pieces.Count * 1.31f, drift = distant ? .035f : .05f };
            float[] progress = { 0f,.22f,.62f,1f };
            float[] visibility = distant ? new[]{.62f,.50f,.30f,.10f} : new[]{1f,.98f,.85f,.58f};
            float[] atmosphere = distant ? new[]{.58f,.66f,.76f,.91f} : new[]{.20f,.26f,.40f,.64f};
            Vector3 start = wrapper.transform.localPosition;
            for (int depth = 0; depth < 4; depth++)
            {
                float p = progress[depth];
                piece.poses[depth] = new TempleDepthVisuals.Pose
                {
                    position = start + new Vector3(side * p * (.45f + order * .23f), p * (order * .18f + .05f), p * (distant ? 3.5f : 6.5f)),
                    euler = new Vector3(p * side * (order-1) * 7f, p * side * 16f, p * side * (8f + order * 9f)),
                    visibility = visibility[depth], atmosphere = atmosphere[depth]
                };
            }
            Pieces.Add(piece);
        }
    }
}
