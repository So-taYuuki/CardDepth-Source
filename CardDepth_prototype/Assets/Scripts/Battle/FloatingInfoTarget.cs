using UnityEngine;

/// <summary>
/// マウスを乗せると文が浮かぶ物(深度の石・継続効果のクレスト)。**出す文と、どこに出すかだけを持つ。**
///
/// <para>
/// 拾うのは <see cref="CardPicker"/>、文を出すのは <see cref="FloatingCaption"/>。
/// この型は自分が乗せられているかを知らされるだけで、拾い方も文の出し方も知らない。
/// 文は Core が解決したものをそのまま持つ(UI で組み立て直さない)。
/// </para>
/// <para>
/// 2026-11-01 の試し(本人「窓を出さずに、乗せたら文が浮かぶ」)。窓の代わりになるかを見るための仮の形。
/// </para>
/// </summary>
public abstract class FloatingInfoTarget : MonoBehaviour
{
	/// <summary>浮かぶ文の見出し(「深度 2」「炎上」など)。</summary>
	public abstract string CaptionTitle { get; }

	/// <summary>浮かぶ文の本文。</summary>
	public abstract string CaptionBody { get; }

	/// <summary>文を寄せる位置(ワールド座標)。文はこの点の左に出る。</summary>
	public virtual Vector3 CaptionAnchor => transform.position;

	/// <summary>マウスが乗った / 離れた。見た目を明るくするかどうかは各自が決める。</summary>
	public virtual void SetHovered(bool hovered) { }
}
