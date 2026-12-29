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

        // #348 의사 검수: 조각(-emia · an-)을 먼저 배우고 조합(an/emia)이 나온다
        [Test]
        public void ACombinedWordWaitsForItsParts()
        {
            var book = new List<WordEntry>
            {
                new WordEntry("anemia", "an/emia", "빈혈", parts: new[] { "an", "emia" }),
                new WordEntry("an", "an-", "없는"),
                new WordEntry("emia", "-emia", "혈액"),
            };
            for (int seed = 0; seed < 30; seed++)
            {
                progress = new VocabularyProgress();
                var selector = new WordSelector(recentHistorySize: 0);
                Assert.AreNotEqual("anemia", selector.SelectNext(book, progress, T0, new Random(seed)).Id, "처음엔 조각만");
                Assert.AreNotEqual("anemia", selector.SelectNew(book, progress, new Random(seed)).Id, "호기심 물약도");
                progress.RecordAnswer("an", true, T0, rules);
                Assert.AreEqual("emia", selector.SelectNext(book, progress, T0, new Random(seed)).Id, "하나만 알면 아직");
                progress.RecordAnswer("emia", false, T0, rules);
                Assert.IsFalse(WordParts.IsKnown("emia", progress), "틀린 채로 남은 조각은 아직 모르는 것");
                Assert.AreEqual("emia", selector.SelectNext(book, progress, T0, new Random(seed)).Id, "틀린 조각부터 다시");
                progress.RecordAnswer("emia", true, T0, rules);
                Assert.AreEqual("anemia", selector.SelectNext(book, progress, T0, new Random(seed)).Id, "둘 다 알면 조합");
            }
        }

        [Test]
        public void APartThatIsNotInThisBookDoesNotBlock()
        {
            var book = new List<WordEntry> { new WordEntry("anemia", "an/emia", "빈혈", parts: new[] { "elsewhere" }) };
            Assert.AreEqual(1, WordParts.Ready(book, book, progress).Count);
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
