using UnityEngine;

/// <summary>
/// メッシュの大きさを実測する。モデルを差し替えても、別のモデル同士でも大きさを揃えられるように。
/// </summary>
public static class MeshMeasure
{
    /// <summary>
    /// ワールドでの長辺。カードは「厚み &lt; 幅 &lt; 高さ」なので3辺の最大が高さ。
    /// 軸は Blender の書き出し方で変わるので決め打ちしない(HandView.MeasureCardWidth と同じ考え方)。
    /// メッシュが無ければ 0。
    /// </summary>
    public static float LongSide(Transform t)
    {
        var filter = t != null ? t.GetComponentInChildren<MeshFilter>() : null;
        if (filter == null || filter.sharedMesh == null) { return 0f; }

        var size = Vector3.Scale(filter.sharedMesh.bounds.size, filter.transform.lossyScale);
        return Mathf.Max(Mathf.Abs(size.x), Mathf.Max(Mathf.Abs(size.y), Mathf.Abs(size.z)));
    }
}
