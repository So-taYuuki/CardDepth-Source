using System.Collections;
using UnityEngine;

/// <summary>
/// ある深度に**初めて**降りたときの演出。DepthEnvironment が1戦に1回だけ呼び、終わるまで待つ。
///
/// <para>
/// 中身(Timeline を流す / コードで組む)は派生クラスが決める。終わった後は DepthEnvironment が
/// 通常の短い補間で「その深度の見た目」へ合流させるので、ここで最終状態まで作り込む必要は無い。
/// </para>
/// <para>
/// 「初めて」は Core の初踏破(`DepthReachState`)と同じ判定になる。着いた深度だけが対象で、
/// 1 → 3 のように飛ばした深度(2)は流さない。初踏破のボーナス(2枚ドロー)と同じ瞬間に重なる。
/// </para>
/// </summary>
public abstract class DepthArrivalEffect : MonoBehaviour
{
    /// <param name="from">降りる前の深度</param>
    /// <param name="to">着いた深度(初めて)</param>
    public abstract IEnumerator Play(int from, int to);
}
