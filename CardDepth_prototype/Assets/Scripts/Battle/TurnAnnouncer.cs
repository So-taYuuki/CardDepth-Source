using System.Collections;
using BattleLogic.Core.Battle;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 手番が変わったことを、箱と手札の間に「Turn Change」の帯で告げる(2026-11-10・本人「ターンが変わるタイミングに演出がないと、え？終わったの？ってなる」)。
/// 誰の手番かは帯の線の色(手番の色)で伝え、文字では言わない(本人が「Turn Change だけ」を選んだ)。
///
/// <para>
/// **いつ告げるか(手番が変わったか)は知らない。**判断するのは <see cref="BattleEventPlayer"/>(<c>TurnStartedEvent</c> を見る)。
/// ここが持つのは出し方だけ: 文を入れてクラスを付け、<c>_holdSeconds</c> だけ待ってから外す。フェードは Turn.uss の transition。
/// 待つのは**手番の中身(ドロー・考える間)を告知の後に始めるため**。外した後のフェード(0.3 秒)は待たない。
/// </para>
/// <para>
/// 待ちは <c>WaitForSeconds</c>(ゲームの時間)なので、<see cref="PresentationFastForward"/> で速めると一緒に短くなる。
/// 深度の告知(<see cref="DepthAnnouncement"/>)と形は同じだが、名前と置き場・待つかどうかが違うので型は分けた。
/// </para>
/// </summary>
public sealed class TurnAnnouncer : MonoBehaviour
{
	private const string VisibleClass = "turn-announce--visible";
	private const string PlayerClass = "turn-announce--player";
	private const string EnemyClass = "turn-announce--enemy";

	[SerializeField] private UIDocument _document;

	[Tooltip("UXML の要素の name")]
	[SerializeField] private string _elementName = "_turnAnnounce";

	[Tooltip("告げてから手番の中身を始めるまで(秒・ゲームの時間)")]
	[SerializeField] private float _holdSeconds = 1.0f;

	[Tooltip("帯の文字(11-10・本人「Turn Change」だけ。誰の手番かは帯の線の色と Turn の丸の色で伝える)")]
	[SerializeField] private string _title = "Turn Change";

	[Tooltip("帯の右に「あなたの手番・ターン N」を小さく添えるか(11-10 は添えない)")]
	[SerializeField] private bool _showDetail = false;

	private VisualElement _root;
	private Label _titleLabel, _detail;
	private bool _bound;

	public IEnumerator Play(BattleActor actor, int turn)
	{
		if (!Bind()) { yield break; }

		bool player = actor == BattleActor.Player;
		_titleLabel.text = _title;
		_detail.text = $"{(player ? "あなたの手番" : "相手の手番")}・ターン {turn}";
		_detail.style.display = _showDetail ? DisplayStyle.Flex : DisplayStyle.None;
		_root.EnableInClassList(PlayerClass, player);
		_root.EnableInClassList(EnemyClass, !player);
		_root.AddToClassList(VisibleClass);

		if (_holdSeconds > 0f) { yield return new WaitForSeconds(_holdSeconds); }
		_root.RemoveFromClassList(VisibleClass);
	}

	private bool Bind()
	{
		if (_bound) { return _root != null; }
		_bound = true;

		var root = _document != null ? _document.rootVisualElement : null;
		var element = root != null ? root.Q<VisualElement>(_elementName) : null;
		var title = element?.Q<Label>(className: "turn-announce__title");
		var turn = element?.Q<Label>(className: "turn-announce__turn");
		if (element == null || title == null || turn == null)
		{
			Debug.LogError($"TurnAnnouncer: '{_elementName}' か、その中の .turn-announce__title / __turn が見つかりません。", this);
			return false;
		}
		_root = element;
		_titleLabel = title;
		_detail = turn;
		_root.RemoveFromClassList(VisibleClass);
		return true;
	}
}
