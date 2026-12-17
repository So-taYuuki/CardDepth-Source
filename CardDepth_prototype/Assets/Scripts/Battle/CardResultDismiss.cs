using UnityEngine;

/// <summary>
/// カードの結果(合流点の像2枚と計算パネル)を、**計算パネルの外を押したら**片付ける。
///
/// <para>
/// 結果は「計算している感じ」を見せるためのもの。読み終えた合図(クリック)で消えればよく、
/// 次のカードやターン終了まで残し続ける必要は無い(2026-10-06)。
/// 継続効果の窓・深度ルールの窓の「窓の外を押したら閉じる」と同じ操作感に揃えてある。
/// </para>
/// <para>
/// **演出の途中は消さない**(像が飛ぶ途中・式の途中で消すと動きが途切れる)。再生が終わっていれば、
/// 自分の手番でも相手の手番でも消せる。手札のカードを押したときも消える(次の行動に移る合図)。
/// ターン終了で消す(BattleDriver)・相手が次のカードを押す前に消す(BattleEventPlayer)はそのまま残る。
/// これは「それより早く消したいとき」の手段。
/// </para>
/// <para>
/// 持つのはクリックを片付けに変えることだけ。片付け方は CardPlayPresenter が持つ。
/// <c>_presenter</c> が未設定なら同じ GameObject から探すので、CardPlayPresenter と同じ所に付ければ配線は要らない。
/// </para>
/// </summary>
public sealed class CardResultDismiss : MonoBehaviour
{
    [SerializeField] private CardPlayPresenter _presenter;

    private void Awake()
    {
        if (_presenter == null) { _presenter = GetComponent<CardPlayPresenter>(); }
        if (_presenter == null) { Debug.LogError("CardResultDismiss: _presenter が未設定で、同じ GameObject にも CardPlayPresenter が無い。", this); }
    }

    private void Update()
    {
        if (_presenter == null || !Input.GetMouseButtonDown(0)) { return; }
        if (_presenter.IsPlaying || !_presenter.HasResult) { return; }

        // **計算パネルの上は消さない**(窓の中は閉じない、の先例と同じ)
        if (_presenter.IsOverResult(Input.mousePosition)) { return; }

        _presenter.ClearResult();
    }
}
