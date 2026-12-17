using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 「この押下は自分のもの」と名乗る受付。カード効果の窓が、名乗りのある押下では閉じないようにするためのもの。
///
/// <para>
/// 右の窓(深度の効果・場の効果)は、カードの窓と並べて見比べられるようにした(2026-10-21・F2・本人の A1 / β)。
/// カードの窓は今まで通り「外を押したら閉じる」が、ファネル・置き場・右の窓の中を押したときまで閉じると並べられない。
/// </para>
/// <para>
/// <b>CardSelection は個別の押せる物を知らない。</b>押せる物の側が自分で名乗りを登録する
/// (09-16 に却下した「CardSelection に押せる物を足していく」案の欠点 = 足すたびに直す場所が増える、を避けるため)。
/// 登録は OnEnable / OnDisable で行い、プレイの間をまたいで古い名乗りが残らないようにする。
/// </para>
/// <para>
/// 名乗りは「今の状態で判定するだけ」の関数。開閉はしないので、同じフレームで Update がどの順に走っても結果は変わらない。
/// </para>
/// </summary>
public static class WindowClickGuard
{
	private static readonly List<Func<Vector3, bool>> _claims = new List<Func<Vector3, bool>>();

	public static void Register(Func<Vector3, bool> claim)
	{
		if (claim != null && !_claims.Contains(claim)) { _claims.Add(claim); }
	}

	public static void Unregister(Func<Vector3, bool> claim) => _claims.Remove(claim);

	/// <summary>どれかが「自分のもの」と名乗る押下か。</summary>
	public static bool IsClaimed(Vector3 screenPosition)
	{
		foreach (var claim in _claims)
		{
			if (claim(screenPosition)) { return true; }
		}
		return false;
	}
}
