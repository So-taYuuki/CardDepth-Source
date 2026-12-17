using TMPro;
using UnityEngine;

/// <summary>
/// 深度の石1つ。**自分の深度と、その深度のルールの文と、数字の光り方を持つだけ。**作って並べるのは <see cref="DepthStones"/>。
/// 石そのものの見た目は変えない(光るのは数字だけ)。
/// </summary>
public sealed class DepthStone : FloatingInfoTarget
{
	private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
	private static readonly int GlowOuterId = Shader.PropertyToID("_GlowOuter");
	private static readonly int GlowPowerId = Shader.PropertyToID("_GlowPower");

	private int _depth;
	private string _body = "";
	private Renderer _renderer;
	private TextMeshPro _number;
	private Color _color, _glow;
	private bool _hovered;

	public override string CaptionTitle => $"深度 {_depth}";
	public override string CaptionBody => _body;

	/// <summary>文は石の左の縁に寄せる(石の右には何も無いので、文は左に出す)。</summary>
	public override Vector3 CaptionAnchor
	{
		get
		{
			if (_renderer == null) { return transform.position; }
			var b = _renderer.bounds;
			return new Vector3(b.min.x, b.center.y, b.center.z);
		}
	}

	public void Init(int depth, Renderer body, TextMeshPro number)
	{
		_depth = depth;
		_renderer = body;
		_number = number;
	}

	public void SetText(string body) => _body = body ?? "";

	/// <summary>数字の色と光(光の a = 強さ。0 なら光らせない)。乗せている間は光を強める。</summary>
	public void SetLook(Color numberColor, Color glow)
	{
		_color = numberColor;
		_glow = glow;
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
		if (_number == null) { return; }
		_number.color = _hovered ? Color.Lerp(_color, Color.white, 0.35f) : _color;

		// TMP の光(Glow)は数字ごとの材質の複製に掛ける(fontMaterial を読むと複製される)
		var glow = _glow;
		if (_hovered) { glow = glow.a > 0.001f ? new Color(glow.r, glow.g, glow.b, glow.a + 0.25f) : new Color(1f, 1f, 1f, 0.3f); }
		var material = _number.fontMaterial;
		if (glow.a <= 0.001f)
		{
			material.DisableKeyword("GLOW_ON");
			return;
		}
		material.EnableKeyword("GLOW_ON");
		material.SetColor(GlowColorId, glow);
		material.SetFloat(GlowOuterId, 1f);
		material.SetFloat(GlowPowerId, 0.35f);
	}
}
