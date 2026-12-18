using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WordRPG.Field
{
    public enum FieldTile
    {
        Floor,    // 길
        Grass,    // 풀숲 — 걸으면 야생 몬스터 조우
        Wall,     // 나무·바위 (막힘)
        Water,    // 물 (막힘)
        Fountain, // 회복의 샘 (막힘, 옆에서 [확인] → HP 회복 + 다른 지역의 샘으로 이동 #216)
        Chest,    // 보물상자 (막힘, 옆에서 [확인] → 열기)
        Altar,    // 성유물 제단 (막힘, 옆에서 [확인] → 성유물 강화 화면)
        Shop,     // 상점 (막힘, 옆에서 [확인] → 상점 화면)
        Door,     // 출입구 — 걸어 들어가면 다른 지역으로 이동 (보스를 물리쳐야 열리는 것도 있음: AreaExit)
        Boss,     // 보스 (막힘, 옆에서 [확인] → 보스 전투)
        Lawn,     // 짧은 잔디·카펫·이끼 땅 — 걸을 수 있고 조우 없음 (탁 트인 곳)
        Lectern,  // 사전 받침대 (막힘, 옆에서 [확인] → 보스의 사전 읽기, 하루 한 번). 그 지역 보스를 물리치기 전엔 비어 있음 (#45)
        Gate,     // 보스 방 문 (#76): 그 지역 열쇠 + 단어 40개 발견 → [확인]으로 열림, 열리면 지나갈 수 있음 (BossGate)
        Key,      // 열쇠 받침대 (#76, 막힘): [확인] → 그 지역 보스 방 열쇠를 얻음
        // ---- 1.1 메아리 정글 (#80, GDD 9-6) — 지금은 정글 테마에서만 씀 (FieldArt.UsesTile)
        Stream,   // 얕은 강 '>' '<' '^' 'v': 걸을 수 있고 조우 없음, 물살 방향으로 걸으면 빨라짐 (방향 = StreamDirection)
        Dock,     // 나루터 'J': 걸을 수 있음. 여기서 깊은 강 쪽으로 가면 뗏목에 타고, 뗏목으로 나루터에 닿으면 내림
        Lever,    // 레버 'Y' (막힘): [확인] → 가장 가까운 덩굴 다리가 놓임
        Bridge,   // 덩굴 다리 'H': 레버를 당기기 전엔 막힘(희미한 윤곽만), 당기면 지나갈 수 있음
        RuinWall, // 유적 돌벽 'U' (막힘)
        RuinFloor,// 유적 바닥 ';': 걸을 수 있고 조우 없음 (보이는 몬스터도 들어오지 않음)
        Tablet,   // 단어 석판 'T' (막힘): [확인] → 빈칸 단어 문제
        Shrine,   // 유적 제단 'A' (막힘): 석판을 다 풀고 단어를 모으면 동료(아라)가 깨어남
        // (동굴 입구 'O'는 1.2부터 출입구 Door — 그림만 큰 동굴 입구, FieldMap.IsCaveMouth #115)
        Decor,    // 꾸밈 'Q' (#86, 막힘): 둘레를 보고 상자·통나무·그루터기·바위·이끼 기둥·석상 중 하나 (FieldDecor.Variant)
        // ---- 1.2 어두운 밀림 동굴 (#112, GDD 9-7)
        GlowStone, // 글자 반딧돌 'I' (막힘): [확인] → 단어 한 문제로 밝히면 둘레가 영영 밝아짐 (GlowStones, 빛 = CaveLight)
        // ---- 1.4 숲 넓히기 — 뒤섞인 이정표 미로 (#279, GDD 9-15)
        Signpost, // 이정표 'X' (막힘): [확인] → 뒤섞인 글자의 바른 철자 고르기 → 바로잡으면 가장 가까운 헷갈 안개가 걷힘 (Signposts)
        Haze,     // 헷갈 안개 'M': 맡은 이정표를 바로잡기 전엔 막힘(부딪히면 맴돌다 제자리), 바로잡으면 걸을 수 있음 — 덩굴 다리 'H'와 같은 방식
        LoopHaze, // 맴도는 안개 'W': 늘 막힘 — 가짜 길 (부딪히면 맴돌다 제자리)
        // ---- 1.5 비밀의 숲 (#292, GDD 9-17)
        SecretHaze, // 숨은 안개 'V': 맴도는 안개와 똑같이 보이고 막힘 — 그 지역 이정표를 모두 바로잡으면 걷혀 열쇠 공터로 가는 길이 드러남 (Signposts.AllFixed)
        BossHaze,   // 보스 뒤 숨은 안개 'Z': 맴도는 안개와 똑같이 보이고 막힘 — 그 지역 보스를 이긴 뒤 가까이 가면 걷혀 비밀의 숲(황금 너구리)으로 가는 길이 드러남
        // ---- 1.5 깊은 동굴 (#310, GDD 9-18)
        Stairs,     // 돌계단 '=': 걸을 수 있고 조우 없음 — 단과 단 사이, 말줄임덩굴 방 뒤 (보이는 몬스터는 안 들어옴)
        Record,     // 첫 기록 'R' (막힘): 벽에 새긴 옛 글자 — [확인]하면 읽음 (FieldArea.RecordLine)
        Crack,      // 갈라진 틈 '%' (막힘): 기술문서 '곡괭이질'이 있으면 [확인] → 단어 문제로 세 번 '깡' → 지나갈 수 있음 (PickCracks)
        LightCrack, // 빛의 틈 '*' (막힘): 깊은 동굴 맨 아래 — 모래에 막혀 빛만 새어 나옴 (CaveLight.CrackLights). 2.0에서 사막 출입구가 됨
        // ---- 1.5 무너진 갱도 꾸미기 (#324)
        Rail,       // 낡은 레일 'j': 걸을 수 있음 — 이웃 레일·광차로 모양을 고름 (FieldAutotile, 끊긴 곳은 끝이 휘어 들림)
        Minecart,   // 광차 'm' (막힘): 레일 위에 선 녹슨 광차 — 바닥은 레일로 이어지고 광차는 큰 그림 (FieldArt.Prop)
        Rubble,     // 돌무더기 'o' (막힘): 무너져 내린 돌
        Timber,     // 나무 버팀목 'b' (막힘): 갱도 천장을 받치던 기둥
        Wreck,      // 넘어진 광차 'w' (막힘)
        // ---- 1.5 광산 (#324, GDD 9-19)
        Lift,       // 도르래 승강기 'e' (막힘): 옆에서 [확인] = 다른 지역으로 오르내림 — 출입구 번호에 들어감 (Doors), 그림은 큰 그림
        Station,    // 레일역 's' (막힘 — 광차가 서 있음): 옆에서 [확인] = 레일 'r'을 따라 다른 역까지 (MineRails). 'c' = 보스 추격 레일역 (IsChaseStation)
        Track,      // 달리는 레일 'r' (막힘 — 광차만): 낭떠러지 위·바위 속 굴
        Chasm,      // 낭떠러지 '_' (막힘)
        Boulder,    // 큰 바위 더미 '&' (막힘): 단어마이트로 폭파하면 열림 (Boulders — WorldState 이벤트)
        Torch       // 벽 횃불 't' (막힘 — 벽): 가까이 가면(탐험 기록) 켜져 빛을 냄 (CaveLight.TorchRadius): 레일 밖에 버려진 광차·상자
    }

    // 지역 분위기에 따라 같은 칸도 다르게 그린다 (초원: 나무·풀숲·물 / 서고: 책장·흩어진 책장·잉크 웅덩이 / 숲: 짙은 덤불·고사리·늪)
    // 에셋에 번호로 저장되므로 새 테마는 맨 뒤에 추가
    public enum FieldTheme
    {
        Meadow,
        Library,
        Forest,
        Jungle,   // 1.1 메아리 정글 (#80)
        Cave      // 1.2 어두운 밀림 동굴 (#112) — 어두운 지역 (FieldDarkness)
    }

    public static class FieldThemes
    {
        // 그 테마의 맵에 쓸 수 있는 칸 — 정글 칸(얕은 강·나루터·레버·덩굴 다리·유적·석판·제단)은 정글에서만 (#80),
        // 동굴(#112)은 글자 반딧돌 + 정글의 레버·덩굴 다리·꾸밈.
        // 그림(Tiles/{테마}_{종류}.png)도 이대로 있어야 함 (AudioArtTests). 다른 테마에서 쓰려면 FieldTiles 표의 테마 칸에 더하고 그림을 만든다
        public static bool Supports(FieldTheme theme, FieldTile tile) => FieldTiles.Of(tile).SupportsTheme(theme);
    }

    public enum Direction
    {
        Up,
        Down,
        Left,
        Right
    }

    public static class DirectionExtensions
    {
        public static Vector2Int ToOffset(this Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return Vector2Int.up;
                case Direction.Down: return Vector2Int.down;
                case Direction.Left: return Vector2Int.left;
                default: return Vector2Int.right;
            }
        }
    }

    // 맵 텍스트 → 격자. 글자 → 칸 종류는 FieldTiles 표 (#116)
    //   '.' 길   ':' 잔디(조우 없음)   ',' 풀숲(조우)   '#' 나무(막힘)   '~' 물(막힘)   'P' 시작 위치(길)
    //   옆에서 [확인]으로 쓰는 칸: 'F' 회복의 샘   'C' 보물상자   'E' 성유물 제단   'S' 상점   'B' 보스   'L' 사전 받침대   'G' 보스 방 문   'K' 열쇠
    //   'D' 출입구 (밟으면 다른 지역으로)
    //   정글 (#80): '>' '<' '^' 'v' 얕은 강(물살 방향)   'J' 나루터   'Y' 레버   'H' 덩굴 다리   'U' 유적 돌벽   ';' 유적 바닥
    //               'T' 단어 석판   'A' 유적 제단   'O' 동굴 입구(1.2부터 출입구 — 'D'와 같고 그림만 큰 동굴, #115)   'Q' 꾸밈(#86, 막힘)
    //   동굴 (#112): 'I' 글자 반딧돌 (정글의 'Y' 레버 · 'H' 덩굴 다리 · 'Q' 꾸밈도 씀)
    //   숲 (#279): 'X' 이정표   'M' 헷갈 안개(이정표를 바로잡으면 걷힘)   'W' 맴도는 안개(가짜 길, 늘 막힘)
    // 좌표: x는 오른쪽, y는 위쪽 (맨 아래 줄이 y=0) — Unity 월드 좌표와 같은 방향
    // 이어진 S 칸 한 덩어리 = 가판대 하나 (#210)
    public readonly struct ShopBlock
    {
        public Vector2Int Min { get; }
        public Vector2Int Max { get; }
        public ShopBlock(Vector2Int min, Vector2Int max)
        {
            Min = min;
            Max = max;
        }
        // 상인이 서는 칸 = 윗줄 가운데. 이름표도 여기
        public Vector2Int MerchantCell => new Vector2Int((Min.x + Max.x) / 2, Max.y);
        public float CenterX => (Min.x + Max.x + 1) / 2f;
    }

    public class FieldMap
    {
        private readonly FieldTile[,] tiles;
        private readonly List<Vector2Int> chests; // 위→아래, 왼→오른 순 (보물상자 내용물 배정 순서)
        private readonly List<Vector2Int> doors;  // 같은 순서 (출입구 연결 배정 순서)
        private readonly Dictionary<Vector2Int, Direction> streams; // 얕은 강 칸의 물살 방향
        private readonly HashSet<Vector2Int> caveMouths;            // 'O' 출입구 (그림만 큰 동굴 입구)
        private HashSet<Vector2Int> chaseStations = new HashSet<Vector2Int>(); // 'c' 레일역 = 보스 추격 레일의 머리 (#324 광산)
        private readonly List<Vector2Int> npcSpots;                 // 인물이 서는 자리 N·n: 위→아래, 왼→오른 순 (FieldArea npcs 배정 순서, #209)
        private HashSet<Vector2Int> raftWater;   // 나루터에서 뗏목으로 갈 수 있는 깊은 물 (처음 물을 때 계산)
        private List<List<Vector2Int>> bridges;   // 이어진 덩굴 다리 칸 덩어리들
        private List<List<Vector2Int>> hazes;     // 이어진 헷갈 안개 칸 덩어리들 (#279)

        public int Width { get; }
        public int Height { get; }
        public Vector2Int Start { get; }
        public IReadOnlyList<Vector2Int> Chests => chests;
        public IReadOnlyList<Vector2Int> Doors => doors;
        public IReadOnlyList<Vector2Int> NpcSpots => npcSpots;
        private List<ShopBlock> shopBlocks;

        public IReadOnlyList<ShopBlock> ShopBlocks
        {
            get
            {
                if (shopBlocks != null) return shopBlocks;
                shopBlocks = new List<ShopBlock>();
                var seen = new HashSet<Vector2Int>();
                for (int y = Height - 1; y >= 0; y--)
                for (int x = 0; x < Width; x++)
                {
                    var first = new Vector2Int(x, y);
                    if (Get(first) != FieldTile.Shop || seen.Contains(first)) continue;
                    var min = first;
                    var max = first;
                    var open = new Stack<Vector2Int>();
                    open.Push(first);
                    seen.Add(first);
                    while (open.Count > 0)
                    {
                        var cell = open.Pop();
                        min = Vector2Int.Min(min, cell);
                        max = Vector2Int.Max(max, cell);
                        foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                        {
                            var next = cell + step;
                            if (Get(next) == FieldTile.Shop && seen.Add(next)) open.Push(next);
                        }
                    }
                    shopBlocks.Add(new ShopBlock(min, max));
                }
                return shopBlocks;
            }
        }
        public Vector2Int? BossPosition { get; }

        private FieldMap(FieldTile[,] tiles, Vector2Int start, List<Vector2Int> chests, List<Vector2Int> doors,
            Vector2Int? boss, Dictionary<Vector2Int, Direction> streams, HashSet<Vector2Int> caveMouths, List<Vector2Int> npcSpots)
        {
            this.tiles = tiles;
            this.chests = chests;
            this.doors = doors;
            this.streams = streams;
            this.caveMouths = caveMouths;
            this.npcSpots = npcSpots;
            BossPosition = boss;
            Width = tiles.GetLength(0);
            Height = tiles.GetLength(1);
            Start = start;
        }

        public static FieldMap Parse(string text)
        {
            var rows = new List<string>();
            foreach (var raw in (text ?? "").Replace("\r", "").Split('\n'))
            {
                var line = raw.TrimEnd();
                if (line.Length > 0) rows.Add(line);
            }
            if (rows.Count == 0) throw new FormatException("맵이 비어 있습니다");

            int width = rows[0].Length;
            int height = rows.Count;
            var tiles = new FieldTile[width, height];
            var chests = new List<Vector2Int>();
            var doors = new List<Vector2Int>();
            var streams = new Dictionary<Vector2Int, Direction>();
            var caveMouths = new HashSet<Vector2Int>();
            var chaseStations = new HashSet<Vector2Int>();
            Vector2Int? start = null;
            Vector2Int? boss = null;
            var npcSpots = new List<Vector2Int>();

            for (int r = 0; r < height; r++)
            {
                if (rows[r].Length != width)
                    throw new FormatException($"맵 {r + 1}번째 줄 길이가 {rows[r].Length}입니다 (첫 줄은 {width})");

                int y = height - 1 - r;
                for (int x = 0; x < width; x++)
                {
                    char c = rows[r][x];
                    if (!FieldTiles.TryParse(c, out var tile))
                        throw new FormatException($"맵 {r + 1}번째 줄 {x + 1}번째 칸: 알 수 없는 글자 '{c}'");
                    var cell = new Vector2Int(x, y);
                    tiles[x, y] = tile;

                    // 칸 종류만으로 끝나지 않는 글자: 위치 목록(상자·출입구 순서)·하나뿐인 칸·물살 방향
                    switch (tile)
                    {
                        case FieldTile.Chest: chests.Add(cell); break;
                        case FieldTile.Door:
                            doors.Add(cell);
                            if (c == FieldTiles.CaveMouthSymbol) caveMouths.Add(cell);
                            break;
                        case FieldTile.Lift: doors.Add(cell); break; // 승강기도 출입구 번호 (#324) — [확인]으로 탐
                        case FieldTile.Station: if (c == FieldTiles.ChaseStationSymbol) chaseStations.Add(cell); break;
                        case FieldTile.Boss:
                            if (boss.HasValue) throw new FormatException("보스 'B'는 지역마다 하나만 둘 수 있습니다");
                            boss = cell;
                            break;
                        case FieldTile.Stream: streams[cell] = FieldTiles.StreamDirection(c); break;
                    }
                    if (c == 'N' || c == 'n') npcSpots.Add(cell);
                    if (c == FieldTiles.StartSymbol)
                    {
                        if (start.HasValue) throw new FormatException("시작 위치 'P'가 두 개 이상입니다");
                        start = cell;
                    }
                }
            }

            if (!start.HasValue) throw new FormatException("시작 위치 'P'가 없습니다");
            return new FieldMap(tiles, start.Value, chests, doors, boss, streams, caveMouths, npcSpots) { chaseStations = chaseStations };
        }

        public bool InBounds(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height;

        // 맵 밖은 벽으로 취급
        public FieldTile Get(Vector2Int p) => InBounds(p) ? tiles[p.x, p.y] : FieldTile.Wall;

        public static bool IsWalkable(FieldTile tile) => FieldTiles.Of(tile).Walkable;

        // 걸을 수는 없지만 옆에서 [확인]을 누르면 무언가 일어나는 칸
        public static bool IsInteractive(FieldTile tile) => FieldTiles.Of(tile).Interactive;

        // 'O'로 적은 출입구인지 (#115): 하는 일은 'D'와 같고 그림만 큰 동굴 입구 (FieldArt.CaveMouthProp)
        public bool IsCaveMouth(Vector2Int p) => caveMouths.Contains(p);

        // 'c'로 적은 레일역인지 (#324): 하는 일은 's'와 같고, 보스 추격이 시작되는 역 — 보스를 이기기 전엔 거꾸로 타고 올 수 없음 (FieldReach)
        public bool IsChaseStation(Vector2Int p) => chaseStations.Contains(p);

        // 붙어 있는 같은 종류 칸 한 덩어리 (위·아래·왼·오른) — 큰 바위 더미처럼 한 번에 열리는 칸 (#324)
        public List<Vector2Int> Group(Vector2Int cell)
        {
            var group = new List<Vector2Int>();
            var tile = Get(cell);
            if (!InBounds(cell)) return group;
            var seen = new HashSet<Vector2Int> { cell };
            var queue = new Queue<Vector2Int>(seen);
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                group.Add(at);
                foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var next = at + step;
                    if (InBounds(next) && Get(next) == tile && seen.Add(next)) queue.Enqueue(next);
                }
            }
            return group;
        }

        // 얕은 강의 물살 방향 (얕은 강이 아니면 null)
        public Direction? StreamDirection(Vector2Int p) => streams.TryGetValue(p, out var d) ? d : (Direction?)null;

        // 이 칸에서 그 방향으로 한 칸 가는 것이 물살을 따라가는 것인지 (얕은 강 위에서 물살 방향으로 → 빨라짐)
        public bool IsWithStream(Vector2Int from, Direction direction) =>
            StreamDirection(from) == direction && Get(from + direction.ToOffset()) == FieldTile.Stream;

        // 뗏목이 다닐 수 있는 깊은 물: 나루터 옆 물에서 이어진 물 칸 전부 (골짜기처럼 나루터가 없는 물은 아님)
        public bool IsRaftWater(Vector2Int p)
        {
            if (raftWater == null)
            {
                raftWater = new HashSet<Vector2Int>();
                var queue = new Queue<Vector2Int>();
                foreach (var dock in FindAll(FieldTile.Dock))
                foreach (var step in Steps)
                {
                    var next = dock + step;
                    if (Get(next) == FieldTile.Water && raftWater.Add(next)) queue.Enqueue(next);
                }
                while (queue.Count > 0)
                {
                    var cell = queue.Dequeue();
                    foreach (var step in Steps)
                    {
                        var next = cell + step;
                        if (Get(next) == FieldTile.Water && raftWater.Add(next)) queue.Enqueue(next);
                    }
                }
            }
            return raftWater.Contains(p);
        }

        // 뗏목이 다니는 물 칸 전부 (보이는 몬스터 중 물에 사는 것의 서식지)
        public List<Vector2Int> RaftWaterCells()
        {
            IsRaftWater(Start);
            return new List<Vector2Int>(raftWater);
        }

        // 레버가 놓는 덩굴 다리: 레버에서 가장 가까운 다리 덩어리 (맵에 다리가 없으면 빈 목록)
        public IReadOnlyList<Vector2Int> BridgeOf(Vector2Int lever)
        {
            List<Vector2Int> best = null;
            int bestDistance = int.MaxValue;
            foreach (var group in Bridges())
            foreach (var cell in group)
            {
                int d = Mathf.Abs(cell.x - lever.x) + Mathf.Abs(cell.y - lever.y);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = group;
                }
            }
            return best ?? (IReadOnlyList<Vector2Int>)Array.Empty<Vector2Int>();
        }

        // 이어진 나루터 칸 덩어리 (#121 2×2 부두) — 그 칸이 든 덩어리 (나루터가 아니면 빈 목록)
        public List<Vector2Int> DockGroup(Vector2Int cell)
        {
            var group = new List<Vector2Int>();
            if (Get(cell) != FieldTile.Dock) return group;
            var seen = new HashSet<Vector2Int> { cell };
            var queue = new Queue<Vector2Int>(seen);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                group.Add(c);
                foreach (var step in Steps)
                    if (Get(c + step) == FieldTile.Dock && seen.Add(c + step)) queue.Enqueue(c + step);
            }
            group.Sort((a, b) => a.y != b.y ? b.y.CompareTo(a.y) : a.x.CompareTo(b.x)); // 위→아래, 왼→오른
            return group;
        }

        // 나루터 덩어리마다 뗏목을 묶어 둘 물 칸 (#121): 부두가 뭍(섬)에 붙은 쪽의 반대 = 강 쪽 끝에 (부두 위에 얹혀 보이지 않게),
        // 그쪽에 뗏목 물이 없으면 앞이 가장 넓게 트인 칸. 묶인 뗏목은 보이기만 함 — 타는 것은 어느 나루터 칸에서든 물 쪽으로
        public List<(Vector2Int water, Vector2Int step)> MooringSpots()
        {
            var spots = new List<(Vector2Int, Vector2Int)>();
            var done = new HashSet<Vector2Int>();
            foreach (var dock in FindAll(FieldTile.Dock))
            {
                if (done.Contains(dock)) continue;
                var group = DockGroup(dock);
                done.UnionWith(group);
                Vector2Int landSide = Steps[0];
                int most = -1;
                foreach (var step in Steps)
                {
                    int contacts = group.Count(c => Get(c + step) != FieldTile.Dock && IsWalkable(c + step));
                    if (contacts > most)
                    {
                        most = contacts;
                        landSide = step;
                    }
                }
                Vector2Int? best = null, bestStep = null;
                int bestScore = -1;
                foreach (var cell in group)
                foreach (var step in Steps)
                {
                    var water = cell + step;
                    if (!IsRaftWater(water)) continue;
                    int open = 0;
                    while (open < 8 && IsRaftWater(water + step * (open + 1))) open++;
                    int score = (step == -landSide ? 100 : 0) + open;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = water;
                        bestStep = step;
                    }
                }
                if (best.HasValue) spots.Add((best.Value, bestStep.Value));
            }
            return spots;
        }

        // 덩굴 다리를 가로(왼↔오른)로 건너는지: 다리 줄의 왼쪽·오른쪽 끝 너머가 물이 아니면 가로 (그림 방향)
        public bool IsBridgeHorizontal(Vector2Int bridge)
        {
            foreach (var step in new[] { Vector2Int.left, Vector2Int.right })
            {
                var cell = bridge + step;
                while (Get(cell) == FieldTile.Bridge) cell += step;
                if (Get(cell) != FieldTile.Water && Get(cell) != FieldTile.Wall) return true;
            }
            return false;
        }

        // 그 다리 칸을 놓는 레버 (다리가 아니거나 맡은 레버가 없으면 null) — 레버마다 가장 가까운 다리를 맡는다
        public Vector2Int? LeverOf(Vector2Int bridge)
        {
            if (Get(bridge) != FieldTile.Bridge) return null;
            foreach (var lever in FindAll(FieldTile.Lever))
            {
                foreach (var cell in BridgeOf(lever))
                    if (cell == bridge) return lever;
            }
            return null;
        }

        private List<List<Vector2Int>> Bridges()
        {
            if (bridges != null) return bridges;
            bridges = new List<List<Vector2Int>>();
            var seen = new HashSet<Vector2Int>();
            foreach (var start in FindAll(FieldTile.Bridge))
            {
                if (!seen.Add(start)) continue;
                var group = new List<Vector2Int> { start };
                var queue = new Queue<Vector2Int>(group);
                while (queue.Count > 0)
                {
                    var cell = queue.Dequeue();
                    foreach (var step in Steps)
                    {
                        var next = cell + step;
                        if (Get(next) != FieldTile.Bridge || !seen.Add(next)) continue;
                        group.Add(next);
                        queue.Enqueue(next);
                    }
                }
                bridges.Add(group);
            }
            return bridges;
        }

        private static readonly Vector2Int[] Steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        // 이정표가 걷어 내는 헷갈 안개 (#279): 이정표에서 가장 가까운 안개 덩어리 (레버 → 덩굴 다리와 같은 방식, 맵에 안개가 없으면 빈 목록).
        // 거리가 같으면 먼저 찾은 덩어리 — 맵 데이터 검사(ForestMazeTests)가 이정표마다 덩어리 하나씩인지 본다
        public IReadOnlyList<Vector2Int> HazeOf(Vector2Int signpost)
        {
            List<Vector2Int> best = null;
            int bestDistance = int.MaxValue;
            foreach (var group in Hazes())
            foreach (var cell in group)
            {
                int d = Mathf.Abs(cell.x - signpost.x) + Mathf.Abs(cell.y - signpost.y);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = group;
                }
            }
            return best ?? (IReadOnlyList<Vector2Int>)Array.Empty<Vector2Int>();
        }

        // 그 안개 칸을 걷어 내는 이정표 (안개가 아니거나 맡은 이정표가 없으면 null)
        public Vector2Int? SignpostOf(Vector2Int haze)
        {
            if (Get(haze) != FieldTile.Haze) return null;
            foreach (var signpost in FindAll(FieldTile.Signpost))
            {
                foreach (var cell in HazeOf(signpost))
                    if (cell == haze) return signpost;
            }
            return null;
        }

        private List<List<Vector2Int>> Hazes()
        {
            if (hazes != null) return hazes;
            hazes = new List<List<Vector2Int>>();
            var seen = new HashSet<Vector2Int>();
            foreach (var start in FindAll(FieldTile.Haze))
            {
                if (!seen.Add(start)) continue;
                var group = new List<Vector2Int> { start };
                var queue = new Queue<Vector2Int>(group);
                while (queue.Count > 0)
                {
                    var cell = queue.Dequeue();
                    foreach (var step in Steps)
                    {
                        var next = cell + step;
                        if (Get(next) != FieldTile.Haze || !seen.Add(next)) continue;
                        group.Add(next);
                        queue.Enqueue(next);
                    }
                }
                hazes.Add(group);
            }
            return hazes;
        }

        // 맵에서 그 종류의 칸 위치 (없으면 null) — 사전 받침대처럼 하나뿐인 칸
        public Vector2Int? Find(FieldTile tile)
        {
            for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (tiles[x, y] == tile) return new Vector2Int(x, y);
            return null;
        }

        public bool IsWalkable(Vector2Int p) => IsWalkable(Get(p));

        // 그 종류의 칸 전부 (보스 방 문처럼 여러 칸이 한 덩어리인 것)
        public List<Vector2Int> FindAll(FieldTile tile)
        {
            var cells = new List<Vector2Int>();
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (tiles[x, y] == tile) cells.Add(new Vector2Int(x, y));
            return cells;
        }

        public int ChestIndex(Vector2Int p) => chests.IndexOf(p);

        public int DoorIndex(Vector2Int p) => doors.IndexOf(p);
    }
}
