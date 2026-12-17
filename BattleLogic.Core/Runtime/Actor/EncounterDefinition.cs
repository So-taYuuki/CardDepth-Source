using BattleLogic.Core.Cards;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Rule.TargetNumber;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Rule.Skill;
using BattleLogic.Core.Battle.ForUnity.Factory.CardFactory;
using BattleLogic.Core.Runtime.Rule;
using BattleLogic.Core.Runtime.Battle.Turn.TurnActionCount;

namespace BattleLogic.Core.Actor
{
    /// <summary>
    /// エンカウント1種類ぶんの**不変**な定義。
    ///
    /// 2026-08-24: BattleContext(乱数) をここから外した。
    /// 乱数は局面の一部なので BattleState が持つ。ここに置いたままだと、
    /// 複製した局面からも encounterDefinition 経由で本番の乱数に手が届いてしまい、
    /// 「複製したのに本番の山札の並びが変わる」という壊れ方をする。
    /// </summary>
    internal class EncounterDefinition
    {
        private readonly TargetNumber _baseTarget;
        private readonly DepthLevel _initialDepth;
        private readonly CardInstance _initialFieldTop;
        private readonly DepthRuleSets _depthRules;
        private readonly string _enemySkillId;
        private readonly string _deckId;
        private readonly HandLimit _handLimit;
        private readonly ActionCountDefinition _actionCountLimit;
        private readonly int _turnStartDrawCount;

        public TargetNumber BaseTarget => _baseTarget;
        public DepthLevel InitialDepth => _initialDepth;
        public CardInstance InitialFieldTop => _initialFieldTop;
        public DepthRuleSets DepthRules => _depthRules;
        public string EnemySkillId => _enemySkillId;
        public string DeckId => _deckId;
        public HandLimit HandLimit => _handLimit;
        public ActionCountDefinition ActionCountLimit => _actionCountLimit;
        public int TurnStartDrawCount => _turnStartDrawCount;

        public EncounterDefinition(
            TargetNumber baseTarget, 
            DepthLevel initialDepth, 
            CardInstance initialFieldTop, 
            DepthRuleSets depthRules, 
            string enemySkillId,
            string deckId,
            HandLimit handLimit,
            ActionCountDefinition actionCountLimit,
            int turnStartDrawCount)
        {
            _baseTarget = baseTarget;
            _initialDepth = initialDepth;
            _initialFieldTop = initialFieldTop;
            _depthRules = depthRules;
            _enemySkillId = enemySkillId;
            _deckId = deckId;
            _handLimit = handLimit;
            _actionCountLimit = actionCountLimit;
            _turnStartDrawCount = turnStartDrawCount;
        }
    }
}
