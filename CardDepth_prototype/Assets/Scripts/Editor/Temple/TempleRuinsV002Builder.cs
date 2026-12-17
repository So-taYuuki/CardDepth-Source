using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CardDepth.TempleSample.Editor
{
    /// <summary>
    /// 開いているシーンの神殿(旧キットの TempleRuins)を、本人の神殿 TempleSelf_v002 と岩 AdobeRocks_v001 で組み直す(2026-10-31)。
    ///
    /// <para>
    /// **配置は旧の 24 部品の位置をそのまま引き継ぐ**(本人「ばらして散らす」)。柱は v002 の Piller(1 メッシュに柱 2・台座 2・柱頭 2)を
    /// 塊ごとに切り出して使う。アーチは v002 に無いので、その位置には岩のセットを置く。かけら 5 つは小さな岩に。
    /// さらに**深さで増える瓦礫**の岩を足す(深度1では見えない)。
    /// </para>
    /// <para>
    /// **姿勢は深度の数だけ**作る(DepthEnvironment のプロファイルの数 = 最大深度)。値は 4 段の山(深度 1 / 2 / 3 / 4 = 無傷 / ずれる /
    /// 折れて浮く / 崩れて漂う)を、深度の数に合わせて間を補って置く。だから深度6版でもこのまま 6 段で作れる。
    /// </para>
    /// <para>
    /// 旧の TempleRuins と旧の TempleDepthVisuals は**消さずに無効にする**。新しい神殿は TempleRuins_v002 として並べ、
    /// 自分用の TempleDepthVisuals を持つ(同じ殻の _Depth を読む)。元に戻すときは新しい方を無効にし、旧の方を有効にする。
    /// 材質は旧と同じ AtmosphericStone(薄れと虚空への溶け込みのため)。何度実行しても同じ結果になる。
    /// </para>
    /// </summary>
    public static class TempleRuinsV002Builder
    {
        private const string Root = "Assets/Art/3D/TempleRuins_v002";
        private const string TemplePrefab = "Assets/Art/3D/TempleSelf_v002/Prefabs/Temple_self_Stone_v002.prefab";
        private const string TempleTex = "Assets/Art/3D/TempleSelf_v002/Textures/TempleSelf_";
        private const string RockPrefabs = "Assets/Art/3D/AdobeRocks_v001/Prefabs/";
        private const string RockTex = "Assets/Art/3D/AdobeRocks_v001/Textures/Rock_WhiteLimestone_";
        private const string NewRootName = "TempleRuins_v002";
        private const string OldRootName = "TempleRuins";
        private static readonly Color StoneTint = new Color(.70f, .67f, .88f, 1f);   // 旧の TempleAtmosphericStone と同じ
        private const int IgnoreRaycast = 2;

        private enum Role { Base, Shaft, Capital, Beam, Stairs, ArchRocks, Fragment, Debris, RestingRock }

        // ── 役割ごとの動き。4 つの山(深度 1 / 2 / 3 / 4 の割合 0 / ⅓ / ⅔ / 1)。深度の数に合わせて間を補う ──
        // 位置: 横(side を掛ける)/ 上 / 奥(カメラから遠ざかる)。回転: 前後の傾き / 横の傾き(side を掛ける)
        // 深度4(最後の山)の奥への移動は最初の値の約6割に抑えた(遠ざかりすぎて画面が空になったため。本人 10-31)
        private sealed class Motion
        {
            public float[] dx, dy, dz, rx, rz;
            public Motion(float[] dx, float[] dy, float[] dz, float[] rx, float[] rz) { this.dx = dx; this.dy = dy; this.dz = dz; this.rx = rx; this.rz = rz; }
        }

        private static readonly Dictionary<Role, Motion> Motions = new Dictionary<Role, Motion>
        {
            // 台座: ほとんど動かない(崩れても足元は残る)
            { Role.Base,      new Motion(new[]{0f,.05f,.15f,.35f}, new[]{0f,0f,-.10f,-.30f}, new[]{0f,.10f,.60f,1.2f}, new[]{0f,0f,4f,10f},   new[]{0f,2f,6f,14f}) },
            // 柱: 深度2でわずかに傾き、3で大きく倒れ、4で漂う
            { Role.Shaft,     new Motion(new[]{0f,.12f,.45f,1.1f}, new[]{0f,0f,-.20f,.30f}, new[]{0f,.20f,1.2f,2.4f}, new[]{0f,2f,6f,12f},    new[]{0f,4f,18f,38f}) },
            // 柱頭: 深度3で柱から外れて浮き上がる(「折れる」)
            { Role.Capital,   new Motion(new[]{0f,.15f,.70f,1.6f}, new[]{0f,.05f,.70f,1.8f}, new[]{0f,.25f,1.6f,2.8f}, new[]{0f,3f,15f,30f},  new[]{0f,6f,40f,85f}) },
            { Role.Beam,      new Motion(new[]{0f,.10f,.50f,1.2f}, new[]{0f,.10f,.80f,2.2f}, new[]{0f,.20f,1.0f,2.2f}, new[]{0f,1f,5f,12f},    new[]{0f,3f,14f,30f}) },
            { Role.Stairs,    new Motion(new[]{0f,.05f,.30f,.80f}, new[]{0f,.20f,.80f,1.8f}, new[]{0f,.20f,1.0f,2.0f}, new[]{0f,4f,12f,20f},   new[]{0f,2f,10f,22f}) },
            { Role.ArchRocks, new Motion(new[]{0f,.05f,.30f,.70f}, new[]{0f,.20f,.90f,2.0f}, new[]{0f,.30f,1.5f,2.2f}, new[]{0f,3f,12f,25f},   new[]{0f,5f,20f,45f}) },
            { Role.Fragment,  new Motion(new[]{0f,.20f,.60f,1.2f}, new[]{0f,.30f,.90f,1.8f}, new[]{0f,.50f,1.8f,2.2f}, new[]{0f,15f,45f,90f},  new[]{0f,20f,60f,120f}) },
            // 瓦礫: 深度1では地面の下(見えない)。2で顔を出し、3で浮き上がり、4で散る
            { Role.Debris,    new Motion(new[]{0f,.10f,.40f,.90f}, new[]{-1.0f,-.20f,.70f,1.8f}, new[]{0f,.30f,1.2f,1.8f}, new[]{0f,10f,35f,70f}, new[]{0f,15f,45f,90f}) },
            // 置かれた岩: 深度1から地面に見えている(本人「通常時が柱しかないから岩も映るように」10-31)。深くなると浮き上がって散る
            { Role.RestingRock, new Motion(new[]{0f,.05f,.30f,.80f}, new[]{0f,.15f,.80f,1.9f}, new[]{0f,.20f,1.0f,1.6f}, new[]{0f,4f,25f,60f}, new[]{0f,6f,35f,80f}) },
        };

        // 見え方 / 溶け込み。瓦礫だけ深度1で 0。
        // 深度1〜3は旧と同じ値。**深度4は旧より残す**(旧は .58 / .10 まで薄れ、溶け込み .64 / .91 で、最大深度が吸い込まれすぎて寂しい — 本人 10-31)
        private static readonly float[] NearVisibility = { 1f, .98f, .88f, .82f };
        private static readonly float[] NearAtmosphere = { .20f, .26f, .36f, .46f };
        private static readonly float[] FarVisibility = { .62f, .52f, .42f, .38f };
        private static readonly float[] FarAtmosphere = { .58f, .64f, .70f, .76f };
        private static readonly float[] DebrisVisibility = { 0f, .60f, .90f, .95f };
        // 画面の端の岩は深くなっても薄れさせない(深度4で端が空かないように。本人 10-31)
        private static readonly float[] EdgeVisibility = { .66f, .66f, .68f, .70f };
        private static readonly float[] EdgeAtmosphere = { .50f, .50f, .52f, .54f };

        [MenuItem("CardDepth/Temple/Build TempleRuins v002 in open scene")]
        public static string Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before building.");
            var environment = UnityEngine.Object.FindFirstObjectByType<DepthEnvironment>();
            if (environment == null) throw new InvalidOperationException("No DepthEnvironment in the open scene.");
            var oldVisuals = environment.GetComponent<TempleDepthVisuals>();
            var oldRoot = environment.transform.Find(OldRootName);
            if (oldVisuals == null || oldRoot == null) throw new InvalidOperationException("The old TempleRuins / TempleDepthVisuals were not found.");

            int depths = CountDepths(environment);
            var shell = new SerializedObject(oldVisuals).FindProperty("_shell").objectReferenceValue as Renderer;
            var tint = new SerializedObject(oldVisuals).FindProperty("_tint").colorValue;

            // 旧の部品を深度1の姿勢に揃えてから測る(位置と大きさを引き継ぐ)
            oldRoot.gameObject.SetActive(true);
            environment.Render(1);
            oldVisuals.enabled = true;
            oldVisuals.Refresh();
            var old = new Dictionary<string, (Vector3 center, Vector3 size, int side, bool far)>();
            foreach (var piece in oldVisuals.Pieces)
            {
                if (piece?.target == null || piece.renderers == null || piece.renderers.Length == 0) continue;
                Bounds b = piece.renderers[0].bounds;
                foreach (var r in piece.renderers) if (r != null) b.Encapsulate(r.bounds);
                bool far = piece.poses[0].visibility < .9f;
                int side = piece.poses[piece.poses.Length - 1].position.x >= piece.poses[0].position.x ? 1 : -1;
                old[piece.target.name] = (b.center, b.size, side, far);
            }

            Directory.CreateDirectory(Root + "/Meshes");
            Directory.CreateDirectory(Root + "/Materials");
            Directory.CreateDirectory(Root + "/Textures");
            AssetDatabase.Refresh();
            var templeMat = MakeMaterial("TempleSelf_AtmosphericStone_v002", TempleTex + "BaseColor.png", TempleTex + "NormalGL.png",
                RoughnessFromSmoothness(TempleTex + "MetallicSmoothness.png", Root + "/Textures/TempleSelf_Roughness_v002.png"));
            var rockMat = MakeMaterial("Rock_AtmosphericStone_v002", RockTex + "BaseColor.png", RockTex + "NormalGL.png",
                RoughnessFromSmoothness(RockTex + "MetallicSmoothness.png", Root + "/Textures/Rock_WhiteLimestone_Roughness_v002.png"));
            var meshes = CutTempleMeshes();

            // 新しい根(旧と同じ親・同じ変換)。作り直すときは中身を消して作る
            var existing = environment.transform.Find(NewRootName);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            var root = new GameObject(NewRootName);
            root.transform.SetParent(environment.transform, false);
            root.transform.localPosition = oldRoot.localPosition;
            root.transform.localRotation = oldRoot.localRotation;
            root.transform.localScale = oldRoot.localScale;
            root.layer = IgnoreRaycast;

            var pieces = new List<TempleDepthVisuals.Piece>();
            // 柱 4 本: 旧の Base / ShaftLower+ShaftUpper / Capital の位置へ
            int column = 0;
            foreach (var name in new[] { "NearLeft", "NearRight", "FarLeft", "FarRight" })
            {
                if (!old.ContainsKey(name + "_Base")) continue;
                var shaftLow = old[name + "_ShaftLower"]; var shaftUp = old[name + "_ShaftUpper"];
                Vector3 shaftCenter = (shaftLow.center + shaftUp.center) * .5f;
                float shaftHeight = (shaftUp.center.y + shaftUp.size.y * .5f) - (shaftLow.center.y - shaftLow.size.y * .5f);
                int pillar = column % 2;   // v002 の柱 2 本を交互に使う
                pieces.Add(Place(root, name + "_Base", meshes["Base" + pillar], templeMat, old[name + "_Base"].center, FitWidth(meshes["Base" + pillar], old[name + "_Base"].size), Role.Base, old[name + "_Base"].side, old[name + "_Base"].far, pieces.Count, depths));
                pieces.Add(Place(root, name + "_Shaft", meshes["Shaft" + pillar], templeMat, shaftCenter, shaftHeight / meshes["Shaft" + pillar].bounds.size.y, Role.Shaft, shaftLow.side, shaftLow.far, pieces.Count, depths));
                pieces.Add(Place(root, name + "_Capital", meshes["Capital" + pillar], templeMat, old[name + "_Capital"].center, FitWidth(meshes["Capital" + pillar], old[name + "_Capital"].size), Role.Capital, old[name + "_Capital"].side, old[name + "_Capital"].far, pieces.Count, depths));
                column++;
            }
            if (old.ContainsKey("UpperBeam"))
            {
                var o = old["UpperBeam"];
                pieces.Add(Place(root, "UpperBeam", meshes["Beam"], templeMat, o.center, o.size.x / meshes["Beam"].bounds.size.x, Role.Beam, o.side, o.far, pieces.Count, depths));
            }
            if (old.ContainsKey("FloatingSteps"))
            {
                var o = old["FloatingSteps"];
                pieces.Add(Place(root, "FloatingSteps", meshes["Stairs"], templeMat, o.center, o.size.x / meshes["Stairs"].bounds.size.x, Role.Stairs, o.side, o.far, pieces.Count, depths));
            }
            // アーチの位置: 岩のセット(v002 にアーチは無い)
            if (old.ContainsKey("FarArch"))
            {
                var o = old["FarArch"];
                pieces.Add(PlaceRock(root, "FarArch_Rocks", "stylized_rock_10_WhiteStone_v001", rockMat, o.center, o.size.y / 2.2f, Role.ArchRocks, o.side, true, pieces.Count, depths, FarVisibility));
            }
            // かけら 5 つ: 小さな岩
            string[] small = { "stylized_rock_11_WhiteStone_v001", "stylized_rock_09_WhiteStone_v001", "stylized_rock_17_large_WhiteStone_v001" };
            for (int i = 0; i < 5; i++)
            {
                if (!old.TryGetValue("StoneFragment_" + i, out var o)) continue;
                pieces.Add(PlaceRock(root, "Fragment_" + i, small[i % small.Length], rockMat, o.center, Mathf.Max(o.size.x, o.size.y) / 1.8f, Role.Fragment, o.side, true, pieces.Count, depths, FarVisibility));
            }
            // 岩: 柱の外側の足元(深度1から置かれている)と、柱頭の外側の上(深さで増える瓦礫・深度1では見えない)。
            // キャラクターの後ろ(画面の中央)には置かない。顔と手札の読みを邪魔しないため(2026-10-31 に撮って確かめた)
            string[] debris = { "stylized_rock_06_large_WhiteStone_v001", "stylized_rock_17_large_WhiteStone_v001", "stylized_rock_09_WhiteStone_v001", "stylized_rock_10_WhiteStone_v001", "stylized_rock_11_WhiteStone_v001" };
            int d = 0;
            Vector3 right = root.transform.TransformDirection(Vector3.right);
            foreach (var name in new[] { "NearLeft", "NearRight", "FarLeft", "FarRight" })
            {
                if (!old.TryGetValue(name + "_Base", out var foot) || !old.TryGetValue(name + "_Capital", out var head)) continue;
                float scale = foot.far ? .80f : .55f;
                Vector3 outside = right * foot.side * (foot.far ? 3.2f : 1.9f);
                pieces.Add(PlaceRock(root, "Debris_" + name + "_High", debris[d++ % debris.Length], rockMat, head.center + outside * .6f + Vector3.up * (foot.far ? 1.6f : 1.0f), scale * .75f, Role.Debris, foot.side, foot.far, pieces.Count, depths, DebrisVisibility));

                // 地面に置いた岩は、足元が卓より上に見えている遠い柱の周りだけ(近い柱の足元は卓の陰で映らない。10-31 に撮って確かめた)。
                // 外側と内側に1つずつ。見え方は遠い柱と同じ
                if (!foot.far) continue;
                pieces.Add(PlaceRock(root, "Rock_" + name + "_GroundOut", debris[d++ % debris.Length], rockMat, foot.center + outside + Vector3.up * .5f, 1.0f, Role.RestingRock, foot.side, true, pieces.Count, depths, FarVisibility));
                pieces.Add(PlaceRock(root, "Rock_" + name + "_GroundIn", debris[d++ % debris.Length], rockMat, foot.center - outside * .55f + Vector3.up * .4f + root.transform.TransformDirection(Vector3.forward) * 1.5f, .85f, Role.RestingRock, -foot.side, true, pieces.Count, depths, FarVisibility));
            }

            // 画面の左右の端の岩(本人「画面の端が寂しい」10-31)。本番の画角(16:9)で端に映る位置をカメラから割り出す。
            // 遠くの地面に置いた大きな岩(足元が卓より上に見える距離)と、高いところに浮いた岩。どちらも深度1から見える
            var camera = Camera.main;
            if (camera != null && old.TryGetValue("FarLeft_Base", out var farFoot))
            {
                float floor = farFoot.center.y;
                camera.aspect = 16f / 9f;
                try
                {
                    var edges = new (float x, float y, float dist, string rock, float scale, bool ground)[]
                    {
                        (.04f, .00f, 19f, "stylized_rock_17_large_WhiteStone_v001", 1.5f, true),
                        (.96f, .00f, 21f, "stylized_rock_06_large_WhiteStone_v001", 1.6f, true),
                        (.10f, .00f, 15f, "stylized_rock_10_WhiteStone_v001", 1.1f, true),
                        (.90f, .00f, 16f, "stylized_rock_09_WhiteStone_v001", 1.1f, true),
                        (.03f, .74f, 12f, "stylized_rock_11_WhiteStone_v001", .9f, false),
                        (.97f, .80f, 13f, "stylized_rock_09_WhiteStone_v001", .8f, false),
                    };
                    for (int i = 0; i < edges.Length; i++)
                    {
                        var e = edges[i];
                        int side = e.x < .5f ? -1 : 1;
                        Vector3 point = camera.ViewportToWorldPoint(new Vector3(e.x, e.ground ? .5f : e.y, e.dist));
                        if (e.ground) point.y = floor + .4f * e.scale;   // 地面に置く(画面の高さは距離で決まる)
                        pieces.Add(PlaceRock(root, "EdgeRock_" + i, e.rock, rockMat, point, e.scale,
                            e.ground ? Role.RestingRock : Role.Fragment, side, true, pieces.Count, depths, EdgeVisibility, EdgeAtmosphere));
                    }
                }
                finally { camera.ResetAspect(); }
            }

            // 新しい表示役。旧は無効に(消さない)
            var visuals = root.AddComponent<TempleDepthVisuals>();
            visuals.Configure(shell, tint, pieces.ToArray());
            oldVisuals.enabled = false;
            oldRoot.gameObject.SetActive(false);
            visuals.Refresh();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            return "built " + NewRootName + " pieces=" + pieces.Count + " depths=" + depths + " in " + SceneManager.GetActiveScene().path;
        }

        /// <summary>深度の数 = DepthEnvironment のプロファイルの数(設定済みのもの)。最低 2</summary>
        private static int CountDepths(DepthEnvironment environment)
        {
            var profiles = new SerializedObject(environment).FindProperty("_profiles");
            int count = 0;
            for (int i = 0; i < profiles.arraySize; i++) if (profiles.GetArrayElementAtIndex(i).objectReferenceValue != null) count = i + 1;
            return Mathf.Max(2, count);
        }

        private static float FitWidth(Mesh mesh, Vector3 oldSize) => Mathf.Max(oldSize.x, oldSize.z) / Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.z);

        private static TempleDepthVisuals.Piece Place(GameObject root, string name, Mesh mesh, Material material, Vector3 worldCenter, float scale,
            Role role, int side, bool far, int index, int depths)
        {
            var wrapper = Wrapper(root, name, worldCenter, scale);
            var model = new GameObject(name + "_Mesh");
            model.transform.SetParent(wrapper.transform, false);
            model.layer = IgnoreRaycast;
            model.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = model.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            Quiet(renderer);
            return MakePiece(wrapper.transform, new Renderer[] { renderer }, role, side, far, index, depths, far ? FarVisibility : NearVisibility);
        }

        private static TempleDepthVisuals.Piece PlaceRock(GameObject root, string name, string prefabName, Material material, Vector3 worldCenter, float scale,
            Role role, int side, bool far, int index, int depths, float[] visibility, float[] atmosphere = null)
        {
            var wrapper = Wrapper(root, name, worldCenter, scale);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RockPrefabs + prefabName + ".prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(wrapper.transform, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(0, index * 47f, 0);   // 同じ岩が並んでも向きを変える
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            foreach (var t in instance.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = IgnoreRaycast;
            foreach (var r in renderers) { r.sharedMaterial = material; Quiet(r); }
            return MakePiece(wrapper.transform, renderers, role, side, far, index, depths, visibility, atmosphere);
        }

        private static GameObject Wrapper(GameObject root, string name, Vector3 worldCenter, float scale)
        {
            var wrapper = new GameObject(name);
            wrapper.transform.SetParent(root.transform, false);
            wrapper.transform.position = worldCenter;
            wrapper.transform.localScale = Vector3.one * scale;
            wrapper.layer = IgnoreRaycast;
            return wrapper;
        }

        private static void Quiet(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static TempleDepthVisuals.Piece MakePiece(Transform target, Renderer[] renderers, Role role, int side, bool far, int index, int depths, float[] visibility, float[] atmosphere = null)
        {
            var motion = Motions[role];
            atmosphere ??= far || role == Role.Debris || role == Role.Fragment || role == Role.ArchRocks ? FarAtmosphere : NearAtmosphere;
            float reach = far ? 1.6f : 1f;   // 遠い物は大きく動かして同じくらいに見せる(旧の作りと同じ考え)
            var piece = new TempleDepthVisuals.Piece
            {
                target = target, renderers = renderers, phase = index * 1.31f, drift = far ? .035f : .05f,
                poses = new TempleDepthVisuals.Pose[depths],
            };
            Vector3 start = target.localPosition;
            for (int k = 0; k < depths; k++)
            {
                float p = depths == 1 ? 0f : (float)k / (depths - 1);
                piece.poses[k] = new TempleDepthVisuals.Pose
                {
                    position = start + new Vector3(side * Sample(motion.dx, p) * reach, Sample(motion.dy, p) * reach, Sample(motion.dz, p) * reach),
                    euler = new Vector3(Sample(motion.rx, p), side * Sample(motion.rz, p) * .45f, side * Sample(motion.rz, p)),
                    visibility = Sample(visibility, p),
                    atmosphere = Sample(atmosphere, p),
                };
            }
            return piece;
        }

        /// <summary>4 つの山(割合 0 / ⅓ / ⅔ / 1)の間を直線で補う。深度の数が 4 でなくても同じ山をなぞる</summary>
        private static float Sample(float[] keys, float p)
        {
            float x = Mathf.Clamp01(p) * (keys.Length - 1);
            int i = Mathf.Min(keys.Length - 2, Mathf.FloorToInt(x));
            return Mathf.Lerp(keys[i], keys[i + 1], x - i);
        }

        // ───── 資産 ─────

        /// <summary>
        /// v002 の Piller(柱 2・台座 2・柱頭 2)と Beam(梁・板)を塊ごとに切り出す。FBX の向きと縮尺(×100)は頂点に焼き込み、
        /// 中心を原点にする。名前: Shaft0/1・Base0/1・Capital0/1・Beam・BeamPlate・Stairs
        /// </summary>
        private static Dictionary<string, Mesh> CutTempleMeshes()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TemplePrefab);
            var result = new Dictionary<string, Mesh>();
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                // プレハブを置いたときの見た目どおりの向き(FBX の軸の変換を含む)と縮尺を焼き込む。位置は焼き込まない
                var bake = Matrix4x4.TRS(Vector3.zero, filter.transform.rotation, filter.transform.lossyScale);
                var islands = Islands(filter.sharedMesh, bake);
                if (filter.name == "Piller")
                {
                    islands.Sort((a, b) => a.center.x.CompareTo(b.center.x));
                    var shafts = islands.FindAll(i => i.size.y > 5f);
                    var slabs = islands.FindAll(i => i.size.y <= 5f);
                    for (int s = 0; s < shafts.Count && s < 2; s++)
                    {
                        result["Shaft" + s] = Save("Shaft" + s, shafts[s]);
                        var mine = slabs.FindAll(i => Mathf.Abs(i.center.x - shafts[s].center.x) < 1.5f);
                        mine.Sort((a, b) => a.center.y.CompareTo(b.center.y));
                        result["Base" + s] = Save("Base" + s, mine[0]);
                        result["Capital" + s] = Save("Capital" + s, mine[mine.Count - 1]);
                    }
                }
                else if (filter.name == "Beam")
                {
                    islands.Sort((a, b) => b.size.y.CompareTo(a.size.y));
                    result["Beam"] = Save("Beam", islands[0]);
                    if (islands.Count > 1) result["BeamPlate"] = Save("BeamPlate", islands[1]);
                }
                else if (filter.name == "Stairs") result["Stairs"] = Save("Stairs", islands[0]);
            }
            foreach (var need in new[] { "Shaft0", "Shaft1", "Base0", "Base1", "Capital0", "Capital1", "Beam", "Stairs" })
                if (!result.ContainsKey(need)) throw new InvalidOperationException("Could not cut " + need + " from " + TemplePrefab);
            return result;
        }

        private sealed class Island { public Mesh mesh; public Vector3 center, size; }

        private static List<Island> Islands(Mesh source, Matrix4x4 bake)
        {
            var v = source.vertices; var n = source.normals; var tan = source.tangents; var uv = source.uv; var tris = source.triangles;
            // UV の継ぎ目で割れた頂点も同じ点として数える
            var key = new Dictionary<Vector3Int, int>(); var id = new int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var k = Vector3Int.RoundToInt(v[i] * 100000f);
                if (!key.TryGetValue(k, out int j)) { j = key.Count; key[k] = j; }
                id[i] = j;
            }
            var parent = new int[key.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            for (int i = 0; i < tris.Length; i += 3)
            {
                int a = Find(id[tris[i]]);
                parent[Find(id[tris[i + 1]])] = a;
                parent[Find(id[tris[i + 2]])] = a;
            }
            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < tris.Length; i += 3)
            {
                int g = Find(id[tris[i]]);
                if (!groups.TryGetValue(g, out var list)) groups[g] = list = new List<int>();
                list.Add(tris[i]); list.Add(tris[i + 1]); list.Add(tris[i + 2]);
            }
            var islands = new List<Island>();
            foreach (var group in groups.Values)
            {
                var remap = new Dictionary<int, int>();
                var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>(); var nu = new List<Vector2>(); var ni = new List<int>();
                foreach (int old in group)
                {
                    if (!remap.TryGetValue(old, out int idx))
                    {
                        idx = nv.Count; remap[old] = idx;
                        nv.Add(bake.MultiplyPoint3x4(v[old]));
                        if (n.Length > 0) nn.Add(bake.MultiplyVector(n[old]).normalized);
                        if (tan.Length > 0) { var t = bake.MultiplyVector(tan[old]).normalized; nt.Add(new Vector4(t.x, t.y, t.z, tan[old].w)); }
                        if (uv.Length > 0) nu.Add(uv[old]);
                    }
                    ni.Add(idx);
                }
                var bounds = new Bounds(nv[0], Vector3.zero);
                foreach (var p in nv) bounds.Encapsulate(p);
                for (int i = 0; i < nv.Count; i++) nv[i] -= bounds.center;
                var mesh = new Mesh { indexFormat = nv.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(nv);
                if (nn.Count == nv.Count) mesh.SetNormals(nn); else mesh.RecalculateNormals();
                if (nt.Count == nv.Count) mesh.SetTangents(nt); else mesh.RecalculateTangents();
                if (nu.Count == nv.Count) mesh.SetUVs(0, nu);
                mesh.SetTriangles(ni, 0);
                mesh.RecalculateBounds();
                islands.Add(new Island { mesh = mesh, center = bounds.center, size = bounds.size });
            }
            return islands;
        }

        private static Mesh Save(string name, Island island)
        {
            string path = Root + "/Meshes/TempleSelf_v002_" + name + ".asset";
            island.mesh.name = "TempleSelf_v002_" + name;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(island.mesh, path); return island.mesh; }
            EditorUtility.CopySerialized(island.mesh, existing);
            return existing;
        }

        /// <summary>AtmosphericStone は粗さの画像(R)を読むので、なめらかさ(A)を反転して作る。半分の大きさで足りる</summary>
        private static Texture2D RoughnessFromSmoothness(string metallicSmoothnessPath, string outPath)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            source.LoadImage(File.ReadAllBytes(metallicSmoothnessPath));
            int w = Mathf.Max(1, source.width / 2), h = Mathf.Max(1, source.height / 2);
            var output = new Texture2D(w, h, TextureFormat.RGB24, false, true);
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float r = 1f - source.GetPixelBilinear((x + .5f) / w, (y + .5f) / h).a;
                    pixels[y * w + x] = new Color(r, r, r, 1f);
                }
            output.SetPixels(pixels);
            File.WriteAllBytes(outPath, output.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(source);
            UnityEngine.Object.DestroyImmediate(output);
            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(outPath);
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        private static Material MakeMaterial(string name, string baseColor, string normal, Texture2D roughness)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("CardDepth/TempleSample/AtmosphericStone")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(baseColor));
            material.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            material.SetTexture("_RoughnessMap", roughness);
            material.SetFloat("_NormalStrength", .6f);
            material.SetColor("_StoneTint", StoneTint);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
