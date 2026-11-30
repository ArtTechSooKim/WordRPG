using System.Collections.Generic;
using WordRPG.Items;
using WordRPG.Monsters;
using WordRPG.Words;

namespace WordRPG.Battle
{
    public enum BattleEventType
    {
        QuizAnswered, // Correct, Mastery
        SkillUsed,    // Actor, Skill, Multiplier(공격 강도 배율, 기본 1)
        SkillFailed,  // Actor, Skill (오답이라 기술이 빗나감)
        Damage,       // Actor, Target, Amount(HP 피해), Absorbed(보호막 흡수), IsCritical, ShieldBonus(보호막 추가 피해 — #239)
        Heal,         // Actor, Target, Amount, IsCritical
        Shield,       // Actor, Target, Amount, IsCritical, Turns(버틸 상대 차례 수 — #294)
        ItemUsed,     // Actor(쓴 아군), Target(받은 아군 — #294 고를 수 있음), Item, Amount(회복한 HP)
        Defeated,     // Target
        MinionsGrown, // Actor, Summoned(자라난 덩굴들) — 말줄임덩굴 기믹 (#246)
        RoundStarted, // Round
        Victory,
        Defeat,
        Combo,        // Actor, Amount(연속 정답 수) — 정답 직후, 기술 발동 전 (Combo.Label로 글자)
        Fled,         // Actor — 도망쳐서 전투가 끝남 (#53)
        FleeBlocked,  // Actor — 보스전이라 도망칠 수 없음 (차례는 그대로)
        FleeQuiz,     // Actor, Target(가장 강한 적) — 도망치려면 단어를 맞혀야 함 (#84). 이어서 CurrentQuestion
        FleeFailed,   // Actor — 도망 문제를 틀려 차례를 놓침 (#84)
        Charging,     // Actor, Skill — 힘을 모으는 기술(SkillData.ChargeTurns)이라 이번 차례는 힘만 모음, 다음 차례에 발동 (#120)
        ShieldShattered, // Actor, Target, Skill, Amount(깨진 보호막) — 보호막을 깨는 기술(#237 빈칸 울음)이 맞기 전에
        ShieldTicked, // Target, Amount(남은 보호막), Turns(남은 턴), Absorbed(이번에 사라진 보호막) — 상대 차례가 끝나 보호막이 한 턴 줄어듦 (#294)
    }

    // 전투 로직이 만들어내는 사건 기록. UI는 이 목록을 순서대로 연출만 한다
    public class BattleEvent
    {
        public BattleEventType Type { get; private set; }
        public BattleUnit Actor { get; private set; }
        public BattleUnit Target { get; private set; }
        public SkillData Skill { get; private set; }
        public ItemData Item { get; private set; }
        public int Amount { get; private set; }
        public int Absorbed { get; private set; }
        public IReadOnlyList<BattleUnit> Summoned { get; private set; } // MinionsGrown (#246)
        public int ShieldBonus { get; private set; } // 보호막이 있어서 더 들어간 피해 (#239 — Amount + Absorbed에 들어 있음)
        public bool IsCritical { get; private set; }
        public bool Correct { get; private set; }
        public MasteryChange Mastery { get; private set; }
        public int Round { get; private set; }
        public float Multiplier { get; private set; } = 1f;
        public int Turns { get; private set; } // 보호막이 버틸 남은 상대 차례 수 (Shield·ShieldTicked — #294)

        private BattleEvent(BattleEventType type) { Type = type; }

        public static BattleEvent QuizAnswered(BattleUnit actor, bool correct, MasteryChange mastery) =>
            new BattleEvent(BattleEventType.QuizAnswered) { Actor = actor, Correct = correct, Mastery = mastery };

        public static BattleEvent SkillUsed(BattleUnit actor, SkillData skill, float multiplier = 1f) =>
            new BattleEvent(BattleEventType.SkillUsed) { Actor = actor, Skill = skill, Multiplier = multiplier };

        public static BattleEvent SkillFailed(BattleUnit actor, SkillData skill) =>
            new BattleEvent(BattleEventType.SkillFailed) { Actor = actor, Skill = skill };

        public static BattleEvent Damage(BattleUnit actor, BattleUnit target, SkillData skill, int amount, int absorbed, bool critical, int shieldBonus = 0) =>
            new BattleEvent(BattleEventType.Damage)
                { Actor = actor, Target = target, Skill = skill, Amount = amount, Absorbed = absorbed, IsCritical = critical, ShieldBonus = shieldBonus };

        public static BattleEvent Heal(BattleUnit actor, BattleUnit target, SkillData skill, int amount, bool critical) =>
            new BattleEvent(BattleEventType.Heal) { Actor = actor, Target = target, Skill = skill, Amount = amount, IsCritical = critical };

        public static BattleEvent Shield(BattleUnit actor, BattleUnit target, SkillData skill, int amount, bool critical, int turns = 1) =>
            new BattleEvent(BattleEventType.Shield) { Actor = actor, Target = target, Skill = skill, Amount = amount, IsCritical = critical, Turns = turns };

        public static BattleEvent ItemUsed(BattleUnit actor, ItemData item, int healed, BattleUnit target = null) =>
            new BattleEvent(BattleEventType.ItemUsed) { Actor = actor, Target = target ?? actor, Item = item, Amount = healed };

        public static BattleEvent ShieldTicked(BattleUnit target, int remaining, int turnsLeft, int faded) =>
            new BattleEvent(BattleEventType.ShieldTicked) { Target = target, Amount = remaining, Turns = turnsLeft, Absorbed = faded };

        public static BattleEvent MinionsGrown(BattleUnit actor, IReadOnlyList<BattleUnit> summoned) =>
            new BattleEvent(BattleEventType.MinionsGrown) { Actor = actor, Summoned = summoned };

        public static BattleEvent Defeated(BattleUnit target) =>
            new BattleEvent(BattleEventType.Defeated) { Target = target };

        public static BattleEvent RoundStarted(int round) =>
            new BattleEvent(BattleEventType.RoundStarted) { Round = round };

        public static BattleEvent Combo(BattleUnit actor, int streak) =>
            new BattleEvent(BattleEventType.Combo) { Actor = actor, Amount = streak };

        public static BattleEvent Fled(BattleUnit actor) => new BattleEvent(BattleEventType.Fled) { Actor = actor };

        public static BattleEvent FleeBlocked(BattleUnit actor) => new BattleEvent(BattleEventType.FleeBlocked) { Actor = actor };

        public static BattleEvent FleeQuiz(BattleUnit actor, BattleUnit blocker) =>
            new BattleEvent(BattleEventType.FleeQuiz) { Actor = actor, Target = blocker };

        public static BattleEvent FleeFailed(BattleUnit actor) => new BattleEvent(BattleEventType.FleeFailed) { Actor = actor };

        public static BattleEvent Charging(BattleUnit actor, SkillData skill) =>
            new BattleEvent(BattleEventType.Charging) { Actor = actor, Skill = skill };

        public static BattleEvent ShieldShattered(BattleUnit actor, BattleUnit target, SkillData skill, int amount) =>
            new BattleEvent(BattleEventType.ShieldShattered) { Actor = actor, Target = target, Skill = skill, Amount = amount };


        public static BattleEvent Victory() => new BattleEvent(BattleEventType.Victory);

        public static BattleEvent Defeat() => new BattleEvent(BattleEventType.Defeat);
    }
}
