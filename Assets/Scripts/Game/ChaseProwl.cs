using System.Collections.Generic;
using UnityEngine;

namespace WordRPG.Game
{
    // 추격 지네가 '보이는' 움직임 (#341 사용자: "지네가 너무 만만해보이네 벽도 막 타고 했으면 좋겠는데 진짜 공포스럽게 다가오면 좋겠어").
    // 거리·문제·잡힘 규칙(ChaseRun·DeepChase)은 그대로 — 여기 값은 화면에만 쓰여서 난이도를 바꾸지 않음.
    //   · 벽 타기: 광산 레일에선 굽은 길을 벽 위로 질러가고 좌우 벽을 오가며, 깊은 갱도에선 정해 둔 구간에서 위·아래 벽을 탐 (끊긴 레일은 벽으로 건넘)
    //   · 달려들기: 멈칫 → 확 (진짜 지네처럼 고르지 않게)
    //   · 문제를 푸는 동안 스르르 다가옴 (맞히면 물러나고 틀리면 그대로 덮침)
    public static class ChaseProwl
    {
        // ------------------------------------------------------------------ 거리

        public const float NearestSeen = 1.7f;   // 잡히기 전엔 턱 끝을 이보다 가까이 그리지 않음
        public const float MateRoom = 1f;        // 동료가 탄 뒤 광차가 있으면 그만큼 더 뒤에
        private const float FullUntil = 5.5f, FarSquash = 0.1f;

        // 규칙의 거리 → 화면의 거리: 멀리 떼어 놓아도 화면 끝에 눈과 턱은 보이게 줄임 (예전엔 1페이즈 내내 화면 밖)
        public static float SeenGap(float gap) =>
            Mathf.Max(NearestSeen, gap <= FullUntil ? gap : FullUntil + (gap - FullUntil) * FarSquash);

        public const float SurgeCells = 1.1f, SurgeEvery = 1.5f;
        private const float SurgeRise = 0.2f, SurgeHold = 0.12f;

        // 달려들기 (0~1): 0.2초 만에 확 → 잠깐 → 천천히 처짐. 두 번에 한 번은 짧게
        public static float Surge(float seconds)
        {
            if (seconds <= 0f) return 0f;
            int beat = Mathf.FloorToInt(seconds / SurgeEvery);
            float t = seconds - beat * SurgeEvery;
            float height = beat % 2 == 0 ? 1f : 0.55f;
            if (t < SurgeRise) return height * Mathf.SmoothStep(0f, 1f, t / SurgeRise);
            t -= SurgeRise + SurgeHold;
            return t <= 0f ? height : height * (1f - Mathf.SmoothStep(0f, 1f, t / (SurgeEvery - SurgeRise - SurgeHold)));
        }

        // 문제를 푸는 동안 다가온 칸: progress = 쓴 시간 비율(0~1). 처음엔 슬금슬금, 끝에 가까울수록 빠르게 바로 뒤까지
        public static float Creep(float seenGap, float progress)
        {
            float k = Mathf.Clamp01(progress);
            return Mathf.Max(0f, seenGap - NearestSeen) * (0.35f * k + 0.65f * k * k);
        }

        // 가까움 0~1 (빨간 가장자리·심장박동·턱 놀림): 5칸부터 느껴지고 2칸이면 가장 셈
        public static float Dread(float seenGap) => Mathf.Clamp01((5.2f - seenGap) / 3.2f);

        // 심장박동 사이 (초): 가까울수록 빠르게
        public static float BeatSeconds(float dread) => Mathf.Lerp(1.05f, 0.46f, Mathf.Clamp01(dread));

        // ------------------------------------------------------------------ 등장 (#346)

        // 쫓기 시작할 때 턱 끝에서 주인공까지 (칸) — 자다가 깨어나던 때(#341)와 같은 거리라 달아나기 난이도가 그대로
        public const float EntranceGap = 3.9f;
        private const float EntranceTurns = 1.25f, EntranceWide = 3.8f, EntranceTall = 1.4f;

        // 벽을 뚫고 쏟아져 나오는 길: 벽 → 주인공 앞을 한 바퀴 넘게 휘돌며 온몸이 벽에서 다 나옴 → EntranceGap 앞에서 주인공을 향해 멈춤.
        // 주인공이 벽에 가까우면 그만큼만 (늘 벽과 주인공 사이). 꺾은선이라 촘촘히 돌려줌
        public static List<Vector2> EntrancePath(Vector2 wall, Vector2 hero)
        {
            var up = wall - hero;
            float distance = up.magnitude;
            up = distance > 1e-3f ? up / distance : Vector2.up;
            var side = new Vector2(up.y, -up.x); // 주인공이 벽을 볼 때 오른쪽
            var end = hero + up * Mathf.Min(EntranceGap, distance);
            const float tighten = 0.25f;         // 뒤쪽 반 바퀴 동안 안쪽으로 감김 (끝 조금은 그대로 — 주인공을 똑바로 보게)
            var center = end - side * (EntranceWide * tighten);
            var path = new List<Vector2> { wall };
            const int steps = 60;
            for (int i = 0; i <= steps; i++)
            {
                float turn = EntranceTurns * i / steps;
                float size = Mathf.Lerp(1f, tighten, Mathf.InverseLerp(EntranceTurns - 0.7f, EntranceTurns - 0.15f, turn));
                float angle = Mathf.PI * (0.5f - 2f * turn); // 벽 쪽에서 시작해 시계 방향 → 주인공을 향해 내려오며 끝남
                path.Add(center + (side * (Mathf.Cos(angle) * EntranceWide) + up * (Mathf.Sin(angle) * EntranceTall)) * size);
            }
            return path;
        }

        // ------------------------------------------------------------------ 벽

        // 바짝 붙으면 벽에서 내려와 레일 위 바로 뒤로 (0 = 레일, 1 = 벽까지)
        public static float Spread(float seenGap) => Mathf.Clamp01((seenGap - 2.2f) / 1.6f);

        private const float WeaveCells = 2.2f, WeaveLength = 17f;

        // 광산 레일: 달린 거리에 따라 왼쪽 벽 ↔ 오른쪽 벽 (칸, 레일에서 옆으로). 벽에 붙어 있는 시간이 길고 건너는 건 짧게
        public static float Weave(float distance) =>
            Mathf.Clamp(Mathf.Sin(distance * Mathf.PI * 2f / WeaveLength) * 1.7f, -1f, 1f) * WeaveCells;

        public readonly struct WallRun
        {
            public readonly float From, To, Row;   // 머리가 이 칸(갱도 x)들 사이에 있으면 그 줄(벽 위)로

            public WallRun(float from, float to, float row)
            {
                From = from;
                To = to;
                Row = row;
            }
        }

        public const float ClimbCells = 3f;        // 벽에 오르내리는 동안 앞으로 가는 칸
        public const float UpperWall = 10.9f, LowerWall = 1.7f; // 갱도 바닥은 3~9줄 — 벽 위

        // 깊은 갱도의 벽 타기 구간 (DeepTunnel 칸). 문제가 뜰 때는 아래 벽에 있지 않게(단어 글자와 겹침) 하고, 땅속으로 들어가기(DigDiveX) 전엔 바닥에 내려와 있음
        public static readonly WallRun[] Runs =
        {
            new WallRun(18f, 27f, UpperWall),
            new WallRun(38f, 46f, LowerWall),
            new WallRun(DeepTunnel.BrokenFrom - 5f, DeepTunnel.BrokenTo + 4f, UpperWall), // 끊긴 레일(낭떠러지)을 벽으로 건넘
            new WallRun(86f, 92f, LowerWall),
            new WallRun(112f, 121f, UpperWall),
            new WallRun(149f, 154f, UpperWall),
            new WallRun(161f, 167f, UpperWall),
        };

        // 그 칸에서 벽을 얼마나 타고 있는지 0~1
        public static float Climb(float x)
        {
            foreach (var run in Runs)
            {
                if (x <= run.From - ClimbCells || x >= run.To + ClimbCells) continue;
                float up = Mathf.Clamp01((x - (run.From - ClimbCells)) / ClimbCells), down = Mathf.Clamp01((run.To + ClimbCells - x) / ClimbCells);
                return Mathf.SmoothStep(0f, 1f, Mathf.Min(up, down));
            }
            return 0f;
        }

        // 깊은 갱도에서 머리가 있을 줄: 벽 타기 구간이면 벽, 아니면 레일. 바짝 붙었으면 레일 쪽으로
        public static float Row(float x, float railRow, float seenGap)
        {
            foreach (var run in Runs)
                if (x > run.From - ClimbCells && x < run.To + ClimbCells)
                    return Mathf.Lerp(railRow, run.Row, Climb(x) * Spread(seenGap));
            return railRow;
        }
    }
}
