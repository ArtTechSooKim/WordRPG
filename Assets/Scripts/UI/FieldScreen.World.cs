using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using WordRPG.Battle;
using WordRPG.Field;
using WordRPG.Game;
using WordRPG.Heroes;
using WordRPG.Items;
using WordRPG.Monsters;
using WordRPG.Words;

namespace WordRPG.UI
{
    // 필드 > 맵 그리기: 글자 맵 → 타일(길·물 테두리, 출입구, 다리, 꾸밈), 칸보다 큰 그림, 월드 오브젝트(주인공·카메라·타일맵)
    public partial class FieldScreen
    {
        // 지역 타일 전체를 그린다 (연 상자·쓰러뜨린 보스·잠긴 출입구 반영). 길 열림 연출에서는 다른 지역도 그린다
        private void DrawTiles(FieldArea fieldArea, Func<Vector2Int, bool> lockedDoor)
        {
            var map = fieldArea.Map;
            tilemap.ClearAllTiles();
            foreach (var glow in exitGlows) Destroy(glow);
            exitGlows.Clear();
            for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                var cell = new Vector2Int(x, y);
                var kind = map.Get(cell);
                bool done = CellState.IsDone(fieldArea, session, cell);
                Tile tile;
                if (kind == FieldTile.Door) tile = DoorTile(fieldArea, cell, lockedDoor(cell));
                else if (kind == FieldTile.Boss && fieldArea.Boss != null && fieldArea.Boss.StandsBig) tile = TileFor(kind, true, fieldArea.Theme); // 바닥만 — 보스는 큰 그림으로 (DrawBigBoss)
                else if (kind == FieldTile.Bridge) tile = BridgeTile(fieldArea.Theme, done, map.IsBridgeHorizontal(cell));
                else if (kind == FieldTile.Decor) tile = DecorTile(fieldArea.Theme, FieldDecor.Variant(map, cell));
                else if (kind == FieldTile.Minecart && AutoTile(fieldArea.Theme, FieldTile.Rail, FieldAutotile.Mask(map, cell)) is Tile railUnder)
                    tile = railUnder; // 광차 밑으로 레일이 지나감 — 광차는 큰 그림으로 (DrawProps, #324)
                else if (kind == FieldTile.Station && AutoTile(fieldArea.Theme, FieldTile.Track, FieldAutotile.MaskAs(map, cell, FieldTile.Track)) is Tile trackUnder)
                    tile = trackUnder; // 레일역 = 레일 끝 + 광차 큰 그림 (#324 광산)
                else if ((kind == FieldTile.Torch || kind == FieldTile.Lift)
                         && AutoTile(fieldArea.Theme, FieldTile.Wall, FieldAutotile.MaskAs(map, cell, FieldTile.Wall),
                             FieldDecor.TileVariant(cell, FieldArt.VariantCount(FieldTile.Wall, fieldArea.Theme))) is Tile wallUnder)
                    tile = wallUnder; // 벽 횃불·승강기는 벽에 붙어 있음 — 횃불은 FieldScreen.Mine, 승강기는 큰 그림 (#324)
                else if (FieldAutotile.IsAutotiled(kind) && AutoTile(fieldArea.Theme, kind, FieldAutotile.Mask(map, cell),
                             FieldDecor.TileVariant(cell, FieldArt.VariantCount(kind, fieldArea.Theme))) is Tile auto) tile = auto;
                else if (!done && FieldArt.VariantCount(kind, fieldArea.Theme) > 0)
                    tile = VariantTile(fieldArea.Theme, kind, FieldDecor.TileVariant(cell, FieldArt.VariantCount(kind, fieldArea.Theme)));
                else tile = TileFor(kind, done, fieldArea.Theme);
                tilemap.SetTile(new Vector3Int(x, y, 0), tile);
            }
            cam.backgroundColor = ThemeLooks.Of(fieldArea.Theme).Outside;
            DrawProps(fieldArea);
            DrawStalls(fieldArea);
            DrawBigBoss(fieldArea);
            DrawTorches(fieldArea); // 광산 벽 횃불 (#324)
        }

        // 보스 방에 크게 서 있는 보스 (#233 사용자 ㉞㊱: 작아서 위엄이 없음). 발밑 = B 칸 아래 변 가운데 → 위로 크게.
        // 앞(아래)에서 다가가는 길은 가리지 않음. 주인공(10)보다 아래 9 — 동굴에선 어둠(14) 아래라 빛 안에서만 보임. 이기면 사라지고 보석이 남음
        private GameObject bigBoss, bossGem;
        private static Sprite gemSprite;
        public Transform BigBoss => bigBoss != null ? bigBoss.transform : null; // 테스트용
        public Transform BossGem => bossGem != null ? bossGem.transform : null; // 테스트용

        // 이긴 보스 자리에 남는 보석 (#251 사용자: 다시 도전을 잘 보이게 — 부딪히는 물건을 남겨 옆에서 [확인]). 칸은 그대로 보스 칸 (FieldTiles: 이겨도 막힘)
        private void DrawBossGem(FieldArea fieldArea)
        {
            if (bossGem != null) Destroy(bossGem);
            bossGem = null;
            var cell = fieldArea.Map.BossPosition;
            if (fieldArea.Boss == null || !cell.HasValue || !session.World.IsBossDefeated(fieldArea.BossId)) return;
            if (gemSprite == null)
            {
                var texture = Resources.Load<Texture2D>("Art/NinjaAdventure/Field/boss_gem");
                if (texture == null) return;
                gemSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 16);
            }
            bossGem = new GameObject("BossGem", typeof(SpriteRenderer));
            bossGem.transform.SetParent(transform, false);
            var renderer = bossGem.GetComponent<SpriteRenderer>();
            renderer.sprite = gemSprite;
            renderer.sortingOrder = 9;
            bossGem.transform.position = CellCenter(cell.Value);
        }

        // 둘둘 만 지네의 가운데 = 큰 그림에서 보이는 몸의 가운데 (막히는 칸 BossBody와 같은 자리)
        private static Vector3 CoilCenter(BossEncounter boss, Vector2Int cell)
        {
            var visible = BossBody.VisiblePart(boss.Species.Sprite);
            var size = boss.FieldSize;
            float left = cell.x + 0.5f - size.x / 2f;
            return new Vector3(left + visible.center.x * size.x, cell.y + visible.center.y * size.y, 0f);
        }

        private void DrawBigBoss(FieldArea fieldArea)
        {
            if (bigBoss != null) Destroy(bigBoss);
            bigBoss = null;
            bossBody = BossBody.None;
            DrawBossGem(fieldArea);
            var boss = fieldArea.Boss;
            var cell = fieldArea.Map.BossPosition;
            if (boss == null || !boss.StandsBig || !cell.HasValue || boss.Species.Sprite == null || session.World.IsBossDefeated(fieldArea.BossId)) return;
            // 그림에 보이는 몸 전체가 보스 (#267): 걸어 들어갈 수 없고, 어느 칸이든 옆에서 [확인]
            bossBody = BossBody.Of(fieldArea.Map, cell.Value, boss.FieldSize, BossBody.VisiblePart(boss.Species.Sprite));
            if (boss.Species.Gimmick == BossGimmick.Chase)
            {
                // 갉아먹지네: 한 장 그림 대신 쫓아올 때와 같은 마디 지네를 둘둘 만 채 (#328 사용자: 처음 크기와 쫓아올 때 크기가 다름).
                // 주인공(10)보다 아래 9 — 깨어나 쫓아올 땐 같은 자리·같은 모양으로 12 (FieldScreen.MineChase BossChase)
                bigBoss = ChaseCentipede.Create(transform, CoilCenter(boss, cell.Value), Vector3.up, 9, coil: true, sleeping: true).gameObject;
                bigBoss.name = "BigBoss_" + boss.Species.SpeciesId;
                return;
            }
            bigBoss = new GameObject("BigBoss_" + boss.Species.SpeciesId, typeof(SpriteRenderer));
            bigBoss.transform.SetParent(transform, false);
            var renderer = bigBoss.GetComponent<SpriteRenderer>();
            renderer.sprite = boss.Species.Sprite;
            renderer.sortingOrder = 9;
            var natural = renderer.sprite.bounds.size;
            var size = boss.FieldSize;
            bigBoss.transform.localScale = new Vector3(size.x / natural.x, size.y / natural.y, 1f);
            var pivot = renderer.sprite.bounds.center; // 그림 가운데가 원점에서 얼마나 떨어졌는지 (보통 0)
            bigBoss.transform.position = new Vector3(cell.Value.x + 0.5f - pivot.x * size.x / natural.x,
                cell.Value.y + size.y / 2f - pivot.y * size.y / natural.y, 0f);
        }

        // 크게 선 보스의 몸 (#267) — 쓰러뜨렸거나 크게 서지 않으면 비어 있음
        private BossBody bossBody = BossBody.None;
        public IReadOnlyCollection<Vector2Int> BossBodyCells => bossBody.Cells; // 테스트용

        // 이름표를 붙일 높이 (칸 아래 변에서 몇 칸 위): 크게 선 보스는 머리 위
        private float NameTagTop(Vector2Int cell) =>
            area != null && area.Boss != null && area.Boss.StandsBig && cell == area.Map.BossPosition && !session.World.IsBossDefeated(area.BossId) ? area.Boss.FieldSize.y
            : area != null && area.Map.Get(cell) == FieldTile.Lift ? LiftArt.FrameHeight / 16f // 도르래 승강기는 그림 꼭대기(바퀴 위) — 도는 바퀴·줄을 가리지 않게 (#326)
            : 1f;

        // 상점 가판대 (#210): 뒤 벽 → (상인 6) → 계산대 → (주인공 10) → 차양. 뒤로 지나가면 차양에 가려짐
        private readonly List<GameObject> stalls = new List<GameObject>();

        private void DrawStalls(FieldArea fieldArea)
        {
            foreach (var stall in stalls) Destroy(stall);
            stalls.Clear();
            foreach (var block in fieldArea.Map.ShopBlocks)
            {
                StallPart(fieldArea, block, "back", 5);
                StallPart(fieldArea, block, "front", 7);
                StallPart(fieldArea, block, "roof", 11);
            }
        }

        private void StallPart(FieldArea fieldArea, ShopBlock block, string part, int order)
        {
            var sprite = FieldArt.Stall(fieldArea.Theme, part);
            if (sprite == null) return;
            var go = new GameObject("Stall_" + part, typeof(SpriteRenderer));
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(block.CenterX, block.Min.y, 0f);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            stalls.Add(go);
        }

        // 칸보다 큰 그림 (#80): 유적 제단의 잠든 석상 · 섬의 동굴 입구. 바닥 칸 아래 가운데에 맞춰 타일 위에 (주인공보다 아래)
        private void DrawProps(FieldArea fieldArea)
        {
            foreach (var prop in props) Destroy(prop);
            props.Clear();
            propAt.Clear();
            ClearLadderHoles(); // 광산 끝 역 옆 사다리 구멍 (#328 — 그 지역에 있는 동안만)
            var map = fieldArea.Map;
            for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                var cell = new Vector2Int(x, y);
                var sprite = map.Get(cell) == FieldTile.Decor ? FieldArt.DecorProp(fieldArea.Theme, FieldDecor.Variant(map, cell))
                    : map.IsCaveMouth(cell) ? FieldArt.CaveMouthProp(fieldArea.Theme)
                    : FieldArt.Prop(map.Get(cell), fieldArea.Theme, CellState.IsDone(fieldArea, session, cell));
                if (sprite == null) continue;
                var go = new GameObject("Prop_" + map.Get(cell), typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(cell.x + 0.5f, cell.y, 0f);
                var renderer = go.GetComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = 5;
                props.Add(go);
                propAt[cell] = go;
            }
        }

        // 칸마다 큰 그림 (#324 — 광차를 타는 동안 레일역에 선 광차를 숨김)
        private readonly Dictionary<Vector2Int, GameObject> propAt = new Dictionary<Vector2Int, GameObject>();

        public int PropCount => props.Count; // 큰 그림 수 (테스트용)

        // 칸 그림 변형 (#98): 서고 책장 3가지·바랜 종이 3가지처럼 같은 종류의 다른 그림
        private Tile VariantTile(FieldTheme theme, FieldTile kind, int variant)
        {
            string key = $"{theme}_{kind}_v{variant}";
            if (!tileCache.TryGetValue(key, out var tile))
            {
                tile = MakeTile(FieldArt.ForTileVariant(kind, theme, variant));
                tileCache[key] = tile;
            }
            return tile;
        }

        private Tile DecorTile(FieldTheme theme, string variant)
        {
            string key = $"{theme}_Decor_{variant}";
            if (!tileCache.TryGetValue(key, out var tile))
            {
                tile = MakeTile(FieldArt.ForDecor(theme, variant));
                tileCache[key] = tile;
            }
            return tile;
        }

        private Tile BridgeTile(FieldTheme theme, bool built, bool horizontal)
        {
            string key = $"{theme}_Bridge_{built}_{horizontal}";
            if (!tileCache.TryGetValue(key, out var tile))
            {
                tile = MakeTile(FieldArt.ForBridge(theme, built, horizontal));
                tileCache[key] = tile;
            }
            return tile;
        }

        private Tile TileFor(FieldTile kind, bool done, FieldTheme? theme = null)
        {
            var t = theme ?? area.Theme;
            string key = $"{t}_{kind}_{done}";
            if (!tileCache.TryGetValue(key, out var tile))
            {
                tile = MakeTile(FieldArt.ForTile(kind, t, done));
                tileCache[key] = tile;
            }
            return tile;
        }

        // 길·물가 자동 테두리 (그림이 없는 테마면 null → 한 칸 그림)
        private Tile AutoTile(FieldTheme theme, FieldTile kind, int mask, int variant = 0)
        {
            string key = $"{theme}_{kind}_auto_{mask}_{variant}";
            if (!tileCache.TryGetValue(key, out var tile))
            {
                var sprite = FieldArt.AutoTile(kind, theme, mask, variant);
                tile = sprite != null ? MakeTile(sprite) : null;
                tileCache[key] = tile;
            }
            return tile;
        }

        // 출입구 그림: 잠김 / 지역 사이 길(초원↔숲↔정글, #120) = 옆 길과 이어진 바닥 + 바깥에서 비치는 빛 /
        // 도착 지역 테마 전용 / 기본
        private Tile DoorTile(FieldArea fieldArea, Vector2Int cell, bool locked)
        {
            var exit = fieldArea.GetExit(cell);
            FieldTheme? target = exit != null && exit.Target != null ? exit.Target.Theme : (FieldTheme?)null;
            if (!locked && FieldArt.ExitGlow(fieldArea.Theme, target) is Color glow
                && AutoTile(fieldArea.Theme, FieldTile.Floor, FieldAutotile.DoorFloorMask(fieldArea.Map, cell)) is Tile floor)
            {
                AddExitGlow(cell, FieldAutotile.Outward(fieldArea.Map, cell), glow);
                return floor;
            }
            string key = $"{fieldArea.Theme}_Door_{target}_{locked}";
            if (!tileCache.TryGetValue(key, out var tile))
            {
                tile = MakeTile(FieldArt.ForDoor(fieldArea.Theme, target, locked));
                tileCache[key] = tile;
            }
            return tile;
        }

        private readonly List<GameObject> exitGlows = new List<GameObject>(); // 지역 사이 길 출입구의 빛 (#120)
        public int ExitGlowCount => exitGlows.Count; // 테스트용

        // 출입구 칸 가운데에 빛 한 장 — 바깥(outward) 쪽이 가장 밝게 돌려 놓음. 타일 위, 큰 그림·주인공 아래
        private void AddExitGlow(Vector2Int cell, Vector2Int outward, Color color)
        {
            var go = new GameObject("ExitGlow", typeof(SpriteRenderer));
            go.transform.SetParent(transform, false);
            go.transform.position = CellCenter(cell);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = FieldArt.ExitGlowSprite();
            renderer.color = color;
            renderer.sortingOrder = 4;
            exitGlows.Add(go);
        }

        private void CreateWorldObjects()
        {
            var gridGo = new GameObject("FieldGrid", typeof(Grid));
            gridGo.transform.SetParent(transform, false);
            var tilemapGo = new GameObject("Tiles", typeof(Tilemap), typeof(TilemapRenderer));
            tilemapGo.transform.SetParent(gridGo.transform, false);
            tilemap = tilemapGo.GetComponent<Tilemap>();

            var playerGo = new GameObject("Player", typeof(SpriteRenderer));
            playerGo.transform.SetParent(transform, false);
            player = playerGo.transform;
            playerRenderer = playerGo.GetComponent<SpriteRenderer>();
            playerRenderer.sortingOrder = 10;
            follower = new FieldFollower(transform);
            roamerViews = new FieldRoamerViews(transform, CellCenter);
            npcs = new FieldNpcs(transform, CellCenter);
            streams = new FieldStreams(transform);
            scatter = new FieldScatter(transform);
            fog = new FieldFog(transform);
            darkness = new FieldDarkness(transform);
            var raftTexture = Resources.Load<Texture2D>("Art/NinjaAdventure/Field/raft");
            if (raftTexture != null)
                raftSprite = Sprite.Create(raftTexture, new Rect(0, 0, raftTexture.width, raftTexture.height), new Vector2(0.5f, 0.5f), 16);
            var raftGo = new GameObject("Raft", typeof(SpriteRenderer));
            raftGo.transform.SetParent(transform, false);
            raftRenderer = raftGo.GetComponent<SpriteRenderer>();
            raftRenderer.sprite = raftSprite;
            raftRenderer.sortingOrder = 8; // 주인공(10)·동료(9·11) 아래
            raftGo.SetActive(false);

            cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                camGo.transform.SetParent(transform, false); // 직접 만든 카메라는 필드와 함께 정리
                cam = camGo.GetComponent<Camera>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
        }

        private static Tile MakeTile(Sprite sprite)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            return tile;
        }
    }
}
