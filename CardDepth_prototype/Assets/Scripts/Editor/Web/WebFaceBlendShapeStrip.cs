using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// **WebGL のときだけ**、相手キャラの顔(<c>Mesh_Head</c>)から使っていないブレンドシェイプを外す(11-04・初回ロードを軽くするため)。
///
/// <para>
/// FBX と読み込み設定は変えない。読み込み直すたびに、ここが外すだけ。
/// <c>context.selectedBuildTarget</c> を読むと読み込みがビルド先に依存するので、ビルド先を切り替えると読み込み直される
/// (Windows に戻せば 39 本のまま)。
/// </para>
/// <para>
/// 外す形は 11-04 に調べたもの: FBX と Animator の全クリップ(54 本)で値が 0 のまま、かつコードが名前で呼んでいない
/// (<see cref="No8FaceExpression"/> が呼ぶのは <c>Blink.L</c> / <c>Blink.R</c> だけ)。
/// ⚠ **表情を足してここの形を使い始めたら、この表から外すこと。**外したままだと WebGL でだけ動かない(エラーは出ない)。
/// </para>
/// </summary>
public sealed class WebFaceBlendShapeStrip : AssetPostprocessor
{
    private const string ModelPath = "Assets/Art/3D/Character/No8_Combat_v005/Model/No8_AdditionalAnimations_v005.fbx";
    private const string MeshName = "Mesh_Head";

    private static readonly HashSet<string> Unused = new HashSet<string>
    {
        "Wink.R", "Teeth", "Face_Extra_10", "Face_Extra_20",
        "Face_Extra_22", "Face_Extra_23", "Face_Extra_24", "Face_Extra_25", "Face_Extra_26", "Face_Extra_27",
        "Face_Extra_29",
    };

    // 表を変えたら上げる(上げると対象の FBX が読み込み直される)
    public override uint GetVersion() => 2;

    private void OnPostprocessModel(GameObject root)
    {
        if (assetPath != ModelPath) { return; }
        if (context.selectedBuildTarget != BuildTarget.WebGL
            && context.selectedBuildTarget != BuildTarget.StandaloneWindows64)
        {
            return;
        }   // ここで読むことがビルド先への依存になる

        foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mesh = skin.sharedMesh;
            if (mesh != null && mesh.name == MeshName) { Strip(mesh, context.selectedBuildTarget); }
        }
    }

    /// <summary>残す形を写し取ってから全部消し、残す形だけ同じ順で入れ直す(Mesh に1本だけ消す口は無い)。</summary>
    private static void Strip(Mesh mesh, BuildTarget target)
    {
        int vertexCount = mesh.vertexCount;
        var kept = new List<(string name, float weight, Vector3[] vertices, Vector3[] normals, Vector3[] tangents)>();
        int removed = 0;

        for (int shape = 0; shape < mesh.blendShapeCount; shape++)
        {
            string name = mesh.GetBlendShapeName(shape);
            if (Unused.Contains(name)) { removed++; continue; }

            for (int frame = 0; frame < mesh.GetBlendShapeFrameCount(shape); frame++)
            {
                var vertices = new Vector3[vertexCount];
                var normals = new Vector3[vertexCount];
                var tangents = new Vector3[vertexCount];
                mesh.GetBlendShapeFrameVertices(shape, frame, vertices, normals, tangents);
                kept.Add((name, mesh.GetBlendShapeFrameWeight(shape, frame), vertices, normals, tangents));
            }
        }

        if (removed == 0) { return; }

        mesh.ClearBlendShapes();
        foreach (var frame in kept)
        {
            mesh.AddBlendShapeFrame(frame.name, frame.weight, frame.vertices, frame.normals, frame.tangents);
        }
        Debug.Log($"[WebFaceBlendShapeStrip] {target}: {mesh.name} のブレンドシェイプを {removed} 本外した(残り {mesh.blendShapeCount} 本)");
    }
}
