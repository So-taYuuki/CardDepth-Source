using System.Collections.Generic;
using System.Text;
using BattleLogic.Core.Battle.ForUnity;
using TMPro;
using UnityEngine;

/// <summary>
/// 深度の効果を、宙に浮いた柱の輪切りの積み重ねで見せる(2026-11-01・本人が選んだ試し。深度の効果の窓の代わり)。
///
/// <para>
/// **石は深度の数だけ作る**(4段で決め打ちしない。深度6版では6段)。上が浅く、下へ行くほど深い。
/// 幅は深いほど狭くする(左上の深度の絵と同じ向き)。石の形は本人の <c>Temple_Panel_self_v001</c>(4つ)で、
/// 深度が石の数より多ければ頭から使い回す。
/// </para>
/// <para>
/// **光るのは数字だけ**(本人「とりあえず数字だけ光らせる」)。深度ルールは累積する(深度3なら 1〜3 が全部効く)ので、
/// 数字は「いまの段 = 強く光る / いまより浅い段 = 弱く光る(効いている)/ 深い段 = 光らない(まだ)」の3つ。
/// 石の材質は全段で同じ(E2 の白い石。色はゲームの情報にだけ使う)。
/// 石には数字だけを出し、ルールの文は乗せたときに <see cref="FloatingCaption"/> が出す。
/// </para>
/// <para>
/// 文は <c>DepthRuleView.Text</c>(Core が解決済み)をそのまま使う。1つの深度に複数あれば改行で並べる
/// (<see cref="DepthRuleWindow"/> と同じ扱い)。条件付きのルール(腐食など)が**いま発火するか**は出さない
/// (View が持っていない → Unity接続メモ §8-3)。
/// </para>
/// <para>
/// 置き場はカメラから見た画面の位置で決める(右の窓があった辺り)。シーンの座標に依存しないので、卓を動かしても画面上の位置は変わらない。
/// </para>
/// <para>
/// **普段はしまってあり、<see cref="SetOpen"/> で出し入れする**(2026-11-02・本人「左上のパネルを押したら、アニメーションと共に出てくる」
/// = 出しっぱなしだと視線が散り、継続効果のクレストが見にくい)。押されたかを見るのは <see cref="DepthStoneSelection"/>。
/// 出すときは上の段から順に右からすべり込み、しまうときは下の段から順に右へ抜ける。深度が変わったことは
/// しまってあっても <c>DepthAnnouncement</c> が告げる。
/// </para>
/// </summary>
public sealed class DepthStones : MonoBehaviour
{
	[SerializeField] private Camera _camera;
	[Tooltip("文字(数字)の字体。未設定なら TMP の既定")]
	[SerializeField] private TMP_FontAsset _numberFont;

	[Header("石の形(Temple_Panel_self_v001)")]
	[Tooltip("浅い段から順に使う。段の方が多ければ頭から使い回す")]
	[SerializeField] private Mesh[] _stoneMeshes;
	[SerializeField] private Material _stoneMaterial;
	[Tooltip("メッシュの向きの直し。Blender の書き出しのまま(上 = +Z・正面 = −Y)を、上 = +Y・正面 = カメラ側に向ける")]
	[SerializeField] private Vector3 _meshEuler = new Vector3(-90f, 180f, 0f);

	[Header("置き場(画面の割合とカメラからの距離)")]
	[SerializeField] private Vector2 _viewport = new Vector2(0.85f, 0.52f);
	[SerializeField] private float _distance = 1.6f;

	[Header("石の大きさ(ワールド)")]
	[SerializeField] private float _topWidth = 0.38f;
	[SerializeField] private float _narrowPerDepth = 0.034f;
	[SerializeField] private float _gap = 0.035f;

	[Header("数字(仮)")]
	[SerializeField] private float _numberSize = 0.7f;
	[SerializeField] private Color _currentNumber = new Color(1.00f, 0.97f, 0.86f);
	[SerializeField] private Color _currentGlow = new Color(1.00f, 0.82f, 0.45f, 1.00f);
	[SerializeField] private Color _activeNumber = new Color(0.66f, 0.62f, 0.56f);
	[SerializeField] private Color _activeGlow = new Color(1.00f, 0.82f, 0.45f, 0.18f);
	[SerializeField] private Color _deeperNumber = new Color(0.30f, 0.29f, 0.33f);

	[Header("出し入れ")]
	[Tooltip("しまってある位置 = 置き場からカメラの右へこれだけずらした所(ワールド)")]
	[SerializeField] private float _slide = 0.25f;
	[SerializeField] private float _revealSeconds = 0.32f;
	[Tooltip("段ごとの遅れ(秒)。上から順に出て、下から順にしまう")]
	[SerializeField] private float _stagger = 0.05f;

	private readonly List<DepthStone> _stones = new List<DepthStone>();
	private readonly List<Reveal> _reveals = new List<Reveal>();
	private int _builtMaxDepth = -1;

	/// <summary>石を出しているか。</summary>
	public bool IsOpen { get; private set; }

	/// <summary>石を出す / しまう。動いている途中で逆を頼まれたら、その場から折り返す。</summary>
	public void SetOpen(bool open)
	{
		if (IsOpen == open) { return; }
		IsOpen = open;
		int n = _reveals.Count;
		for (int i = 0; i < n; i++)
		{
			_reveals[i].Play(open, delay: _stagger * (open ? i : n - 1 - i));
		}
	}

	/// <param name="depth">いまの深度(1 始まり)。</param>
	/// <param name="maxDepth">最大深度 = 石の数。</param>
	public void Render(int depth, int maxDepth, IReadOnlyList<DepthRuleView> rules)
	{
		if (maxDepth <= 0) { return; }
		// 深度ルールは戦闘中に変わらないので、段数が変わったときだけ作り直す(DepthRuleWindow と同じ)
		if (maxDepth != _builtMaxDepth) { Build(maxDepth); }

		for (int i = 0; i < _stones.Count; i++)
		{
			int d = i + 1;
			_stones[i].SetText(RuleText(d, rules));

			if (d == depth) { _stones[i].SetLook(_currentNumber, _currentGlow); }
			else if (d < depth) { _stones[i].SetLook(_activeNumber, _activeGlow); }
			else { _stones[i].SetLook(_deeperNumber, Color.clear); }
		}
	}

	/// <summary>その深度のルールの文。無ければ「ルールなし」(深度の効果の窓と同じ言い方)。</summary>
	public static string RuleText(int depth, IReadOnlyList<DepthRuleView> rules)
	{
		var text = new StringBuilder();
		if (rules != null)
		{
			foreach (var rule in rules)
			{
				if (rule.RequiredDepth != depth) { continue; }
				if (text.Length > 0) { text.Append('\n'); }
				text.Append(rule.Text);
			}
		}
		return text.Length > 0 ? text.ToString() : "ルールなし";
	}

	private void Build(int maxDepth)
	{
		foreach (var stone in _stones) { if (stone != null) { Destroy(stone.gameObject); } }
		_stones.Clear();
		_reveals.Clear();
		_builtMaxDepth = maxDepth;

		var camera = _camera != null ? _camera : Camera.main;
		if (camera == null || _stoneMeshes == null || _stoneMeshes.Length == 0)
		{
			Debug.LogError("[DepthStones] カメラか石のメッシュ(_stoneMeshes)が無い。インスペクタで割り当てること。", this);
			return;
		}

		// 段ごとの大きさを先に決める(深いほど幅が狭く、高さもそれに比例する)
		var meshRotation = Quaternion.Euler(_meshEuler);
		var scales = new float[maxDepth];
		var sizes = new Vector3[maxDepth];
		float total = 0f;
		for (int d = 1; d <= maxDepth; d++)
		{
			var size = Abs(meshRotation * MeshOf(d).bounds.size);
			float width = Mathf.Max(0.08f, _topWidth - _narrowPerDepth * (d - 1));
			scales[d - 1] = width / size.x;
			sizes[d - 1] = size * scales[d - 1];
			total += sizes[d - 1].y + (d > 1 ? _gap : 0f);
		}

		// 積みの中心をカメラから見た位置に置き、石の正面をカメラの**位置**へ向ける
		// (カメラの向きに揃えると、画面の右端では石の左の側面が見えて正面の枠が斜めになる)
		var center = camera.ViewportToWorldPoint(new Vector3(_viewport.x, _viewport.y, _distance));
		var facing = Quaternion.LookRotation(center - camera.transform.position, Vector3.up);
		float y = total * 0.5f;

		for (int d = 1; d <= maxDepth; d++)
		{
			var size = sizes[d - 1];
			y -= size.y * 0.5f;

			var root = new GameObject($"DepthStone_{d}");
			root.transform.SetParent(transform, false);
			var body = CreateBody(root.transform, MeshOf(d), meshRotation, scales[d - 1]);
			var number = CreateNumber(root.transform, d, size);

			var stone = root.AddComponent<DepthStone>();
			stone.Init(d, body, number);

			var bob = root.AddComponent<Bobbing>();
			bob.Configure(amplitude: 0.010f, period: 3.4f, tiltDegrees: 1.2f);
			bob.SetRest(center + facing * new Vector3(0f, y, 0f), facing, phase: d * 0.17f);

			var reveal = root.AddComponent<Reveal>();
			reveal.Init(camera.transform.right * _slide, _revealSeconds, IsOpen);

			_stones.Add(stone);
			_reveals.Add(reveal);
			y -= size.y * 0.5f + _gap;
		}
	}

	private Mesh MeshOf(int depth) => _stoneMeshes[(depth - 1) % _stoneMeshes.Length];

	/// <summary>メッシュを向きの直しと拡大を掛けて置き、中心を石の原点に合わせる。当たり判定(CardPicker が拾う)も付ける。</summary>
	private Renderer CreateBody(Transform stone, Mesh mesh, Quaternion rotation, float scale)
	{
		var go = new GameObject("Body");
		go.transform.SetParent(stone, false);
		go.transform.localRotation = rotation;
		go.transform.localScale = Vector3.one * scale;
		go.transform.localPosition = -(rotation * mesh.bounds.center) * scale;
		go.AddComponent<MeshFilter>().sharedMesh = mesh;
		var renderer = go.AddComponent<MeshRenderer>();
		renderer.sharedMaterial = _stoneMaterial;
		go.AddComponent<BoxCollider>();    // メッシュの外形に合わせて大きさが決まる
		return renderer;
	}

	/// <summary>石の正面(カメラ側)の真ん中に数字を置く。正面の枠は彫り込みなので、外形の少し手前に浮かせる。</summary>
	private TextMeshPro CreateNumber(Transform stone, int depth, Vector3 size)
	{
		var go = new GameObject("Number");
		go.transform.SetParent(stone, false);
		go.transform.localPosition = new Vector3(0f, 0f, -size.z * 0.5f - 0.002f);

		var tmp = go.AddComponent<TextMeshPro>();
		if (_numberFont != null) { tmp.font = _numberFont; }
		tmp.text = depth.ToString();
		tmp.fontSize = _numberSize;
		tmp.alignment = TextAlignmentOptions.Center;
		tmp.rectTransform.sizeDelta = new Vector2(size.x, size.y);
		return tmp;
	}

	private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

	/// <summary>
	/// 石1つの出し入れの動き。<see cref="Bobbing"/> が Update で置いた位置に、LateUpdate でずれと縮みを足すだけ
	/// (揺れの中心は動かさない)。しまい終わったら物ごと隠す = 当たり判定も消えるので、しまった石には乗れない。
	/// </summary>
	private sealed class Reveal : MonoBehaviour
	{
		private Vector3 _hiddenOffset;
		private float _seconds;
		private float _amount;          // 0 = しまってある / 1 = 出ている
		private bool _showing;
		private float _startAt;

		public void Init(Vector3 hiddenOffset, float seconds, bool shown)
		{
			_hiddenOffset = hiddenOffset;
			_seconds = Mathf.Max(0.01f, seconds);
			_showing = shown;
			_amount = shown ? 1f : 0f;
			// しまった形にしてから隠す。出し始めの1フレームが揺れの中心(= 出きった位置)に映らないように
			Apply();
			gameObject.SetActive(shown);
		}

		public void Play(bool show, float delay)
		{
			_showing = show;
			_startAt = Time.time + delay;
			if (show) { gameObject.SetActive(true); }   // 隠したときの形(ずれて縮んだまま)から動き出す
		}

		private void LateUpdate()
		{
			if (Time.time >= _startAt)
			{
				_amount = Mathf.MoveTowards(_amount, _showing ? 1f : 0f, Time.deltaTime / _seconds);
			}
			Apply();
			if (!_showing && _amount <= 0f) { gameObject.SetActive(false); }
		}

		private void Apply()
		{
			// 出るときは勢いよく来て止まる(三次の減速)。しまうときも同じ曲線を逆にたどる
			float eased = 1f - Mathf.Pow(1f - _amount, 3f);
			transform.position += _hiddenOffset * (1f - eased);
			transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, eased);
		}
	}
}
