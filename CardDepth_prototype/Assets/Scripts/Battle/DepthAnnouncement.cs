using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 新しい深度に入ったことを、画面の上の方に大きく告げて数秒で消す(2026-11-01・本人が選んだ試し)。
///
/// <para>
/// <see cref="CardEffectWindow"/> と同じく、MonoBehaviour ではない Bind / Show だけの形。
/// **いつ告げるか(深度が変わったか)は知らない。**判断するのは <see cref="FloatingBoardInfo"/>。
/// 出し入れは USS のクラスの付け外しだけで、フェードは FloatingInfo.uss の transition が受け持つ。
/// </para>
/// </summary>
public sealed class DepthAnnouncement
{
	private const string VisibleClass = "depth-announce--visible";
	private const string BannerClass = "depth-announce--banner";
	private const long HoldMilliseconds = 2600;

	private readonly VisualElement _root;
	private readonly Label _depth, _rule;
	private IVisualElementScheduledItem _hide;

	private DepthAnnouncement(VisualElement root, Label depth, Label rule)
	{
		_root = root;
		_depth = depth;
		_rule = rule;
	}

	public static DepthAnnouncement Bind(VisualElement root, string name)
	{
		var element = root != null ? root.Q<VisualElement>(name) : null;
		var depth = element?.Q<Label>(className: "depth-announce__depth");
		var rule = element?.Q<Label>(className: "depth-announce__rule");
		if (element == null || depth == null || rule == null)
		{
			Debug.LogError($"DepthAnnouncement: '{name}' か、その中の .depth-announce__depth / __rule が見つかりません。");
			return null;
		}
		element.RemoveFromClassList(VisibleClass);
		return new DepthAnnouncement(element, depth, rule);
	}

	/// <summary>告げて、しばらくしたら消す。続けて呼ばれたら、後の方で出し直す。</summary>
	/// <param name="banner">後ろに暗い帯を敷くか。**いつ敷くかはここでは決めない**(呼ぶ側の判断)</param>
	public void Show(int depth, string ruleText, bool banner)
	{
		_depth.text = $"深度 {depth}";
		_rule.text = ruleText;
		_root.EnableInClassList(BannerClass, banner);
		_root.AddToClassList(VisibleClass);

		_hide?.Pause();
		_hide = _root.schedule.Execute(() => _root.RemoveFromClassList(VisibleClass)).StartingIn(HoldMilliseconds);
	}
}
