using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Runtime.Battle.ForUnity.Event;

namespace BattleLogic_sandbox.Log
{
    /// <summary>
    /// 1試合の明細ログ。BattleState は直接読まず、
    /// ヘッダは BattleView、明細は BattleFlowResult.Events からのみ書く。
    /// 出力先は TextWriter で受けるので、ファイル / コンソール / StringWriter(再現性テスト)
    /// のどれでも同じコードで書ける。
    /// </summary>
    internal sealed class BattleLogWriter
    {
        private const int IndentWidth = 2;

        private readonly TextWriter _out;

        public BattleLogWriter(TextWriter output)
        {
            _out = output;
        }

        /// <summary>
        /// 試合の頭。view を渡すと深度ルールの一覧も書く
        /// (`[DepthRule]` のイベントは誰が焚いたかしか言わないので、対応表がここに要る)。
        /// </summary>
        public void WriteMatchStart(int seed, BattleView? view = null)
        {
            _out.WriteLine($"##### match seed={seed}");
            if (view == null) { return; }
            foreach (var rule in view.DepthRules)
            {
                _out.WriteLine($"  [Rule] 深度{rule.RequiredDepth} : {rule.Text}");
            }
        }

        public void WriteMatchEnd(BattleResultType result, int turn)
        {
            _out.WriteLine($"##### result={result} turn={turn}");
            _out.WriteLine();
        }

        public void WriteFailure(int turn, string message)
        {
            _out.WriteLine($"##### FAILED at turn {turn}: {message}");
            _out.WriteLine();
        }

        /// <summary>ターン見出し。BeginTurn の後に取った BattleView を渡すこと(Target が確定済みになる)。</summary>
        public void WriteTurnHeader(BattleView view)
        {
            _out.WriteLine(
                $"=== Turn {view.Turn} / {view.CurrentActor}" +
                $" | Depth {view.Depth}" +
                $" | Target {view.CurrentTarget}" +
                $" | FieldTop {view.FieldTopNumber}" +
                $" | HP P{view.PlayerHp} E{view.EnemyHp}" +
                $" | Hand P{view.PlayerHand.Count} E{view.EnemyHand.Count}");

            // 継続効果はイベントに出ないので、ここまでログに一度も現れていなかった。
            // 表示は DisplayName(解決済み)。引けていないキーは [[key]] のまま出る。
            if (view.ActiveEffects.Count > 0)
            {
                _out.WriteLine("    継続: " + string.Join(" / ", view.ActiveEffects
                    .Select(e => $"{e.Owner} {e.DisplayName}(残り{e.RemainingLifetime})")));
            }
        }

        public void WriteEvents(IReadOnlyList<BattleEvent> events)
        {
            // 入れ子の歩き方は BattleEventTree が正本。ここは深さをインデントに使うだけ。
            foreach (var (battleEvent, depth) in BattleEventTree.Flatten(events))
            {
                WriteLine(depth, Describe(battleEvent));
            }
        }

        /// <summary>
        /// 1イベント = 1行。未対応の型は EventType だけ出して落とさない
        /// (イベントを増やしたときにログが例外で止まるのを避ける)。
        /// </summary>
        private string Describe(BattleEvent battleEvent)
        {
            switch (battleEvent)
            {
                case TurnStartedEvent e:
                    return $"[TurnStarted] {e.Actor}";

                case TargetResolvedEvent e:
                    return $"[TargetResolved] prev {e.PreviousTarget}"
                         + $" / base {e.BaseTarget} -> final {e.FinalTarget}";

                case CardPlayedEvent e:
                    return $"[CardPlayed] {e.Actor} \"{e.CardName}\" No.{e.CardNumber}"
                         + $" (id {e.CardInstanceId}){(e.IsPlaying ? "" : " <FAILED>")}";

                case SkillPlayedEvent e:
                    return $"[SkillPlayed] {e.Actor} \"{e.SkillName}\" (id {e.SkillId})"
                         + $"{(e.IsPlaying ? "" : " <FAILED>")}";

                case HpChangedEvent e:
                    return $"[Hp:{e.Kind}] {e.SourceActor} -> {e.TargetActor}"
                         + $" {e.FinalDamage} (base {e.BaseDamage})"
                         + $" hp {e.BeforeHp} -> {e.AfterHp}";

                case DrawAppliedEvent e:
                    return $"[Draw] {e.Actor} {e.DrawCount}"
                         + $"{(e.OverFlowDraw > 0 ? $" (overflow {e.OverFlowDraw})" : "")}"
                         + $" hand {e.HandCountBefore} -> {e.HandCountAfter}";

                case DiscardAppliedEvent e:
                    return $"[Discard] {e.Actor} {e.DiscardCount}"
                         + $" hand {e.HandCountBefore} -> {e.HandCountAfter}";

                case DepthChangedEvent e:
                    return $"[Depth] {e.Actor} {e.PreviousDepth} -> {e.NewDepth}";

                case ActiveEffectAddedEvent e:
                    return $"[Effect+] {e.Owner} \"{e.EffectName}\"";

                case ActiveEffectAppliedEvent e:
                    return $"[Effect*] {e.Owner} \"{e.EffectName}\"";

                case DepthEffectPlayedEvent e:
                    return $"[DepthRule] {e.Owner} \"{e.RuleName}\"";

                case ActiveEffectExpiredEvent e:
                    return $"[Effect-] {e.Owner} \"{e.EffectName}\" ({e.Reason})";

                case SkippedEffectEvent e:
                    return $"[Skipped] {e.SourceActor}";

                case TurnEndedEvent e:
                    return $"[TurnEnded] {e.Actor} | skillCD {e.SkillRemainingTurn}";

                case BattleFinishedEvent e:
                    return $"[BattleFinished] {e.ResultStatus}";

                default:
                    return $"[{battleEvent.EventType}] (未対応: {battleEvent.GetType().Name})";
            }
        }

        private void WriteLine(int depth, string text)
        {
            _out.WriteLine(new string(' ', depth * IndentWidth) + text);
        }
    }
}
