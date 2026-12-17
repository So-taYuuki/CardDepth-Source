using System;
using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Rule;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.CardUse.EffectProcessing
{
    internal class EffectResolutionContext
    {
        private readonly List<Formation> _operations  = new List<Formation>{};
        public IReadOnlyList<Formation> Operations => _operations;
        public BattleState BattleState { get; }
        public BattleActor BattleActor { get; }
        public FieldTopNumber FieldTopAtUse { get; }
        public DepthLevel DepthAtUse { get; }
        private readonly AnswerCursor _answerCursor;

        public EffectResolutionContext(
            BattleState battleState,
            BattleActor battleActor,
            IEnumerable<Formation> operations,
            FieldTopNumber fieldTopAtUse,
            DepthLevel depthAtUse,
            IReadOnlyList<ChoiceAnswer> answers)
            : this(
                battleState,
                battleActor,
                operations,
                fieldTopAtUse,
                depthAtUse,
                new AnswerCursor(answers))
        {
        }

        private EffectResolutionContext(
            BattleState battleState,
            BattleActor battleActor,
            IEnumerable<Formation> operations,
            FieldTopNumber fieldTopAtUse,
            DepthLevel depthAtUse,
            AnswerCursor answerCursor)
        {
            BattleState = battleState;
            BattleActor = battleActor;
            FieldTopAtUse = fieldTopAtUse;
            DepthAtUse = depthAtUse;
            _answerCursor = answerCursor;
            foreach (var formation in operations)
            {
                _operations.Add(formation);
            }
        }

        public ChoiceAnswer TakeNextAnswer() => _answerCursor.TakeNext();

        public EffectResolutionContext WithOperations(IEnumerable<Formation> operations)
        {
            return new EffectResolutionContext(
                BattleState,
                BattleActor,
                operations,
                FieldTopAtUse,
                DepthAtUse,
                _answerCursor);
        }

        private sealed class AnswerCursor
        {
            private readonly IReadOnlyDictionary<int, ChoiceAnswer> _answers;
            private int _nextRequestId = 0;

            public AnswerCursor(IReadOnlyList<ChoiceAnswer> answers)
            {
                _answers = answers.ToDictionary(a => a.RequestId);
            }

            public ChoiceAnswer TakeNext()
            {
                if (!_answers.TryGetValue(_nextRequestId, out var answer))
                    throw new InvalidOperationException(
                        $"RequestId {_nextRequestId} の Answer が存在しない（Provider の Id 付けとズレている）");
                _nextRequestId++;
                return answer;
            }
        }
    }
}
