using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WordRPG.Game;
using WordRPG.Heroes;
using WordRPG.Items;
using WordRPG.Monsters;
using WordRPG.Save;

namespace WordRPG.Tests
{
    // 튜토리얼(안내)을 본 기록 (#36): 본 것은 다시 안 뜨고, 세이브에 남고, [건너뛰기]는 전부 본 것으로
    public class TutorialProgressTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 10, 6, 0, 0, 0, DateTimeKind.Utc);

        [Test]
        public void MarkAndMarkAll()
        {
            var progress = new TutorialProgress();
            Assert.IsFalse(progress.Has(TutorialProgress.Field), "처음엔 아무것도 안 봄");
            progress.Mark(TutorialProgress.Quiz);
            Assert.IsTrue(progress.Has(TutorialProgress.Quiz));
            Assert.IsFalse(progress.Has(TutorialProgress.Potion));

            progress.MarkAll();
            foreach (var id in TutorialProgress.All) Assert.IsTrue(progress.Has(id), id);
            progress.Clear();
            Assert.IsFalse(progress.Seen.Any(), "다시 보기");
        }

        // #131 입장 영상을 본 기록: 세이브에 남고, 튜토리얼 다시 보기로는 지우지 않음 (다시 켤 때마다 영상이 나오지 않게)
        [Test]
        public void IntroRecordSurvivesTutorialReplay()
        {
            var progress = new TutorialProgress();
            progress.Mark(TutorialProgress.Intro);
            progress.Mark(TutorialProgress.Field);
            progress.Clear();
            Assert.IsTrue(progress.Has(TutorialProgress.Intro), "영상을 본 기록은 남음");
            Assert.IsFalse(progress.Has(TutorialProgress.Field), "안내는 다시");
            CollectionAssert.DoesNotContain(TutorialProgress.All, TutorialProgress.Intro, "다시 보기 목록이 아님");
        }

        // #316 걷기 안내는 처음 하는 사람과 [튜토리얼 다시 보기]만 — 안내 중간에 앱을 꺼서 기록이 없는 세이브도 싸워 봤으면 다시 안 뜸
        [Test]
        public void FieldGuideIsOnlyForNewPlayersOrReplay()
        {
            var progress = new TutorialProgress();
            Assert.IsTrue(progress.FieldGuideDue(0), "새 게임");
            Assert.IsFalse(progress.FieldGuideDue(12), "기록이 없어도 싸워 본 사람은 안 뜸 (1.5 (1) 사용자)");

            progress.Mark(TutorialProgress.Field);
            Assert.IsFalse(progress.FieldGuideDue(0), "본 사람");

            progress.Clear(); // [튜토리얼 다시 보기]
            Assert.IsTrue(progress.FieldGuideDue(12), "다시 보기를 누르면 하던 사람도");

            var reloaded = new TutorialProgress(progress.Seen); // 다시 켬 — 다시 보기를 누른 것은 세이브에 안 남음
            Assert.IsFalse(reloaded.FieldGuideDue(12));
            Assert.IsTrue(reloaded.FieldGuideDue(0));
        }

        // #138 1.1의 영상 기록(intro_video)은 못 열어도 남았으므로 인정하지 않음 → 1.2로 업데이트하면 한 번 더
        [Test]
        public void OldIntroRecordDoesNotCount()
        {
            Assert.AreNotEqual("intro_video", TutorialProgress.Intro);
            Assert.IsFalse(new TutorialProgress(new[] { "intro_video" }).Has(TutorialProgress.Intro));
        }

        [Test]
        public void SeenTutorialsSurviveSaveAndOldSavesStartEmpty()
        {
            var quill = TestData.Relic("relic_quill", TestData.Skill("splash", SkillKind.Damage, SkillTarget.AllEnemies, 14),
                new MonsterStats(0, 4, 0));
            var heroData = TestData.Hero(new MonsterStats(60, 14, 10), quill);
            var database = ScriptableObject.CreateInstance<GameDatabase>();
            database.ReplaceContents(new MonsterSpecies[0], new ItemData[0], null, new[] { quill });

            var session = GameSession.NewGame(heroData);
            session.Tutorials.Mark(TutorialProgress.Field);
            session.Tutorials.Mark(TutorialProgress.Intensity);
            session.Tutorials.Mark(TutorialProgress.Intro);
            var json = session.ToSaveData(T0).ToJson();
            var loaded = GameSession.FromSaveData(SaveData.FromJson(json), database, heroData);
            Assert.IsTrue(loaded.Tutorials.Has(TutorialProgress.Intro), "영상을 본 기록 (#131)");
            Assert.IsTrue(loaded.Tutorials.Has(TutorialProgress.Field));
            Assert.IsTrue(loaded.Tutorials.Has(TutorialProgress.Intensity));
            Assert.IsFalse(loaded.Tutorials.Has(TutorialProgress.Potion));

            // 튜토리얼이 생기기 전 세이브(필드 없음)는 아무것도 안 본 것으로 → 한 번씩 보여 준다
            string oldJson = json.Replace("\"tutorials\"", "\"oldUnknownField\"");
            var old = GameSession.FromSaveData(SaveData.FromJson(oldJson), database, heroData);
            Assert.IsFalse(old.Tutorials.Seen.Any());
        }
    }
}
