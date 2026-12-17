using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Cards;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Runtime.Battle.Turn.LegalAction;
using BattleLogic.Core.Runtime.Rule.Skill.SkillUse;
using System;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;
namespace BattleLogic.Core.Battle.Turn
{
    internal class TurnService
    {
        private readonly CardUseService _cardUseService;
        private readonly ISkillUseService _skillUseService;

        public TurnService(
            CardUseService cardUseService,
            ISkillUseService skillUseService)
        {
            _cardUseService = cardUseService;
            _skillUseService = skillUseService;
        }

        public IReadOnlyList<BattleEvent> ExecuteAction(
            BattleState battleState,
            BattleAction battleAction)
        {
            return battleAction switch
            {
                PlayCardAction playCardAction =>
                    ExecutePlayCardAction(battleState, playCardAction),
                SkillAction skillAction => 
                    ExecuteSkillAction(battleState, skillAction),
                EndTurnAction endTurnAction =>
                    ExecuteEndTurnAction(battleState, endTurnAction),
                _ => throw new NotImplementedException()

            };
        }

        private IReadOnlyList<BattleEvent> ExecutePlayCardAction(
            BattleState battleState,
            PlayCardAction playCardAction)
        {
            var cardResult = _cardUseService.UseCard(
                battleState,
                playCardAction);

            return new List<BattleEvent> { cardResult.CardEvent };
        }

        private IReadOnlyList<BattleEvent> ExecuteSkillAction(
            BattleState battleState,
            SkillAction skillAction)
        {
            var skillResult = _skillUseService
                .UseSkill(battleState, skillAction);

            var userState = battleState.UserState();
            userState.SkillState.SetCooldown();

            return new List<BattleEvent> { skillResult.SkillEvent };
        }

        private IReadOnlyList<BattleEvent> ExecuteEndTurnAction(
            BattleState battleState,
            EndTurnAction endTurnAction)
        {
            return new List<BattleEvent> { };
        }
    }
}
