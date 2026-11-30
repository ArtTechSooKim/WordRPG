using System.Collections.Generic;
using WordRPG.Heroes;
using WordRPG.Monsters;

namespace WordRPG.Battle
{
    // 전투 중인 한 명 (주인공 또는 적 몬스터). HP는 Combatant에 직접 반영되어 전투 후에도 유지되고, 보호막만 전투 전용
    public class BattleUnit
    {
        public ICombatant Combatant { get; }
        public MonsterInstance Monster => Combatant as MonsterInstance; // 적이면 몬스터, 주인공이면 null
        public Hero Hero => Combatant as Hero;
        public Companion Companion => Combatant as Companion; // 동료 (#77)
        public bool IsPlayerSide { get; }
        public int Index { get; } // 같은 편 안에서의 위치 (UI 배치용)
        // 보호막 (#294 사용자: 보호막마다 지속 턴이 다름): 받은 보호막마다 한 겹 — 남은 양 · 남은 상대 차례 수.
        // 맞으면 곧 사라질 겹부터 깎이고, 상대 차례가 끝날 때마다 한 턴씩 줄어 0이면 사라짐 (BattleEngine.TickShields)
        private readonly List<(int amount, int turns)> shields = new List<(int, int)>();
        public int Shield
        {
            get
            {
                int total = 0;
                foreach (var layer in shields) total += layer.amount;
                return total;
            }
        }
        // 보호막이 모두 사라질 때까지 남은 상대 차례 수 (없으면 0) — 카드의 'n턴'
        public int ShieldTurnsLeft
        {
            get
            {
                int turns = 0;
                foreach (var layer in shields)
                    if (layer.amount > 0 && layer.turns > turns) turns = layer.turns;
                return turns;
            }
        }
        public bool IsSummoned { get; } // 전투 중에 자라난 적 (#246 덩굴) — 보상이 없고, 부른 보스가 쓰러지면 같이 시듦

        public string DisplayName => Combatant.DisplayName;
        public int Level => Combatant.Level;
        public int Hp => Combatant.CurrentHp;
        public int MaxHp => Combatant.Stats.MaxHp;
        public int Attack => Combatant.Stats.Attack;
        public int Defense => Combatant.Stats.Defense;
        public IReadOnlyList<SkillData> Skills => Combatant.Skills;
        public bool IsDefeated => Combatant.IsFainted;

        public BattleUnit(ICombatant combatant, bool isPlayerSide, int index, bool summoned = false)
        {
            Combatant = combatant;
            IsPlayerSide = isPlayerSide;
            Index = index;
            IsSummoned = summoned;
        }

        // 보호막이 먼저 흡수하고(곧 사라질 겹부터) 남은 만큼 HP가 깎인다
        internal void ReceiveDamage(int amount, out int hpDamage, out int absorbed)
        {
            int left = System.Math.Max(0, amount);
            absorbed = 0;
            shields.Sort((a, b) => a.turns.CompareTo(b.turns));
            for (int i = 0; i < shields.Count && left > 0; i++)
            {
                int take = System.Math.Min(left, shields[i].amount);
                shields[i] = (shields[i].amount - take, shields[i].turns);
                absorbed += take;
                left -= take;
            }
            shields.RemoveAll(layer => layer.amount <= 0);
            hpDamage = Combatant.TakeDamage(left);
        }

        internal int ReceiveHeal(int amount) => Combatant.Heal(amount);

        // turns = 버틸 상대 차례 수 (1 이상)
        internal void AddShield(int amount, int turns = 1)
        {
            if (amount > 0) shields.Add((amount, System.Math.Max(1, turns)));
        }

        // 상대 차례가 하나 끝남: 모든 겹이 한 턴씩 줄고 0이 된 겹은 사라짐. 반환 = 사라진 보호막 양
        internal int TickShields()
        {
            int faded = 0;
            for (int i = 0; i < shields.Count; i++) shields[i] = (shields[i].amount, shields[i].turns - 1);
            foreach (var layer in shields)
                if (layer.turns <= 0) faded += layer.amount;
            shields.RemoveAll(layer => layer.turns <= 0 || layer.amount <= 0);
            return faded;
        }

        internal void ClearShield() => shields.Clear();
    }
}
