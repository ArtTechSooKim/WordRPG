using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using WordRPG.Battle;
using WordRPG.Field;
using WordRPG.Game;
using WordRPG.Words;

namespace WordRPG.UI
{
    // 광산 보스 추격 2·3페이즈 (#327 사용자 '추격 3배' — 규칙 Game/DeepChase.cs): 1페이즈 끝 역에서 "휴.. 따돌린 것 같아" → "쿠오..!!!" → "무슨소리지?" →
    // 바닥이 무너져 더 깊은 갱도로 떨어짐(광산 맵·레일 규칙은 그대로 — 갱도는 따로 그림) → 지네가 바로 뒤 벽을 뚫고 나옴 →
    // 2페이즈(단어 문제 · 갈림길 [선로 바꾸기]) → 3페이즈(낙석 · 땅속 앞지르기 · 폭탄 3개) → 갱도가 무너져 지네가 묻힘 = 승리.
    // [선로 바꾸기]는 새 버튼 없이 [확인] 자리 (사용자). 잡히면 그 페이즈 처음부터 (사용자). 배경은 더 어둡게 (갱도 색 + ChaseGloom)
    public partial class FieldScreen
    {
        private static readonly Vector3 TunnelOrigin = new Vector3(0f, -400f, 0f); // 광산 맵과 겹치지 않는 먼 곳
        private const float TunnelAcross = 15f;      // 깊은 갱도에선 조금 멀리 봄 (가로 칸 수 — 광산은 11)
        private const float TunnelCameraDown = 1.5f; // 카메라를 갱도 가운데보다 조금 아래로 (아래쪽은 거리 막대·스틱이 가림)
        private const float DeepMaxStep = 0.05f;     // 한 프레임에 흐르는 시간 상한 — 끊겨도 [선로 바꾸기] 때를 건너뛰지 않게
        private const float ChaseGloomDeep = 0.85f;
        private const float DeepLineSeconds = 1.9f;
        private static readonly Color TunnelTint = new Color(0.62f, 0.6f, 0.7f); // 더 깊고 어두운 갱도

        private Tilemap tunnelMap;
        private readonly List<GameObject> tunnelProps = new List<GameObject>();
        private float? tilesAcrossOverride;
        private bool confirmTapped;          // [확인]을 눌렀다 — Update가 지우지 않음 (추격 중 [선로 바꾸기])
        private int deepCorrect;             // 2·3페이즈에서 맞힌 수 (보상)
        private GateCutscene deepFade;       // 이긴 뒤 검게 끝난 화면 — 부른 쪽이 걷음
        private DeepStep? switchShown;
        private UiRing switchRing;
        private GameObject bombRow;
        private readonly List<Image> bombIcons = new List<Image>();

        public DeepChase CurrentDeep { get; private set; }  // 테스트용 — 깊은 갱도를 달리는 중
        public int DeepRuns { get; private set; }           // 2·3페이즈를 시작한 수 (다시 하기 포함)
        public int DeepCatches { get; private set; }
        public DeepCatch LastDeepCatch { get; private set; }
        public int TrackSwitches { get; private set; }
        public bool SwitchPromptShowing => switchShown.HasValue;
        public float CameraTilesAcross => tilesAcrossOverride ?? tilesAcross;
        public readonly List<string> ChaseLines = new List<string>(); // 추격 동안 한 말 (테스트용)

        private Vector3 TunnelPoint(float x, float row) => TunnelOrigin + new Vector3(x + 0.5f, row + 0.5f, 0f);

        private IEnumerator DeepChaseRun(BossEncounter boss, GameObject cart, Vector3 rubble, TrainingQuizProvider quiz)
        {
            string name = boss.Species.DisplayName;
            // 1) 끝 역: 휴… → 쿠오…!!! (무너진 돌 밑에서) → 무슨소리지?
            yield return SayChase(DeepTunnel.PhaseOneEnd, 1.8f);
            var anchor = new GameObject("RoarAnchor").transform;
            anchor.SetParent(transform, false);
            anchor.position = rubble + new Vector3(0f, 0.4f, 0f);
            Sound.Play(Sfx.CentipedeRoar);
            StartCoroutine(ShakeCamera(1f, 0.16f));
            for (int i = 0; i < 3; i++)
                StartCoroutine(FieldFx.Play(transform, rubble + new Vector3(Random.Range(-1f, 1f), Random.Range(-0.3f, 0.8f), 0f), Fx.Dust, 1.2f, animationScale, 14,
                    tint: new Color(0.8f, 0.72f, 0.65f)));
            ChaseLines.Add(DeepTunnel.Roar);
            bubble.Speak(anchor, "", DeepTunnel.Roar, 1.6f);
            yield return WaitLine(1.6f);
            Destroy(anchor.gameObject);
            yield return SayChase(DeepTunnel.WhatSound, 1.4f);
            bubble.Hide();

            // 2) 바닥이 무너짐 → 광차째 아래로
            var seat = cart.transform.position;
            var crack = new GameObject("FloorCrack", typeof(SpriteRenderer));
            crack.transform.SetParent(transform, false);
            crack.transform.position = seat + new Vector3(0f, 0.4f, 0f);
            crack.transform.localScale = Vector3.one * 2f;
            var crackView = crack.GetComponent<SpriteRenderer>();
            crackView.sprite = ChaseCentipede.Part(ChaseCentipede.PartBulge + 1);
            crackView.sortingOrder = 6;
            Sound.Play(Sfx.SkillRock);
            Sound.Play(Sfx.CentipedeRoar);
            StartCoroutine(ShakeCamera(0.9f, 0.26f));
            for (int i = 0; i < 5; i++)
                StartCoroutine(FieldFx.Play(transform, seat + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0f, 1f), 0f), Fx.Rock, 1.3f, animationScale, 14));
            yield return WaitUnscaled(0.5f);
            deepFade = GateCutscene.Create(transform);
            StartCoroutine(deepFade.Fade(0f, 1f, 0.45f * animationScale));
            float drop = 0.45f * animationScale;
            for (float t = 0f; t < drop; t += Time.unscaledDeltaTime)
            {
                float k = t / drop;
                cart.transform.localScale = Vector3.one * (1f - 0.45f * k);
                PlaceCart(cart, seat + new Vector3(0f, 0.5f - 1.2f * k * k, 0f), Direction.Right);
                yield return null;
            }
            cart.transform.localScale = Vector3.one;
            Destroy(crack);
            yield return deepFade.Fade(1f, 1f, 0f);

            // 3) 더 깊은 갱도 (어둡게, 조금 멀리 봄) — 위에서 떨어져 위 레일에 쿵
            BuildTunnel();
            tilesAcrossOverride = TunnelAcross;
            if (gloom == null) gloom = ChaseGloom.Create(transform, cam, ChaseGloomDeep);
            gloom.FadeTo(ChaseGloomDeep);
            var landing = TunnelPoint(DeepTunnel.LandX, DeepTunnel.UpperRow);
            PlaceTunnelCart(cart, landing + new Vector3(0f, 6f, 0f));
            yield return deepFade.Fade(1f, 0f, 0.35f * animationScale);
            Destroy(deepFade.gameObject);
            deepFade = null;
            float fall = 0.35f * animationScale;
            for (float t = 0f; t < fall; t += Time.unscaledDeltaTime)
            {
                float k = t / fall;
                PlaceTunnelCart(cart, landing + new Vector3(0f, 6f * (1f - k * k), 0f));
                yield return null;
            }
            PlaceTunnelCart(cart, landing);
            Sound.Play(Sfx.SkillHeavy);
            StartCoroutine(ShakeCamera(0.4f, 0.2f));
            StartCoroutine(FieldFx.Play(transform, landing + new Vector3(0f, -0.4f, 0f), Fx.Dust, 1.6f, animationScale, 14, tint: new Color(0.8f, 0.72f, 0.65f)));
            yield return WaitUnscaled(0.3f);

            // 4) 바로 뒤 벽을 뚫고 지네가 나옴 (#327 사용자 '바로 지네가 뒤까지 따라붙음')
            var hole = TunnelPoint(1.2f, DeepTunnel.UpperRow);
            Sound.Play(Sfx.SkillRock);
            Sound.Play(Sfx.CentipedeRoar);
            StartCoroutine(ShakeCamera(0.7f, 0.22f));
            StartCoroutine(FieldFx.Play(transform, hole, Fx.Explosion, 2f, animationScale, 14, tint: new Color(0.85f, 0.75f, 0.65f)));
            for (int i = 0; i < 4; i++)
                StartCoroutine(FieldFx.Play(transform, hole + new Vector3(Random.Range(0f, 1.2f), Random.Range(-1f, 1f), 0f), Fx.Rock, 1.4f, animationScale, 14));
            centipede = ChaseCentipede.Create(transform, hole, Vector3.left, 12);
            centipede.Line(hole, Vector3.left, true); // 몸은 아직 벽 속
            yield return WaitUnscaled(0.2f);

            // 5) 2·3페이즈 — 이길 때까지 (잡히면 그 페이즈 처음부터)
            int phase = 2, phaseTwoCorrect = 0;
            float seen = 0f;
            bool first = true;
            DeepChase run;
            while (true)
            {
                run = new DeepChase(phase, seen);
                CurrentDeep = run;
                DeepRuns++;
                if (!first) ResetDeepRun(run, cart);
                first = false;
                yield return DeepRide(run, cart, quiz, c => phaseTwoCorrect = c);
                seen = Mathf.Max(seen, run.X);
                if (run.Blasted)
                {
                    deepCorrect = (phase == 3 ? phaseTwoCorrect : 0) + run.Correct; // 3페이즈부터 다시 했으면 2페이즈 때 맞힌 수 + 이번
                    break;
                }
                DeepCatches++;
                LastDeepCatch = run.Catch;
                phase = run.Phase;
                yield return DeepCaught(run, cart, boss);
            }

            // 6) 폭탄 3개 → 펑! 펑! 펑! → 갱도가 무너져 지네가 묻힘 → 광차는 끝까지 굴러가 멈춤
            yield return DeepWin(run, cart, name);
            CurrentDeep = null;
        }

        private IEnumerator SayChase(string line, float seconds)
        {
            ChaseLines.Add(line);
            LastMineLine = line;
            bubble.Say(line, seconds);
            yield return WaitLine(seconds);
        }

        // 달리는 동안의 말 (기다리지 않음). 동료의 말은 함께 다니는 동료가 — 없으면 주인공이 (#327)
        private void SpeakDeep(DeepEvent line)
        {
            ChaseLines.Add(line.Text);
            LastMineLine = line.Text;
            var mate = FollowingCompanion;
            if (line.Speaker == ChaseSpeaker.Companion && mate != null && follower.Visible)
                bubble.Speak(follower.Root, mate.Data.DisplayName, line.Text, DeepLineSeconds);
            else bubble.Say(line.Text, DeepLineSeconds);
        }

        // ------------------------------------------------------------------ 달리기

        private IEnumerator DeepRide(DeepChase run, GameObject cart, TrainingQuizProvider quiz, System.Action<int> phaseTwoDone)
        {
            float scale = Mathf.Max(0.01f, animationScale), rumble = 0f, spark = 0.3f, lineFree = 0f;
            var shadows = new List<GameObject>();
            GameObject bulge = null, diveHole = null;
            bool wasBurrowed = false, wasBombing = false;
            int bursts = run.Bursts;
            Vector3 diveFrom = Vector3.zero;
            confirmTapped = false;
            switchShown = null;
            while (!run.Over)
            {
                if (preemptView.IsOpen)
                {
                    yield return null; // 문제를 푸는 동안은 멈춤
                    continue;
                }
                if (run.Asking.HasValue)
                {
                    if (quiz != null) AskDeep(run, quiz, cart, shadows);
                    else run.Answer(true); // 단어가 없으면 (테스트 맵 등) 그냥 지나감
                    yield return null;
                    continue;
                }
                float dt = Mathf.Min(DeepMaxStep, Time.unscaledDeltaTime / scale);

                // [선로 바꾸기] — [확인] 자리
                var window = run.SwitchWindow;
                if (window != switchShown)
                {
                    ShowSwitchPrompt(window);
                    if (window == DeepStep.Fork) ShowToast("위 레일이 끊겨 있다! 선로를 바꿔!", 1.6f);
                    else if (window == DeepStep.Dig) ShowToast("앞쪽 땅이 불룩해진다! 선로를 바꿔!", 1.6f);
                }
                if (window.HasValue)
                {
                    UpdateSwitchPrompt(run.SwitchLeft);
                    if ((confirmTapped || ConfirmKeyPressed()) && run.PressSwitch())
                    {
                        TrackSwitches++;
                        Sound.Play(Sfx.PickaxeClang); // 철컥 — 선로가 바뀜
                        ShowSwitchPrompt(null);
                    }
                }
                confirmTapped = false;

                // 말 — 겹치지 않게 하나씩
                if (Time.unscaledTime >= lineFree && run.TryTakeLine(out var line))
                {
                    SpeakDeep(line);
                    lineFree = Time.unscaledTime + DeepLineSeconds;
                }

                int phaseBefore = run.Phase;
                run.Tick(dt);
                if (phaseBefore == 2 && run.Phase == 3) phaseTwoDone(run.Correct);
                var at = TunnelPoint(run.X, run.RowAt(run.X));
                PlaceTunnelCart(cart, at);

                // 지네: 땅속 앞지르기 — 땅속으로 → 흙 둔덕이 앞쪽 불룩한 땅으로 → 옆에서 튀어나와 다시 뒤로
                if (run.Burrowed && centipede != null)
                {
                    var burst = TunnelPoint(DeepTunnel.BurstX, DeepTunnel.Row(run.BulgeLane ?? ChaseLane.Lower));
                    if (!wasBurrowed)
                    {
                        diveFrom = centipede.Head;
                        diveHole = MakeTunnelSprite("DiveHole", ChaseCentipede.PartHole, diveFrom, 1.6f, 6);
                        bulge = MakeTunnelSprite("Bulge", ChaseCentipede.PartBulge, burst, 1.4f, 6);
                        Sound.Play(Sfx.MoleDig);
                        Sound.Play(Sfx.CentipedeRoar);
                        StartCoroutine(FieldFx.Play(transform, diveFrom, Fx.Dust, 1.8f, animationScale, 14, tint: new Color(0.8f, 0.72f, 0.65f)));
                    }
                    centipede.Underground = true;
                    float k = Mathf.Clamp01((run.X - DeepTunnel.DigDiveX) / (DeepTunnel.BurstX - 1f - DeepTunnel.DigDiveX));
                    centipede.MoveTo(Vector3.Lerp(diveFrom, burst, k));
                    if (bulge != null)
                    {
                        bool close = run.X > DeepTunnel.BurstX - 5f;
                        var view = bulge.GetComponent<SpriteRenderer>();
                        view.sprite = ChaseCentipede.Part(ChaseCentipede.PartBulge + (close ? 1 : 0));
                        bulge.transform.position = burst + new Vector3(Mathf.Sin(Time.unscaledTime * 40f) * (close ? 0.06f : 0.02f), 0f, 0f);
                    }
                }
                else if (centipede != null)
                {
                    if (run.Bursts != bursts)
                    {
                        // 불룩한 땅에서 튀어나옴 (내가 비켜 간 옆 레일)
                        bursts = run.Bursts;
                        var burst = TunnelPoint(DeepTunnel.BurstX, DeepTunnel.Row(run.BulgeLane ?? ChaseLane.Lower));
                        centipede.Underground = false;
                        centipede.MoveTo(burst);
                        if (bulge != null) Destroy(bulge);
                        bulge = MakeTunnelSprite("BurstHole", ChaseCentipede.PartHole, burst, 1.8f, 6);
                        Sound.Play(Sfx.SkillRock);
                        Sound.Play(Sfx.CentipedeRoar);
                        StartCoroutine(ShakeCamera(0.5f, 0.2f));
                        for (int i = 0; i < 4; i++)
                            StartCoroutine(FieldFx.Play(transform, burst + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.5f, 0.8f), 0f), Fx.Rock, 1.3f, animationScale, 14));
                    }
                    var target = TunnelPoint(run.BossX, run.RowAt(run.BossX));
                    // 튀어나온 뒤엔 내 레일 뒤쪽으로 몸을 틀어 따라옴 (한 번에 뛰지 않게)
                    centipede.MoveTo(Vector3.MoveTowards(centipede.Head, target, Mathf.Max(DeepChase.CartSpeed * 2.5f, 1f) * dt));
                }
                wasBurrowed = run.Burrowed;

                // 낙석 그림자: 앞쪽 내 레일에
                if (run.RockShadows && shadows.Count == 0)
                {
                    float row = DeepTunnel.Row(run.Lane);
                    for (int i = 0; i < 3; i++)
                        shadows.Add(MakeTunnelSprite("RockShadow", ChaseCentipede.PartShadow, TunnelPoint(DeepTunnel.RockX + 1.5f + i, row + (i == 1 ? 0.3f : -0.1f)), 1.2f, 7));
                    Sound.Play(Sfx.SkillRock);
                    StartCoroutine(ShakeCamera(0.6f, 0.08f));
                }
                foreach (var shadow in shadows)
                    if (shadow != null) shadow.transform.localScale = Vector3.one * (1.1f + Mathf.Sin(Time.unscaledTime * 10f) * 0.12f);

                // 폭탄 단계: 도화선 '치이이익' + 폭탄 칸
                if (run.Bombing && !wasBombing)
                {
                    Sound.PlayLoop(Sfx.FuseHiss);
                    ShowBombRow(true);
                }
                wasBombing = run.Bombing;

                UpdateChaseBar(run.Gap, DeepChase.MaxGap);
                rumble -= dt;
                if (rumble <= 0f)
                {
                    rumble = 0.4f;
                    Sound.Play(Sfx.CartRumble);
                }
                spark -= dt;
                if (spark <= 0f)
                {
                    spark = 0.4f;
                    StartCoroutine(FieldFx.Play(transform, at + new Vector3(0f, -0.35f, 0f), Fx.Spark, 0.5f, animationScale, 12, tint: new Color(1f, 0.8f, 0.45f)));
                }
                yield return null;
            }
            ShowSwitchPrompt(null);
            foreach (var shadow in shadows) if (shadow != null) Destroy(shadow);
            if (bulge != null) Destroy(bulge);
            if (diveHole != null) Destroy(diveHole, 2f);
            if (!run.Blasted) Sound.StopLoop();
        }

        // 문제 (단어 문제 · 낙석 · 폭탄) — 1페이즈와 같은 선제공격 창
        private void AskDeep(DeepChase run, TrainingQuizProvider quiz, GameObject cart, List<GameObject> shadows)
        {
            var step = run.Asking.Value;
            var question = quiz.NextQuestion(QuizDirection.EnglishToMeaning);
            int bomb = run.BombsLit + 1;
            var look = step == DeepStep.Rockfall
                ? new PreemptLook
                {
                    Banner = "낙석!",
                    BannerSub = "맞히면 광차가 빨라져 피한다!",
                    HitTitle = "휙!",
                    HitSub = "돌을 피했다! 돌이 지네 위로!",
                    MissTitle = "쿵!",
                    MissSub = "돌에 맞아 느려졌다!",
                    TimeoutSub = "시간 초과! 돌에 맞아 느려졌다!",
                    HitSound = Sfx.Flee,
                    MissSound = Sfx.SkillRock,
                    Slash = false
                }
                : step == DeepStep.Bombs
                    ? new PreemptLook
                    {
                        Banner = $"폭탄 {bomb}/{DeepChase.BombsNeeded}",
                        BannerSub = "도화선이 타는 동안 뜻을 맞혀 불을 붙여라!",
                        HitTitle = "불붙었다!",
                        HitSub = $"폭탄 {bomb}/{DeepChase.BombsNeeded}",
                        MissTitle = "피식…",
                        MissSub = "불발! 지네가 다가온다!",
                        TimeoutSub = "시간 초과! 지네가 다가온다!",
                        HitSound = Sfx.TorchIgnite,
                        MissSound = Sfx.BlastFizzle,
                        Slash = false
                    }
                    : new PreemptLook
                    {
                        Banner = "단어마이트!",
                        BannerSub = "맞히면 뒤로 던져 지네를 막는다!",
                        HitTitle = "펑!",
                        HitSub = "천장이 무너져 지네가 막혔다!",
                        MissTitle = "놓쳤다!",
                        MissSub = "지네가 바짝 따라붙었다!",
                        TimeoutSub = "시간 초과! 지네가 바짝 따라붙었다!",
                        HitSound = Sfx.WordmiteBang,
                        MissSound = Sfx.CentipedeRoar,
                        Slash = false
                    };
            Vector3 FocusAt() => step == DeepStep.Rockfall && shadows.Count > 0 && shadows[1] != null ? shadows[1].transform.position
                : centipede != null ? centipede.Head : cart.transform.position;
            Vector2? Focus() => MarkPoint(FocusAt());
            if (step == DeepStep.Question) Sound.PlayLoop(Sfx.FuseHiss); // 단어마이트 도화선 (폭탄 단계는 계속 타는 중)
            preemptView.Show(question, Preemptive.AnswerSeconds, index =>
            {
                bool correct = question.IsCorrect(index);
                quiz.SubmitAnswer(question, correct);
                if (step == DeepStep.Question) Sound.StopLoop();
                if (CurrentDeep != run || run.Over) return;
                run.Answer(correct);
                var boss = centipede != null ? centipede.Head : cart.transform.position;
                switch (step)
                {
                    case DeepStep.Question:
                        if (correct)
                        {
                            StartCoroutine(FieldFx.Play(transform, boss + new Vector3(0f, 0.6f, 0f), Fx.Explosion, 2.2f, animationScale, 14, tint: new Color(1f, 0.85f, 0.65f)));
                            for (int i = 0; i < 3; i++)
                                StartCoroutine(FieldFx.Play(transform, boss + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0f, 1.2f), 0f), Fx.Rock, 1.3f, animationScale, 14));
                            StartCoroutine(ShakeCamera(0.4f, 0.14f));
                        }
                        else StartCoroutine(ShakeCamera(0.3f, 0.08f));
                        break;
                    case DeepStep.Rockfall:
                        StartCoroutine(RocksFall(correct, cart, new List<GameObject>(shadows)));
                        shadows.Clear();
                        break;
                    case DeepStep.Bombs:
                        if (correct) LightBomb(run.BombsLit);
                        else
                        {
                            StartCoroutine(FieldFx.Play(transform, cart.transform.position + new Vector3(0f, 0.8f, 0f), Fx.Smoke, 0.8f, animationScale, 14, tint: new Color(0.7f, 0.7f, 0.7f)));
                            StartCoroutine(ShakeCamera(0.3f, 0.08f));
                        }
                        break;
                }
            }, Focus, TilePixels, 0, settings != null && settings.Vibration, look);
        }

        // 낙석: 맞힘 = 광차가 빨라져 지나간 뒤 그림자 자리에 쿵 + 지네 위로도 / 틀림 = 광차 위로 바로 쿵
        private IEnumerator RocksFall(bool dodged, GameObject cart, List<GameObject> shadows)
        {
            if (!dodged)
            {
                foreach (var shadow in shadows) if (shadow != null) Destroy(shadow);
                var at = cart.transform.position + new Vector3(0f, 0.6f, 0f);
                for (int i = 0; i < 3; i++)
                    StartCoroutine(FieldFx.Play(transform, at + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0f, 0.8f), 0f), Fx.Rock, 1.4f, animationScale, 14));
                StartCoroutine(ShakeCamera(0.5f, 0.2f));
                yield break;
            }
            yield return WaitUnscaled(0.45f);
            foreach (var shadow in shadows)
            {
                if (shadow == null) continue;
                StartCoroutine(FieldFx.Play(transform, shadow.transform.position + new Vector3(0f, 0.3f, 0f), Fx.Rock, 1.5f, animationScale, 14));
                Destroy(shadow);
            }
            if (centipede != null)
                for (int i = 0; i < 3; i++)
                    StartCoroutine(FieldFx.Play(transform, centipede.Head + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0f, 1f), 0f), Fx.Rock, 1.4f, animationScale, 14));
            Sound.Play(Sfx.SkillRock);
            StartCoroutine(ShakeCamera(0.4f, 0.14f));
        }

        // ------------------------------------------------------------------ 잡힘 · 이김

        private IEnumerator DeepCaught(DeepChase run, GameObject cart, BossEncounter boss)
        {
            transitioning = true;
            Sound.StopLoop();
            ShowSwitchPrompt(null);
            ShowBombRow(false);
            bubble.Hide();
            string name = boss.Species.DisplayName;
            var at = cart.transform.position + new Vector3(0f, 0.5f, 0f);
            string what;
            string hint;
            switch (run.Catch)
            {
                case DeepCatch.Fell:
                    what = "레일이 끊겨 떨어졌다!";
                    hint = "위 레일은 끊겨 있어 — [선로 바꾸기]를 꼭 눌러!";
                    Sound.Play(Sfx.Fail);
                    float drop = 0.4f * animationScale;
                    var from = at;
                    for (float t = 0f; t < drop; t += Time.unscaledDeltaTime)
                    {
                        float k = t / drop;
                        cart.transform.localScale = Vector3.one * (1f - 0.7f * k);
                        PlaceTunnelCart(cart, from + new Vector3(0.8f * k, -0.6f * k, 0f) - new Vector3(0f, 0.5f, 0f));
                        yield return null;
                    }
                    break;
                case DeepCatch.Ambushed:
                    what = $"땅속에서 {UiKit.WithJosa(name, "이", "가")} 덮쳤다!";
                    hint = "앞쪽 땅이 불룩해지면 [선로 바꾸기]!";
                    if (centipede != null)
                    {
                        centipede.Underground = false;
                        centipede.MoveTo(at);
                    }
                    Sound.Play(Sfx.SkillRock);
                    for (int i = 0; i < 4; i++)
                        StartCoroutine(FieldFx.Play(transform, at + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.5f, 0.8f), 0f), Fx.Rock, 1.3f, animationScale, 14));
                    break;
                default:
                    what = run.Catch == DeepCatch.DeadEnd ? "막다른 곳에서 잡혔다!" : $"{name}에게 잡혔다!";
                    hint = run.Bombing ? $"폭탄 {DeepChase.BombsNeeded}개를 모두 불붙여야 해!" : boss.Species.GimmickHint;
                    if (centipede != null) centipede.MoveTo(at);
                    break;
            }
            Sound.Play(Sfx.CentipedeRoar);
            StartCoroutine(ShakeCamera(0.5f, 0.2f));
            ShowToast(what, 2f);
            yield return WaitUnscaled(0.9f);
            var fade = GateCutscene.Create(transform);
            yield return fade.Fade(0f, 1f, 0.35f * animationScale);
            cart.transform.localScale = Vector3.one;
            yield return fade.Fade(1f, 0f, 0.35f * animationScale);
            Destroy(fade.gameObject);
            transitioning = true;
            ShowToast("이 구간 처음부터 다시!" + (hint.Length > 0 ? $"\n{hint}" : ""), 3f);
        }

        // 다시 하기: 광차는 그 페이즈 시작 자리, 지네는 그 뒤 레일 위에 곧게
        private void ResetDeepRun(DeepChase run, GameObject cart)
        {
            PlaceTunnelCart(cart, TunnelPoint(run.X, run.RowAt(run.X)));
            var head = TunnelPoint(run.BossX, run.RowAt(run.BossX));
            if (centipede == null) centipede = ChaseCentipede.Create(transform, head, Vector3.left, 12);
            centipede.Line(head, Vector3.left);
            centipede.MoveTo(head);
            UpdateChaseBar(run.Gap, DeepChase.MaxGap);
            ShowBombRow(false);
        }

        private IEnumerator DeepWin(DeepChase run, GameObject cart, string name)
        {
            transitioning = true;
            ShowSwitchPrompt(null);
            var bossAt = centipede != null ? centipede.Head : cart.transform.position - new Vector3(4f, 0f, 0f);
            // 불붙인 폭탄 셋을 뒤로 던짐
            var bombSprite = UiKit.ArtSprite("NinjaAdventure/Items/skilldoc_wordmite");
            var thrown = new List<GameObject>();
            for (int i = 0; i < DeepChase.BombsNeeded; i++)
            {
                var go = new GameObject("ThrownBomb", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                var view = go.GetComponent<SpriteRenderer>();
                view.sprite = bombSprite;
                view.sortingOrder = 13;
                thrown.Add(go);
            }
            Sound.Play(Sfx.Flee);
            var start = cart.transform.position + new Vector3(0f, 1f, 0f);
            float fly = 0.5f * animationScale;
            for (float t = 0f; t < fly; t += Time.unscaledDeltaTime)
            {
                float k = t / fly;
                for (int i = 0; i < thrown.Count; i++)
                {
                    var end = bossAt + new Vector3((i - 1) * 1.1f, (i == 1 ? 0.6f : -0.3f), 0f);
                    thrown[i].transform.position = Vector3.Lerp(start, end, k) + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 2f, 0f);
                    thrown[i].transform.rotation = Quaternion.Euler(0f, 0f, k * 540f + i * 40f);
                }
                yield return null;
            }
            Sound.StopLoop();
            // 펑! 펑! 펑!
            for (int i = 0; i < thrown.Count; i++)
            {
                var at = thrown[i].transform.position;
                Destroy(thrown[i]);
                Sound.Play(Sfx.WordmiteBang);
                StartCoroutine(FieldFx.Play(transform, at, Fx.Explosion, 2.6f, animationScale, 14, tint: new Color(1f, 0.85f, 0.65f)));
                StartCoroutine(ShakeCamera(0.45f, 0.22f));
                yield return WaitUnscaled(0.18f);
            }
            BombsBlasted++;
            // 갱도가 무너짐 — 돌이 쏟아져 지네가 묻힘
            Sound.Play(Sfx.CentipedeRoar);
            Sound.Play(Sfx.SkillRock);
            StartCoroutine(ShakeCamera(1f, 0.26f));
            for (int i = 0; i < 10; i++)
                StartCoroutine(FieldFx.Play(transform, bossAt + new Vector3(Random.Range(-3.5f, 1.5f), Random.Range(-2.5f, 2.5f), 0f), Fx.Rock, 1.6f, animationScale, 14));
            yield return WaitUnscaled(0.3f);
            BuryTunnel(bossAt);
            if (centipede != null) Destroy(centipede.gameObject);
            centipede = null;
            ShowBombRow(false);
            ShowToast($"쿠르릉… 무너진 돌에 {UiKit.WithJosa(name, "이", "가")} 묻혔다!", 2f);
            // 광차는 끝까지 굴러가 멈춤
            float x = run.X, end2 = DeepTunnel.EndX - 0.5f, roll = 1.2f * animationScale;
            for (float t = 0f; t < roll; t += Time.unscaledDeltaTime)
            {
                float k = 1f - (1f - t / roll) * (1f - t / roll);
                float cx = Mathf.Lerp(x, end2, k);
                PlaceTunnelCart(cart, TunnelPoint(cx, run.RowAt(cx)));
                yield return null;
            }
            yield return WaitUnscaled(0.6f);
            deepFade = GateCutscene.Create(transform);
            yield return deepFade.Fade(0f, 1f, 0.4f * animationScale);
            tilesAcrossOverride = null;
        }

        public int BombsBlasted { get; private set; }

        // 무너진 갱도: 지네가 있던 곳 몇 줄을 큰 바위 더미 그림으로
        private void BuryTunnel(Vector3 at)
        {
            if (tunnelMap == null) return;
            var tile = TileFor(FieldTile.Boulder, false, area.Theme);
            int cx = Mathf.FloorToInt(at.x - TunnelOrigin.x);
            for (int x = cx - 2; x <= cx + 1; x++)
            for (int y = 3; y <= 9; y++)
                if (x > 1 && x < DeepTunnel.Width) tunnelMap.SetTile(new Vector3Int(x, y, 0), tile);
        }

        // ------------------------------------------------------------------ 갱도 그리기

        private void BuildTunnel()
        {
            ClearTunnel();
            var map = FieldMap.Parse(DeepTunnel.Map);
            var go = new GameObject("DeepTunnel", typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(tilemap.transform.parent, false);
            go.transform.localPosition = TunnelOrigin;
            tunnelMap = go.GetComponent<Tilemap>();
            tunnelMap.color = TunnelTint;
            var theme = area.Theme;
            for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                var cell = new Vector2Int(x, y);
                var kind = map.Get(cell);
                int variants = FieldArt.VariantCount(kind, theme);
                Tile tile = null;
                if (FieldAutotile.IsAutotiled(kind)) tile = AutoTile(theme, kind, FieldAutotile.Mask(map, cell), FieldDecor.TileVariant(cell, variants));
                if (tile == null) tile = variants > 0 ? VariantTile(theme, kind, FieldDecor.TileVariant(cell, variants)) : TileFor(kind, false, theme);
                tunnelMap.SetTile(new Vector3Int(x, y, 0), tile);
                var prop = FieldArt.Prop(kind, theme, false);
                if (prop == null) continue;
                var p = new GameObject("TunnelProp_" + kind, typeof(SpriteRenderer));
                p.transform.SetParent(transform, false);
                p.transform.position = TunnelOrigin + new Vector3(x + 0.5f, y, 0f);
                var view = p.GetComponent<SpriteRenderer>();
                view.sprite = prop;
                view.sortingOrder = 5;
                view.color = TunnelTint;
                tunnelProps.Add(p);
            }
        }

        private void ClearTunnel()
        {
            if (tunnelMap != null) Destroy(tunnelMap.gameObject);
            tunnelMap = null;
            foreach (var p in tunnelProps) if (p != null) Destroy(p);
            tunnelProps.Clear();
            tilesAcrossOverride = null;
            ShowSwitchPrompt(null);
            ShowBombRow(false);
            CurrentDeep = null;
        }

        private GameObject MakeTunnelSprite(string name, int part, Vector3 at, float scale, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * scale;
            var view = go.GetComponent<SpriteRenderer>();
            view.sprite = ChaseCentipede.Part(part);
            view.sortingOrder = order;
            return go;
        }

        // 광차 + 카메라: 갱도 가운데 높이에 고정해 두 레일이 다 보이게 (갈아탈 때 흔들리지 않게)
        private void PlaceTunnelCart(GameObject cart, Vector3 center)
        {
            PlaceCart(cart, center, Direction.Right);
            cameraFocus = new Vector3(center.x, TunnelOrigin.y + DeepTunnel.Height / 2f - TunnelCameraDown, 0f);
        }

        // ------------------------------------------------------------------ [선로 바꾸기] · 폭탄 칸

        // [확인] 자리에 [선로 바꾸기] (사용자: 새 버튼 없이) — 금색 + 맥박 + 줄어드는 고리
        private void ShowSwitchPrompt(DeepStep? window)
        {
            switchShown = window;
            if (confirmLabel == null) return;
            if (window.HasValue)
            {
                SetConfirmReady(true);
                confirmLabel.text = "선로\n바꾸기";
                confirmLabel.fontSize = 40;
                confirmLabel.lineSpacing = 0.85f;
                if (switchRing == null)
                {
                    switchRing = UiRing.Create("SwitchRing", confirmImage.transform.parent, Palette.Gold, 8f, 260f);
                    switchRing.raycastTarget = false;
                }
                switchRing.gameObject.SetActive(true);
                Sound.Play(Sfx.IntensityUp);
            }
            else
            {
                if (switchRing != null) switchRing.gameObject.SetActive(false);
                confirmLabel.text = "확인";
                confirmLabel.fontSize = 52;
                confirmLabel.lineSpacing = 1f;
                confirmImage.rectTransform.localScale = Vector3.one;
                SetConfirmReady(false);
            }
        }

        private void UpdateSwitchPrompt(float left)
        {
            if (switchRing != null) switchRing.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(186f, 300f, left);
            confirmImage.rectTransform.localScale = Vector3.one * (1.06f + Mathf.Sin(Time.unscaledTime * 16f) * 0.06f);
        }

        // 거리 막대 오른쪽 위 폭탄 세 칸: 불붙이면 하나씩 밝아짐
        private void ShowBombRow(bool show)
        {
            if (!show)
            {
                if (bombRow != null) Destroy(bombRow);
                bombRow = null;
                bombIcons.Clear();
                return;
            }
            if (bombRow != null || chaseBar == null) return;
            var row = UiKit.Rect("BombRow", chaseBar.transform, 0.72f, 0.5f, 0.97f, 1f);
            bombRow = row.gameObject;
            var sprite = UiKit.ArtSprite("NinjaAdventure/Items/skilldoc_wordmite");
            for (int i = 0; i < DeepChase.BombsNeeded; i++)
            {
                var icon = UiKit.IconImage("Bomb" + i, row, sprite, i / 3f + 0.02f, 0.05f, (i + 1) / 3f - 0.02f, 0.95f);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.color = new Color(0.25f, 0.25f, 0.3f, 0.8f);
                bombIcons.Add(icon);
            }
        }

        private void LightBomb(int lit)
        {
            for (int i = 0; i < bombIcons.Count; i++)
                if (bombIcons[i] != null) bombIcons[i].color = i < lit ? Color.white : new Color(0.25f, 0.25f, 0.3f, 0.8f);
            if (lit > 0 && lit <= bombIcons.Count && bombIcons[lit - 1] != null) StartCoroutine(UiMotion.Pop(bombIcons[lit - 1].rectTransform, 0.3f, 1.4f));
        }
    }
}
