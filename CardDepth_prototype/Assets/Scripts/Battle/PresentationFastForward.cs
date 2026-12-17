using UnityEngine;

/// <summary>
/// 演出の最中にクリックしたら、**その演出1つが終わるまで**速める(2026-11-10・本人「アニメーションをクリックなどで飛ばしたい」→ 速める案 →
/// 「倍速がターンの終わりまで続くので、アニメーション単位にしたい」)。
///
/// <para>
/// 演出1つ = <see cref="BattleEventPlayer"/> が流す**一番上のイベント1つ**(カード1枚なら、像が飛ぶ → 計算 → 子のダメージ・深度の変化まで)。
/// 区切りは <see cref="BattleEventPlayer"/> が <see cref="BeginUnit"/> / <see cref="EndUnit"/> で伝える。ここは手番の流れも入力も知らない。
/// 演出の外(プレイヤーが選んでいる間・CPU の計算を待つ間)のクリックは数えない。
/// </para>
/// <para>
/// 速め方は <see cref="Time.timeScale"/> を上げるだけ。DOTween・Animator・<c>WaitForSeconds</c> はこれで一緒に速くなる。
/// **UI Toolkit の transition と <c>schedule</c>(HP の帯・深度の告知の 2.6 秒など)は実時間なので速くならない。**
/// CPU が考えている時間(別スレッドの計算)も速くならない。決着の画面の前には <see cref="Stop"/> で止める。
/// </para>
/// <para>
/// ⚠ <c>Time.timeScale</c> はシーンを跨いで残る。無効になる・壊れるときは必ず 1 に戻す。
/// </para>
/// </summary>
public sealed class PresentationFastForward : MonoBehaviour
{
	[Tooltip("速めたときの倍率")]
	[SerializeField] private float _scale = 4f;

	private bool _inUnit;
	private bool _fast;
	private bool _stopped;

	private void Update()
	{
		if (_stopped || !_inUnit || _fast) { return; }
		if (Input.GetMouseButtonDown(0)) { SetFast(true); }
	}

	/// <summary>演出1つを流し始める。ここから <see cref="EndUnit"/> までのクリックで速める。</summary>
	public void BeginUnit() => _inUnit = true;

	/// <summary>演出1つが終わった。等倍に戻す(次の演出は、またクリックされるまで等倍)。</summary>
	public void EndUnit()
	{
		_inUnit = false;
		SetFast(false);
	}

	/// <summary>等倍に戻し、この後はクリックしても速めない(決着の画面の前)。</summary>
	public void Stop()
	{
		_stopped = true;
		EndUnit();
	}

	private void SetFast(bool fast)
	{
		_fast = fast;
		Time.timeScale = fast ? Mathf.Max(1f, _scale) : 1f;
	}

	private void OnDisable() => SetFast(false);
}
