using System.Collections.Generic;

namespace WordRPG.Game
{
    // 업데이트 안내 한 개: 타이틀에서 한 번 뜨는 창의 제목·설명
    public class UpdateNotice
    {
        public string Id { get; }
        public string Title { get; }
        public string Message { get; }
        // 메일함에도 남길 때 그 메일 id (#286 사용자: 안내 창을 닫아도 메일함에서 다시 읽게). 비우면 창만. 세이브에 적히니 출시 뒤 바꾸지 말 것
        public string MailId { get; }

        public UpdateNotice(string id, string title, string message, string mailId = null)
        {
            Id = id;
            Title = title;
            Message = message;
            MailId = mailId;
        }
    }

    // 업데이트 안내 (#115, 사용자 결정): 앱을 업데이트한 사람만 처음 켤 때 타이틀에서 한 번 보는 창 (Figma '타이틀 — 업데이트 안내 (#115)').
    // 본 안내 id는 세이브에 (튜토리얼과 따로 — [튜토리얼 다시 보기]로 다시 뜨지 않음). 예전 세이브엔 없음 → 아직 안 본 것.
    // 새 게임은 지금 있는 안내를 모두 본 것으로 시작 → 새로 설치한 사람에겐 안 뜸. 새 업데이트 안내는 All 맨 뒤에 더한다
    public class UpdateNotices
    {
        // 1.2: 정글 강 가운데 섬의 동굴 입구가 열림 (문구 = 사용자가 정한 그대로)
        public static readonly UpdateNotice Cave = new UpdateNotice("update_1_2_cave",
            "업데이트 해주셔서 감사합니다", "새로운 지역 동굴이 열렸습니다!\n숲 지역에 있는 동굴을 찾아보세요!");

        // 1.3: 말을 잃어 가는 사람들 (#213, 사용자: 짧게). 누군가의 기록은 이스터에그라 쓰지 않음, AI 곡은 권리 답에 따라 빠질 수 있어 쓰지 않음
        public static readonly UpdateNotice People = new UpdateNotice("update_1_3_people",
            "업데이트 해주셔서 감사합니다", "말을 잃어 가는 사람들이 나타났습니다!\n만나면 말을 걸어 보세요!");

        // 1.4: 처음 시작할 때 외울 단어장 고르기 (#273). 하던 모험은 수능·내신 그대로 (고르기는 새 게임에서 한 번 — 사용자 결정)
        public static readonly UpdateNotice Courses = new UpdateNotice("update_1_4_courses",
            "1.4 업데이트 안내", // 2026-11-21 사용자 문구 (#282)
            "이제 처음 시작할 때 외울 단어장을 고를 수 있어요!\n수능·내신 · 비즈니스 · 의학 용어\n지금 하던 모험은 수능·내신 단어로 이어져요\n숲이 두 배로 넓어졌어요 — 뒤섞인 이정표를 바로잡아 보세요!",
            "update_1_4"); // 메일함에도 (#286) — 메일 글은 이 제목·설명 그대로 (SampleDataBuilder.BuildUpdateMails)

        // 1.5: 깊은 동굴 (#310 Claude 초안 → #314 사용자 확인 + 마지막 줄: 이미 이긴 사람은 샘에서 바로 — FieldArea.springOpenedByBossOf). 메일 id update_1_5 (출시 뒤 바꾸지 말 것)
        public static readonly UpdateNotice DeepCave = new UpdateNotice("update_1_5_deep_cave",
            "1.5 업데이트 안내",
            "새로운 지역 '깊은 동굴'이 열렸어요!\n동굴의 말줄임덩굴을 물리치면\n그 뒤로 내려가는 돌계단이 나타나요\n이미 물리쳤다면 샘에서 바로 갈 수 있어요!\n깊은 동굴 끝 도르래를 타면 '광산'까지!",
            "update_1_5"); // 마지막 줄 = 광산 (#324 Claude 초안)

        public static readonly IReadOnlyList<UpdateNotice> All = new[] { Cave, People, Courses, DeepCave };

        private readonly HashSet<string> seen = new HashSet<string>();

        public UpdateNotices() { }

        public UpdateNotices(IEnumerable<string> seenIds)
        {
            if (seenIds == null) return;
            foreach (var id in seenIds) if (!string.IsNullOrEmpty(id)) seen.Add(id);
        }

        public IEnumerable<string> Seen => seen;
        public bool Has(string id) => seen.Contains(id);
        public void Mark(string id) => seen.Add(id);

        public void MarkAll()
        {
            foreach (var notice in All) seen.Add(notice.Id);
        }

        // 메일함에도 남기는 안내 (#286)
        public static IEnumerable<UpdateNotice> WithMail()
        {
            foreach (var notice in All)
                if (!string.IsNullOrEmpty(notice.MailId)) yield return notice;
        }

        // 메일이 붙은 안내 중 가장 최근 것 — 새 게임은 이것만 메일함에 받음 (#323). 없으면 null
        public static UpdateNotice LatestWithMail()
        {
            UpdateNotice latest = null;
            foreach (var notice in WithMail()) latest = notice;
            return latest;
        }

        // 아직 안 본 안내 중 가장 오래된 것 (없으면 null)
        public UpdateNotice NextUnseen()
        {
            foreach (var notice in All)
                if (!seen.Contains(notice.Id)) return notice;
            return null;
        }
    }
}
