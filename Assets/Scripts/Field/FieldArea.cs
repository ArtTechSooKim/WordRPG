using System.Linq;
using System;
using System.Collections.Generic;
using UnityEngine;
using WordRPG.Heroes;
using WordRPG.Items;
using WordRPG.Monsters;
using WordRPG.Words;

namespace WordRPG.Field
{
    [Serializable]
    public class ChestContent
    {
        [SerializeField] private ItemData item;
        [SerializeField] private int count = 1;
        [SerializeField] private int gold;
        [Tooltip("상자에서 나오는 성유물 (없으면 비워 둠)")]
        [SerializeField] private RelicData relic;

        public ItemData Item => item;
        public int Count => count;
        public int Gold => gold;
        public RelicData Relic => relic;

        private ChestContent() { } // Unity 직렬화용

        public ChestContent(ItemData item, int count, int gold = 0, RelicData relic = null)
        {
            this.item = item;
            this.count = count;
            this.gold = gold;
            this.relic = relic;
        }
    }

    // 출입구(D) 하나의 연결: 도착 지역 + 도착 지역 맵의 몇 번째 D에 나타나는지.
    // openedByBossOf를 정하면 그 지역의 보스를 물리치기 전까지 잠겨 있다 (예: 서고 보스 → 초원의 숲 입구)
    [Serializable]
    public class AreaExit
    {
        [SerializeField] private FieldArea target;
        [Tooltip("도착 지역 맵에서 D를 위→아래, 왼→오른 순으로 센 번호 (0부터)")]
        [SerializeField] private int targetDoorIndex;
        [Tooltip("이 지역의 보스를 물리쳐야 열림 (비우면 처음부터 열림)")]
        [SerializeField] private FieldArea openedByBossOf;

        public FieldArea Target => target;
        public int TargetDoorIndex => targetDoorIndex;
        public FieldArea OpenedByBossOf => openedByBossOf != null && openedByBossOf.Boss != null ? openedByBossOf : null;

        private AreaExit() { } // Unity 직렬화용

        public AreaExit(FieldArea target, int targetDoorIndex, FieldArea openedByBossOf = null)
        {
            this.target = target;
            this.targetDoorIndex = targetDoorIndex;
            this.openedByBossOf = openedByBossOf;
        }
    }

    // 한쪽에서만 터뜨릴 수 있는 큰 바위 더미 (#336 사용자: 광산 승강장 아래 지름길은 아래에서만 —
    // 위에서 터뜨리면 레일·큰 낭떠러지·동쪽 굴을 건너뜀). 규칙 = Boulders.CanBlastFrom
    [Serializable]
    public class OneWayBoulder
    {
        [Tooltip("바위 더미 안의 한 칸 (맵 좌표 — x = 왼쪽부터, y = 아래부터)")]
        [SerializeField] private Vector2Int cell;
        [Tooltip("주인공이 바위 더미의 이쪽에 서 있을 때만 터뜨릴 수 있음 (Down = 아래에서만)")]
        [SerializeField] private Direction side;

        public Vector2Int Cell => cell;
        public Direction Side => side;

        private OneWayBoulder() { } // Unity 직렬화용

        public OneWayBoulder(Vector2Int cell, Direction side)
        {
            this.cell = cell;
            this.side = side;
        }
    }

    // 보스를 물리치면 열리는 출입구 하나 (어느 지역의 어느 칸)
    public readonly struct AreaGate
    {
        public FieldArea Area { get; }
        public Vector2Int Cell { get; }
        public AreaExit Exit { get; }

        public AreaGate(FieldArea area, Vector2Int cell, AreaExit exit)
        {
            Area = area;
            Cell = cell;
            Exit = exit;
        }
    }

    [Serializable]
    public class BossEncounter
    {
        [SerializeField] private MonsterSpecies species;
        [SerializeField] private int level = 7;
        [Tooltip("처음 쓰러뜨리면 주는 성유물 (없으면 비워 둠)")]
        [SerializeField] private RelicData rewardRelic;
        [Tooltip("처음 쓰러뜨리면 주는 아이템 — 기술문서 등 (없으면 비워 둠)")]
        [SerializeField] private ItemData rewardItem;
        [Tooltip("전투를 시작할 때 보스가 하는 말 (#207)")]
        [SerializeField] private string bossLine;
        [Tooltip("이어서 주인공이 하는 말")]
        [SerializeField] private string heroLine;
        [Tooltip("이긴 뒤 주인공 머리 위에 나오는 글. 보석에 부딪혀도 나옴 — 그 지역에 들어와 한 번만 (#288)")]
        [SerializeField] private string afterLine;
        [Tooltip("필드에 서 있는 보스 그림 크기 (칸, 가로·세로). 0이면 B 칸 하나에 작게 (#233 사용자: 보스 방에 꽉 차게 — 위엄)")]
        [SerializeField] private Vector2 fieldSize;

        public MonsterSpecies Species => species;
        public int Level => level;
        public RelicData RewardRelic => rewardRelic;
        public ItemData RewardItem => rewardItem;
        public string BossLine => bossLine ?? "";
        public string HeroLine => heroLine ?? "";
        public string AfterLine => afterLine ?? "";
        public Vector2 FieldSize => fieldSize;
        public bool StandsBig => fieldSize.x > 1.01f && fieldSize.y > 1.01f; // B 칸 하나보다 큰 그림으로 서 있음

        private BossEncounter() { } // Unity 직렬화용

        public BossEncounter(MonsterSpecies species, int level, RelicData rewardRelic = null, ItemData rewardItem = null)
        {
            this.species = species;
            this.level = level;
            this.rewardRelic = rewardRelic;
            this.rewardItem = rewardItem;
        }
    }

    // 탐험 지역 하나 (초원, 던전 …): 맵 + 출현 몬스터 + 출제 단어장 + 보물상자 내용물(재료·골드·성유물)
    [CreateAssetMenu(fileName = "NewArea", menuName = "WordRPG/Field Area", order = 31)]
    public class FieldArea : ScriptableObject
    {
        [Tooltip("세이브에 기록되는 id. 정한 뒤에는 바꾸지 말 것")]
        [SerializeField] private string areaId;
        [SerializeField] private string displayName; // 예: "초원"
        [SerializeField] private FieldTheme theme = FieldTheme.Meadow;

        [Tooltip(". 길  : 잔디(조우 없음)  , 풀숲(조우)  # 나무  ~ 물  P 시작 위치  D 출입구  /  옆에서 [확인]으로 사용: F 회복의 샘  C 보물상자  E 성유물 제단  S 상점  B 보스  L 사전  G 보스 방 문  K 열쇠 받침대  /  정글: > < ^ v 얕은 강  J 나루터  Y 레버  H 덩굴 다리  U 유적 벽  ; 유적 바닥  T 석판  A 유적 제단  O 동굴 입구(출입구 D와 같음, 그림만 동굴)  Q 꾸밈  /  동굴: I 글자 반딧돌")]
        [TextArea(12, 40)]
        [SerializeField] private string map;

        [Header("전투")]
        [SerializeField] private EncounterTable encounters;
        [SerializeField] private WordDatabase words;
        [Tooltip("풀숲 한 걸음마다 조우 확률")]
        [Range(0f, 1f)]
        [SerializeField] private float encounterRate = 0.12f;
        [Tooltip("조우 직후 이 걸음 수만큼은 다시 조우하지 않음")]
        [SerializeField] private int minStepsBetweenEncounters = 4;
        [Tooltip("Grass = 풀숲을 밟으면 확률로 조우 / Roaming = 보이는 몬스터가 마른 덤불(,) 근처를 돌다 쫓아옴 — 부딪히면 전투, 가까우면 [선제공격] (#73)")]
        [SerializeField] private EncounterStyle encounterStyle = EncounterStyle.Grass;
        [Tooltip("Roaming 지역에서 물에 사는 보이는 몬스터 — 뗏목이 다니는 깊은 강에 나타나 뗏목을 쫓아온다 (#80, 정글의 흉내문어). 비우면 물엔 없음")]
        [SerializeField] private EncounterTable waterEncounters;

        [Header("마을")]
        [Tooltip("맵의 S(상점) 앞에서 [확인]을 누르면 여는 상점")]
        [SerializeField] private ShopData shop;

        [Header("보물상자 — 맵의 C를 위→아래, 왼→오른 순서로 하나씩 대응")]
        [SerializeField] private List<ChestContent> chests = new List<ChestContent>();
        [Tooltip("맵의 N·n을 위→아래, 왼→오른 순서로 채우는 인물 (#209). 같은 인물을 여러 번 넣어도 됨")]
        [SerializeField] private List<NpcData> npcs = new List<NpcData>();

        [Header("출입구 — 맵의 D를 위→아래, 왼→오른 순서로 하나씩 대응")]
        [SerializeField] private List<AreaExit> exits = new List<AreaExit>();

        [Header("보스 — 맵의 B (한 번 쓰러뜨리면 다시 나오지 않음)")]
        [SerializeField] private BossEncounter boss;
        [Tooltip("보스를 이긴 뒤 '시작 지점으로 돌아갈까요?'가 데려가는 지역 (비우면 이 지역). 서고처럼 마을에서 들어가는 던전은 마을로 (#232 사용자)")]
        [SerializeField] private FieldArea returnAfterBoss;

        [Header("보스 방 문 — 맵의 G (#76)")]
        [Tooltip("맵의 열쇠 받침대 'K'에서 얻는 열쇠 (종류 Key). 이 열쇠 + 단어 발견 수가 모이면 보스 방 문 'G'가 열린다")]
        [SerializeField] private ItemData bossKey;
        [Tooltip("보스 방 문을 열려면 이 지역 단어장에서 발견해야 하는 단어 수 (사용자 결정 40)")]
        [SerializeField] private int bossGateWords = 40;

        [Header("고대 유적 — 맵의 석판 T · 제단 A (#80, 정글)")]
        [Tooltip("유적 제단 'A'에서 깨어나는 동료. 석판 'T'를 모두 풀고 이 지역 단어를 shrineWords개 발견하면 조우 연출 → 파티에")]
        [SerializeField] private CompanionData shrineCompanion;
        [Tooltip("동료가 깨어나려면 이 지역 단어장에서 발견해야 하는 단어 수 (사용자 결정 60)")]
        [SerializeField] private int shrineWords = 60;

        [Header("글자 반딧돌 — 맵의 I (#112, 동굴)")]
        [Tooltip("이 지역의 글자 반딧돌 'I'를 모두 밝히면 주는 성유물 (#115, 동굴의 반딧돌 등잔). 비우면 보상 없음")]
        [SerializeField] private RelicData glowStoneRelic;

        [Header("정식판")]
        [Tooltip("정식판(인앱 결제)을 사야 들어갈 수 있는 지역 — 입구에서 정식판 안내가 뜬다 (#40, 숲부터)")]
        [SerializeField] private bool requiresFullVersion;

        [Tooltip("이야기 순서 (샘 이동 창에 나오는 순서, #216). 새 지역은 맨 뒤 번호로")]
        [SerializeField] private int storyOrder;

        [Tooltip("이 지역 보스를 이긴 사람은 이 지역의 샘을 아직 못 봤어도 샘으로 바로 올 수 있음 (#314 사용자: 깊은 동굴 = 동굴 — 업데이트 전에 말줄임덩굴을 이긴 사람이 계단까지 다시 걷지 않게). 비우면 본 샘만")]
        [SerializeField] private FieldArea springOpenedByBossOf;

        [Tooltip("이 지역 보스를 이긴 뒤 후기를 부탁함 (#252 사용자: 동굴). 세이브마다 한 번 — ReviewPrompt")]
        [SerializeField] private bool asksReviewAfterBoss;

        [Tooltip("보스의 사전 이름 (예: 숲의 사전). 맵의 받침대 'L'에 이 지역 보스를 물리치면 놓이고, 이 지역 단어장의 단어를 하루 한 번 하나씩 알려 준다 (#45)")]
        [SerializeField] private string dictionaryName;

        [Header("황금 너구리 — 비밀의 숲 (#292)")]
        [Tooltip("황금 너구리가 도망가 서는 자리 (맵 좌표 — x = 왼쪽부터, y = 아래부터, 차례대로). 비우면 너구리 없음. 하루 한 번 처음 자리부터 (GoldRaccoon)")]
        [SerializeField] private List<Vector2Int> goldRaccoonSpots = new List<Vector2Int>();
        [Tooltip("자리마다 잡으면 주는 골드 — 자리 수와 같게. 마지막 자리 = 동전이 파바바박 터지고 사라짐 (#292 사용자: 100 · 150 · 200 · 1000)")]
        [SerializeField] private List<int> goldRaccoonGold = new List<int>();

        [Header("깊은 동굴 — 첫 기록 R · 갈라진 틈 % (#310)")]
        [Tooltip("벽에 새긴 첫 기록 'R'의 글 — 맵의 R을 위→아래, 왼→오른 순서로 한 줄씩. 사용자가 고쳐 쓴 글이 기준 (Docs/GameStory/깊은동굴_시놉시스.md)")]
        [SerializeField] private List<string> records = new List<string>();
        [Tooltip("기록 'R'의 이름표 (비우면 표의 기본 '첫 기록'). 광산 = '광부의 기록' (#339)")]
        [SerializeField] private string recordName;
        [Tooltip("기록을 읽을 때 앞에 붙는 혼잣말 (비우면 '벽에 옛 글자가 새겨져 있다…'). 광산 = 옛 광부가 새긴 글 (#339)")]
        [SerializeField] private string recordIntro;
        [Tooltip("갈라진 틈 '%'을 벌리는 도구 = 기술문서 '곡괭이질'. 가방에 있거나 배웠으면 [확인]으로 곡괭이질 (PickCracks)")]
        [SerializeField] private ItemData crackTool;
        [Tooltip("1.5 광산 (#324): 큰 바위 더미 '&'를 폭파하고 갈라진 틈도 한 번에 벌리는 도구 (기술문서 단어마이트 — 가지고만 있어도)")]
        [SerializeField] private ItemData blastTool;
        [Tooltip("한쪽에서만 터뜨릴 수 있는 바위 더미 (#336 — 지름길: 먼 길로 돌아온 쪽에서만). 비우면 모든 바위 더미를 어느 쪽에서나")]
        [SerializeField] private List<OneWayBoulder> oneWayBoulders = new List<OneWayBoulder>();

        [Header("보스 낌새 — 사사삭 지나감 (#339)")]
        [Tooltip("보스를 이기기 전, 이 칸 가까이(옆 칸까지) 처음 오면 보스가 벽 속에서 나와 앞을 사사삭 지나감 — 세이브마다 한 번 (BossOmen). 광산 = 경사 레일에서 내리는 칸")]
        [SerializeField] private Vector2Int bossOmenTrigger;
        [Tooltip("보스가 지나가는 길 (맵 좌표, 차례대로) — 첫 칸·끝 칸은 벽 속 (벽에서 나와 벽으로 사라짐). 두 칸보다 적으면 낌새 없음")]
        [SerializeField] private List<Vector2Int> bossOmenPath = new List<Vector2Int>();

        [NonSerialized] private FieldMap parsed;
        [NonSerialized] private string parsedFrom;

        public string AreaId => areaId;
        public string DisplayName => displayName;
        public EncounterTable Encounters => encounters;
        public WordDatabase Words => words;
        public float EncounterRate => encounterRate;
        public int MinStepsBetweenEncounters => minStepsBetweenEncounters;
        public EncounterStyle EncounterStyle => encounterStyle;
        public EncounterTable WaterEncounters => waterEncounters;
        public IReadOnlyList<ChestContent> ChestContents => chests;
        public IReadOnlyList<NpcData> Npcs => npcs;
        public ShopData Shop => shop;
        public FieldTheme Theme => theme;
        public IReadOnlyList<AreaExit> Exits => exits;
        public BossEncounter Boss => boss != null && boss.Species != null ? boss : null;
        public string BossId => $"{areaId}:boss";
        public FieldArea ReturnAfterBoss => returnAfterBoss != null ? returnAfterBoss : this;
        public string DictionaryName => dictionaryName;
        public bool HasDictionary => !string.IsNullOrEmpty(dictionaryName);
        public bool RequiresFullVersion => requiresFullVersion;
        public int StoryOrder => storyOrder;
        public FieldArea SpringOpenedByBossOf => springOpenedByBossOf != null && springOpenedByBossOf.Boss != null ? springOpenedByBossOf : null;
        public bool AsksReviewAfterBoss => asksReviewAfterBoss;
        public ItemData BossKey => bossKey;
        public int BossGateWords => bossGateWords;
        public CompanionData ShrineCompanion => shrineCompanion;
        public int ShrineWords => shrineWords;
        public RelicData GlowStoneRelic => glowStoneRelic;
        public IReadOnlyList<string> Records => records ?? (IReadOnlyList<string>)Array.Empty<string>();
        public ItemData CrackTool => crackTool;
        public ItemData BlastTool => blastTool;
        public string BoulderId(Vector2Int position) => ChestId(position); // 큰 바위 더미 (#324)
        public IReadOnlyList<OneWayBoulder> OneWayBoulders => oneWayBoulders ?? (IReadOnlyList<OneWayBoulder>)Array.Empty<OneWayBoulder>();
        public string RecordName => recordName;
        public string RecordIntro => recordIntro;
        public Vector2Int BossOmenTrigger => bossOmenTrigger;
        public IReadOnlyList<Vector2Int> BossOmenPath => bossOmenPath ?? (IReadOnlyList<Vector2Int>)Array.Empty<Vector2Int>();
        public IReadOnlyList<Vector2Int> GoldRaccoonSpots => goldRaccoonSpots ?? (IReadOnlyList<Vector2Int>)Array.Empty<Vector2Int>();
        public IReadOnlyList<int> GoldRaccoonGold => goldRaccoonGold ?? (IReadOnlyList<int>)Array.Empty<int>();

        // 맵 텍스트가 바뀌면 다시 해석 (인스펙터에서 고치면서 플레이할 수 있게)
        public FieldMap Map
        {
            get
            {
                if (parsed == null || parsedFrom != map)
                {
                    parsed = FieldMap.Parse(map);
                    parsedFrom = map;
                }
                return parsed;
            }
        }

        // 세이브용 상자 id. 맵에서 상자 위치를 옮기면 새 상자로 취급된다
        public string ChestId(Vector2Int position) => $"{areaId}:{position.x},{position.y}";

        // 레버·석판도 같은 방식 (#80) — 위치를 옮기면 새 레버·석판
        public string LeverId(Vector2Int position) => ChestId(position);
        public string TabletId(Vector2Int position) => ChestId(position);
        public string StoneId(Vector2Int position) => ChestId(position); // 글자 반딧돌 (#112)
        public string SignpostId(Vector2Int position) => ChestId(position); // 뒤섞인 이정표 (#279)
        public string CrackId(Vector2Int position) => ChestId(position); // 갈라진 틈 (#310)

        // 첫 기록 'R'의 글 (#310): 맵의 R을 위→아래, 왼→오른 순서로 records와 짝지음. 글이 모자라면 null
        public string RecordLine(Vector2Int position)
        {
            if (Map.Get(position) != FieldTile.Record) return null;
            var all = Map.FindAll(FieldTile.Record);
            all.Sort((a, b) => a.y != b.y ? b.y.CompareTo(a.y) : a.x.CompareTo(b.x)); // 맵 글자 순서 (y는 아래부터라 큰 것이 위)
            int index = all.IndexOf(position);
            return index >= 0 && index < Records.Count ? Records[index] : null;
        }

        public AreaExit GetExit(Vector2Int position)
        {
            int index = Map.DoorIndex(position);
            return index >= 0 && index < exits.Count ? exits[index] : null;
        }

        // 이름표 글자: 상점 이름 · 보스 이름 · 사전 이름 · 열쇠 이름 · 출입구는 도착 지역 이름, 나머지는 FieldTiles 표의 기본 글자
        // (성유물 제단 · 회복의 샘 · 레버 …). 이름표가 없는 칸은 null
        public string LandmarkName(Vector2Int position)
        {
            var tile = Map.Get(position);
            switch (tile)
            {
                case FieldTile.Shop:
                    if (Map.ShopBlocks.Count > 0 && !Map.ShopBlocks.Any(block => block.MerchantCell == position)) return null; // 가판대마다 이름표 하나 (#210)
                    if (shop != null) return shop.DisplayName;
                    break;
                case FieldTile.Boss: return Boss?.Species.DisplayName;
                case FieldTile.Lectern: if (HasDictionary) return dictionaryName; break;
                case FieldTile.Gate: if (!IsMiddleOfRun(position, tile)) return null; break; // 여러 칸짜리 문은 가운데 칸에만
                case FieldTile.Crack: if (!IsMiddleOfRun(position, tile)) return null; break; // 이어진 갈라진 틈도 이름표 하나 (#310)
                case FieldTile.Boulder: if (Map.Group(position).Min(c => (-c.y, c.x)) != (-position.y, position.x)) return null; break; // 바위 더미 한 덩어리에 이름표 하나 — 맵 글자 순서로 첫 칸 (#324)
                case FieldTile.Key: if (bossKey != null) return bossKey.DisplayName; break;
                case FieldTile.Record: if (!string.IsNullOrEmpty(recordName)) return recordName; break; // 광산 = '광부의 기록' (#339)
                case FieldTile.Dock: if (Map.DockGroup(position)[0] != position) return null; break; // 2×2 부두는 맨 위 왼쪽 칸에만 (#121)
                case FieldTile.Door:
                    var exit = GetExit(position);
                    return exit != null && exit.Target != null ? exit.Target.DisplayName : null;
            }
            return FieldTiles.Of(tile).Label;
        }

        private bool IsMiddleOfRun(Vector2Int position, FieldTile tile)
        {
            int left = position.x, right = position.x;
            while (Map.Get(new Vector2Int(left - 1, position.y)) == tile) left--;
            while (Map.Get(new Vector2Int(right + 1, position.y)) == tile) right++;
            return position.x == left + (right - left) / 2;
        }

        // bossArea의 보스를 물리치면 열리는 출입구들 (연출에서 카메라가 찾아가 보여 준다)
        public static List<AreaGate> GatesOpenedBy(FieldArea bossArea, IEnumerable<FieldArea> areas)
        {
            var gates = new List<AreaGate>();
            if (bossArea == null || areas == null) return gates;
            foreach (var area in areas)
            {
                if (area == null) continue;
                var doors = area.Map.Doors;
                for (int i = 0; i < area.exits.Count && i < doors.Count; i++)
                {
                    if (area.exits[i] != null && area.exits[i].OpenedByBossOf == bossArea)
                        gates.Add(new AreaGate(area, doors[i], area.exits[i]));
                }
            }
            return gates;
        }

        public ChestContent GetChestContent(Vector2Int position)
        {
            int index = Map.ChestIndex(position);
            return index >= 0 && index < chests.Count ? chests[index] : null;
        }
    }
}
