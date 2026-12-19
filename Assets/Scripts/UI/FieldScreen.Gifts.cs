using UnityEngine;
using WordRPG.Game;

namespace WordRPG.UI
{
    // 필드 — 철마다 여는 선물 퀴즈 (#274 사용자: 12월 1~31일에 켠 사람에게 크리스마스 단어 3문제 — 기본 선물 + 맞힌 문제마다 하나 더,
    // 선물은 상자를 열 때까지 비밀, 받은 뒤 개발자의 편지).
    // 그 시기에 들어오면 바로 뜸 (#275 사용자 — 처음 시작 흐름·걷기 안내 중에는 끝난 뒤, 첫 승리 뒤 촌장 이야기·목표 갱신도 끝난 뒤 #323).
    // [나중에]면 메일함 맨 위에 '크리스마스 선물' 줄로 남음(#323 사용자: 나중에를 눌렀더니 그냥 사라짐 — 받을 때까지, 그 시기 동안).
    // 저절로 뜨는 창은 세이브마다 그해 한 번만 (#331 사용자: 다시 켰더니 또 나옴 — 예전엔 받을 때까지 켤 때마다 다시 떴음), 그 뒤엔 메일함 줄로만.
    // 다 풀면 그 자리에서 소지품에 넣고 저장 → 올해는 다시 안 뜸 (규칙 GiftEvents, 받은 기록 = WorldState 이벤트). 편지는 메일함에도
    public partial class FieldScreen
    {
        private const float GiftOfferDelay = 0.3f; // 화면이 다 그려진 뒤 바로

        private GiftQuizView giftView;
        private GiftEvent giftEvent;
        private GiftQuiz giftQuiz;
        private bool giftOfferDone; // 이번에 필드를 연 동안 이미 띄웠거나 띄울 것이 없음
        private float giftIdle;

        public GiftQuizView GiftView => giftView; // 테스트용
        public void HoldGiftForGoalReminder(bool hold) => goalReminderRunning = hold; // 테스트용 — 첫 승리 뒤 목표 안내가 도는 것처럼
        public bool GiftOpen => giftView != null && giftView.IsOpen;

        // 필드에 가만히 서 있을 때마다 부름. 창을 띄웠으면 true
        private bool UpdateGiftOffer(float dt)
        {
            if (giftOfferDone) return false;
            if (database == null || session == null || database.SeasonalEvents.Count == 0)
            {
                giftOfferDone = true;
                return false;
            }
            if (fieldTutorialRunning || guide.IsShowing || goalReminderRunning)
            {
                giftIdle = 0f; // 걷기·첫 전투 안내, 첫 승리 뒤 촌장 이야기·목표 갱신을 가리지 않게 — 끝나고 잠깐 뒤에 (#323)
                return false;
            }
            giftIdle += dt;
            if (giftIdle < GiftOfferDelay) return false;
            giftOfferDone = true;
            var gift = database != null ? GiftEvents.PopUp(session, database.SeasonalEvents, LocalClock()) : null; // 올해 한 번도 안 뜬 것만 (#331)
            if (gift == null)
            {
                RefreshMailDot(); // 이미 한 번 뜬 선물이 남아 있으면 메일함 빨간 점으로 (#331)
                return false;
            }
            OpenGift(gift);
            return true;
        }

        // 오늘 받을 수 있는(아직 안 받은) 선물 퀴즈 — 메일함 맨 위 줄도 이것 (없으면 null)
        private GiftEvent PendingGift() =>
            database != null && session != null ? GiftEvents.Offer(session, database.SeasonalEvents, LocalClock()) : null;

        // 메일함 빨간 점: 이번에 켠 동안 선물 창을 이미 띄웠는데 아직 안 받았으면 (처음 시작 흐름 중엔 창보다 먼저 점이 뜨지 않게)
        private bool GiftWaitsInMailbox => giftOfferDone && PendingGift() != null;

        // 안내 창부터 (테스터 메뉴도 이것으로 — 날짜와 상관없이)
        public void OpenGift(GiftEvent gift)
        {
            if (gift == null) return;
            if (giftView == null) giftView = GiftQuizView.Create(hudRoot);
            giftEvent = gift;
            giftQuiz = null;
            giftOfferDone = true; // 메일함·테스터 메뉴에서 열었어도 이번에 켠 동안은 저절로 다시 뜨지 않게
            GiftEvents.MarkShown(session, gift, LocalClock()); // 다음에 켤 때도 (#331) — 받기 전까지는 메일함 맨 위 줄로
            SaveNow();
            giftView.ShowIntro(gift, BeginGiftQuiz, () =>
            {
                giftView.Hide();
                ShowToast($"메일함에 넣어 뒀어요 · {gift.EndLabel}까지 받을 수 있어요", 3f);
                RefreshMailDot();
            });
        }

        private void BeginGiftQuiz()
        {
            giftQuiz = new GiftQuiz(giftEvent.Words.Words, giftEvent.Questions, rng);
            giftView.ShowQuestion(giftEvent, giftQuiz, PickGiftAnswer);
        }

        private void PickGiftAnswer(int index)
        {
            var answer = giftQuiz.Answer(index);
            if (answer == GiftAnswer.Ignored) return;
            Sound.Play(answer == GiftAnswer.Correct ? Sfx.Correct : Sfx.Wrong);
            giftView.ShowAnswer(giftEvent, giftQuiz, NextGiftQuestion);
        }

        private void NextGiftQuestion()
        {
            giftQuiz.Next();
            if (!giftQuiz.IsComplete)
            {
                giftView.ShowQuestion(giftEvent, giftQuiz, PickGiftAnswer);
                return;
            }
            // 다 풀면 바로 소지품에 넣고 저장 (선물 상자를 여는 연출·편지 중에 꺼져도 받은 것) — 무엇인지는 상자를 열 때 보여 줌
            var given = GiftEvents.Claim(session, giftEvent, giftQuiz.CorrectCount, LocalClock());
            SaveNow();
            RefreshHud();
            RefreshMailDot(); // 메일함의 선물 줄이 사라지고 편지가 들어옴
            var letter = giftEvent.Letter;
            giftView.ShowUnwrap(giftEvent, giftQuiz, given, () => giftView.Hide(), () =>
            {
                Mails.MarkRead(session, letter); // 여기서 읽었으면 메일함에서도 읽은 것으로 (#275)
                SaveNow();
                RefreshMailDot();
            });
        }
    }
}
