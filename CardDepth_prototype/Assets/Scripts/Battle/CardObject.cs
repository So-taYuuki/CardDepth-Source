using System;
using UnityEngine;
using TMPro;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Cards;

/// <summary>
/// カード1枚分の3Dオブジェクト。表示するだけ
/// </summary>
public sealed class CardObject : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int OverlayId = Shader.PropertyToID("_OverlayTexture");

    [SerializeField] private TextMeshPro _number;
    [SerializeField] private TextMeshPro _name;
    [SerializeField] private Color[] _numberColors = new Color[6];
    // 数字ごとの飾り(2026-10-21・Face_v007。刃の本数 = 数字)。空の要素は材質の _OverlayTexture のまま
    [SerializeField] private Texture2D[] _numberOverlays = new Texture2D[6];
    private MaterialPropertyBlock _brock;

    public CardInstanceId Id { get; private set; }

    /// <summary>
    /// 表示に使った内容。効果ウィンドウが <c>EffectText</c> を読むために持っている。
    /// **Core が解決済みの文字列**なので、ここで組み立て直さないこと。
    /// </summary>
    public CardView Card { get; private set; }

    /// <summary>
    /// いま表面に塗っている地の色(数字ごと)。2D でカードを描く窓(<see cref="DiscardWindow"/>)が同じ色を使うために読む。
    /// 色の正本は prefab の <c>_numberColors</c> 1か所のまま(USS に写さない)。
    /// </summary>
    public Color FaceColor { get; private set; } = Color.gray;

    private void Awake()
    {
        EnsureCollider();
    }

    /// <summary>
    /// クリックを拾うための当たり判定を用意する。**prefab に付いていなくても動くようにする。**
    ///
    /// メッシュと**同じ GameObject** に付けるので、大きさは <c>mesh.bounds</c> をそのまま入れられる
    /// (親から見た回転やずれを計算しなくて済む)。モデルを差し替えても追従する。
    /// prefab 側に既に付いているなら、そちらを尊重して何もしない。
    /// </summary>
    private void EnsureCollider()
    {
        var filter = GetComponentInChildren<MeshFilter>();
        if (filter == null || filter.sharedMesh == null)
        {
            Debug.LogError("[CardObject] MeshFilter が無いので当たり判定を作れない。", this);
            return;
        }

        if (filter.GetComponent<BoxCollider>() != null) { return; }

        var box = filter.gameObject.AddComponent<BoxCollider>();
        box.center = filter.sharedMesh.bounds.center;
        box.size = filter.sharedMesh.bounds.size;
    }

    /// <summary>
    /// カードのBaseColorをCardのナンバーから引き出す。
    /// カードの色の候補はあらかじめ与えられている
    /// </summary>
    private void ApplyColor(int number)
    {
        if (number >= 0 && number < _numberColors.Length) { FaceColor = _numberColors[number]; }

        var renderer = GetComponentInChildren<MeshRenderer>();
        var materials = renderer.sharedMaterials;

        //表面のマテリアルにのみ割り振る
        for (int i = 0; i<materials.Length; i++)
        {
            //nullとOverlayIdを持っていなかったら飛ばす
            if (materials[i] == null || !materials[i].HasProperty(OverlayId)) { continue; }

            _brock ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(_brock, i);
            _brock.SetColor(BaseColorId, _numberColors[number]);
            if (number >= 0 && number < _numberOverlays.Length && _numberOverlays[number] != null)
            {
                _brock.SetTexture(OverlayId, _numberOverlays[number]);
            }
            renderer.SetPropertyBlock(_brock, i);
        }
    }

    public void Bind(CardView card)
    {
        Id = card.Id;
        Card = card;
        BindFace(card.CardNumber, card.CardName);
    }

    /// <summary>
    /// 見た目だけを描く。**Card / Id は持たない**(選べるカードではない)。
    /// 演出用の像に使う。相手のカードや場のカードは CardView が手に入らないので、
    /// イベントが持っている数字と名前だけで描く。
    /// </summary>
    public void BindFace(int number, string cardName)
    {
        if (_number != null) { _number.text = number.ToString(); }
        if (_name != null) { _name.text = cardName; }
        gameObject.name = $"Card_{cardName}_{number}";
        ApplyColor(number);
    }
}
