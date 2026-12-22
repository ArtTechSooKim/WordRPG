using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WordRPG.Battle;
using WordRPG.Field;
using WordRPG.Game;
using WordRPG.Words;

namespace WordRPG.UI
{
    // 필드 > 1.5 깊은 동굴 (#310 사용자, GDD 9-18): 첫 기록 'R'(벽 글 읽기) · 갈라진 틈 '%'(곡괭이질 — 선제공격처럼 단어 문제, 연속 세 번 '깡'이면 벌어짐, 틀리면 '팅' 처음부터 #321) ·
    // 빛의 틈 '*'(1.5엔 모래에 막혀 빛만 — 2.0에 사막 출입구). 규칙은 PickCracks·PickaxeDig·FieldArea.RecordLine, 빛은 CaveLight.CrackLights
    public partial class FieldScreen
    {
        private ConfirmDialog crackDialog;          // '곡괭이질을 해 볼까?'
        private PickaxeDig dig;                     // 지금 하는 곡괭이질 (null = 안 함)
        private Vector2Int digCell;
        private TrainingQuizProvider digQuiz;
        private readonly HashSet<string> cracksLookedAt = new HashSet<string>(); // 이번에 켠 뒤 '반짝이는 게…'를 본 틈 (두 번째부터는 짧게)

        public bool IsDigging => dig != null;          // 테스트용
        public int DigHits => dig != null ? dig.Hits : 0;
        public int CracksOpened { get; private set; }
        public int DigFails { get; private set; } // 테스트용 — '팅'으로 끝난 곡괭이질 수 (#321)
        public string LastRecordRead { get; private set; }
        public string LastLightCrackLine { get; private set; } // 테스트용

        // 첫 기록 [확인]: 주인공이 벽의 옛 글자를 읽음 (글 = FieldArea records — 사용자 글)
        private void ReadRecord(Vector2Int cell)
        {
            string line = area.RecordLine(cell);
            LastRecordRead = line;
            if (string.IsNullOrEmpty(line))
            {
                bubble.Say("벽에 옛 글자가 빼곡히 새겨져 있다…\n너무 닳아서 읽을 수 없다", 3.5f);
                return;
            }
            // 빛의 틈 쪽 기록은 모래에 깎임 (글에 '· · ·' — 시놉시스 4장). 광산 '광부의 기록'은 지역의 앞말 (#339)
            string intro = !string.IsNullOrEmpty(area.RecordIntro) ? area.RecordIntro
                : line.Contains("· · ·") ? "옛 글자가 모래에 깎여 군데군데 지워져 있다…" : "벽에 옛 글자가 새겨져 있다…";
            bubble.Say($"{intro}\n'{line}'", 5.5f);
            bubbleKeepUntil = Time.unscaledTime + 1.5f;
        }

        // 빛의 틈 [확인]: 1.5엔 모래에 막혀 지나갈 수 없음 (2.0에서 사막으로). 옛말 화석을 가졌으면 화석이 떨림 —
        // 2.0에서 화석이 틈을 엶 (#314 사용자 GDD 9-18 '2.0 고리' ①: 첫 기록 '첫 기록을 기억하는 이가 길을 열리라')
        private void TouchLightCrack()
        {
            LastLightCrackLine = PickCracks.FossilStirs(area, session.Hero)
                ? "모래에 꽉 막혀 지나갈 수 없다.\n화석이 희미하게 떨린다… 아직은 모래가 너무 두꺼워"
                : "모래에 꽉 막혀 지나갈 수 없다.\n바람에서 모래 냄새가 나… 이 너머엔 뭐가 있을까?";
            bubble.Say(LastLightCrackLine, 5f);
            bubbleKeepUntil = Time.unscaledTime + 1.5f;
        }

        // 갈라진 틈 [확인] (#310 사용자): 반짝이는 게 보임 → 곡괭이가 있으면 '해 볼까?' / 없으면 '무너진 갱도에 있을 것 같은데?'
        private void TouchCrack(Vector2Int cell)
        {
            if (PickCracks.IsOpen(area, session.World, cell) || transitioning) return;
            if (moving) SnapPlayer();
            StartCoroutine(CrackLines(cell));
        }

        private IEnumerator CrackLines(Vector2Int cell)
        {
            transitioning = true; // 말을 넘기는 [확인]이 옆 물건을 누르지 않게 (#251)
            string id = area.CrackId(cell);
            if (cracksLookedAt.Add(id))
            {
                bubble.Say("틈 사이에 반짝이는 게 있는 것 같다", 2.6f);
                yield return WaitLine(2.6f);
                bubble.Say("곡괭이질로 틈을 벌릴 수 있을 것 같다", 2.6f);
                yield return WaitLine(2.6f);
            }
            if (Wordmite.Has(area, session)) // 광산의 단어마이트 (#324 — 곡괭이질 상위호환): 한 문제로 한 번에
            {
                bubble.Hide();
                transitioning = false;
                OfferBlast(cell, true);
                yield break;
            }
            if (!PickCracks.HasTool(area, session))
            {
                bubble.Say("곡괭이가 필요하겠어…", 2.4f);
                yield return WaitLine(2.4f);
                bubble.Say("무너진 갱도에 있을 것 같은데?", 3f);
                yield return WaitLine(3f);
                bubble.Hide();
                transitioning = false;
                interactCooldown = 0.5f;
                yield break;
            }
            bubble.Hide();
            transitioning = false;
            // #318 사용자: 설명엔 '깡!' 대신 곡괭이로 깬다고만 ('깡'은 소리로) · #321: 한 번이라도 틀리면 처음부터
            crackDialog.Show("곡괭이질을 해 볼까?", $"단어의 뜻을 맞힐 때마다 곡괭이로 틈을 깬다.\n{PickCracks.HitsNeeded}번 연속으로 깨면 틈이 벌어진다.\n한 번이라도 틀리면 처음부터!",
                "해 보기", false, () => StartDig(cell), "skill_attack", "나중에");
        }

        private void StartDig(Vector2Int cell)
        {
            var books = Preemptive.QuizBooks(area.Words != null ? area.Words.Words : null,
                TrainingBooks().ConvertAll(b => (IReadOnlyList<WordEntry>)b.Words), session.Vocabulary);
            if (books.Count == 0)
            {
                bubble.Say("단어를 더 만나면 힘이 날 것 같다", 3f);
                return;
            }
            digQuiz = PuzzleWords(books); // 이정표·석판·반딧돌과 같은 한 바퀴 (#290)
            dig = new PickaxeDig();
            digCell = cell;
            guide.Hide();
            Swing();
        }

        // 한 번 휘두르기 = 선제공격과 같은 QTE (이미 본 단어 하나 — 뜻 고르기)
        private void Swing()
        {
            if (dig == null) return;
            if (inBattle || area == null || area.Map.Get(digCell) != FieldTile.Crack)
            {
                dig = null; // 전투가 끼어들면 처음부터
                return;
            }
            var question = digQuiz.NextQuestion(QuizDirection.EnglishToMeaning);
            var look = new PreemptLook
            {
                Banner = "곡괭이질!",
                BannerSub = "뜻을 맞히면 곡괭이로 깬다!",
                HitTitle = "깡!",
                HitSub = dig.Hits + 1 >= PickCracks.HitsNeeded ? "틈이 벌어졌다!" : $"틈이 조금 벌어졌다 ({dig.Hits + 1}/{PickCracks.HitsNeeded})",
                MissTitle = "팅!", // #321 사용자: 틀리면 곡괭이가 튕겨 나오고 처음부터
                MissSub = "곡괭이가 튕겨 나왔다… 처음부터 다시",
                TimeoutSub = "시간 초과! 곡괭이가 튕겨 나왔다… 처음부터 다시",
                HitSound = Sfx.PickaxeClang,
                MissSound = Sfx.PickaxeTick,
                Slash = false
            };
            Vector2? Focus() => MarkPoint(CellCenter(digCell));
            preemptView.Show(question, Preemptive.AnswerSeconds, index =>
            {
                bool correct = question.IsCorrect(index);
                digQuiz.SubmitAnswer(question, correct);
                if (dig == null) return;
                dig.Swing(correct);
                // 맞히면 돌이 부서지는 효과, 틀리면 부스러기만 조금
                StartCoroutine(FieldFx.Play(transform, CellCenter(digCell), Fx.Rock, correct ? 1.3f : 0.6f, animationScale, 14,
                    tint: correct ? new Color(1f, 0.92f, 0.75f) : new Color(0.7f, 0.65f, 0.6f)));
                if (dig.Done) StartCoroutine(OpenCrack(digCell));
                else if (dig.Failed) StopDig();
                else StartCoroutine(SwingAgain());
            }, Focus, TilePixels, 0, settings != null && settings.Vibration, look);
        }

        // '팅' — 이번 곡괭이질은 끝 (#321). 다시 [확인]하면 처음부터
        private void StopDig()
        {
            dig = null;
            digQuiz = null;
            DigFails++;
            interactCooldown = 0.8f; // 도장을 보는 동안 [확인]이 바로 다시 열지 않게
        }

        private IEnumerator SwingAgain()
        {
            yield return WaitUnscaled(0.35f);
            Swing();
        }

        // 세 번 '깡' → 틈이 벌어짐: 같은 덩어리의 틈 칸이 모두 열림 (세이브에 바로)
        private IEnumerator OpenCrack(Vector2Int cell)
        {
            dig = null;
            digQuiz = null;
            transitioning = true;
            var opened = PickCracks.Open(area, session.World, cell);
            SaveNow();
            yield return WaitUnscaled(0.2f);
            foreach (var crack in opened)
            {
                tilemap.SetTile(new Vector3Int(crack.x, crack.y, 0), TileFor(FieldTile.Crack, true));
                StartCoroutine(FieldFx.Play(transform, CellCenter(crack), Fx.Rock, 1.6f, animationScale, 14, tint: new Color(1f, 0.92f, 0.75f)));
            }
            CracksOpened++;
            Sound.PlayJingle(Sfx.GateOpen);
            ShowToast("틈이 벌어졌다! 안쪽으로 들어갈 수 있다", 2.5f);
            AfterFieldChange();
            yield return WaitUnscaled(0.6f);
            transitioning = false;
            interactCooldown = 0.5f;
        }
    }
}
