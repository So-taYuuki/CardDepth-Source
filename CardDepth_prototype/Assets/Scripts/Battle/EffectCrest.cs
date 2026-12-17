using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using TMPro;
using UnityEngine;

/// <summary>
/// 継続効果1件のクレスト。**いま見せている効果1件と、残りの数字を持つだけ。**作って並べるのは <see cref="EffectCrests"/>。
///
/// <para>
/// 浮かぶ文は <c>DisplayName</c> / <c>DetailText</c> / <c>RemainingText</c>(どれも Core が解決済み)をそのまま出す。
/// 石の数字は <c>RemainingLifetime</c>。ターンか回数かの単位は View に無いので、単位は浮かぶ文(RemainingText)の側で出す。
/// </para>
/// <para>
/// 見た目は2通り(11-02): **結晶 + 印**(印の表に Key がある効果)は、無彩色の結晶に持ち主の色を掛け、印を光る色で塗る。
/// **仮の形**(表に無い効果)は今まで通り <see cref="BlockoutMaterial"/> で塗る。
/// </para>
/// </summary>
public sealed class EffectCrest : FloatingInfoTarget
{
	private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
	private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

	/// <summary>印の色を光る色から白へ寄せる割合(細い線の字が背景に沈まないように)。</summary>
	private const float EmblemWhiteness = 0.45f;
	/// <summary>結晶そのものの光の強さ(光る色に対する割合)。</summary>
	private const float CrystalGlow = 0.25f;

	private ActiveEffectStatusView _effect;
	private Renderer _renderer;
	private TextMeshPro _number;
	private SpriteRenderer _emblem;
	private Color _base, _emission;
	private bool _hovered;

	public override string CaptionTitle =>
		_effect == null ? "" : $"{_effect.DisplayName}({(_effect.Owner == BattleActor.Player ? "自分" : "相手")})";

	public override string CaptionBody
	{
		get
		{
			if (_effect == null) { return ""; }
			return string.IsNullOrEmpty(_effect.RemainingText) ? _effect.DetailText : $"{_effect.DetailText}\n{_effect.RemainingText}";
		}
	}

	/// <summary>印(<paramref name="emblem"/>)が null なら仮の形として塗る。</summary>
	public void Init(Renderer body, TextMeshPro number, SpriteRenderer emblem)
	{
		_renderer = body;
		_number = number;
		_emblem = emblem;
	}

	public void Show(ActiveEffectStatusView effect, Color baseColor, Color emission)
	{
		_effect = effect;
		_base = baseColor;
		_emission = emission;
		if (_number != null) { _number.text = effect.RemainingLifetime.ToString(); }
		Apply();
	}

	public override void SetHovered(bool hovered)
	{
		if (_hovered == hovered) { return; }
		_hovered = hovered;
		Apply();
	}

	private void Apply()
	{
		if (_renderer == null) { return; }
		if (_emblem == null)
		{
			BlockoutMaterial.Set(_renderer.material, _base, _hovered ? _emission * 1.8f : _emission);
			return;
		}

		// 結晶: 面の艶は材質のまま、色と光だけ掛ける(BlockoutMaterial.Set は滑らかさも上書きするので使わない)
		var material = _renderer.material;
		material.SetColor(BaseColorId, _base);
		material.EnableKeyword("_EMISSION");
		material.SetColor(EmissionColorId, _emission * (_hovered ? CrystalGlow * 2.5f : CrystalGlow));

		var emblemColor = Color.Lerp(_emission, Color.white, EmblemWhiteness);
		_emblem.color = _hovered ? Color.Lerp(emblemColor, Color.white, 0.5f) : emblemColor;
	}
}
