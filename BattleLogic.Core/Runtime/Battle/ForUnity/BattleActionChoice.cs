using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.Rule.Skill;

namespace BattleLogic.Core.Battle.ForUnity
{
    //Unityに公開する用のBattleAction
    public abstract class BattleActionChoice
    {
        public BattleActor Actor { get; }
        public int ChoiceId { get; }

        protected BattleActionChoice(
            BattleActor actor, int choiceId)
        {
            Actor = actor;
            ChoiceId = choiceId;
        }
    }

    public sealed class PlayCardActionChoice : BattleActionChoice
    {
        public CardInstanceId CardId { get; }
        public string CardName { get; }
        public IReadOnlyList<ChoiceRequest> Requests { get; }

        public PlayCardActionChoice(
            BattleActor actor,
            CardInstanceId cardId,
            string cardName,
            int choiceId,
            IEnumerable<ChoiceRequest> requests)
            : base(actor, choiceId)
        {
            CardId = cardId;
            CardName = cardName;
            Requests = requests.ToList();
        }
    }

    public sealed class SkillActionChoice : BattleActionChoice
    {
        public SkillId SkillId { get; }
        public string SkillName { get; }

        public SkillActionChoice(
            BattleActor actor,
            SkillId skillId,
            string skillName,
            int choiceId)
            : base(actor, choiceId)
        {
            SkillId = skillId;
            SkillName = skillName;
        }
    }

    public sealed class EndTurnActionChoice : BattleActionChoice
    {
        public EndTurnActionChoice(
            BattleActor actor,
            int choiceId)
            : base(actor, choiceId)
        {}
    }
}
