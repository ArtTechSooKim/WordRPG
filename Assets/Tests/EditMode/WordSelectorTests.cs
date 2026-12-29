using System;
using System.Collections.Generic;
using NUnit.Framework;
using WordRPG.Words;

namespace WordRPG.Tests
{
    public class WordSelectorTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        private List<WordEntry> words;
        private VocabularyProgress progress;
        private MasteryRules rules;

        [SetUp]
        public void SetUp()
        {
            words = TestData.SampleWords();
            progress = new VocabularyProgress();
            rules = new MasteryRules();
        }

        [Test]
        public void WrongNoteWordComesFirst()
        {
            progress.RecordAnswer("budget", false, T0, rules);
            var selector = new WordSelector();

            var picked = selector.SelectNext(words, progress, T0.AddSeconds(1), new Random(1));

            Assert.AreEqual("budget", picked.Id);
        }

        [Test]
        public void DueReviewComesBeforeNewWords()
        {
            progress.RecordAnswer("submit", true, T0, rules);
            var selector = new WordSelector();
            var later = T0 + rules.GetReviewInterval(MasteryLevel.Learning);

            var picked = selector.SelectNext(words, progress, later, new Random(1));

            Assert.AreEqual("submit", picked.Id);
        }

        [Test]
        public void RecentWordsAreNotRepeated()
        {
            var selector = new WordSelector(recentHistorySize: 4);
            var rng = new Random(7);
            var seen = new List<string>();

            for (int i = 0; i < 5; i++)
            {
                var picked = selector.SelectNext(words, progress, T0, rng);
                CollectionAssert.DoesNotContain(seen, picked.Id);
                seen.Add(picked.Id);
                progress.RecordAnswer(picked.Id, true, T0, rules);
            }
        }

        [Test]
        public void StopsIntroducingNewWordsWhenTooManyAreBeingLearned()
        {
            progress.RecordAnswer("abandon", true, T0, rules);
            progress.RecordAnswer("budget", true, T0, rules);
            var selector = new WordSelector(recentHistorySize: 0, maxWordsInLearning: 2);

            var picked = selector.SelectNext(words, progress, T0.AddSeconds(1), new Random(3));

            CollectionAssert.Contains(new[] { "abandon", "budget" }, picked.Id);
        }

        // #349 의사 검수: 조각 하나를 알면 그 조각이 든 단어가 바로 이어지고, 조각을 하나도 모르는 조합은 안 나옴
        private static List<WordEntry> PartBook() => new List<WordEntry>
        {
            new WordEntry("anuria", "an/uria", "무뇨", parts: new[] { "an", "uria" }),
            new WordEntry("polyuria", "poly/uria", "다뇨증", parts: new[] { "uria" }),
            new WordEntry("endocardium", "endo/cardium", "심내막", parts: new[] { "endo" }),
            new WordEntry("an", "an-", "없는"),
            new WordEntry("uria", "-uria", "소변"),
            new WordEntry("endo", "endo-", "안"),
        };

        [Test]
        public void ANewPieceIsFollowedByAWordMadeOfIt()
        {
            var book = PartBook();
            for (int seed = 0; seed < 30; seed++)
            {
                progress = new VocabularyProgress();
                var rng = new Random(seed);
                var selector = new WordSelector(recentHistorySize: 0);
                CollectionAssert.Contains(new[] { "an", "uria", "endo" }, selector.SelectNext(book, progress, T0, rng).Id, "처음엔 조각만");
                CollectionAssert.Contains(new[] { "an", "uria", "endo" }, selector.SelectNew(book, progress, rng).Id, "호기심 물약도");

                progress.RecordAnswer("an", true, T0, rules);
                Assert.AreEqual("anuria", selector.SelectNext(book, progress, T0.AddDays(9), rng).Id, "an-만 알아도 무뇨, 복습보다 먼저");
                Assert.AreEqual("anuria", selector.SelectNew(book, progress, rng).Id);
                progress.RecordAnswer("endo", true, T0.AddSeconds(5), rules);
                Assert.AreEqual("endocardium", selector.SelectNew(book, progress, rng).Id, "가장 최근 조각부터");
            }
        }

        [Test]
        public void AWrongPieceIsAskedAgainBeforeItsWords()
        {
            var book = PartBook();
            progress.RecordAnswer("endo", false, T0, rules);
            Assert.IsFalse(WordParts.IsKnown("endo", progress));
            Assert.IsFalse(WordParts.IsUnlocked(book[2], book, progress));
            var selector = new WordSelector(recentHistorySize: 0);
            Assert.AreEqual("endo", selector.SelectNext(book, progress, T0, new Random(1)).Id);
            progress.RecordAnswer("endo", true, T0, rules);
            Assert.AreEqual("endocardium", selector.SelectNext(book, progress, T0, new Random(1)).Id);
        }

        [Test]
        public void UnlockedWordsAndNewPiecesAreMixed()
        {
            var book = PartBook();
            progress.RecordAnswer("uria", true, T0, rules);
            progress.RecordAnswer("polyuria", true, T0, rules); // -uria의 단어를 하나 만남 → 이어 줄 것은 없음
            int pieces = 0, rng0 = 300;
            for (int seed = 0; seed < rng0; seed++)
            {
                var id = new WordSelector().SelectNew(book, progress, new Random(seed)).Id;
                Assert.AreNotEqual("endocardium", id, "endo-를 모르면 안 나옴");
                if (id != "anuria") pieces++;
            }
            Assert.That(pieces, Is.InRange(60, 140), "세 번에 한 번쯤 새 조각");
        }

        [Test]
        public void APartThatIsNotInThisBookDoesNotBlock()
        {
            var book = new List<WordEntry> { new WordEntry("anemia", "an/emia", "빈혈", parts: new[] { "elsewhere" }) };
            Assert.IsTrue(WordParts.IsUnlocked(book[0], book, progress));
        }

        [Test]
        public void TinyPoolStillReturnsAWord()
        {
            var single = new List<WordEntry> { words[0] };
            var selector = new WordSelector(recentHistorySize: 4);
            var rng = new Random(1);

            Assert.AreEqual("abandon", selector.SelectNext(single, progress, T0, rng).Id);
            Assert.AreEqual("abandon", selector.SelectNext(single, progress, T0, rng).Id);
        }
    }
}
