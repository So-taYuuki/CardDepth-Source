using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.CPU;
using BattleLogic.Core.Rule;
using BattleLogic.Core.Rule.TargetNumber;
using BattleLogic.Core.Runtime.Battle.Turn.LegalAction;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;
using static System.Collections.Specialized.BitVector32;
namespace BattleLogic.Core.Battle.Turn
{
    internal class TurnFlow
    {
        private readonly TurnService _turnService;
        private readonly TargetResolutionService _targetResolutionService;
        private readonly EndPhaseService _endPhaseService;
        private readonly LegalActionProvider _legalActionProvider;
        private readonly TurnStartDrawService _turnStartDrawService;
        private readonly EncounterDefinition _encounterDefinition;
        private readonly WinJudge _winJudge;


        public TurnFlow(
            TurnService turnService,
            TargetResolutionService targetResolutionService,
            EndPhaseService endPhaseService,
            LegalActionProvider legalActionProvider,
            EncounterDefinition encounterDefinition,
            TurnStartDrawService turnStartDrawService,
            WinJudge winJudge)
        {
            _turnService = turnService;
            _targetResolutionService = targetResolutionService;
            _endPhaseService = endPhaseService;
            _legalActionProvider = legalActionProvider;
            _encounterDefinition = encounterDefinition;
            _turnStartDrawService = turnStartDrawService;
            _winJudge = winJudge;
        }

        public BattleFlowResult BeginTurn(
            BattleState battle)
        {
            battle.ActionCount.ResetCount();
            var turnDrawResult = _turnStartDrawService.Apply(battle);
            var resolutionResult = _targetResolutionService.Resolution(
                _encounterDefinition, battle);

            ActorState actorState = battle.User switch
            {
                BattleActor.Player => battle.PlayerState,
                BattleActor.Enemy => battle.EnemyState,
                _ => throw new NotImplementedException()
            };

            var regalActions = _legalActionProvider.Provide(actorState, battle);
            battle.SetLegalActionResult(regalActions);

            var beginEvent = new TurnStartedEvent(
                    battle.CurrentTurn,
                    battle.User,
                    turnDrawResult.ToList().Select(e => e.Event));
            var resolutionEvent = resolutionResult.TargetEvent;

            return new TurnStartResult(
                new BattleActionRequest(
                    battle.User,
                    resolutionResult.FinalTarget.Target,
                    regalActions.BattleActionsChoice),
                new List<BattleEvent> { beginEvent, resolutionEvent});
        }

        public BattleFlowResult SubmitAction(
            BattleActionResult result,
            BattleState battleState)
        {
            ActorState actorState = battleState.UserState();

            BattleAction selectionAction = FindSelectedAction(
                result,
                battleState.CurrentAction);

            var events = _turnService.ExecuteAction(battleState, selectionAction);

            var currentActionJudge = _winJudge.Judge(battleState);
            //アクション後に決着がついているかどうか
            if (currentActionJudge == BattleResultType.EnemyWin
                || currentActionJudge == BattleResultType.PlayerWin
                || currentActionJudge == BattleResultType.Draw)
            {
                return new ContinueAfterActionResolved(events);
            }

            //明示的なターン終了ボタンの選択かターン上限の際
            if (selectionAction is EndTurnAction )
                return new ContinueAfterActionResolved(events);

            //ターン内の使用ActionCountを減らす
            if(selectionAction is PlayCardAction) battleState.ReduceActionCount();

            var next = _legalActionProvider.Provide(actorState, battleState);
            battleState.SetLegalActionResult(next);
            return new ContinueTurnResult(
                new BattleActionRequest(
                    battleState.User,
                    battleState.CurrentTargetNumber.Target,
                    next.BattleActionsChoice),
                events);
        }

        public BattleFlowResult EndTurn(
            BattleState battleState)
        {
            //既に決着しているかの判定
            var judge = _winJudge.Judge(battleState);
            if (judge == BattleResultType.EnemyWin
                || judge == BattleResultType.PlayerWin
                || judge == BattleResultType.Draw)
            {
                return new BattleFinishedResult(new List<BattleEvent>(), judge);
            }

            //ActiveEffectなど処理
            var endResult = _endPhaseService.ResolveEndPhase(battleState);

            //終了判定
            judge = _winJudge.Judge(battleState);
            if(judge != BattleResultType.Continue)
            {
                return new BattleFinishedResult(endResult.Events, judge);
            }

            //ターン進行
            battleState.AdvanceTurn();
            battleState.SwitchUser();

            return new TurnEndedResult(endResult.Events);
        }

        private BattleAction FindSelectedAction(
            BattleActionResult actionResult,
            LegalActionProvideResult legalResult)
        {
            //外部からの回答がLegalAction内にあるか
            foreach (var legalAction in legalResult.BattleActions)
            {
                if (actionResult.ChoiceId == legalAction.ChoiceId)
                {
                    //Answerが正常であるかの検証を実装予定
                    //→（変更）switch軸で別途にそれぞれの判断メソッドを実装
                    var currentAction = CheckAnswer(
                        actionResult, 
                        legalAction,
                        legalResult.BattleActionsChoice);
                    return currentAction;
                }
            }
            throw new InvalidOperationException("そのカードは使用できません");
        }

        private BattleAction CheckAnswer(
            BattleActionResult actionResult,
            BattleAction action,
            IEnumerable<BattleActionChoice> actionChoices)
        {
            return action switch
            {
                PlayCardAction playCardAction =>
                    CheckPlayCardAnswer(
                        actionResult, playCardAction, actionChoices),
                SkillAction skillAction =>
                    CheckSkillAnswer(actionResult, skillAction),
                EndTurnAction endTurnAction =>
                    CheckEndTurnAnswer(actionResult, endTurnAction),

                _ => throw new NotImplementedException()
            };
        }
        private PlayCardAction CheckPlayCardAnswer(
            BattleActionResult actionResult,
            PlayCardAction action,
            IEnumerable<BattleActionChoice> choices)
        {
            //PlayCardAction => 回答はまだ保持していない
            //choices => 外部公開用合法手を保持し、リクエストの内容も持っている
            //BattleActionResult => 外部からの回答

            //合法手から選んだものの特定
            var choice = choices
                .FirstOrDefault(c => c.ChoiceId == actionResult.ChoiceId)
                ?? throw new InvalidOperationException();
            if(choice is not PlayCardActionChoice legalChoice)
            {
                throw new InvalidOperationException("そのChoiceIdは合法手にないです");
            }

            //回答の個数が投げかけたものと同じか
            if(actionResult.ChoiceAnswers.Count != legalChoice.Requests.Count)
            {
                throw new InvalidOperationException("回答の数がリクエスト数と合致しないです");
            }

            //Idが1対1対応しているか（重複なし）
            var requestIds = legalChoice.Requests
                .Select(c => c.Id).ToList();
            var answerIds = actionResult.ChoiceAnswers
                .Select(c => c.RequestId).ToList();
            bool isValid = 
                requestIds.Count == requestIds.Distinct().Count()
                && answerIds.Count == answerIds.Distinct().Count()
                && requestIds.ToHashSet().SetEquals(answerIds);
            if (!isValid)
            {
                throw new InvalidOperationException("回答とリクエストのIdが1対1対応していません");
            }

            //各リクエストによる確認
            var answers = actionResult.ChoiceAnswers;
            foreach (var request in legalChoice.Requests)
            {
                var answer = answers.SingleOrDefault(a => a.RequestId == request.Id)
                    ?? throw new InvalidOperationException($"RequestId {request.Id} の Answer がありません");
                if (!request.Accepts(answer))
                    throw new InvalidOperationException($"RequestId {request.Id} の Answer が不正です");
            }

            return new PlayCardAction(
                action.Actor,
                action.CardId,
                action.Result,
                action.ChoiceId,
                actionResult.ChoiceAnswers);
        }

        private SkillAction CheckSkillAnswer(
            BattleActionResult actionResult,
            SkillAction action)
        {
            if (actionResult.ChoiceAnswers.Count != 0)
            {
                throw new InvalidOperationException("SkillActionにAnswerは指定できません");
            }

            return action;
        }

        private EndTurnAction CheckEndTurnAnswer(
            BattleActionResult actionResult,
            EndTurnAction endTurnAction)
        {
            if(actionResult.ChoiceAnswers.Count != 0)
            {
                throw new InvalidOperationException("EndTurnActionにAnswerは指定できません");
            }

            return endTurnAction;
        }
    }
}