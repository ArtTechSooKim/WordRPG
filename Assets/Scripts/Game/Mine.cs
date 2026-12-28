using System;
using System.Collections.Generic;
using UnityEngine;
using WordRPG.Field;
using WordRPG.Monsters;

namespace WordRPG.Game
{
    // 1.5 광산 (#324 사용자, GDD 9-19 · Docs/GameStory/광산_시놉시스.md): 레일역 's'에서 [확인] = 광차를 타고 레일 'r'을 따라 다른 역까지.
    // 'c' = 보스 추격 레일역 — 보스(갉아먹지네)를 이기기 전엔 거꾸로(끝 역 → 보스 방) 탈 수 없음
    public static class MineRails
    {
        private static readonly Vector2Int[] Steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        // 그 역에서 광차가 달리는 길: 레일 칸들 + 마지막에 도착 역 (역은 빼고 다음 칸부터). 레일이 없거나 다른 역에 닿지 않으면 빈 목록
        public static List<Vector2Int> Ride(FieldMap map, Vector2Int station) =>
            map != null ? FieldReach.RidePath(map, station) : new List<Vector2Int>();

        // 도착 역 (없으면 null)
        public static Vector2Int? Destination(FieldMap map, Vector2Int station)
        {
            var path = Ride(map, station);
            return path.Count > 0 ? path[path.Count - 1] : (Vector2Int?)null;
        }

        // 탈 수 있는지: 도착 역이 보스 추격 레일역이면 보스를 이긴 뒤에만 (그 전엔 도망칠 때 타고 온 광차뿐)
        public static bool CanRide(FieldMap map, Vector2Int station, bool chaseOpen)
        {
            var end = Destination(map, station);
            return end.HasValue && (chaseOpen || !map.IsChaseStation(end.Value));
        }

        // 역에서 내리는 칸: 역 옆 걸을 수 있는 칸 — 레일 반대쪽부터, 다음은 양옆. canStand가 있으면 그것도 봄 (열린 바위 더미 등)
        public static Vector2Int? ExitCell(FieldMap map, Vector2Int station, Func<Vector2Int, bool> canStand = null)
        {
            Vector2Int railSide = Vector2Int.zero;
            foreach (var step in Steps)
                if (map.Get(station + step) == FieldTile.Track) railSide = step;
            var order = new List<Vector2Int> { -railSide };
            foreach (var step in new[] { Vector2Int.down, Vector2Int.left, Vector2Int.right, Vector2Int.up })
                if (!order.Contains(step)) order.Add(step);
            foreach (var step in order)
            {
                if (step == Vector2Int.zero) continue;
                var cell = station + step;
                if (canStand != null ? canStand(cell) : map.IsWalkable(cell)) return cell;
            }
            return null;
        }
    }

    // 큰 바위 더미 '&' (#324): 단어마이트 한 문제로 '펑' — 붙어 있는 덩어리가 한 번에 날아감 (세이브 = WorldState 이벤트, 세이브 칸 없음)
    public static class Boulders
    {
        private const string EventPrefix = "boulder:";

        public static string EventId(FieldArea area, Vector2Int cell) => EventPrefix + area.BoulderId(cell);

        public static bool IsBlasted(FieldArea area, WorldState world, Vector2Int cell) => world.HasEvent(EventId(area, cell));

        // 이 자리(player)에서 터뜨릴 수 있는지 (#336 사용자): FieldArea.OneWayBoulders에 든 덩어리는 정한 쪽에 서 있을 때만 —
        // 광산 승강장 아래 지름길은 아래(먼 길로 돌아온 쪽)에서만. 그 밖의 바위 더미는 어느 쪽에서나
        public static bool CanBlastFrom(FieldArea area, Vector2Int cell, Vector2Int player)
        {
            var group = area.Map.Group(cell);
            foreach (var oneWay in area.OneWayBoulders)
            {
                if (oneWay == null || !group.Contains(oneWay.Cell)) continue;
                int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
                foreach (var at in group)
                {
                    minX = Mathf.Min(minX, at.x); maxX = Mathf.Max(maxX, at.x);
                    minY = Mathf.Min(minY, at.y); maxY = Mathf.Max(maxY, at.y);
                }
                switch (oneWay.Side)
                {
                    case Direction.Down: return player.y < minY;
                    case Direction.Up: return player.y > maxY;
                    case Direction.Left: return player.x < minX;
                    default: return player.x > maxX;
                }
            }
            return true;
        }

        // 폭파. 반환 = 이번에 열린 칸들 (바위 더미가 아니거나 이미 열렸으면 빈 목록)
        public static IReadOnlyList<Vector2Int> Blast(FieldArea area, WorldState world, Vector2Int cell)
        {
            if (area.Map.Get(cell) != FieldTile.Boulder || IsBlasted(area, world, cell)) return new Vector2Int[0];
            var group = area.Map.Group(cell);
            foreach (var boulder in group) world.MarkEvent(EventId(area, boulder));
            return group;
        }
    }

    // 보스 낌새 (#339 사용자: '지네가 사사삭 지나가는 연출'): 보스를 이기기 전 FieldArea.BossOmenTrigger 가까이(옆 칸까지) 처음 오면
    // 보스가 벽 속에서 나와 BossOmenPath를 따라 앞을 지나가 벽으로 사라짐 — 세이브마다 한 번 (WorldState 이벤트 boss_omen:{areaId})
    public static class BossOmen
    {
        public const string EventPrefix = "boss_omen:";

        public static string EventId(FieldArea area) => EventPrefix + area.AreaId;

        public static bool Has(FieldArea area) => area != null && area.BossOmenPath.Count >= 2 && area.Boss != null;

        public static bool IsDue(FieldArea area, WorldState world, Vector2Int player)
        {
            if (!Has(area) || world == null || world.IsBossDefeated(area.BossId) || world.HasEvent(EventId(area))) return false;
            var offset = player - area.BossOmenTrigger;
            return Mathf.Abs(offset.x) <= 1 && Mathf.Abs(offset.y) <= 1;
        }

        public static void Mark(FieldArea area, WorldState world) => world.MarkEvent(EventId(area));
    }

    // 보스 등장을 감추기 (#346 사용자: '지네가 처음부터 보이니까 별로 안 무서운 것 같아 — 처음에는 가리고 등장씬이 나온 뒤에 도망가는 걸로'):
    // 추격 보스(갉아먹지네)는 방에 보이지 않고 갉아 먹다 만 낱말석 더미만 있음. 나타나기 전엔 이름도 어디서나 '???'.
    // 한 번 나타났으면(WorldState 이벤트 boss_seen:{areaId}) 이름을 부르고, 다시 도전할 땐 짧은 등장만
    public static class BossReveal
    {
        public const string EventPrefix = "boss_seen:";
        public const string HiddenName = "???";

        public static string EventId(FieldArea area) => EventPrefix + area.AreaId;

        // 방에 서 있지 않고 숨어 있는 보스인지 (추격 보스)
        public static bool Hides(FieldArea area) => area?.Boss != null && area.Boss.Species.Gimmick == BossGimmick.Chase;

        // 아직 한 번도 나타나지 않았는지 (이겼으면 본 것)
        public static bool IsUnseen(FieldArea area, WorldState world) =>
            Hides(area) && world != null && !world.IsBossDefeated(area.BossId) && !world.HasEvent(EventId(area));

        public static void Mark(FieldArea area, WorldState world) => world.MarkEvent(EventId(area));

        // 화면에 쓸 보스 이름 (이름표·지도·목표 글)
        public static string NameOf(FieldArea area, WorldState world) =>
            area?.Boss == null ? "" : IsUnseen(area, world) ? HiddenName : area.Boss.Species.DisplayName;
    }

    // 단어마이트 (#324 사용자 — 곡괭이질의 상위호환): 기술문서를 가지고만 있어도(배우지 않아도) 필드에서 씀.
    // 바위 더미는 단어마이트로만, 갈라진 틈은 곡괭이(연속 세 번) 대신 단어마이트 한 번으로도
    public static class Wordmite
    {
        public static bool Has(FieldArea area, GameSession session)
        {
            var tool = area != null ? area.BlastTool : null;
            if (tool == null || session == null) return false;
            return session.Inventory.GetCount(tool) > 0 || session.Hero.Knows(tool);
        }
    }

    // 벽 횃불 't' (#324): 주인공이 가까이 가서 그 칸이 탐험 기록에 들어가면 켜짐 (탐험 시야 WorldState.SightRadius = 3칸 — 세이브 칸 없음)
    public static class Torches
    {
        public static bool IsLit(FieldArea area, WorldState world, Vector2Int cell) =>
            area.Map.Get(cell) == FieldTile.Torch && world.IsExplored(area.AreaId, cell);
    }

    // 도르래 승강기 'e' (#324): 출입구처럼 지역을 잇지만 막힌 칸이라 [확인]으로 탐 — 도착하면 승강기 옆에 섬
    public static class MineLift
    {
        // 도착 칸: 승강기 아래 → 양옆 → 위 중 걸을 수 있는 칸
        public static Vector2Int ArrivalCell(FieldMap map, Vector2Int lift)
        {
            foreach (var step in new[] { Vector2Int.down, Vector2Int.left, Vector2Int.right, Vector2Int.up })
                if (map.IsWalkable(lift + step)) return lift + step;
            return map.Start;
        }

        // 내려가는지 (도착 지역이 이야기 순서로 뒤) — 말('내려가볼까?' / '올라가볼까?')과 연출(내려갈 때만 긴 연출)
        public static bool GoesDown(FieldArea from, FieldArea to) => from != null && to != null && to.StoryOrder > from.StoryOrder;
    }

    // 보스 추격 (#324 사용자 '추격이 곧 보스전'): 광차가 레일을 달리고 보스가 뒤쫓아 옴. 몇 초마다 단어 한 문제 —
    // 맞히면 단어마이트로 천장이 무너져 보스가 잠깐 막힘(StunSeconds) / 틀리면 보스가 바짝(LungeCells). 끝 역에 닿으면 따돌림(승리),
    // 거리가 CaughtGap 아래가 되면 잡힘(보스 방에서 바로 다시 — 사용자). 문제를 보여 주는 동안 화면은 Tick을 부르지 않음 (멈춤)
    public class ChaseRun
    {
        public const float CartSpeed = 6f;       // 광차 빠르기 (칸/초) — 걷기(6.25)쯤
        public const float BossSpeed = 7f;       // 보스 빠르기 — 광차보다 조금 빨라서 그냥 두면 따라잡힘 (6칸 앞에서 출발 → 약 6초)
        public const float StartGap = 6f;        // 출발할 때 거리 (칸)
        public const float MaxGap = 11f;         // 화면에서 보스가 너무 멀어지지 않게
        public const float CaughtGap = 0.9f;
        public const float StunSeconds = 1.4f;   // 맞힘 → 무너진 돌에 막혀 멈춤 (그동안 광차가 8칸쯤 벌림)
        public const float LungeCells = 2.5f;    // 틀림 → 바짝 붙음
        public const float FirstQuestion = 1.4f; // 출발 뒤 첫 문제까지 (초)
        public const float QuestionEvery = 2.6f; // 답한 뒤 다음 문제까지 (초)
        public const float QuietEnd = 3f;        // 끝 역 몇 칸 앞부터는 문제 없음 (그냥 달려 들어감)

        public float Length { get; }
        public float Cart { get; private set; }        // 광차가 달린 거리 (칸)
        public float Gap { get; private set; }         // 보스와의 거리 (칸)
        public float StunLeft { get; private set; }
        public float UntilQuestion { get; private set; }
        public int Correct { get; private set; }
        public int Wrong { get; private set; }

        public float Boss => Cart - Gap;               // 보스가 있는 곳 (레일 위 거리 — 0보다 작으면 아직 역 뒤)
        public bool Caught => Gap <= CaughtGap;
        public bool Escaped => !Caught && Cart >= Length;
        public bool Over => Caught || Escaped;
        public bool Stunned => StunLeft > 0f;
        public bool QuestionDue => !Over && UntilQuestion <= 0f && Length - Cart > QuietEnd;

        public ChaseRun(float length)
        {
            Length = Mathf.Max(1f, length);
            Gap = StartGap;
            UntilQuestion = FirstQuestion;
        }

        public void Tick(float seconds)
        {
            if (Over || seconds <= 0f) return;
            float moved = Mathf.Min(CartSpeed * seconds, Length - Cart);
            Cart += moved;
            float stunned = Mathf.Min(StunLeft, seconds);
            StunLeft -= stunned;
            float bossMoved = BossSpeed * (seconds - stunned);
            Gap = Mathf.Min(MaxGap, Gap + moved - bossMoved);
            UntilQuestion -= seconds;
        }

        // 문제에 답함
        public void Answer(bool correct)
        {
            if (Over) return;
            if (correct)
            {
                Correct++;
                StunLeft = StunSeconds;
            }
            else
            {
                Wrong++;
                Gap -= LungeCells;
            }
            UntilQuestion = QuestionEvery;
        }
    }
}
