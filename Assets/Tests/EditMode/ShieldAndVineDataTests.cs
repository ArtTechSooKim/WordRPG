using System.Linq;
using NUnit.Framework;
using UnityEditor;
using WordRPG.Battle;
using WordRPG.Heroes;
using WordRPG.Monsters;

namespace WordRPG.Tests
{
    // #294 사용자: 보호막마다 지속 턴이 다르게 · 말줄임덩굴의 덩굴이 유의미한 피해(평타 60)
    public class ShieldAndVineDataTests
    {
        private static SkillData[] AllSkills() =>
            AssetDatabase.FindAssets("t:SkillData", new[] { "Assets/Data/Skills" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<SkillData>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();

        // 보호막 기술은 모두 지속 턴을 직접 정해 둠 (0이면 1로 보지만, 새 보호막 기술을 만들고 잊지 않게 — SampleDataBuilder.ShieldTurnsById)
        [Test]
        public void EveryGuardSkillSetsItsOwnTurns()
        {
            var guards = AllSkills().Where(s => s.Kind == SkillKind.Guard).ToList();
            Assert.IsNotEmpty(guards);
            foreach (var skill in guards)
            {
                int raw = new SerializedObject(skill).FindProperty("shieldTurns").intValue;
                Assert.Greater(raw, 0, $"{skill.SkillId}: 보호막 지속 턴 (SampleDataBuilder.ShieldTurnsById)");
                Assert.LessOrEqual(raw, 4, $"{skill.SkillId}: 너무 길면 예전처럼 '전투 내내'가 됨");
            }
            Assert.GreaterOrEqual(guards.Select(s => s.ShieldTurns).Distinct().Count(), 2, "보호막마다 다르게 (사용자) — 모두 같은 턴이면 안 됨");
        }

        // #304 사용자가 정한 턴 (1.5): 백과사전·피리 보호막을 줄임 — 초안(3·4·2·3)으로 되돌아가지 않게
        [TestCase("shell_book_shield", 1)]
        [TestCase("tortoise_encyclo_wall", 2)]
        [TestCase("flute_echo_veil", 1)]
        [TestCase("flute_echo_wall", 2)]
        public void ShieldTurnsAsTheUserSet(string skillId, int turns)
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillData>($"Assets/Data/Skills/{skillId}.asset");
            Assert.IsNotNull(skill, skillId);
            Assert.AreEqual(turns, skill.ShieldTurns, skillId);
        }

        // 각성한 보호막은 원래 보호막보다 짧지 않음 (각성이 손해가 되지 않게)
        [Test]
        public void AwakenedGuardsLastAtLeastAsLong()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:RelicData", new[] { "Assets/Data/Relics" }))
            {
                var relic = AssetDatabase.LoadAssetAtPath<RelicData>(AssetDatabase.GUIDToAssetPath(guid));
                if (relic.Skill == null || relic.AwakenedSkill == null || relic.Skill.Kind != SkillKind.Guard) continue;
                Assert.GreaterOrEqual(relic.AwakenedSkill.ShieldTurns, relic.Skill.ShieldTurns, relic.RelicId);
            }
        }

        // 덩굴 한 대 ≈ 60 — 동굴 보스 앞 주인공(Lv23~27: 방어 54 + 조롱박 3 ~ 60 + 조롱박 6) 기준
        [Test]
        public void TheVineMinionHitsForAbout60()
        {
            var vine = AssetDatabase.LoadAssetAtPath<MonsterSpecies>("Assets/Data/Monsters/vine_minion.asset");
            var boss = AssetDatabase.LoadAssetAtPath<MonsterSpecies>("Assets/Data/Monsters/boss_ellipsis_vine.asset");
            Assert.AreSame(vine, boss.Minion);
            var minion = new MonsterInstance(vine, boss.MinionLevel);
            var tap = vine.Skills.Single(s => s.Kind == SkillKind.Damage);
            foreach (int defense in new[] { 57, 62, 66 })
            {
                int hit = BattleFormulas.ExpectedDamage(tap.Power, minion.Stats.Attack, defense);
                Assert.That(hit, Is.InRange(55, 70), $"방어 {defense}: 덩굴 한 대 {hit}");
            }
            Assert.AreEqual(50, minion.Stats.MaxHp, "HP는 그대로 — 광역 한 번에 쓸리게 (#246)");
            Assert.AreEqual(0, vine.ExpReward, "보상 없음 그대로");
        }
    }
}
