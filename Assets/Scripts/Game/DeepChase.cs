using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WordRPG.Game
{
    // 광산 보스 추격 2·3페이즈 (#327 사용자 '추격 3배'): 1페이즈(ChaseRun — 광산 레일) 끝 역에서 바닥이 무너져 더 깊은 갱도로 떨어짐 →
    // 두 줄 레일(위·아래)을 오른쪽으로 달림.
    //   2페이즈 = 단어 문제(맞히면 단어마이트로 지네를 막음) + 갈림길(위 레일이 끊겨 있음 → [확인] 자리의 [선로 바꾸기]를 꼭 눌러야 함)
    //   3페이즈 = 낙석(그림자 → 한 문제: 맞히면 빨라져서 피하고 돌이 지네 위로 / 틀리면 맞아서 느려짐) ·
    //            땅속 앞지르기(지네가 땅속으로 → 앞쪽 내 레일의 땅이 불룩 → [선로 바꾸기]) · 폭탄 3개(도화선이 타는 동안 연달아 문제 — 세 개를 다 붙이면
    //            갱도가 무너져 지네가 묻힘 = 승리, 막다른 곳까지 못 붙이면 잡힘)
    // 잡히면 그 페이즈 처음부터 (사용자). 거리·위치는 칸. 화면(FieldScreen.MineChase)은 Tick을 부르고, 문제(Asking)가 떠 있는 동안은 부르지 않음.
    // 해야 할 일(문제·[선로 바꾸기])끼리는 MinCalmCells 넘게 떨어뜨림 (#328 사용자: 폭탄 던지기와 끊긴 레일이 너무 가까워 눈이 바쁨).
    // 이기면 막다른 곳의 사다리로 올라감 (#328 사용자 — ClimbLines)
    public enum ChaseLane { Upper, Lower }
    public enum DeepStep { Line, Question, Fork, Rockfall, Dig, Bombs }
    public enum ChaseSpeaker { Hero, Companion }
    public enum DeepCatch { None, Bitten, Fell, Ambushed, DeadEnd } // 물림 · 끊긴 레일로 떨어짐 · 땅속에서 덮침 · 막다른 곳

    public readonly struct DeepEvent
    {
        public readonly DeepStep Step;
        public readonly float At;              // 광차가 이 칸(x)에 닿으면
        public readonly int Phase;
        public readonly ChaseSpeaker Speaker;  // 말 (Line)
        public readonly string Text;

        public DeepEvent(DeepStep step, float at, int phase, ChaseSpeaker speaker = ChaseSpeaker.Hero, string text = null)
        {
            Step = step;
            At = at;
            Phase = phase;
            Speaker = speaker;
            Text = text ?? "";
        }
    }

    // 더 깊은 갱도: 글자 맵 (화면은 광산 맵과 따로 그림 — 광산 맵·레일 규칙은 그대로, 사용자 결정) + 사건 자리
    public static class DeepTunnel
    {
        public const int Width = EndX + 6, Height = 13;
        public const int UpperRow = 7, LowerRow = 5;      // 두 줄 레일 (가운데 줄 6 = 갈아타는 곳만 레일)
        public const float LandX = 8f;                    // 떨어진 곳 = 2페이즈 시작 (위 레일)
        public const int ForkX = 58;                      // 갈림길: 아래 레일이 여기서 갈라짐
        public const int BrokenFrom = 62, BrokenTo = 68;  // 위 레일이 끊긴 곳 (낭떠러지)
        public const float Phase3X = 102f;                // 3페이즈 시작 (아래 레일)
        public const float RockX = 114f;                  // 낙석 문제
        public const float RockWarn = 5f;                 // 그림자가 먼저 보이는 거리
        public const float DigDiveX = 132f;               // 지네가 땅속으로
        public const int DigX = 140;                      // 땅속 앞지르기 — 갈아타는 곳
        public const float BurstX = 145f;                 // 불룩한 땅 = 튀어나오는 곳
        public const float BombsX = 160f;                 // 폭탄 3개
        public const int EndX = 180;                      // 막다른 곳 (레일 끝 멈춤 막이)
        public const float SwitchLead = 6f;               // 갈아타는 곳 몇 칸 앞부터 [선로 바꾸기] (광차 빠르기로 1초)
        public const float SwitchLate = 0.3f;             // 이 칸 앞까지 눌러야 함
        public const float MinCalmCells = 14f;            // 해야 할 일 사이 (광차 빠르기로 2초 넘게) — #328 사용자 '눈이 바쁨'
        public const int LadderX = EndX + 2;              // 막다른 곳 사다리 (위 벽을 타고 올라감)

        // 사용자 대사 (#327 — 글 그대로, '이대론는'만 고침). 말하는 사람이 적혀 있지 않은 말 = 주인공, '아라:' = 함께 다니는 동료 (없으면 주인공)
        public const string PhaseOneEnd = "휴.. 따돌린 것 같아";
        public const string Roar = "쿠오..!!!";
        public const string WhatSound = "무슨소리지?";

        public static readonly DeepEvent[] Events =
        {
            new DeepEvent(DeepStep.Line, 10f, 2, ChaseSpeaker.Hero, "어떡해! 지네가 많이 화난 것 같아!"),
            new DeepEvent(DeepStep.Question, 20f, 2),
            new DeepEvent(DeepStep.Line, 28f, 2, ChaseSpeaker.Hero, "이대로는 못 따돌리겠는데?"),
            new DeepEvent(DeepStep.Question, 36f, 2),
            new DeepEvent(DeepStep.Fork, ForkX, 2),                        // [선로 바꾸기] = ForkX - SwitchLead부터 (Q 36 뒤 16칸)
            new DeepEvent(DeepStep.Line, 74f, 2, ChaseSpeaker.Hero, "점점 가까워져!!"),
            new DeepEvent(DeepStep.Question, 84f, 2),                      // 끊긴 레일(~68) 뒤 16칸
            new DeepEvent(DeepStep.Line, 90f, 2, ChaseSpeaker.Companion, "폭탄을 여러개 써볼까?"),
            new DeepEvent(DeepStep.Line, 96f, 2, ChaseSpeaker.Hero, "좋아 그럼 폭탄 3개를 한번에 불붙여서 터뜨려보자"),
            new DeepEvent(DeepStep.Rockfall, RockX, 3),
            new DeepEvent(DeepStep.Dig, DigDiveX, 3),
            new DeepEvent(DeepStep.Bombs, BombsX, 3),
        };

        // 이긴 뒤 (#328 사용자 — 글 그대로, '자기봐'만 '저기봐'로 고침): 보상을 받은 다음 → 이 말들 → 사다리로 올라감 → 올라와서 SafeAtLast.
        // 동료의 말은 함께 다니는 동료가 (없으면 주인공이)
        public static readonly DeepEvent[] ClimbLines =
        {
            new DeepEvent(DeepStep.Line, EndX, 3, ChaseSpeaker.Hero, "근데 어떻게 올라가지?"),
            new DeepEvent(DeepStep.Line, EndX, 3, ChaseSpeaker.Companion, "저기봐 사다리가 있어!"),
            new DeepEvent(DeepStep.Line, EndX, 3, ChaseSpeaker.Hero, "올라가보자"),
        };
        public const string SafeAtLast = "휴 다행이다";

        // 해야 할 일이 화면을 차지하는 구간 [시작, 끝] (칸): 문제 = 그 칸 · 갈림길 = [선로 바꾸기]가 뜰 때부터 끊긴 레일 끝까지 ·
        // 땅속 앞지르기 = 땅속으로 들어갈 때부터 튀어나올 때까지 · 폭탄 = 폭탄 칸부터 막다른 곳까지 (#328 — 이것끼리 MinCalmCells 넘게)
        public static IEnumerable<(float from, float to, DeepStep step)> Busy()
        {
            foreach (var e in Events)
                switch (e.Step)
                {
                    case DeepStep.Question: yield return (e.At, e.At, e.Step); break;
                    case DeepStep.Rockfall: yield return (e.At - RockWarn, e.At, e.Step); break;
                    case DeepStep.Fork: yield return (ForkX - SwitchLead, BrokenTo, e.Step); break;
                    case DeepStep.Dig: yield return (DigDiveX, BurstX, e.Step); break;
                    case DeepStep.Bombs: yield return (BombsX, EndX, e.Step); break;
                }
        }

        public static float Row(ChaseLane lane) => lane == ChaseLane.Upper ? UpperRow : LowerRow;
        public static ChaseLane Other(ChaseLane lane) => lane == ChaseLane.Upper ? ChaseLane.Lower : ChaseLane.Upper;
        public static float StartOf(int phase) => phase >= 3 ? Phase3X : LandX;

        private static string map;
        public static string Map => map ??= BuildMap();

        // 위·아래 3줄 벽 · 가운데 바닥 7줄. 위 레일 = 왼쪽 끝부터, 아래 레일 = 갈림길부터. 갈아타는 곳 = 가운데 줄 레일 한 칸.
        // 위 레일 끊긴 곳 = 낭떠러지 3줄. 꾸밈 = 천장 쪽 나무 버팀목 'b' · 바닥 쪽 돌무더기 'o' (막힘 — 레일엔 안 닿음)
        public static string BuildMap()
        {
            var grid = new char[Width, Height];
            for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                bool wall = y < 3 || y > 9 || x < 2 || x >= EndX + 3;
                grid[x, y] = wall ? '#' : '.';
            }
            for (int x = 2; x <= EndX; x++)
            {
                if (x < BrokenFrom || x > BrokenTo) grid[x, UpperRow] = 'r';
                if (x >= ForkX) grid[x, LowerRow] = 'r';
            }
            for (int x = BrokenFrom; x <= BrokenTo; x++)
            for (int y = UpperRow - 1; y <= UpperRow + 1; y++)
                grid[x, y] = '_';
            grid[ForkX, (UpperRow + LowerRow) / 2] = 'r';
            grid[DigX, (UpperRow + LowerRow) / 2] = 'r';
            for (int x = 12; x < EndX - 4; x += 13)
                if (x < BrokenFrom - 1 || x > BrokenTo + 1) grid[x, 9] = 'b';
            for (int x = 18; x < EndX - 4; x += 17) grid[x, 3] = 'o';
            grid[3, 4] = 'P'; // 글자 맵의 시작 자리 (쓰지 않음 — 광차는 LandX에 떨어짐)

            var text = new StringBuilder();
            for (int y = Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < Width; x++) text.Append(grid[x, y]);
                if (y > 0) text.Append('\n');
            }
            return text.ToString();
        }
    }

    public class DeepChase
    {
        public const float CartSpeed = 6f;       // 광차 (칸/초) — 1페이즈와 같음
        public const float FarClosing = 1.4f;    // 멀면 이만큼 빨리 다가옴 (많이 화남 — 1페이즈는 1)
        public const float NearClosing = 0.08f;  // 가까우면 바짝 붙은 채 천천히 ('점점 가까워져!!') — 문제 사이가 길어져서 한 번 틀려도 다음 문제까지 버티게 (#328, 예전 0.15)
        public const float NearGap = 3.5f;
        public const float MaxGap = 8f;          // 화면에서 지네가 너무 멀어지지 않게
        public const float CaughtGap = 0.8f;
        public const float Phase2Gap = 6f;       // 벽을 뚫고 나왔을 때 거리
        public const float Phase3Gap = 6f;       // 3페이즈를 다시 할 때 거리
        public const float StunSeconds = 1.4f;   // 문제를 맞힘 → 단어마이트로 막힘
        public const float LungeCells = 2f;      // 틀림 → 바짝 (한 번 틀려도 다음을 맞히면 버팀 — 두 번 연달아 틀리면 잡힘)
        public const float BoostSpeed = 1.7f, BoostSeconds = 1.2f, RockStun = 1f; // 낙석: 맞히면 빨라져서 피하고 돌이 지네 위로
        public const float SlowSpeed = 0.6f, SlowSeconds = 0.6f;                  // 낙석: 틀리면 맞아서 느려짐
        public const float DigGapAfter = 5f, EmergeSeconds = 0.6f;                // 땅속 앞지르기를 피한 뒤 (지네가 땅에서 나와 다시 뒤로)
        public const int BombsNeeded = 3;
        public const float BombEvery = 0.45f, BombStun = 0.5f, DudLunge = 1.2f;  // 폭탄: 문제 사이 · 붙이면 움찔 · 불발이면 다가옴

        private readonly List<(int at, ChaseLane from, ChaseLane to)> switches = new List<(int, ChaseLane, ChaseLane)>();
        private readonly Queue<DeepEvent> lines = new Queue<DeepEvent>();
        private readonly ChaseLane startLane;
        private readonly float skipLinesBefore;
        private int next;
        private float untilBomb;

        public int Phase { get; private set; }
        public float X { get; private set; }               // 광차가 있는 칸 (갱도 x)
        public float Gap { get; private set; }             // 지네와의 거리 (레일을 따라)
        public float StunLeft { get; private set; }
        public float BoostLeft { get; private set; }
        public float SlowLeft { get; private set; }
        public DeepStep? Asking { get; private set; }      // 답을 기다리는 문제 (Question·Rockfall·Bombs)
        public DeepCatch Catch { get; private set; }
        public bool Blasted { get; private set; }          // 폭탄 3개 = 갱도가 무너져 지네가 묻힘
        public bool Burrowed { get; private set; }         // 지네가 땅속 (땅속 앞지르기)
        public ChaseLane? BulgeLane { get; private set; }  // 불룩해진 레일
        public int Bursts { get; private set; }            // 땅속에서 튀어나온 수 (화면 연출용)
        public bool Bombing { get; private set; }          // 폭탄 단계 (도화선이 타는 중)
        public int BombsLit { get; private set; }
        public int Duds { get; private set; }
        public int Correct { get; private set; }
        public int Wrong { get; private set; }

        public bool Caught => Catch != DeepCatch.None;
        public bool Over => Caught || Blasted;
        public float BossX => X - Gap;
        public ChaseLane Lane => LaneAt(X);
        public bool RockShadows => Phase >= 3 && (Asking == DeepStep.Rockfall || (X >= DeepTunnel.RockX - DeepTunnel.RockWarn && next <= RockIndex));
        public float Length => DeepTunnel.EndX - DeepTunnel.StartOf(Phase);

        private static int RockIndex => System.Array.FindIndex(DeepTunnel.Events, e => e.Step == DeepStep.Rockfall);

        // phase 2 = 떨어진 곳(위 레일)부터 · 3 = 3페이즈 시작(아래 레일)부터. skipLinesBefore = 다시 할 때 이미 본 말은 건너뜀
        public DeepChase(int phase = 2, float skipLinesBefore = 0f)
        {
            Phase = phase >= 3 ? 3 : 2;
            X = DeepTunnel.StartOf(Phase);
            Gap = Phase == 3 ? Phase3Gap : Phase2Gap;
            startLane = Phase == 3 ? ChaseLane.Lower : ChaseLane.Upper;
            this.skipLinesBefore = skipLinesBefore;
            while (next < DeepTunnel.Events.Length && DeepTunnel.Events[next].At < X) next++;
        }

        // 그 칸에서 광차가 달리는 레일 (갈아탄 곳을 지나면 바뀜)
        public ChaseLane LaneAt(float x)
        {
            var lane = startLane;
            foreach (var (at, _, to) in switches)
                if (x >= at) lane = to;
            return lane;
        }

        // 그리기용 줄 높이: 갈아타는 곳 앞뒤 한 칸 동안 부드럽게 넘어감
        public float RowAt(float x)
        {
            float row = DeepTunnel.Row(startLane);
            foreach (var (at, from, to) in switches)
            {
                if (x <= at - 1f) continue;
                float k = x >= at + 1f ? 1f : Mathf.SmoothStep(0f, 1f, (x - (at - 1f)) / 2f);
                row = Mathf.Lerp(DeepTunnel.Row(from), DeepTunnel.Row(to), k);
            }
            return row;
        }

        // [선로 바꾸기]를 누를 때: 갈림길(2페이즈, 위 레일이 끊김) · 땅속 앞지르기(지네가 땅속) — 갈아타는 곳 SwitchLead칸 앞부터
        public DeepStep? SwitchWindow
        {
            get
            {
                if (Over || Asking.HasValue) return null;
                if (Phase == 2 && !Switched(DeepTunnel.ForkX) && InWindow(DeepTunnel.ForkX)) return DeepStep.Fork;
                if (Burrowed && !Switched(DeepTunnel.DigX) && InWindow(DeepTunnel.DigX)) return DeepStep.Dig;
                return null;
            }
        }

        // 남은 시간 (1 = 막 떴음 → 0 = 마지막) — 버튼의 줄어드는 고리
        public float SwitchLeft
        {
            get
            {
                var window = SwitchWindow;
                if (!window.HasValue) return 0f;
                int at = window == DeepStep.Fork ? DeepTunnel.ForkX : DeepTunnel.DigX;
                return Mathf.Clamp01((at - DeepTunnel.SwitchLate - X) / (DeepTunnel.SwitchLead - DeepTunnel.SwitchLate));
            }
        }

        public bool Switched(int connector) => switches.Exists(s => s.at == connector);

        private bool InWindow(int connector) => X >= connector - DeepTunnel.SwitchLead && X < connector - DeepTunnel.SwitchLate;

        public bool PressSwitch()
        {
            var window = SwitchWindow;
            if (!window.HasValue) return false;
            int at = window == DeepStep.Fork ? DeepTunnel.ForkX : DeepTunnel.DigX;
            var from = LaneAt(at - 0.01f);
            switches.Add((at, from, DeepTunnel.Other(from)));
            return true;
        }

        // 말할 차례가 된 대사 (문제와 겹치지 않게 화면이 꺼내 감)
        public bool TryTakeLine(out DeepEvent line)
        {
            if (lines.Count > 0)
            {
                line = lines.Dequeue();
                return true;
            }
            line = default;
            return false;
        }

        public void Tick(float seconds)
        {
            if (Over || Asking.HasValue || seconds <= 0f) return;
            float speed = CartSpeed * (BoostLeft > 0f ? BoostSpeed : SlowLeft > 0f ? SlowSpeed : 1f);
            float moved = Mathf.Min(speed * seconds, DeepTunnel.EndX - X);
            X += moved;
            BoostLeft = Mathf.Max(0f, BoostLeft - seconds);
            SlowLeft = Mathf.Max(0f, SlowLeft - seconds);
            if (!Burrowed)
            {
                float stunned = Mathf.Min(StunLeft, seconds);
                StunLeft -= stunned;
                float closing = Gap > NearGap ? FarClosing : NearClosing;
                Gap = Mathf.Min(MaxGap, Gap + moved - (CartSpeed + closing) * (seconds - stunned));
                if (Gap <= CaughtGap)
                {
                    Catch = DeepCatch.Bitten;
                    return;
                }
            }
            if (Phase == 2 && X >= DeepTunnel.Phase3X) Phase = 3;

            // 갈림길: 위 레일에 남아 있으면 끊긴 곳에서 떨어짐
            if (X >= DeepTunnel.BrokenFrom - 0.5f && X <= DeepTunnel.BrokenTo && LaneAt(X) == ChaseLane.Upper)
            {
                X = DeepTunnel.BrokenFrom - 0.5f;
                Catch = DeepCatch.Fell;
                return;
            }
            // 땅속 앞지르기: 불룩한 땅 바로 앞 — 그 레일에 있으면 덮침, 아니면 옆에서 튀어나와 다시 뒤로
            if (Burrowed && X >= DeepTunnel.BurstX - 1f)
            {
                if (LaneAt(X) == BulgeLane)
                {
                    Catch = DeepCatch.Ambushed;
                    return;
                }
                Burrowed = false;
                Bursts++;
                Gap = DigGapAfter;
                StunLeft = EmergeSeconds;
            }
            if (Bombing && !Blasted)
            {
                untilBomb -= seconds;
                if (untilBomb <= 0f) Asking = DeepStep.Bombs;
            }
            if (X >= DeepTunnel.EndX && !Blasted)
            {
                Catch = DeepCatch.DeadEnd;
                return;
            }
            while (!Asking.HasValue && next < DeepTunnel.Events.Length && X >= DeepTunnel.Events[next].At)
            {
                var step = DeepTunnel.Events[next++];
                switch (step.Step)
                {
                    case DeepStep.Line:
                        if (step.At >= skipLinesBefore) lines.Enqueue(step);
                        break;
                    case DeepStep.Question:
                    case DeepStep.Rockfall:
                        Asking = step.Step;
                        break;
                    case DeepStep.Dig:
                        Burrowed = true;
                        BulgeLane = LaneAt(X);
                        break;
                    case DeepStep.Bombs:
                        Bombing = true;
                        Asking = DeepStep.Bombs;
                        break;
                }
            }
        }

        // 문제에 답함 (Asking이 있을 때만)
        public void Answer(bool correct)
        {
            if (!Asking.HasValue || Over) return;
            var step = Asking.Value;
            Asking = null;
            if (correct) Correct++;
            else Wrong++;
            switch (step)
            {
                case DeepStep.Question:
                    if (correct) StunLeft = StunSeconds;
                    else Gap -= LungeCells;
                    break;
                case DeepStep.Rockfall:
                    if (correct)
                    {
                        BoostLeft = BoostSeconds;
                        StunLeft = RockStun;
                    }
                    else SlowLeft = SlowSeconds;
                    break;
                case DeepStep.Bombs:
                    if (correct)
                    {
                        BombsLit++;
                        StunLeft = Mathf.Max(StunLeft, BombStun);
                        if (BombsLit >= BombsNeeded)
                        {
                            Blasted = true;
                            Bombing = false;
                        }
                    }
                    else
                    {
                        Duds++;
                        Gap -= DudLunge;
                    }
                    untilBomb = BombEvery;
                    break;
            }
            if (!Blasted && Gap <= CaughtGap) Catch = DeepCatch.Bitten;
        }
    }
}
