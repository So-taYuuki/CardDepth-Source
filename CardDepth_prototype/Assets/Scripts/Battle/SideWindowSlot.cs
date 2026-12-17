using System;

/// <summary>
/// 右の置き場(<c>.wp-slot-right</c>)に開いている窓を1つだけ覚える。片方が開いたら、もう片方を閉じる。
///
/// <para>
/// 深度の効果・場の効果の窓は「外を押しても閉じない」(2026-10-21・F2)ので、
/// 前のように「外を押したら閉じる」に任せて重ならないようにはできなくなった。ここで入れ替える。
/// </para>
/// <para>
/// 持つのは「今開いている窓の閉じ方」1つだけ。窓の側は開くときに <see cref="Open"/>、閉じるときに <see cref="Release"/> を呼ぶ。
/// </para>
/// </summary>
public static class SideWindowSlot
{
	private static Action _closeCurrent;

	/// <summary>窓を開く。別の窓が開いていれば先に閉じる。</summary>
	public static void Open(Action close)
	{
		var previous = _closeCurrent;
		_closeCurrent = close;
		if (previous != null && previous != close) { previous(); }
	}

	/// <summary>窓が閉じた。開いているのがその窓なら忘れる。</summary>
	public static void Release(Action close)
	{
		if (_closeCurrent == close) { _closeCurrent = null; }
	}
}
