using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Rule.Skill;

namespace BattleLogic.Core.Battle.Turn
{
    internal abstract class BattleAction
    {
        public BattleActor Actor { get; }
        public int ChoiceId { get; }
        public BattleAction(BattleActor actor, int choiceId)
        {
            Actor = actor;
            ChoiceId = choiceId;
        }
    }

    internal sealed class PlayCardAction : BattleAction
    {
        //個体番号で管理してオブジェクト参照を引きずらない
        public CardInstanceId CardId { get; }
        public EstablishmentResult Result { get; }
        public IReadOnlyList<ChoiceAnswer> Answers { get; }
        public PlayCardAction(
            BattleActor actor,
            CardInstanceId cardId,
            EstablishmentResult result,
            int choiceId,
            IEnumerable<ChoiceAnswer> answers)
            : base(actor, choiceId)
        {
            CardId = cardId;
            Result = result;
            Answers = answers.ToList();
        }
    }

    internal sealed class SkillAction : BattleAction
    {
        public SkillDefinition SkillDefinition { get; }
        public SkillAction(
            BattleActor actor,
            SkillDefinition skillDefinition,
            int choiceId)
            : base(actor, choiceId)
        {
            SkillDefinition = skillDefinition;
        }
    }

    internal sealed class EndTurnAction : BattleAction
    {
        public EndTurnAction(BattleActor actor, int choiceId)
            : base(actor, choiceId) { }
    }
}
