using BattleLogic.Core.Battle.ForUnity;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 深度の石・継続効果のクレスト・深度の告げる表示に、盤面を配る(2026-11-01・本人が選んだ試し。深度の効果 / 場の効果の窓の代わり)。
///
/// <para>
/// <c>BattleDriver</c> が知るのはこの1つだけ(<c>DepthEnvironment</c> と同じく任意の欄)。
/// ここが持つ判断は**「深度が変わったか」と「その深度に初めて降りたか」**で、変わったら告げる。最初の1回は告げない(始まりの深度は見えている)。
/// 石・クレスト・告げる表示は、それぞれ自分の出し方だけを知る。
/// </para>
/// <para>
/// 「初めて降りた」は <c>DepthEnvironment</c>(初到達の演出)と同じ判定: 降りたとき(深くなったとき)に、着いた深度をまだ見ていなければ初回。
/// 飛ばした深度は数えない。<c>DepthEnvironment</c> の記録を借りると依存が1本増えるので、ここでも小さく覚える(11-10)。
/// </para>
/// <para>
/// 告知の暗い帯は**既定では毎回敷く**(11-10・本人「この帯なら毎回付属させてもいいかも」)。
/// 初回だけに戻したいときはインスペクタの <c>_bannerOnlyFirstArrival</c> を入れる。初回の判定はそのために残してある。
/// </para>
/// </summary>
public sealed class FloatingBoardInfo : MonoBehaviour
{
	[SerializeField] private DepthStones _stones;
	[SerializeField] private EffectCrests _crests;
	[SerializeField] private UIDocument _document;

	[Tooltip("告知の後ろの暗い帯を、その深度に初めて降りたとき(新しいルールが加わるとき)だけ敷く。false なら毎回敷く(11-10 本人「この帯なら毎回」で既定を false に)")]
	[SerializeField] private bool _bannerOnlyFirstArrival = false;

	private DepthAnnouncement _announcement;
	private bool _boundAnnouncement;
	private int _lastDepth = -1;
	private readonly System.Collections.Generic.HashSet<int> _seenDepths = new System.Collections.Generic.HashSet<int>();

	public void Render(BattleView view)
	{
		if (view == null) { return; }

		int maxDepth = view.DepthReached.Length - 1;    // 添字 = 深度で [0] は未使用(BattleHud と同じ)
		if (_stones != null) { _stones.Render(view.Depth, maxDepth, view.DepthRules); }
		if (_crests != null) { _crests.Render(view.ActiveEffects); }

		if (_lastDepth < 0) { _seenDepths.Add(view.Depth); }   // 始まりの深度は「見た」ことにする
		else if (view.Depth != _lastDepth)
		{
			bool first = view.Depth > _lastDepth && _seenDepths.Add(view.Depth);
			bool banner = first || !_bannerOnlyFirstArrival;
			Announcement()?.Show(view.Depth, DepthStones.RuleText(view.Depth, view.DepthRules), banner);
		}
		_lastDepth = view.Depth;
	}

	private DepthAnnouncement Announcement()
	{
		if (_boundAnnouncement) { return _announcement; }
		_boundAnnouncement = true;
		var root = _document != null ? _document.rootVisualElement : null;
		_announcement = DepthAnnouncement.Bind(root, "_depthAnnounce");
		return _announcement;
	}
}
