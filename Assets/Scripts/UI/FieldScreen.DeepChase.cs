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
    // [선로 바꾸기]는 새 버튼 없이 [확인] 자리 (사용자). 잡히면 그 페이즈 처음부터 (사용자). 배경은 더 어둡게 (갱도 색 + ChaseGloom).
    // 이기면 막다른 곳에서 보상 → 사다리로 올라가 광산 끝 역 옆 구멍으로 나옴 (#328 사용자 — ClimbOutOfTunnel · RiseFromLadder)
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

        // 앞 광차 그림의 아래 가운데. cart 오브젝트 자신의 자리는 늘 맵 원점 — 움직이는 건 그 안의 광차 (#352: 그걸 써서 화면이 튀고 돌·연기·폭발이 엉뚱한 곳에 났음)
        private static Vector3 CartBottom(GameObject cart)
        {
            var ride = cart.GetComponent<RidingCart>();
            return ride != null ? ride.LeadBottom : cart.transform.position;
        }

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
            var seat = CartBottom(cart);
            var crack = new GameObject("FloorCrack", typeof(SpriteRenderer));
            crack.transform.SetParent(transform, false);
            crack.transform.position = seat + new Vector3(0f, 0.4f, 0f);
            crack.transform.localScale = Vector3.one * 2f;
            var crackView = crack.GetComponent<SpriteRenderer>();
            crackView.sprite = ChaseCentipede.Part(ChaseCentipede.PartBulge + 1);
            crackView.sortingOrder = 6;
            Sound.StopRolling();
            Sound.Play(Sfx.CaveIn); // 바닥이 무너짐 '쿠구구구' (#328)
            Sound.Play(Sfx.CentipedeRoar);
            StartCoroutine(ShakeCamera(0.9f, 0.26f));
            for (int i = 0; i < 5; i++)
                StartCoroutine(FieldFx.Play(transform, seat + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0f, 1f), 0f), Fx.Rock, 1.3f, animationScale, 14));
            yield return WaitUnscaled(0.5f);
            Sound.Play(Sfx.FallWhoosh);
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
            Sound.Play(Sfx.CartRumble);
            StartCoroutine(ShakeCamera(0.4f, 0.2f));
            StartCoroutine(FieldFx.Play(transform, landing + new Vector3(0f, -0.4f, 0f), Fx.Dust, 1.6f, animationScale, 14, tint: new Color(0.8f, 0.72f, 0.65f)));
            yield return WaitUnscaled(0.3f);

            // 4) 바로 뒤 벽을 뚫고 지네가 나옴 (#327 사용자 '바로 지네가 뒤까지 따라붙음')
            var hole = TunnelPoint(1.2f, DeepTunnel.UpperRow);
            Sound.Play(Sfx.SkillRock);
            Sound.Play(Sfx.CaveIn);
            Sound.Play(Sfx.CentipedeRoar);
            StartCoroutine(ShakeCamera(0.7f, 0.22f));
            StartCoroutine(FieldFx.Play(transform, hole, Fx.Explosion, 2f, animationScale, 14, tint: new Color(0.85f, 0.75f, 0.65f)));
            for (int i = 0; i < 4; i++)
                StartCoroutine(FieldFx.Play(transform, hole + new Vector3(Random.Range(0f, 1.2f), Random.Range(-1f, 1f), 0f), Fx.Rock, 1.4f, animationScale, 14));
            centipede = ChaseCentipede.Create(transform, hole, Vector3.left, 12);
            centipede.Light = TunnelLight;
            centipede.Line(hole, Vector3.left, true); // 몸은 아직 벽 속
            centipede.Loom = 1f;                      // 턱을 벌린 채 튀어나옴 (#341)
            seenAlong = float.NegativeInfinity;
            seenGap = ChaseProwl.SeenGap(DeepChase.Phase2Gap);
            asking = onWall = false;
            stalk = surgeWeight = 0f;
            if (dread != null) dread.Set(ChaseProwl.NearestSeen);
            yield return WaitUnscaled(0.45f);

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

            // 6) 폭탄 3개 → 시네마틱(#357 BlastCinematicView: 펑 셋 · 광차로 탈출 · 지네의 최후) → 광차는 끝까지 굴러가 멈춤 (보상·사다리는 부른 쪽 — RailChase)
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
            float scale = Mathf.Max(0.01f, animationScale), skitter = 0f, dig = 0f, spark = 0.3f, lineFree = 0f;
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
                    Sound.StopRolling(); // 문제를 푸는 동안은 멈춤 — 굴러가는 소리도
                    // …하지만 지네는 스르르 다가오며 몸을 일으킴 (#341 — 보이기만, 거리 규칙은 그대로)
                    float near = Stalk(), creptTo = run.X - Behind(near);
                    MoveCentipede(TunnelPoint(creptTo, ChaseProwl.Row(creptTo, run.RowAt(creptTo), near)), creptTo);
                    Tremble();
                    yield return null;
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
                Sound.PlayRolling(Sfx.CartRoll);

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
                        Sound.Play(Sfx.RailSwitch); // 철컥 — 선로가 바뀜 (#328)
                        ShowSwitchPrompt(null);
                    }
                }
                confirmTapped = false;

                // 말 — 겹치지 않게 하나씩
                if (Time.unscaledTime >= lineFree && run.TryTakeLine(out var line))
                {
                    SpeakDeep(line);
                    lineFree = Time.unscaledTime + DeepLineSeconds * animationScale; // 광차와 같은 빠르기로 (테스트는 빨리 감기)
                }

                int phaseBefore = run.Phase;
                run.Tick(dt);
                if (phaseBefore == 2 && run.Phase == 3) phaseTwoDone(run.Correct);
                var at = TunnelPoint(run.X, run.RowAt(run.X));
                PlaceTunnelCart(cart, at, TailPoint(run));

                // 지네: 땅속 앞지르기 — 땅속으로 → 흙 둔덕이 앞쪽 불룩한 땅으로 → 옆에서 튀어나와 다시 뒤로
                if (run.Burrowed && centipede != null)
                {
                    var burst = TunnelPoint(DeepTunnel.BurstX, DeepTunnel.Row(run.BulgeLane ?? ChaseLane.Lower));
                    if (!wasBurrowed)
                    {
                        diveFrom = centipede.Head;
                        diveHole = MakeTunnelSprite("DiveHole", ChaseCentipede.PartHole, diveFrom, 2.4f, 6);
                        bulge = MakeTunnelSprite("Bulge", ChaseCentipede.PartBulge, burst, 1.8f, 6);
                        if (dread != null) dread.Set(3.4f); // 어디서 나올지 모르는 동안 심장박동
                        Sound.Play(Sfx.MoleDig);
                        Sound.Play(Sfx.CentipedeGrowl);
                        StartCoroutine(FieldFx.Play(transform, diveFrom, Fx.Dust, 1.8f, animationScale, 14, tint: new Color(0.8f, 0.72f, 0.65f)));
                    }
                    centipede.Underground = true;
                    dig -= dt;
                    if (dig <= 0f)
                    {
                        dig = 0.5f;
                        Sound.Play(Sfx.MoleDig); // 땅속을 파고 오는 소리 (#328 — 빠진 효과음)
                    }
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
                        bulge = MakeTunnelSprite("BurstHole", ChaseCentipede.PartHole, burst, 2.6f, 6);
                        centipede.Loom = 1f; // 튀어나오며 덮침 (#341)
                        seenAlong = float.NegativeInfinity;
                        Sound.Play(Sfx.SkillRock);
                        Sound.Play(Sfx.CentipedeGrowl);
                        StartCoroutine(ShakeCamera(0.5f, 0.2f));
                        for (int i = 0; i < 4; i++)
                            StartCoroutine(FieldFx.Play(transform, burst + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.5f, 0.8f), 0f), Fx.Rock, 1.3f, animationScale, 14));
                    }
                    // 벽 타기 · 달려들기 (#341 ChaseProwl). 튀어나온 뒤엔 내 레일 뒤쪽으로 몸을 틀어 따라옴 (한 번에 뛰지 않게)
                    float seen = Prowl(run.Gap, dt, run.StunLeft > 0f), along = run.X - Behind(seen);
                    var target = TunnelPoint(along, ChaseProwl.Row(along, run.RowAt(along), seen));
                    MoveCentipede(target, along, DeepChase.CartSpeed * 2.5f * dt);
                    ClimbEffects(ChaseProwl.Climb(along) * ChaseProwl.Spread(seen) > 0.6f, dt, 14, 6);
                    Tremble();
                }
                wasBurrowed = run.Burrowed;

                // 낙석 그림자: 앞쪽 내 레일에
                if (run.RockShadows && shadows.Count == 0)
                {
                    float row = DeepTunnel.Row(run.Lane);
                    for (int i = 0; i < 3; i++)
                        shadows.Add(MakeTunnelSprite("RockShadow", ChaseCentipede.PartShadow, TunnelPoint(DeepTunnel.RockX + 1.5f + i, row + (i == 1 ? 0.3f : -0.1f)), 1.2f, 7));
                    Sound.Play(Sfx.CaveIn); // 천장이 우르르 (#328)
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
                if (!run.Burrowed) skitter = Skitter(skitter, dt, onWall ? Mathf.Min(seenGap, SkitterGap) : seenGap);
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
            Sound.StopRolling();
        }

        // 뒤 광차(동료) 자리: 레일을 따라 한 칸 뒤 (#328)
        private Vector3 TailPoint(DeepChase run)
        {
            float x = run.X - FieldFollower.Gap;
            return TunnelPoint(x, run.RowAt(x));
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
                        MissSound = Sfx.CentipedeGrowl,
                        Slash = false
                    };
            Vector3 FocusAt() => step == DeepStep.Rockfall && shadows.Count > 0 && shadows[1] != null ? shadows[1].transform.position
                : centipede != null ? centipede.HeadTransform.position : CartBottom(cart); // 과녁은 머리에
            Vector2? Focus() => MarkPoint(FocusAt());
            if (step == DeepStep.Question) Sound.PlayLoop(Sfx.FuseHiss); // 단어마이트 도화선 (폭탄 단계는 계속 타는 중)
            preemptView.Show(question, Preemptive.AnswerSeconds, index =>
            {
                bool correct = question.IsCorrect(index);
                quiz.SubmitAnswer(question, correct);
                if (step == DeepStep.Question) Sound.StopLoop();
                if (CurrentDeep != run || run.Over) return;
                run.Answer(correct);
                var boss = centipede != null ? centipede.Head : CartBottom(cart);
                switch (step)
                {
                    case DeepStep.Question:
                        if (correct)
                        {
                            StartCoroutine(SoundLater(Sfx.CaveIn, 0.25f)); // 펑 → 천장이 무너짐 '쿠구구구' (#328 사용자)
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
                            StartCoroutine(FieldFx.Play(transform, CartBottom(cart) + new Vector3(0f, 0.8f, 0f), Fx.Smoke, 0.8f, animationScale, 14, tint: new Color(0.7f, 0.7f, 0.7f)));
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
                var at = CartBottom(cart) + new Vector3(0f, 0.6f, 0f);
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
            Sound.StopRolling();
            ShowSwitchPrompt(null);
            ShowBombRow(false);
            bubble.Hide();
            string name = boss.Species.DisplayName;
            var at = TunnelPoint(run.X, run.RowAt(run.X)); // cart의 자리는 늘 맵 원점(움직이는 건 그 안의 광차) — 그걸 써서 지네가 화면 밖으로 사라졌음 (#352)
            string what;
            string hint;
            switch (run.Catch)
            {
                case DeepCatch.Fell:
                    what = "레일이 끊겨 떨어졌다!";
                    hint = "위 레일은 끊겨 있어 — [선로 바꾸기]를 꼭 눌러!";
                    yield return FallIntoPit(cart);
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
                    Sound.Play(Sfx.MoleDig);
                    for (int i = 0; i < 4; i++)
                        StartCoroutine(FieldFx.Play(transform, at + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.5f, 0.8f), 0f), Fx.Rock, 1.3f, animationScale, 14));
                    break;
                default:
                    what = run.Catch == DeepCatch.DeadEnd ? "막다른 곳에서 잡혔다!" : $"{name}에게 잡혔다!";
                    hint = run.Bombing ? $"폭탄 {DeepChase.BombsNeeded}개를 모두 불붙여야 해!" : boss.Species.GimmickHint;
                    if (centipede != null) centipede.MoveTo(at);
                    break;
            }
            if (run.Catch != DeepCatch.Fell) StartCoroutine(ShakeCamera(0.5f, 0.2f));
            ShowToast(what, 2f);
            if (run.Catch == DeepCatch.Fell) yield return WaitUnscaled(1f); // 텅 빈 낭떠러지를 보며 — 떨어졌다는 걸 알 틈
            else yield return Bitten(at); // 얼굴이 덮치고 턱이 콱 (#341)
            var fade = GateCutscene.Create(transform);
            yield return fade.Fade(0f, 1f, 0.35f * animationScale);
            EndBite();
            StandUpCart(cart);
            yield return fade.Fade(1f, 0f, 0.35f * animationScale);
            Destroy(fade.gameObject);
            transitioning = true;
            ShowToast("이 구간 처음부터 다시!" + (hint.Length > 0 ? $"\n{hint}" : ""), 3f);
        }

        // 끊긴 레일에서 떨어짐 (#352 사용자: 떨어지는 게 안 보여서 죽은 줄 모름 — 예전엔 0.4초 동안 작아지기만):
        // 레일 끝을 넘어 미끄러짐 → 허공에서 덜컥 멈춰 '으아아아!' → 빙글 돌며 까만 바닥으로 점점 작게 → 아래에서 '쿵' + 먼지
        private IEnumerator FallIntoPit(GameObject cart)
        {
            var edge = TunnelPoint(DeepTunnel.BrokenFrom - 0.5f, DeepTunnel.UpperRow);
            var air = TunnelPoint(DeepTunnel.BrokenFrom + 2.5f, DeepTunnel.UpperRow);  // 동료 광차까지 낭떠러지 위
            var bottom = TunnelPoint(DeepTunnel.BrokenFrom + 3f, DeepTunnel.UpperRow - 0.6f);
            var ride = cart.GetComponent<RidingCart>();
            Sound.Hush(4f * animationScale);
            Sound.Play(Sfx.CartStop); // 바퀴가 레일 끝을 벗어남 '덜컹'
            StartCoroutine(ShakeCamera(0.25f, 0.12f));
            StartCoroutine(FieldFx.Play(transform, edge + new Vector3(0.3f, -0.4f, 0f), Fx.Spark, 0.9f, animationScale, 13, tint: new Color(1f, 0.8f, 0.45f)));
            float slip = 0.35f * animationScale;
            for (float t = 0f; t < slip; t += Time.unscaledDeltaTime)
            {
                float k = t / slip;
                PlaceTunnelCart(cart, Vector3.Lerp(edge, air, 1f - (1f - k) * (1f - k)));
                yield return null;
            }

            bubble.Say(FallCry, 0.9f);
            LastMineLine = FallCry;
            float hang = 0.5f * animationScale;
            for (float t = 0f; t < hang; t += Time.unscaledDeltaTime)
            {
                PlaceTunnelCart(cart, air + new Vector3(Mathf.Sin(t / animationScale * 70f) * 0.05f, 0f, 0f));
                yield return null;
            }

            PitFalls++;
            Sound.Play(Sfx.FallWhoosh);
            Haptics.Vibrate();
            float drop = 0.95f * animationScale;
            for (float t = 0f; t < drop; t += Time.unscaledDeltaTime)
            {
                float k = t / drop, fall = k * k; // 점점 빨리
                var at = Vector3.Lerp(air, bottom, fall);
                PlaceTunnelCart(cart, at);
                if (ride != null) ride.Tumble(at, at + Vector3.left * FieldFollower.Gap, Mathf.Lerp(1f, 0.1f, fall), -200f * fall, 0.85f * fall);
                yield return null;
            }
            cart.SetActive(false); // 어둠 속으로 사라짐
            bubble.Hide();
            yield return WaitUnscaled(0.3f);
            Sound.Play(Sfx.SkillHeavy); // 한참 아래에서 '쿵'
            StartCoroutine(ShakeCamera(0.35f, 0.16f));
            StartCoroutine(FieldFx.Play(transform, bottom, Fx.Dust, 1.4f, animationScale, 13, tint: new Color(0.6f, 0.55f, 0.52f)));
        }

        private const string FallCry = "으아아아아!!";
        public int PitFalls { get; private set; } // 테스트용 — 낭떠러지로 떨어지는 모습을 보여 준 수

        // 떨어지며 돌아가고 어두워진 광차를 원래대로 (다시 하기)
        private static void StandUpCart(GameObject cart)
        {
            cart.SetActive(true);
            cart.transform.localScale = Vector3.one;
            var ride = cart.GetComponent<RidingCart>();
            if (ride != null) ride.StandUp();
        }

        // 다시 하기: 광차는 그 페이즈 시작 자리, 지네는 그 뒤 레일 위에 곧게
        private void ResetDeepRun(DeepChase run, GameObject cart)
        {
            PlaceTunnelCart(cart, TunnelPoint(run.X, run.RowAt(run.X)), TailPoint(run));
            var head = TunnelPoint(run.BossX, run.RowAt(run.BossX));
            if (centipede == null) centipede = ChaseCentipede.Create(transform, head, Vector3.left, 12);
            centipede.Light = TunnelLight;
            centipede.Loom = 0f;
            ClearClawMarks();
            asking = onWall = false;
            stalk = 0f;
            seenGap = ChaseProwl.SeenGap(run.Gap);
            seenAlong = float.NegativeInfinity;
            centipede.Line(head, Vector3.left);
            centipede.MoveTo(head);
            UpdateChaseBar(run.Gap, DeepChase.MaxGap);
            ShowBombRow(false);
        }

        private IEnumerator DeepWin(DeepChase run, GameObject cart, string name)
        {
            transitioning = true;
            ShowSwitchPrompt(null);
            var bossAt = centipede != null ? centipede.Head : CartBottom(cart) - new Vector3(4f, 0f, 0f);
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
            var start = CartBottom(cart) + new Vector3(0f, 1f, 0f);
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
            foreach (var go in thrown) Destroy(go);
            bubble.Hide();
            ShowBombRow(false);
            ShowChaseBar(false); // 지네가 죽었으니 거리 막대도 (#357 — 사다리를 오를 때까지 남아 있었음)
            if (dread != null) dread.Calm();

            // 지네의 최후 시네마틱 (#357 사용자: '폭발을 뒤로하고 광차로 탈출하며 지네 죽는 거 보여주는') — 펑 셋 · 탈출 · 지네가 부서져 묻힘
            var mateData = FollowingCompanion != null ? FollowingCompanion.Data : null;
            blastView = BlastCinematicView.Create(transform, mateData);
            BlastCinemas++;
            yield return blastView.Play(animationScale);
            BombsBlasted++;
            BuryTunnel(bossAt);
            if (centipede != null) Destroy(centipede.gameObject);
            centipede = null;
            PlaceTunnelCart(cart, TunnelPoint(run.X, run.RowAt(run.X)), TailPoint(run));
            var curtain = GateCutscene.Create(transform); // 시네마틱은 검게 끝남 — 그대로 이어서 걷음
            yield return curtain.Fade(1f, 1f, 0f);
            Destroy(blastView.gameObject);
            blastView = null;
            Sound.Play(Sfx.CaveIn); // 뒤에서 아직 무너지는 소리
            StartCoroutine(ShakeCamera(0.8f, 0.12f));
            yield return curtain.Fade(1f, 0f, 0.35f * animationScale);
            Destroy(curtain.gameObject);
            ShowToast($"쿠르릉… 무너진 돌에 {UiKit.WithJosa(name, "이", "가")} 묻혔다!", 2f);
            // 광차는 끝까지 굴러가 멈춤 '덜컹 쿵'
            float x = run.X, end2 = DeepTunnel.EndX - 0.5f, roll = 1.2f * animationScale;
            Sound.PlayRolling(Sfx.CartRoll);
            for (float t = 0f; t < roll; t += Time.unscaledDeltaTime)
            {
                float k = 1f - (1f - t / roll) * (1f - t / roll);
                float cx = Mathf.Lerp(x, end2, k);
                PlaceTunnelCart(cart, TunnelPoint(cx, run.RowAt(cx)), TunnelPoint(cx - FieldFollower.Gap, run.RowAt(cx - FieldFollower.Gap)));
                yield return null;
            }
            PlaceTunnelCart(cart, TunnelPoint(end2, run.RowAt(end2)), TunnelPoint(end2 - FieldFollower.Gap, run.RowAt(end2 - FieldFollower.Gap)));
            Sound.StopRolling();
            Sound.Play(Sfx.CartStop);
            StartCoroutine(ShakeCamera(0.2f, 0.06f));
            yield return WaitUnscaled(0.5f);
        }

        private BlastCinematicView blastView;         // 나오는 동안만 (뒤로가기 = 건너뛰기)
        public int BlastCinemas { get; private set; } // 테스트용 (#357)
        public int BombsBlasted { get; private set; }
        public int LadderClimbs { get; private set; } // 테스트용 — 이긴 뒤 사다리로 올라온 수 (#328)

        // ------------------------------------------------------------------ 이긴 뒤 사다리 (#328 사용자)

        private const float LadderFootY = 8.5f;      // 갱도 사다리 아래 끝 (위 레일 바로 위 바닥 줄 가운데)
        private const float LadderTopY = 12.6f;      // 주인공이 천장 구멍으로 사라지는 높이
        private const float ClimbCellsPerSecond = 2.4f;
        private const float RiseSeconds = 0.55f;     // 끝 역 옆 구멍에서 올라오는 시간
        private const float HoleLip = 5.5f / 16f;    // 구멍 그림(mine_ladder_top)의 가운데 줄 = 칸 아래 변에서 — 이 아래로 몸이 들어가 보이지 않음
        private bool mateScripted;                   // 연출이 동료를 직접 움직이는 동안 (LateUpdate가 따라오게 하지 않음)
        private readonly List<GameObject> ladderHoles = new List<GameObject>(); // 끝 역 옆 구멍 (지역을 떠나면 치움)

        private static readonly Dictionary<string, Sprite> LadderSprites = new Dictionary<string, Sprite>();

        // Field/mine_ladder(아래 가운데 기준) · mine_ladder_top(가운데 기준) — Tools/make_mine_art.py
        private static Sprite LadderSprite(string name)
        {
            if (LadderSprites.TryGetValue(name, out var cached) && cached != null) return cached;
            var texture = Resources.Load<Texture2D>("Art/NinjaAdventure/Field/" + name);
            Sprite sprite = null;
            if (texture != null)
            {
                var pivot = name == "mine_ladder" ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, 16, 0, SpriteMeshType.FullRect);
                sprite.name = name;
            }
            LadderSprites[name] = sprite;
            return sprite;
        }

        // 막다른 곳에서 (보상을 받은 뒤): "근데 어떻게 올라가지?" → "저기봐 사다리가 있어!"(동료, 없으면 주인공) → "올라가보자" →
        // 광차에서 내려 사다리까지 걸어가 위로 올라감 (동료는 자취를 따라 한 칸 뒤) → 천장 구멍으로 사라지며 검게. 검은 막(deepFade)은 부른 쪽이 걷음
        private IEnumerator ClimbOutOfTunnel(GameObject cart)
        {
            transitioning = true;
            foreach (var line in DeepTunnel.ClimbLines)
            {
                SpeakDeep(line);
                yield return WaitLine(DeepLineSeconds);
            }
            bubble.Hide();

            // 광차에서 내림 (광차는 그 자리에 둠)
            if (riding != null)
            {
                riding.SetHero(null);
                riding.SetMate(null);
            }
            cartSeat = null;
            playerRenderer.enabled = true;
            if (follower != null) follower.BodyHidden = false;
            var seat = player.position;
            var floor = TunnelPoint(DeepTunnel.LadderX - 1f, LadderFootY - 0.5f);
            var foot = TunnelPoint(DeepTunnel.LadderX, LadderFootY - 0.5f);
            float hop = 0.3f * animationScale;
            Sound.Play(Sfx.CartRumble);
            for (float t = 0f; t < hop; t += Time.unscaledDeltaTime)
            {
                float k = t / hop;
                player.position = Vector3.Lerp(seat, floor, k) + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 0.5f, 0f);
                playerRenderer.sprite = PlayerArt.GetRun(Direction.Right, 1);
                FollowCameraX(player.position.x);
                yield return null;
            }
            player.position = floor;
            yield return WalkScripted(floor, foot, Direction.Right);

            // 사다리를 타고 위로 — 천장 구멍에 닿으면 사라지며 검게
            var top = TunnelOrigin + new Vector3(DeepTunnel.LadderX + 0.5f, LadderTopY, 0f);
            float climb = (top.y - foot.y) / ClimbCellsPerSecond * animationScale, stepEvery = 0.5f / ClimbCellsPerSecond * animationScale, nextStep = 0f;
            int frame = 0;
            for (float t = 0f; t < climb; t += Time.unscaledDeltaTime)
            {
                float k = t / climb;
                player.position = Vector3.Lerp(foot, top, k);
                if (t >= nextStep)
                {
                    nextStep += stepEvery;
                    frame++;
                    Sound.Play(Sfx.LadderStep);
                }
                playerRenderer.sprite = PlayerArt.Get(Direction.Up, frame);
                playerRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01((LadderTopY + 0.2f - (player.position.y - TunnelOrigin.y)) / 0.8f));
                if (deepFade == null && k > 0.72f)
                {
                    deepFade = GateCutscene.Create(transform);
                    StartCoroutine(deepFade.Fade(0f, 1f, 0.45f * animationScale));
                }
                yield return null;
            }
            playerRenderer.color = Color.white;
            if (deepFade == null) deepFade = GateCutscene.Create(transform);
            yield return deepFade.Fade(1f, 1f, 0.2f * animationScale);
            LadderClimbs++;
        }

        // 연출 걷기: from → to 걷는 그림 (칸 기록 없음 — 깊은 갱도는 광산 맵 밖)
        private IEnumerator WalkScripted(Vector3 from, Vector3 to, Direction facing)
        {
            float seconds = Vector3.Distance(from, to) * HeroStep * animationScale;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                player.position = Vector3.Lerp(from, to, k);
                playerRenderer.sprite = PlayerArt.Get(facing, Mathf.FloorToInt(k * Vector3.Distance(from, to) * 2f));
                FollowCameraX(player.position.x);
                yield return null;
            }
            player.position = to;
            playerRenderer.sprite = PlayerArt.Get(facing, 0);
        }

        // 깊은 갱도 카메라: 높이는 그대로 (두 레일이 다 보이게), 가로만 따라감
        private void FollowCameraX(float x)
        {
            if (cameraFocus.HasValue) cameraFocus = new Vector3(x, cameraFocus.Value.y, 0f);
        }

        // 광산 끝 역 옆 (walker는 이미 내리는 칸): 바닥 구멍(사다리 끝이 삐죽)에서 주인공이 올라와 옆 칸으로 → 동료도 올라옴 →
        // 검은 막을 걷고 "휴 다행이다". fade = 걷을 검은 막
        private IEnumerator RiseFromLadder(GateCutscene fade)
        {
            var mate = FollowingCompanion;
            mateScripted = mate != null && follower != null;
            var (holeCell, heroSpot, mateSpot) = LadderSpots(walker.Position, mateScripted);
            var holeCenter = CellCenter(holeCell);
            var hole = new GameObject("LadderHole", typeof(SpriteRenderer));
            hole.transform.SetParent(transform, false);
            hole.transform.position = holeCenter;
            var holeView = hole.GetComponent<SpriteRenderer>();
            holeView.sprite = LadderSprite("mine_ladder_top");
            holeView.sortingOrder = 6;
            ladderHoles.Add(hole);
            var lip = holeCenter + new Vector3(0f, -0.5f + HoleLip, 0f);
            if (mateScripted) follower.BodyHidden = true;

            playerRenderer.sprite = RidingCart.Top(PlayerArt.Get(Direction.Up, 0), 1);
            player.position = lip;
            cameraFocus = CameraTarget(holeCenter);
            yield return fade.Fade(1f, 0f, 0.4f * animationScale);
            Destroy(fade.gameObject);

            yield return RiseOutOfHole(lip, k => playerRenderer.sprite = RidingCart.Top(PlayerArt.Get(Direction.Up, Mathf.FloorToInt(k * 4f)), Mathf.Max(1, Mathf.RoundToInt(16 * k))));
            playerRenderer.sprite = PlayerArt.Get(Direction.Up, 0); // 가운데 기준 그림으로 — 아래 변은 그대로 구멍 가장자리
            player.position = lip + new Vector3(0f, 0.5f, 0f);
            walker.WarpTo(holeCell);
            if (heroSpot != holeCell) yield return HopTo(heroSpot);
            else
            {
                player.position = holeCenter;
                walker.Face(Direction.Down);
            }
            playerRenderer.sprite = PlayerArt.Get(walker.Facing, 0);

            if (mateScripted)
            {
                var stand = mateSpot.HasValue ? CellCenter(mateSpot.Value) : holeCenter;
                var rise = new GameObject("MateRise", typeof(SpriteRenderer));
                rise.transform.SetParent(transform, false);
                rise.transform.position = lip;
                var riseView = rise.GetComponent<SpriteRenderer>();
                riseView.sortingOrder = 9;
                follower.StandAt(holeCenter, player.position, Direction.Up);
                var up = follower.BodySprite;
                yield return RiseOutOfHole(lip, k => riseView.sprite = RidingCart.Top(up, Mathf.Max(1, Mathf.RoundToInt(16 * k))));
                Destroy(rise);
                follower.BodyHidden = false;
                float hop = 0.28f * animationScale;
                for (float t = 0f; t < hop; t += Time.unscaledDeltaTime)
                {
                    float k = t / hop;
                    follower.StandAt(Vector3.Lerp(holeCenter, stand, k) + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 0.35f, 0f), player.position, walker.Facing);
                    yield return null;
                }
                follower.StandAt(stand, player.position, walker.Facing);
                mateScripted = false;
            }
            cameraFocus = null;
            yield return SayChase(DeepTunnel.SafeAtLast, 1.8f);
            bubble.Hide();
        }

        // 구멍·주인공·동료 자리 (#328 캡처): 구멍은 내린 칸 둘레에서 — 끝 역 이름표가 덮는 칸(역 바로 위)은 피함.
        // 주인공은 구멍 옆(가로, 끝 역에서 먼 쪽 먼저 — 위로 내리면 구멍이 발밑에 가려 보임), 동료는 구멍 건너편이나 주인공 옆.
        // 셋이 가로로 나란히 설 수 있는 구멍 자리를 먼저 고르고, 없으면 처음 찾은 자리
        public Vector2Int LadderHoleCell { get; private set; } // 테스트용
        private (Vector2Int hole, Vector2Int hero, Vector2Int? mate) LadderSpots(Vector2Int exit, bool withMate)
        {
            var station = FindStationNextTo(exit);
            var tagCell = station + Vector2Int.up;
            bool Free(Vector2Int c) => c != tagCell && FreeFloor(c);
            (Vector2Int hole, Vector2Int hero, Vector2Int? mate)? first = null;
            foreach (var hole in new[] { exit, exit + Vector2Int.left, exit + Vector2Int.right, exit + (exit - station), exit + Vector2Int.up, exit + Vector2Int.down })
            {
                if (!Free(hole)) continue;
                var left = hole + Vector2Int.left;
                var right = hole + Vector2Int.right;
                bool leftFar = (left - station).sqrMagnitude >= (right - station).sqrMagnitude;
                Vector2Int? hero = null;
                foreach (var c in new[] { leftFar ? left : right, leftFar ? right : left, hole + Vector2Int.down, hole + Vector2Int.up })
                    if (Free(c)) { hero = c; break; }
                if (hero == null) { first ??= (hole, hole, null); continue; }
                Vector2Int? mate = null;
                foreach (var c in new[] { hole + (hole - hero.Value), hero.Value + (hero.Value - hole), hole + Vector2Int.up, hole + Vector2Int.down, hero.Value + Vector2Int.up, hero.Value + Vector2Int.down })
                    if (c != hero.Value && c != hole && Free(c)) { mate = c; break; }
                // 동료 자리가 주인공 너머면 둘을 바꿈 — 주인공이 두 칸 뛰고 동료가 바로 옆 (동료가 주인공을 넘어 뛰지 않게)
                if (withMate && mate.HasValue && mate.Value == hero.Value + (hero.Value - hole)) (hero, mate) = (mate, hero);
                bool inRow = hero.Value.y == hole.y && (!withMate || mate.HasValue && mate.Value.y == hole.y);
                if (inRow) { LadderHoleCell = hole; return (hole, hero.Value, mate); }
                first ??= (hole, hero.Value, mate);
            }
            var pick = first ?? (exit, exit, null);
            LadderHoleCell = pick.hole;
            return pick;
        }

        // 구멍에서 올라옴: k 0 → 1 (몸이 보이는 비율), 사다리 '톡' 세 번
        private IEnumerator RiseOutOfHole(Vector3 lip, System.Action<float> show)
        {
            float rise = RiseSeconds * animationScale;
            int steps = 0;
            for (float t = 0f; t < rise; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / rise);
                show(k);
                if (k * 3f >= steps)
                {
                    steps++;
                    Sound.Play(Sfx.LadderStep);
                }
                yield return null;
            }
            show(1f);
        }

        // 구멍에서 옆 칸으로 폴짝
        private IEnumerator HopTo(Vector2Int cell)
        {
            var from = player.position;
            var to = CellCenter(cell);
            var facing = FacingToward(cell - walker.Position);
            float hop = 0.28f * animationScale;
            for (float t = 0f; t < hop; t += Time.unscaledDeltaTime)
            {
                float k = t / hop;
                player.position = Vector3.Lerp(from, to, k) + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 0.35f, 0f);
                playerRenderer.sprite = PlayerArt.GetRun(facing, 1);
                yield return null;
            }
            walker.WarpTo(cell);
            walker.Face(facing);
            SnapPlayer();
            session.World.SetPosition(area.AreaId, walker.Position);
            minimap.SetPlayer(cell);
        }

        private bool FreeFloor(Vector2Int cell) => walker.CanStand(cell) && walker.Map.Get(cell) != FieldTile.Station;

        private Vector2Int FindStationNextTo(Vector2Int cell)
        {
            foreach (var step in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                if (walker.Map.Get(cell + step) == FieldTile.Station) return cell + step;
            return cell + Vector2Int.left;
        }

        // 지역을 떠나면 끝 역 옆 구멍을 치움
        private void ClearLadderHoles()
        {
            foreach (var h in ladderHoles) if (h != null) Destroy(h);
            ladderHoles.Clear();
        }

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
            // 막다른 곳 위 벽에 걸친 사다리 (#328 — 이긴 뒤 이걸로 올라감)
            var ladder = new GameObject("TunnelLadder", typeof(SpriteRenderer));
            ladder.transform.SetParent(transform, false);
            ladder.transform.position = TunnelOrigin + new Vector3(DeepTunnel.LadderX + 0.5f, LadderFootY, 0f);
            var ladderView = ladder.GetComponent<SpriteRenderer>();
            ladderView.sprite = LadderSprite("mine_ladder");
            ladderView.sortingOrder = 6;
            ladderView.color = TunnelTint;
            tunnelProps.Add(ladder);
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
            ClearClawMarks();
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
        private void PlaceTunnelCart(GameObject cart, Vector3 center, Vector3? tail = null)
        {
            PlaceCart(cart, center, Direction.Right, tail);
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
