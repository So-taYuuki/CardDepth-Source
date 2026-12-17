using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Rule.TargetNumber;
using System;
using System.Collections.Generic;
using System.Text;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;
using BattleLogic.Core.Depth;

namespace BattleLogic.Core.Battle.ForUnity
{
    public class BattleFacade
    {
        private readonly BattleState _battleState;
        private readonly TurnFlow _turnFlow;
        private readonly DepthRuleSets _depthRuleSets;
        private readonly BattleViewFactory _battleViewFactory;
        private  BattlePhase _battlePhase;
        internal BattleFacade(
            BattleState battleState,
            TurnFlow turnFlow,
            BattlePhase battlePhase,
            DepthRuleSets depthRuleSets)
        {
            _battleState = battleState;
            _turnFlow = turnFlow;
            _battlePhase = battlePhase;
            _depthRuleSets = depthRuleSets;
            _battleViewFactory = new BattleViewFactory(depthRuleSets);
        }

        /// <summary>
        /// 探索用の直読み口。**CreateView を経由せずに CpuKnowledge を組むため**にある。
        /// CreateView は場の堆積ぶんまで CardView を作るので、葉ごとに呼ぶと重い。
        /// 情報ポリシーの門は CpuKnowledge 側にあるので、ここが internal でも線は動かない。
        /// </summary>
        internal BattleState State => _battleState;

        /// <summary>
        /// 局面を複製した Facade を返す。**探索用**。
        ///
        /// TurnFlow は共有でよい。サービス群は BattleState を引数で受け取る形になっていて、
        /// フィールドで抱え込んでいないため状態を持たない(唯一の例外がこの Facade 自身)。
        /// フェイズも複製するので、複製元がどのフェイズに居ても続きから打てる。
        /// </summary>
        internal BattleFacade CloneForSearch()
        {
            return new BattleFacade(_battleState.Clone(), _turnFlow, _battlePhase, _depthRuleSets);
        }

        public BattleView CreateView()
        {
            return _battleViewFactory.Create(_battleState);
        }

        public BattleFlowResult BeginTurn()
        {
            Guard(BattlePhase.TurnStart);
            return Apply(_turnFlow.BeginTurn(_battleState));
        }
        
        public BattleFlowResult SubmitAction(BattleActionResult result)
        {
            Guard(BattlePhase.WaitingAction);
            return Apply(_turnFlow.SubmitAction(result, _battleState));
        }

        public BattleFlowResult EndTurn()
        {
            Guard(BattlePhase.EndPhase);
            return Apply(_turnFlow.EndTurn(_battleState));
        }

        //受け取ったResultからFacade内のPhaseを更新
        private BattleFlowResult Apply(BattleFlowResult result)
        {
            _battlePhase = result switch
            {
                TurnStartResult => BattlePhase.WaitingAction,
                ContinueTurnResult => BattlePhase.WaitingAction,
                ContinueAfterActionResolved => BattlePhase.EndPhase,
                TurnEndedResult => BattlePhase.TurnStart,
                BattleFinishedResult => BattlePhase.BattleEnd,
                _ => throw new NotImplementedException("未対応のBattleFlowResult")
            };
            return result;
        }
        private void Guard(BattlePhase phase)
        {
            if(phase != _battlePhase)
            {
                throw new InvalidOperationException("不正なPhase対応");
            }
            return;
        }
    }
}
