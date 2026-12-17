using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Cards;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BattleLogic.Core.Cards.Effects;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.CardUse.EffectApplyResult
{
    internal class DrawApplyResult : EffectResult
    {
        private DrawCalculationContext _drawContext;
        private List<CardInstance> _drawnCards;
        private List<CardInstance> _overFlowedCards;
        public DrawCalculationContext DrawContext => _drawContext;
        public IReadOnlyList<CardInstance> DrawnCards => _drawnCards;
        public IReadOnlyList<CardInstance> OverFlowedCards => _overFlowedCards;
        private DrawCalculationResult _calculationResult;
        public DrawCalculationResult CalculationResult => _calculationResult;
        
        public int DrawnCount => _drawnCards.Count;
        public int FailedCount => CalculationResult.FinalDrawCount.DrawValue - DrawnCount;
        public bool IsComplete => FailedCount == 0;
        public bool IsDrawnAny => DrawnCount > 0;
        public DrawAppliedEvent DrawEvent { get; }
        public DrawApplyResult(
            DrawCalculationContext drawContext,
            IEnumerable<CardInstance> drawnCards,
            IEnumerable<CardInstance> overFlowedCards,
            DrawCalculationResult calculationResult,
            DrawAppliedEvent drawEvent,
            IEnumerable<EffectDefinition> followUps)
        : base(drawEvent, followUps)
        {
            _drawContext = drawContext;
            _drawnCards = drawnCards.ToList();
            _overFlowedCards = overFlowedCards.ToList();
            _calculationResult = calculationResult;
            DrawEvent = drawEvent;
        }

        public override string ToLogText()
        {
            var builder = new StringBuilder();

            builder.AppendLine($"DrawRequest: {CalculationResult.BaseDrawCount.DrawValue}");
            builder.AppendLine($"Target: {DrawContext.DrawEffect.Target}");
            builder.AppendLine($"FinalDrawCount: {CalculationResult.FinalDrawCount.DrawValue}");
            builder.AppendLine($"DrawnCount: {DrawnCount}");
            builder.AppendLine($"FailedCount: {FailedCount}");
            builder.AppendLine($"IsComplete: {IsComplete}");

            if(_drawnCards.Count == 0)
            {
                builder.AppendLine("DrawnCards: None");
                return builder.ToString();
            }

            builder.AppendLine("DrawnCards:");
            foreach (CardInstance card in _drawnCards)
            {
                builder.AppendLine($" - {ToCardLogText(card)}");
            }
            return builder.ToString();
        }

        private string ToCardLogText(CardInstance cardInstance)
        {
            return $"{cardInstance.CardDefinition.CardName} / Number: {cardInstance.CardDefinition.Number.ID}";
        }
    }
}
