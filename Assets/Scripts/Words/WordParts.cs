using System.Collections.Generic;

namespace WordRPG.Words
{
    // 조각을 먼저, 조합은 나중에 (#348 의사 검수): 'an/emia'(빈혈)는 'a-, an-'(없는)과 '-emia'(혈액)를 알아야 새 단어로 나온다.
    // 조각 = WordEntry.Parts (단어 CSV의 parts 열). 조각끼리·조각이 없는 단어는 언제나 무작위
    public static class WordParts
    {
        // 새 단어 후보 가운데 지금 나와도 되는 것. 하나도 없으면 빈 목록 (부르는 쪽이 정함)
        public static List<WordEntry> Ready(IReadOnlyList<WordEntry> fresh, IReadOnlyList<WordEntry> book, VocabularyProgress progress)
        {
            HashSet<string> unknown = null; // 이 단어장에 있는데 아직 모르는 단어
            var ready = new List<WordEntry>();
            foreach (var word in fresh)
            {
                bool blocked = false;
                if (word.Parts.Count > 0)
                {
                    unknown ??= Unknown(book, progress);
                    foreach (var part in word.Parts) blocked |= unknown.Contains(part);
                }
                if (!blocked) ready.Add(word);
            }
            return ready;
        }

        // 만난 적이 있고, 틀린 채로 남아 있지 않으면 아는 것
        public static bool IsKnown(string wordId, VocabularyProgress progress)
        {
            var p = progress.Find(wordId);
            return p != null && p.Level != MasteryLevel.New && !p.InWrongNote;
        }

        // 다른 단어장에만 있는 조각은 막지 않는다 (여기서는 배울 수 없어서 영영 안 나오게 됨)
        private static HashSet<string> Unknown(IReadOnlyList<WordEntry> book, VocabularyProgress progress)
        {
            var ids = new HashSet<string>();
            foreach (var word in book) if (!IsKnown(word.Id, progress)) ids.Add(word.Id);
            return ids;
        }
    }
}
