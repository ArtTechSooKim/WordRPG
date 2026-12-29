using System;
using System.Collections.Generic;

namespace WordRPG.Words
{
    // 새 단어를 조각에서 조합으로 이어 준다 (#348·#349 의사 검수, 의학 용어):
    //  1. 조합 단어(an/uria)는 조각(an- · -uria) 가운데 하나라도 알아야 나온다
    //  2. 새 조각을 알게 되면 바로 다음 새 단어는 그 조각이 든 단어 (endo- → endo/cardium)
    //  3. 그다음엔 해금된 단어들이 나오고, 사이사이(NewPieceChance) 새 조각이 섞인다
    // 조각 = WordEntry.Parts (단어 CSV의 parts 열). 조각이 없는 단어장(수능·비즈니스)은 모두 무작위 그대로
    public static class WordParts
    {
        public const double NewPieceChance = 1.0 / 3.0;

        // 만난 적이 있고, 틀린 채로 남아 있지 않으면 아는 것
        public static bool IsKnown(string wordId, VocabularyProgress progress)
        {
            var p = progress.Find(wordId);
            return p != null && p.Level != MasteryLevel.New && !p.InWrongNote;
        }

        // 지금 새 단어로 나와도 되는지. 조각이 모두 다른 단어장에만 있고 모르면 여기서 배울 수 없으니 막지 않는다
        public static bool IsUnlocked(WordEntry word, IReadOnlyList<WordEntry> book, VocabularyProgress progress)
        {
            if (word.Parts.Count == 0) return true;
            foreach (var part in word.Parts) if (IsKnown(part, progress)) return true;
            foreach (var other in book)
                foreach (var part in word.Parts) if (other.Id == part) return false;
            return true;
        }

        // 다음 새 단어 (fresh = 아직 안 만난 후보). 후보가 없거나 모두 잠겨 있으면 null (틀린 조각을 다시 맞히면 풀림)
        public static WordEntry PickNew(IReadOnlyList<WordEntry> fresh, IReadOnlyList<WordEntry> book, VocabularyProgress progress, Random rng)
        {
            if (fresh.Count == 0) return null;
            var next = FollowUp(fresh, book, progress, rng);
            if (next != null) return next;

            var starts = new List<WordEntry>();   // 새 조각 · 조각이 없는 단어
            var unlocked = new List<WordEntry>(); // 해금된 조합
            foreach (var word in fresh)
            {
                if (word.Parts.Count == 0) starts.Add(word);
                else if (IsUnlocked(word, book, progress)) unlocked.Add(word);
            }
            if (starts.Count == 0 && unlocked.Count == 0) return null;
            var pool = unlocked.Count == 0 ? starts
                : starts.Count == 0 ? unlocked
                : rng.NextDouble() < NewPieceChance ? starts : unlocked;
            return pool[rng.Next(pool.Count)];
        }

        // 알게 됐는데 아직 그 조각이 든 단어를 하나도 못 만난 조각이 있으면 (가장 최근 것부터) 그 단어. 없으면 null
        public static WordEntry FollowUp(IReadOnlyList<WordEntry> fresh, IReadOnlyList<WordEntry> book, VocabularyProgress progress, Random rng)
        {
            Dictionary<string, List<WordEntry>> byPart = null;
            foreach (var word in fresh)
                foreach (var part in word.Parts)
                {
                    byPart ??= new Dictionary<string, List<WordEntry>>();
                    if (!byPart.TryGetValue(part, out var list)) byPart[part] = list = new List<WordEntry>();
                    list.Add(word);
                }
            if (byPart == null) return null;

            foreach (var word in book) // 이미 그 조각이 든 단어를 만난 조각은 빼기
                if (word.Parts.Count > 0 && progress.GetLevel(word.Id) != MasteryLevel.New)
                    foreach (var part in word.Parts) byPart.Remove(part);

            List<WordEntry> best = null;
            var latest = DateTime.MinValue;
            foreach (var piece in book)
            {
                if (!byPart.TryGetValue(piece.Id, out var words) || !IsKnown(piece.Id, progress)) continue;
                var met = progress.Find(piece.Id).DiscoveredUtc ?? DateTime.MinValue;
                if (best != null && met <= latest) continue;
                best = words;
                latest = met;
            }
            return best?[rng.Next(best.Count)];
        }
    }
}
