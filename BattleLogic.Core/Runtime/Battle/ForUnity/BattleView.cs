using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity
{
    public class BattleView
    {
        public int Turn { get; }
        public int Depth { get; }
        public int CurrentTarget { get; }
        public int FieldTopNumber { get; }
        public int PlayerHp { get; }
        public int MaxPlayerHp { get; }
        public int EnemyHp { get; }
        public int MaxEnemyHp { get; }
        public int CardPlaysLeft { get; }
        public BattleActor CurrentActor { get; }
        public IReadOnlyList<CardView> PlayerHand { get; }
        public IReadOnlyList<CardView> EnemyHand { get; }
        public IReadOnlyList<CardView> FieldCards { get; }
        public IReadOnlyList<DepthRuleView> DepthRules { get; }
        public int DeckCount { get; }
        public int PlayerSkillCD { get; }
        public int EnemySkillCD { get; }
        public bool[] DepthReached { get; }
        public bool[] DepthPlayerBreakThrough { get; }
        public bool[] DepthEnemyBreakThrough { get; }

        /// <summary>場に効いている継続効果。両者ぶん。場に出ている情報なので見せてよい。</summary>
        public IReadOnlyList<ActiveEffectStatusView> ActiveEffects { get; }


        public BattleView(
            int turn,
            int depth,
            int currentTarget,
            int fieldTopNumber,
            int playerHp,
            int maxPlayerHp,
            int enemyHp,
            int maxEnemyHp,
            int cardPlaysLeft,
            BattleActor currentActor,
            IEnumerable<CardView> playerHand,
            IEnumerable<CardView> enemyHand,
            IEnumerable<CardView> fieldCards,
            IEnumerable<DepthRuleView> depthRules,
            int deckCount,
            int playerSkillCD,
            int enemySkillCD,
            bool[] depthReached,
            bool[] depthPlayerBreakThrough,
            bool[] depthEnemyBreakThrough,
            IEnumerable<ActiveEffectStatusView> activeEffects)
        {
            Turn = turn;
            Depth = depth;
            CurrentTarget = currentTarget;
            FieldTopNumber = fieldTopNumber;
            PlayerHp = playerHp;
            MaxPlayerHp = maxPlayerHp;
            EnemyHp = enemyHp;
            MaxEnemyHp = maxEnemyHp;
            CardPlaysLeft = cardPlaysLeft;
            CurrentActor = currentActor;
            PlayerHand = playerHand.ToList();
            EnemyHand = enemyHand.ToList();
            FieldCards = fieldCards.ToList();
            DepthRules = depthRules.ToList();
            DeckCount = deckCount;
            PlayerSkillCD = playerSkillCD;
            EnemySkillCD = enemySkillCD;
            DepthReached = depthReached;
            DepthPlayerBreakThrough = depthPlayerBreakThrough;
            DepthEnemyBreakThrough = depthEnemyBreakThrough;
            ActiveEffects = activeEffects == null
                ? (IReadOnlyList<ActiveEffectStatusView>)new List<ActiveEffectStatusView>()
                : activeEffects.ToList();
        }
    }
}
