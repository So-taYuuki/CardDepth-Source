using UnityEngine;

/// <summary>
/// カード像が飛び始める位置。相手キャラクターがカードを放った瞬間(`CardUse`)の、そのカードの位置・向き・長辺。
///
/// <para>
/// EnemyCharacter が写し取り、監督(BattleEventPlayer)が CardPlayPresenter へ渡す。
/// **値だけを運ぶ**ので、CardPlayPresenter はキャラクターを知らずに済む。
/// 写し取れなかったとき(合図が来なかった等)は <see cref="Valid"/> が false で、CardPlayPresenter は _enemyPoint から飛ばす。
/// </para>
/// </summary>
public readonly struct CardLaunch
{
    public readonly Vector3 Position;
    public readonly Quaternion Rotation;
    public readonly float LongSide;   // ワールドでの長辺。像の出発時の大きさをこれに合わせる
    public readonly bool Valid;

    public CardLaunch(Vector3 position, Quaternion rotation, float longSide)
    {
        Position = position;
        Rotation = rotation;
        LongSide = longSide;
        Valid = longSide > 0f;
    }
}
