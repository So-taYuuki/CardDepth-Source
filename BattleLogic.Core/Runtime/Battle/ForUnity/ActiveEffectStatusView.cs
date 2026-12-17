using BattleLogic.Core.Battle;

namespace BattleLogic.Core.Battle.ForUnity
{
    /// <summary>
    /// 場に効いている継続効果1件の見え方。
    ///
    /// **場に出ている情報なので両者ぶん見せてよい**(隠すのは相手の手札の中身と山札の並びだけ)。
    /// UI ではアイコンと残りターン数の表示に、CPU では脅威と猶予の判断に使う。
    ///
    /// Name は表示テキストではなく **キー**。効果テキストと同じテーブルを引く。
    /// → [[効果テキストはキー+テーブル方式]]
    /// </summary>
    public sealed class ActiveEffectStatusView
    {
        /// <summary>
        /// 効果の種類キー。**判別に使う**(CPU / ログ)。表示には DisplayName を使うこと。
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// 解決済みの表示名。**UI はこれをそのまま出す**(CardView.EffectText と同じ扱い)。
        /// テーブルに Key が無いときは "[[Key]]" が入るので、引けていないことが画面に出る。
        /// </summary>
        public string DisplayName { get; }

        /// <summary>
        /// 解決済みの中身。**UI はこれをそのまま出す**(CardView.EffectText と同じ扱い)。
        /// 「何ダメージか」などの量はここに入る。View は生の数値を持たない。
        /// </summary>
        public string DetailText { get; }

        /// <summary>誰が貼ったか。</summary>
        public BattleActor Owner { get; }

        /// <summary>残り寿命。ターン寿命なら残りターン、適用回数寿命なら残り回数。</summary>
        public int RemainingLifetime { get; }

        /// <summary>
        /// 解決済みの残り(「あと2ターン」「あと3回」)。
        ///
        /// <para>
        /// ⚠ <b><see cref="RemainingLifetime"/> だけでは単位が決まらない。</b>
        /// ターン寿命か適用回数寿命かは寿命の型が持っていて View には出ていないので、
        /// **UI 側で単位を付けられない。**だから文にして渡している。
        /// </para>
        /// </summary>
        public string RemainingText { get; }

        public bool HasReaction { get; }
        public bool HasModifier { get; }
        public bool HasFilter { get; }

        public ActiveEffectStatusView(
            string key,
            string displayName,
            string detailText,
            BattleActor owner,
            int remainingLifetime,
            string remainingText,
            bool hasReaction,
            bool hasModifier,
            bool hasFilter)
        {
            Key = key;
            DisplayName = displayName;
            DetailText = detailText;
            Owner = owner;
            RemainingLifetime = remainingLifetime;
            RemainingText = remainingText;
            HasReaction = hasReaction;
            HasModifier = hasModifier;
            HasFilter = hasFilter;
        }
    }
}
