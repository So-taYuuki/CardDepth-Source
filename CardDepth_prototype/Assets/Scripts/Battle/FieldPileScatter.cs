using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// FieldTop の位置に場の積みを散らして置く**飾り**。戦闘の場の札とはつながっていない
/// (2026-10-12 に本人が「飾りのまま」と決めた。枚数・一番上の数字・並びはインスペクタの固定値)。
///
/// ルール上、捨てたカードは「場の最下段」に入る(20_Decisions/捨て先は場の最下段)。
/// 一番上(=FieldTop)は数字がそろう向きで置き、下ほど乱れて重なる。
/// 「いま捨てた」1枚は、山の下から外へはみ出す形で差し込んで見せる。
/// コンポーネントのメニュー「Generate」で並べ直す。
/// </summary>
[ExecuteAlways]
public sealed class FieldPileScatter : MonoBehaviour
{
    [SerializeField] private CardObject _cardPrefab;
    [SerializeField, Min(1)] private int _count = 9;
    [SerializeField] private int _topNumber = 5;
    [SerializeField] private bool _showDiscard = true;
    [SerializeField] private int _seed = 3;
    [Tooltip("山の広がり(ローカル x / z、m)")]
    [SerializeField] private Vector2 _spread = new Vector2(0.10f, 0.07f);
    [SerializeField, Range(0, 90)] private float _maxYaw = 38f;
    [Tooltip("カードを卓に寝かせる角度。90 で水平、FieldTop の数字は 77.8")]
    [SerializeField, Range(60, 90)] private float _lieAngle = 90f;
    [SerializeField] private float _cardScale = 257f;
    [SerializeField] private float _layerStep = 0.0012f;
    [Header("円状に散らす")]
    [Tooltip("オンで、一番上を中央に置き、残りを中央のまわりに崩れた輪のように散らす")]
    [SerializeField] private bool _ring = true;
    [Tooltip("輪の半径(ローカル x / z、m)。z を小さくすると手前と奥に潰れた楕円になる")]
    [SerializeField] private Vector2 _ringRadius = new Vector2(0.20f, 0.14f);
    [Tooltip("半径・角度・向きの崩し方(0 で整った輪)")]
    [SerializeField, Range(0, 1)] private float _ringJitter = 0.55f;
    [Tooltip("輪を途切れさせる確率(完全な円にしないため)")]
    [SerializeField, Range(0, 0.6f)] private float _ringGap = 0.2f;

    private static readonly string[] Names =
        { "Strike", "DeRise", "DeLock", "DShare", "DParity", "Overload", "HSum", "Out2Draw2", "DeSink", "Pay3Draw3" };

    // カードの色は MaterialPropertyBlock で付くのでシーンに保存されない。Play では並べ直して付け直す(seed 固定なので同じ並び)
    private void Start()
    {
        if (Application.isPlaying) { Generate(); }
    }

    [ContextMenu("Generate")]
    public void Generate()
    {
        Clear();
        if (_cardPrefab == null) { return; }
        var rng = new System.Random(_seed);
        float R(float a) => (float)(rng.NextDouble() * 2 - 1) * a;

        if (_ring) { GenerateRing(rng); return; }

        // 下から積む。i = 0 が最下段。
        var placed = new List<Transform>();
        for (int i = 0; i < _count; i++)
        {
            bool top = i == _count - 1;
            float settle = top ? 0.15f : 1f - 0.5f * i / Mathf.Max(1, _count - 1);   // 上ほど中央に寄る
            var pos = new Vector3(R(_spread.x) * settle, i * _layerStep, R(_spread.y) * settle);
            float yaw = top ? R(4f) : R(_maxYaw);
            int number = top ? _topNumber : rng.Next(0, 6);
            placed.Add(Spawn(pos, yaw, number, Names[rng.Next(Names.Length)], "Field_" + i));
        }

        if (_showDiscard)
        {
            // 捨てた1枚: 最下段のさらに下へ、外側にはみ出させて差し込む
            var pos = new Vector3(_spread.x * 1.25f, -_layerStep, -_spread.y * 0.9f);
            Spawn(pos, -24f, rng.Next(0, 6), Names[rng.Next(Names.Length)], "Discarded");
        }
    }

    /// <summary>
    /// 一番上(FieldTop)を中央に、残りをそのまわりへ崩れた輪に散らす。
    /// 角度・半径・向きに揺らぎを入れ、ところどころ抜けや重なりを作って「円に並べた」感じを消す。
    /// </summary>
    private void GenerateRing(System.Random rng)
    {
        float R(float a) => (float)(rng.NextDouble() * 2 - 1) * a;
        int around = Mathf.Max(0, _count - 1);
        float step = 360f / Mathf.Max(1, around);
        float start = R(180f);
        int layer = 0;

        for (int i = 0; i < around; i++)
        {
            float angle = start + i * step + R(step * 0.45f * _ringJitter * 2f);
            if (rng.NextDouble() < _ringGap)
            {
                // 抜け: この位置は飛ばし、隣へ寄せて重ねる(輪が途切れ、別の所が厚くなる)
                angle += step * (rng.NextDouble() < 0.5 ? 0.6f : -0.6f);
            }
            float rad = angle * Mathf.Deg2Rad;
            float scale = 1f + R(0.35f * _ringJitter);
            var pos = new Vector3(Mathf.Cos(rad) * _ringRadius.x * scale, layer++ * _layerStep, Mathf.Sin(rad) * _ringRadius.y * scale);
            pos += new Vector3(R(0.03f), 0, R(0.02f)) * _ringJitter;
            // 外向き(放射方向)を基準に、大きく崩す
            float yaw = -angle + 90f + R(70f * _ringJitter);
            Spawn(pos, yaw, rng.Next(0, 6), Names[rng.Next(Names.Length)], "Field_" + i);
        }

        // 中央に一番上(FieldTop)。輪の上に乗るよう最後に置く
        Spawn(new Vector3(R(0.01f), (layer + 1) * _layerStep, R(0.01f)), R(6f), _topNumber, Names[rng.Next(Names.Length)], "Field_Top");

        if (_showDiscard)
        {
            // 捨てた1枚: 中央の山の下から外へはみ出させる
            Spawn(new Vector3(_ringRadius.x * 0.45f, -_layerStep, -_ringRadius.y * 0.35f), -28f, rng.Next(0, 6), Names[rng.Next(Names.Length)], "Discarded");
        }
    }

    [ContextMenu("Clear")]
    public void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) { Destroy(child); } else { DestroyImmediate(child); }
        }
    }

    private Transform Spawn(Vector3 localPos, float yaw, int number, string cardName, string label)
    {
        var card = Instantiate(_cardPrefab, transform);
        card.transform.localPosition = localPos;
        card.transform.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(_lieAngle, 0, 0);
        card.transform.localScale = Vector3.one * _cardScale;
        card.BindFace(number, cardName);
        card.gameObject.name = label + "_" + cardName + "_" + number;
        foreach (var c in card.GetComponentsInChildren<Collider>()) { c.enabled = false; }
        return card.transform;
    }
}
