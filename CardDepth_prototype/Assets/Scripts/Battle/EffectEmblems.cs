using System;
using UnityEngine;

/// <summary>
/// 継続効果の種類(<c>ActiveEffectStatusView.Key</c>)ごとの印。**Key と絵の対応表を持つだけ。**
///
/// <para>
/// 「カードの色は数字で分け、効果の種類は形で出す」の、形の正本。どの効果にどの印を当てるかは見た目の判断なので、
/// コードではなくこのアセットに持たせる(本人が差し替えられるように)。
/// 2026-11-02 の試し: 本人が選んだ B(3D の台は結晶1つ + 種類ごとの 2D の印)。絵は Kenney Rune Pack(CC0)の字だけを抜いたもの。
/// </para>
/// <para>
/// 表に無い Key をどう見せるかは使う側(<see cref="EffectCrests"/>)が決める。ここは「無い」と返すだけ。
/// </para>
/// </summary>
[CreateAssetMenu(fileName = "EffectEmblems", menuName = "CardDepth/Effect Emblems")]
public sealed class EffectEmblems : ScriptableObject
{
	[Serializable]
	private sealed class Entry
	{
		[Tooltip("ActiveEffectStatusView.Key(= 効果の定義の名前。DotDamage など)")]
		public string Key;
		public Sprite Emblem;
	}

	[SerializeField] private Entry[] _entries = Array.Empty<Entry>();

	public bool TryGet(string key, out Sprite emblem)
	{
		foreach (var entry in _entries)
		{
			if (entry != null && entry.Key == key && entry.Emblem != null)
			{
				emblem = entry.Emblem;
				return true;
			}
		}
		emblem = null;
		return false;
	}
}
