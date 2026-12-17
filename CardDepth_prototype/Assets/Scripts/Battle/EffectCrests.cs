using System.Collections.Generic;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using TMPro;
using UnityEngine;

/// <summary>
/// 継続効果を、黒い穴の縁に浮かぶクレストで見せる(2026-11-01・本人が選んだ試し。場の効果の窓の代わり)。
///
/// <para>
/// **誰の効果かは色と置く側の両方で分ける**(色だけに頼らない): 自分の効果は手前(カメラ側)、相手の効果は奥。
/// 穴が画面の右端に近いので、どちらも穴の左半分に寄せる(右に置くと画面からはみ出した・11-01 に撮って確かめた)。
/// </para>
/// <para>
/// **形は効果の種類(<c>Key</c>)で分ける**(11-02・本人が選んだ B): 台は全部同じ結晶(本人の造形)で、種類は結晶の前に浮かぶ印で出す。
/// Key と印の対応は <see cref="EffectEmblems"/> が持ち、ここは引くだけ。**表に無い Key は警告を1度出して仮の形で出す**
/// (起こる(Reaction)= 球 / 数が変わる(Modifier)= ひし形 / 縛る(Filter)= 円盤)。新しい効果を足して表を忘れても、黙って消えないように。
/// </para>
/// <para>
/// 1か所に置くのは片側 4 つまで。超えた分は外側にもう1周置く(窓の器と同じく全部で 8 つを想定)。
/// 盤面が動くたびに作り直す(数が少なく、揺れの位相は置き場ごとに決まっているので、作り直しても揺れは途切れない)。
/// </para>
/// </summary>
public sealed class EffectCrests : MonoBehaviour
{
	[SerializeField] private Camera _camera;
	[Tooltip("黒い穴。この Renderer の中心の周りに並べる")]
	[SerializeField] private Renderer _hole;
	[SerializeField] private TMP_FontAsset _numberFont;

	[Header("置き方(ワールド)")]
	[SerializeField] private float _radius = 0.30f;
	[SerializeField] private float _outerStep = 0.09f;
	[SerializeField] private float _height = 0.10f;
	[SerializeField] private float _size = 0.07f;
	[Tooltip("自分の効果の置き場の角度(穴の中心から見て、カメラへの向きからのずれ。上から見て左回りが正)")]
	[SerializeField] private float[] _playerSlotDegrees = { -35f, -10f, 15f, 40f };
	[Tooltip("相手の効果の置き場の角度(同じ基準。カメラの反対側 = 180)")]
	[SerializeField] private float[] _enemySlotDegrees = { 220f, 245f, 270f, 295f };

	[Header("色(仮)")]
	[SerializeField] private Color _playerColor = new Color(0.30f, 0.36f, 0.85f);
	[SerializeField] private Color _playerGlow = new Color(0.25f, 0.32f, 1.00f);
	[SerializeField] private Color _enemyColor = new Color(0.80f, 0.20f, 0.45f);
	[SerializeField] private Color _enemyGlow = new Color(1.00f, 0.22f, 0.50f);

	[Header("結晶と印")]
	[Tooltip("クレストの台。全部の効果で同じ結晶を使う")]
	[SerializeField] private Mesh _crystalMesh;
	[Tooltip("無彩色の材質。持ち主の色はクレストごとに掛ける")]
	[SerializeField] private Material _crystalMaterial;
	[Tooltip("Blender の軸(上 = +Z・正面 = −Y)を、上 = +Y・正面 = カメラ側に直す回転")]
	[SerializeField] private Vector3 _meshEuler = new Vector3(-90f, 180f, 0f);
	[Tooltip("結晶の高さ(ワールド)")]
	[SerializeField] private float _crystalHeight = 0.11f;
	[SerializeField] private EffectEmblems _emblems;
	[Tooltip("印の大きさ(結晶の幅に対する割合)")]
	[SerializeField] private float _emblemScale = 0.6f;

	private readonly List<GameObject> _crests = new List<GameObject>();
	private readonly List<TextMeshPro> _numbers = new List<TextMeshPro>();
	private readonly HashSet<string> _warnedKeys = new HashSet<string>();

	public void Render(IReadOnlyList<ActiveEffectStatusView> effects)
	{
		foreach (var crest in _crests) { if (crest != null) { Destroy(crest); } }
		foreach (var number in _numbers) { if (number != null) { Destroy(number.gameObject); } }
		_crests.Clear();
		_numbers.Clear();
		if (effects == null || effects.Count == 0) { return; }

		var camera = _camera != null ? _camera : Camera.main;
		if (camera == null || _hole == null)
		{
			Debug.LogError("[EffectCrests] カメラか黒い穴(_hole)が無い。インスペクタで割り当てること。", this);
			return;
		}

		var center = _hole.bounds.center;
		var toCamera = camera.transform.position - center;
		toCamera.y = 0f;
		float nearDegrees = Mathf.Atan2(toCamera.z, toCamera.x) * Mathf.Rad2Deg;

		int playerIndex = 0, enemyIndex = 0;
		foreach (var effect in effects)
		{
			bool mine = effect.Owner == BattleActor.Player;
			int index = mine ? playerIndex++ : enemyIndex++;
			var slots = mine ? _playerSlotDegrees : _enemySlotDegrees;
			int perRing = Mathf.Max(1, slots.Length);
			int ring = index / perRing;
			float degrees = nearDegrees + (slots.Length > 0 ? slots[index % perRing] : 0f) + ring * 12f;
			float radius = _radius + ring * _outerStep;
			float rad = degrees * Mathf.Deg2Rad;
			var rest = center + new Vector3(Mathf.Cos(rad) * radius, _height, Mathf.Sin(rad) * radius);

			var facing = Quaternion.LookRotation(rest - camera.transform.position, Vector3.up);
			_crests.Add(Create(effect, mine, rest, facing, phase: (mine ? 0f : 0.5f) + index * 0.23f));
		}

		// 作った当たり判定を、置いた位置で今すぐ拾えるようにする(自動の同期は切ってあるので、次の物理の更新まで元の位置に残る)。
		// これが無いと、作り直した直後の1フレームはマウスの下にクレストが無いことになり、文が一瞬消えた(11-02 に Play で測った)
		Physics.SyncTransforms();
	}

	private GameObject Create(ActiveEffectStatusView effect, bool mine, Vector3 rest, Quaternion facing, float phase)
	{
		if (FindEmblem(effect.Key, out var emblem))
		{
			return CreateCrystal(effect, mine, emblem, rest, facing, phase);
		}
		return CreatePlaceholder(effect, mine, rest, phase);
	}

	private bool FindEmblem(string key, out Sprite emblem)
	{
		emblem = null;
		if (_crystalMesh == null || _crystalMaterial == null || _emblems == null) { return false; }
		if (_emblems.TryGet(key, out emblem)) { return true; }
		if (_warnedKeys.Add(key ?? ""))
		{
			Debug.LogWarning($"[EffectCrests] 印の表(EffectEmblems)に '{key}' が無い。仮の形で出す。", this);
		}
		return false;
	}

	/// <summary>結晶 + 前に浮かぶ印。結晶の正面をカメラの位置へ向け、印はその手前に置く(結晶と一緒に揺れる)。</summary>
	private GameObject CreateCrystal(ActiveEffectStatusView effect, bool mine, Sprite emblem, Vector3 rest, Quaternion facing, float phase)
	{
		var root = new GameObject($"Crest_{effect.Key}");
		root.transform.SetParent(transform, true);

		var rotation = Quaternion.Euler(_meshEuler);
		var size = Abs(rotation * _crystalMesh.bounds.size);
		float scale = _crystalHeight / Mathf.Max(0.0001f, size.y);

		var body = new GameObject("Body");
		body.transform.SetParent(root.transform, false);
		body.transform.localRotation = rotation;
		body.transform.localScale = Vector3.one * scale;
		body.transform.localPosition = -(rotation * _crystalMesh.bounds.center) * scale;
		body.AddComponent<MeshFilter>().sharedMesh = _crystalMesh;
		var renderer = body.AddComponent<MeshRenderer>();
		renderer.sharedMaterial = _crystalMaterial;
		body.AddComponent<BoxCollider>();

		var mark = new GameObject("Emblem");
		mark.transform.SetParent(root.transform, false);
		mark.transform.localPosition = new Vector3(0f, 0f, -(size.z * scale * 0.5f + 0.004f));
		mark.transform.localScale = Vector3.one * (size.x * scale * _emblemScale);   // 絵は 1 単位四方で取り込んである
		var sprite = mark.AddComponent<SpriteRenderer>();
		sprite.sprite = emblem;

		return Finish(root, renderer, sprite, effect, mine, rest, facing, phase, numberOffset: _crystalHeight * 0.5f + 0.02f, tiltDegrees: 3f);
	}

	/// <summary>表に無い効果の仮の形(11-01 の形のまま)。</summary>
	private GameObject CreatePlaceholder(ActiveEffectStatusView effect, bool mine, Vector3 rest, float phase)
	{
		var shape = effect.HasModifier ? PrimitiveType.Cube : effect.HasFilter ? PrimitiveType.Cylinder : PrimitiveType.Sphere;
		var body = GameObject.CreatePrimitive(shape);
		body.name = $"Crest_{effect.Key}";
		body.transform.SetParent(transform, true);

		var rotation = Quaternion.identity;
		if (shape == PrimitiveType.Cube)
		{
			body.transform.localScale = Vector3.one * (_size * 0.75f);
			rotation = Quaternion.Euler(45f, 0f, 45f);     // ひし形に見える向き
		}
		else if (shape == PrimitiveType.Cylinder)
		{
			body.transform.localScale = new Vector3(_size, _size * 0.12f, _size);
			rotation = Quaternion.Euler(70f, 0f, 0f);      // 円盤をカメラへ少し起こす
		}
		else
		{
			body.transform.localScale = Vector3.one * _size;
		}

		return Finish(body, body.GetComponent<Renderer>(), null, effect, mine, rest, rotation, phase, numberOffset: _size * 0.95f, tiltDegrees: 6f);
	}

	/// <summary>どちらの形にも共通: 残りの数字・クレスト本体・揺れを付ける。</summary>
	private GameObject Finish(GameObject crestObject, Renderer body, SpriteRenderer emblem, ActiveEffectStatusView effect, bool mine,
		Vector3 rest, Quaternion rotation, float phase, float numberOffset, float tiltDegrees)
	{
		var number = CreateNumber(crestObject.transform.parent, rest);
		var crest = crestObject.AddComponent<EffectCrest>();
		crest.Init(body, number, emblem);
		crest.Show(effect, mine ? _playerColor : _enemyColor, mine ? _playerGlow : _enemyGlow);

		var bob = crestObject.AddComponent<Bobbing>();
		bob.Configure(amplitude: 0.012f, period: 2.6f, tiltDegrees: tiltDegrees);
		bob.SetRest(rest, rotation, phase);

		// 数字は揺れに付いていかせる(クレストの子にすると、ひし形の傾きで字が倒れるので、毎フレーム位置だけ合わせる)
		_numbers.Add(number);
		number.gameObject.AddComponent<FollowAbove>().Init(crestObject.transform, numberOffset);
		return crestObject;
	}

	private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

	private TextMeshPro CreateNumber(Transform parent, Vector3 at)
	{
		var go = new GameObject("Remaining");
		go.transform.SetParent(parent, true);
		go.transform.position = at;
		var tmp = go.AddComponent<TextMeshPro>();
		if (_numberFont != null) { tmp.font = _numberFont; }
		tmp.fontSize = 0.45f;
		tmp.alignment = TextAlignmentOptions.Center;
		tmp.color = Color.white;
		tmp.outlineWidth = 0.25f;
		tmp.outlineColor = new Color32(10, 8, 30, 255);
		tmp.rectTransform.sizeDelta = new Vector2(0.08f, 0.06f);
		return tmp;
	}

	private void LateUpdate()
	{
		// 数字はいつもカメラへ向ける
		var camera = _camera != null ? _camera : Camera.main;
		if (camera == null) { return; }
		foreach (var number in _numbers)
		{
			if (number != null) { number.transform.rotation = camera.transform.rotation; }
		}
	}

	private void OnDestroy()
	{
		foreach (var number in _numbers) { if (number != null) { Destroy(number.gameObject); } }
	}

	/// <summary>付いていく先の真上に居続ける(向きは付いていかない)。</summary>
	private sealed class FollowAbove : MonoBehaviour
	{
		private Transform _target;
		private float _offset;

		public void Init(Transform target, float offset)
		{
			_target = target;
			_offset = offset;
		}

		private void LateUpdate()
		{
			if (_target == null) { Destroy(gameObject); return; }
			transform.position = _target.position + Vector3.up * _offset;
		}
	}
}
