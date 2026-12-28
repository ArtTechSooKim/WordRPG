"""무너진 갱도 꾸미기 (#324, 1.5 — 사용자: '갱도를 광산처럼, 돌과 끊긴 레일과 레일 탈것') 필드 타일.

    python Tools/make_mine_art.py      (Pillow 필요)

  - 낡은 레일 'j' (FieldTile.Rail, 걸을 수 있음): 이웃 레일·광차로 모양을 고르는 자동 이음 아틀라스 Cave_Rail_auto.png (16×16칸, 칸 번호 = FieldAutotile 마스크)
    — 곧은 길·굽은 길·갈림길·끊긴 끝. 변형 둘(_v1 = 레일이 끊김 · _v2 = 침목이 빠지고 녹슮)을 칸 위치로 섞음 (FieldDecor.TileVariant)
  - 광차 'm' (FieldTile.Minecart, 막힘): 바닥은 레일 그대로(레일과 이어짐) + 위에 광차 그림 Cave_Minecart_prop.png (FieldArt.Prop)
  - 돌무더기 'o' (FieldTile.Rubble) · 나무 버팀목 'b' (FieldTile.Timber) · 넘어진 광차 'w' (FieldTile.Wreck): 막힘, 바위 바닥 위에 그림
    소품 그림 = Tools/MineArt/{종류}.png (PixelLab — 팩 동굴 꾸밈 4장을 예시로 만든 16px 후보에서 고르고 색을 줄인 것, 작업메모 #324)

바닥은 동굴 바위 바닥(Cave_Lawn — import_ninja_art.py가 만든 것)을 그대로 깔고 그 위에 그린다.
효과는 은은하게 (사용자 #95): 레일은 바닥보다 한두 톤 밝은 쇠색, 침목은 어두운 나무색.

1.5 광산 (#324, GDD 9-19) 칸도 여기서: 달리는 레일 Cave_Track_auto(까만 바닥 위 레일 — 낭떠러지 다리·바위 속 굴) · 낭떠러지 Cave_Chasm_auto ·
레일역 Cave_Station(_prop = 랜턴 단 광차) · 도르래 승강기 Cave_Lift(_prop 2×2.5칸) · 큰 바위 더미 Cave_Boulder(_v1·_done) · 벽 횃불 Cave_Torch(_done) +
Field/torch_off·torch_lit(불꽃 3장) · 승강기 연출 Field/lift_shaft(흙벽)·lift_platform·lift_turn(돌아가는 도르래 6장 #326) · 성유물 Relics/relic_word_ore (낱말 원석) ·
보스 추격 끝 사다리 Field/mine_ladder(깊은 갱도 벽)·mine_ladder_top(끝 역 옆 구멍) (#328) ·
보스 방의 갉아 먹다 만 낱말석 더미 Field/gnawed_ore (#346 — 지네는 나오기 전까지 안 보임)
"""
import math
import os
import random
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import import_ninja_art as na  # noqa: E402

TILES = os.path.join(na.OUT, "Tiles")
PROPS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "MineArt")

N, NE, E, SE, S, SW, W, NW = (1 << i for i in range(8))

SLEEPER = (96, 70, 52, 255)
SLEEPER_HI = (124, 94, 68, 255)
SLEEPER_LO = (62, 44, 34, 255)
RAIL_HI = (170, 172, 176, 255)
RAIL_LO = (84, 86, 94, 255)
RUST = (138, 92, 62, 255)
RUST_LO = (92, 62, 46, 255)

RAILS_H = {4: RAIL_HI, 5: RAIL_LO, 10: RAIL_HI, 11: RAIL_LO}   # 가로 레일 두 줄 (16칸 가운데 맞춤: 4↔11, 5↔10)
SLEEPER_AT = ((1, 2), (5, 6), (9, 10), (13, 14))             # 4px마다 침목


class Cell:
    """한 칸 그림: 바닥 + 침목 층 + 레일 층 (층을 따로 둬서 변형에서 일부를 지울 수 있게)"""

    def __init__(self, ground):
        self.ground = ground
        self.sleeper = {}   # (x, y) → 색
        self.rail = {}

    def image(self):
        out = self.ground.copy()
        px = out.load()
        for layer in (self.sleeper, self.rail):
            for (x, y), c in layer.items():
                if 0 <= x < 16 and 0 <= y < 16:
                    px[x, y] = c
        return out


def straight(cell, horizontal, lo=0, hi=15):
    """곧은 레일 (lo~hi = 그리는 범위, 가로면 x, 세로면 y)"""
    for a, b in SLEEPER_AT:
        for t in (a, b):
            if not lo <= t <= hi:
                continue
            for u in range(3, 13):
                c = SLEEPER_HI if u == 3 else SLEEPER_LO if u == 12 else SLEEPER
                cell.sleeper[(t, u) if horizontal else (u, t)] = c
    for u, c in RAILS_H.items():
        for t in range(lo, hi + 1):
            cell.rail[(t, u) if horizontal else (u, t)] = c


def corner(cell, cx, cy):
    """굽은 레일: 칸 모서리 (cx, cy)를 가운데로 하는 사분원 — 레일 반지름 4~6 · 10~12 (곧은 레일과 맞물림)"""
    for y in range(16):
        for x in range(16):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            d = math.hypot(dx, dy)
            ang = math.degrees(math.atan2(abs(dy), abs(dx)))
            for k in range(4):                       # 침목 넷 — 반지름 방향
                theta = (k + 0.5) * 22.5
                perp = abs(d * math.sin(math.radians(ang - theta)))
                if perp < 1.0 and 3 <= d <= 13:
                    cell.sleeper[(x, y)] = SLEEPER_LO if d > 12 else SLEEPER
            if 4 <= d < 5 or 10 <= d < 11:
                cell.rail[(x, y)] = RAIL_HI
            elif 5 <= d < 6 or 11 <= d < 12:
                cell.rail[(x, y)] = RAIL_LO


def broken_end(cell, direction):
    """끊긴 끝: 그 변에서 가운데쯤까지만 오다가 레일 끝이 휘어 들림"""
    horizontal = direction in (E, W)
    if direction in (E, S):
        straight(cell, horizontal, 7, 15)
        ends = ((6, 3), (7, 12)) if horizontal else ((3, 6), (12, 7))
    else:
        straight(cell, horizontal, 0, 8)
        ends = ((9, 3), (8, 12)) if horizontal else ((3, 9), (12, 8))
    for x, y in ends:                                # 휘어 들린 레일 끝 (한 칸 바깥으로)
        cell.rail[(x, y)] = RAIL_HI
    # 떨어져 나간 침목 하나 (비스듬히 놓인 판자)
    if direction in (E, S):
        plank(cell, 1, 5, 6, 1) if horizontal else plank(cell, 5, 1, 6, 1, vertical=True)
    else:
        plank(cell, 11, 5, 6, -1) if horizontal else plank(cell, 5, 10, 6, -1, vertical=True)


def plank(cell, x0, y0, length, slope, vertical=False):
    """비스듬히 놓인 침목 판자 (두께 2px, 아래 가장자리 어둡게). slope = 두 칸 갈 때마다 옆으로 한 칸"""
    for i in range(length):
        a, b = x0 + (i // 2) * slope, y0 + i
        for t in range(2):
            x, y = (a + t, b) if not vertical else (b, a + t)
            cell.sleeper[(x, y)] = SLEEPER_HI if t == 0 and i == 0 else SLEEPER_LO if i == length - 1 or t == 1 else SLEEPER


def fragment(cell, x, y, horizontal):
    """떨어진 레일 토막 (3px, 비스듬히)"""
    for i in range(3):
        a, b = (x + i, y + i // 2) if horizontal else (x + i // 2, y + i)
        cell.rail[(a, b)] = RAIL_HI
        cell.rail[(a, b + 1) if horizontal else (a + 1, b)] = RAIL_LO


def loose(cell):
    """이웃이 없는 레일 칸 = 흩어진 침목 둘 + 휘어진 레일 토막"""
    plank(cell, 2, 3, 7, 1)
    plank(cell, 11, 6, 7, -1)
    for i, x in enumerate(range(4, 12)):
        lift = 1 if 5 <= i <= 6 else 0
        cell.rail[(x, 11 - lift)] = RAIL_HI
        cell.rail[(x, 12 - lift)] = RAIL_LO


def draw(ground, mask):
    n, e, s, w = bool(mask & N), bool(mask & E), bool(mask & S), bool(mask & W)
    cell = Cell(ground)
    count = n + e + s + w
    if count == 0:
        loose(cell)
    elif count == 1:
        broken_end(cell, N if n else E if e else S if s else W)
    elif count == 2 and (n and s or e and w):
        straight(cell, e and w)
    elif count == 2:
        cx = 16 if e else 0
        cy = 0 if n else 16
        corner(cell, cx, cy)
    else:
        # 갈림길: 이어진 두 변을 곧게 + 나머지는 가운데까지 (레일만 겹침)
        if e and w:
            straight(cell, True)
            if n:
                straight_part(cell, False, 0, 4)
            if s:
                straight_part(cell, False, 11, 15)
        else:
            straight(cell, False)
            if e:
                straight_part(cell, True, 11, 15)
            if w:
                straight_part(cell, True, 0, 4)
    return cell


def straight_part(cell, horizontal, lo, hi):
    """갈림길 가지: 레일만 (침목은 큰길 것을 같이 씀)"""
    for u, c in RAILS_H.items():
        for t in range(lo, hi + 1):
            cell.rail[(t, u) if horizontal else (u, t)] = c


def break_rail(cell, mask, seed):
    """변형 1 — 레일 한 군데가 끊김: 한쪽 레일을 5px쯤 끊고, 떨어진 토막이 레일 사이에 놓임"""
    if not cell.rail:
        return
    rr = random.Random(seed)
    n, e, s, w = bool(mask & N), bool(mask & E), bool(mask & S), bool(mask & W)
    curved = (n + e + s + w) == 2 and not (n and s or e and w)
    horizontal = e or w or not (n or s)
    if curved:
        cand = [p for p, c in cell.rail.items() if c == RAIL_HI and 5 <= p[0] <= 10 and 5 <= p[1] <= 10] or list(cell.rail)
        cx, cy = sorted(cand)[rr.randrange(len(cand))]
        for p in list(cell.rail):
            if math.hypot(p[0] - cx, p[1] - cy) <= 2.3:
                del cell.rail[p]
        cell.rail[(cx, cy)] = RUST_LO
        return
    along = rr.randrange(5, 11)
    rail_at = rr.choice((4, 10))                     # 위(왼) 레일 또는 아래(오른) 레일
    for p in list(cell.rail):
        a, u = (p[0], p[1]) if horizontal else (p[1], p[0])
        if abs(a - along) <= 2 and rail_at <= u <= rail_at + 1:
            del cell.rail[p]
    inner = 7 if rail_at == 4 else 7
    fragment(cell, along - 1, inner, True) if horizontal else fragment(cell, inner, along - 1, False)


def rust_and_gap(cell, mask, seed):
    """변형 2 — 침목 하나가 빠지고 레일 군데군데 녹"""
    rr = random.Random(seed)
    if cell.sleeper:
        horizontal = bool(mask & (E | W)) or not mask & (N | S)
        a, b = SLEEPER_AT[rr.randrange(4)]
        for p in list(cell.sleeper):
            if (p[0] if horizontal else p[1]) in (a, b):
                del cell.sleeper[p]
    for p, c in list(cell.rail.items()):
        if c == RAIL_HI and rr.random() < 0.18:
            cell.rail[p] = RUST


def atlas(ground, variant):
    out = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    for mask in range(256):
        cell = draw(ground, mask & (N | E | S | W))
        if variant == 1:
            break_rail(cell, mask, mask * 7 + 1)
        elif variant == 2:
            rust_and_gap(cell, mask, mask * 11 + 2)
        out.paste(cell.image(), ((mask % 16) * 16, (mask // 16) * 16))
    return out


def single(ground, variant):
    cell = draw(ground, E | W)
    if variant == 1:
        break_rail(cell, E | W, 1)
    elif variant == 2:
        rust_and_gap(cell, E | W, 2)
    return cell.image()


def prop_tile(ground, name):
    """막힌 소품 칸 = 바위 바닥 + 소품 그림 (없으면 None — 게임은 PlaceholderArt)"""
    path = os.path.join(PROPS, name + ".png")
    if not os.path.exists(path):
        return None
    sprite = Image.open(path).convert("RGBA")
    out = ground.copy()
    out.alpha_composite(sprite, ((16 - sprite.width) // 2, 16 - sprite.height))
    return out


# ============================================================================ 1.5 광산 (#324 — GDD 9-19)
# 달리는 레일 'r' · 낭떠러지 '_' · 레일역 's'/'c' · 도르래 승강기 'e' · 큰 바위 더미 '&' · 벽 횃불 't' + 승강기 연출 그림 + 성유물 '낱말 원석'
FIELD = os.path.join(na.OUT, "Field")
RELICS = os.path.join(na.OUT, "Relics")
OUTLINE = (20, 18, 24, 255)
PIT = (16, 14, 20, 255)
PIT_SPECK = (28, 25, 32, 255)
GROUND = (143, 117, 101, 255)
GROUND_LO = (113, 97, 92, 255)
CLIFF = [(112, 94, 84, 255), (92, 78, 72, 255), (72, 62, 60, 255), (54, 47, 48, 255), (38, 33, 36, 255)]
WOOD, WOOD_HI, WOOD_LO = (122, 86, 56, 255), (156, 114, 74, 255), (78, 54, 38, 255)
ROPE, ROPE_LO = (186, 160, 112, 255), (132, 108, 72, 255)
IRON, IRON_HI, IRON_LO = (98, 100, 108, 255), (150, 154, 162, 255), (60, 62, 70, 255)
ROCK, ROCK_HI, ROCK_LO = (104, 104, 110, 255), (146, 146, 150, 255), (70, 70, 78, 255)
FLAME = [(255, 236, 150, 255), (255, 186, 70, 255), (232, 110, 40, 255), (160, 60, 30, 255)]


def pit_ground(seed=0):
    """낭떠러지·굴 바닥: 거의 까만 보라 + 희미한 점 (은은하게 #95)"""
    rr = random.Random(seed)
    img = Image.new("RGBA", (16, 16), PIT)
    px = img.load()
    for _ in range(5):
        px[rr.randrange(16), rr.randrange(16)] = PIT_SPECK
    return img


def track_cell(mask):
    """달리는 레일 한 칸: 까만 바닥(낭떠러지 위 다리 · 바위 속 굴) 위에 침목 + 레일. 이웃 레일·역 쪽으로 이어짐 (네 변만 봄)"""
    n, e, s, w = bool(mask & N), bool(mask & E), bool(mask & S), bool(mask & W)
    cell = Cell(pit_ground(mask))
    count = n + e + s + w
    if count == 2 and not (n and s or e and w):
        corner(cell, 16 if e else 0, 0 if n else 16)
    elif count >= 3:
        if e and w:
            straight(cell, True)
            if n:
                straight_part(cell, False, 0, 4)
            if s:
                straight_part(cell, False, 11, 15)
        else:
            straight(cell, False)
            if e:
                straight_part(cell, True, 11, 15)
            if w:
                straight_part(cell, True, 0, 4)
    elif count == 1:                                  # 끝 = 가운데까지 + 멈춤 나무
        horizontal = e or w
        lo, hi = (7, 15) if (e or s) else (0, 8)
        straight(cell, horizontal, lo, hi)
        stop = 7 if (e or s) else 8
        for u in range(2, 14):
            for t in (stop, stop + (1 if (e or s) else -1)):
                cell.sleeper[(t, u) if horizontal else (u, t)] = WOOD_LO if u in (2, 13) else WOOD
    else:
        straight(cell, not (n or s))
    return cell.image()


def track_atlas():
    out = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    for mask in range(256):
        out.paste(track_cell(mask & (N | E | S | W)), ((mask % 16) * 16, (mask // 16) * 16))
    return out


def chasm_cell(mask):
    """낭떠러지 한 칸: 까만 구멍. 낭떠러지·레일이 아닌 쪽엔 가장자리 — 위(먼 쪽)는 절벽면이 보이고, 옆·아래는 바위 바닥 턱"""
    img = pit_ground(mask * 3 + 1)
    px = img.load()
    rr = random.Random(mask * 13 + 5)
    if not mask & N:                                   # 절벽면 (위쪽 땅에서 내려다보는 벽)
        for x in range(16):
            depth = 4 + (1 if (x * 7 + mask) % 5 == 0 else 0)
            for y in range(depth + 1):
                c = CLIFF[min(len(CLIFF) - 1, y * len(CLIFF) // (depth + 1))]
                if y == 0:
                    c = GROUND_LO
                px[x, y] = c
            if x % 4 == 1:                             # 세로 금
                for y in range(1, depth):
                    px[x, y] = CLIFF[min(4, y)]
    lip = []
    if not mask & S:
        lip += [(x, 15) for x in range(16)] + [(x, 14) for x in range(16) if rr.random() < 0.4]
    if not mask & W:
        lip += [(0, y) for y in range(16)] + [(1, y) for y in range(16) if rr.random() < 0.35]
    if not mask & E:
        lip += [(15, y) for y in range(16)] + [(14, y) for y in range(16) if rr.random() < 0.35]
    for x, y in lip:
        if px[x, y] == PIT or px[x, y] == PIT_SPECK:
            px[x, y] = GROUND_LO
    # 안쪽 모서리: 두 변은 이어졌는데 모서리 칸이 땅 → 그 구석에 작은 턱
    for bit, (cx, cy) in ((NE, (15, 0)), (SE, (15, 15)), (SW, (0, 15)), (NW, (0, 0))):
        sides = {NE: (N, E), SE: (S, E), SW: (S, W), NW: (N, W)}[bit]
        if mask & sides[0] and mask & sides[1] and not mask & bit:
            for dx in range(2):
                for dy in range(2):
                    px[abs(cx - dx), abs(cy - dy)] = GROUND_LO if bit in (SE, SW) else CLIFF[1]
    return img


def chasm_atlas():
    out = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    for mask in range(256):
        out.paste(chasm_cell(na.auto_normalize(mask)), ((mask % 16) * 16, (mask // 16) * 16))
    return out


def outline(img, color=OUTLINE):
    """불투명 칸 둘레(투명한 이웃)에 1px 진한 테두리 — 어두운 동굴에서도 모양이 보이게 (#324 소품과 같은 처리)"""
    src = img.copy()
    sp, px = src.load(), img.load()
    for y in range(img.height):
        for x in range(img.width):
            if sp[x, y][3] > 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < img.width and 0 <= ny < img.height and sp[nx, ny][3] > 0:
                    px[x, y] = color
                    break
    return img


def rock_blob(img, cx, cy, rx, ry, seed):
    """둥근 바위 하나 (위 왼쪽이 밝고 아래 오른쪽이 어두움)"""
    rr = random.Random(seed)
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
            d = dx * dx + dy * dy
            if d > 1:
                continue
            light = -dx * 0.6 - dy * 0.8
            c = ROCK_HI if light > 0.55 else ROCK_LO if light < -0.35 or d > 0.82 and light < 0 else ROCK
            if rr.random() < 0.08:
                c = ROCK_LO
            px[x, y] = c


def boulder_sprite(variant):
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    if variant == 0:
        rock_blob(img, 5.5, 10.5, 5.2, 4.6, 1)
        rock_blob(img, 11.2, 11.5, 4.3, 3.9, 2)
        rock_blob(img, 8.5, 5.8, 4.6, 4.2, 3)
    else:
        rock_blob(img, 10.5, 10.5, 5.2, 4.8, 4)
        rock_blob(img, 4.8, 11.8, 4.0, 3.6, 5)
        rock_blob(img, 6.8, 5.6, 4.4, 4.0, 6)
    return outline(img)


def boulder_done(ground):
    """폭파한 자리: 바닥 + 흩어진 자갈 + 그을음 (지나갈 수 있음이 보이게 가볍게)"""
    img = ground.copy()
    px = img.load()
    rr = random.Random(7)
    for x, y in ((5, 6), (6, 6), (9, 8), (10, 8), (10, 9), (7, 11), (12, 4), (3, 12)):
        px[x, y] = (88, 76, 72, 255)
    for _ in range(7):
        x, y = rr.randrange(2, 14), rr.randrange(2, 14)
        px[x, y] = ROCK
        px[x, min(15, y + 1)] = ROCK_LO
    return img


LIFT_TURN_FRAMES = 6   # 바퀴살 셋(120°) = 6장 (한 장에 20°) · 밧줄 무늬 3px = 3장 → 6장이면 둘 다 제자리로 돌아와 이어짐
LIFT_TURN_STEP = 20    # 한 장에 바퀴가 도는 각도 (#326 — 시안 넷 중 살 셋·20°가 가장 또렷하게 돌아 보임)
WHEEL_INSIDE = (30, 31, 38, 255)  # 바퀴 안 (어둡게 채워 밝은 살이 보이게)


def lift_prop(turn=0):
    """도르래 승강기 (2칸 너비 × 2.5칸): 나무 기둥 둘 + 위 가로대의 도르래 바퀴 + 밧줄 + 아래 나무 발판 (승강기 칸 아래 변에 맞춤).
    turn = 돌아가는 장 번호 (#326 사용자: 바퀴가 실제로 돌고 왼쪽 줄은 내려가고 오른쪽 줄은 올라가게) —
    화면에서 시계 반대 방향으로 turn×10° · 왼쪽 밧줄 무늬는 turn px 아래로 · 오른쪽은 turn px 위로. 0 = 멈춘 그림 (필드 칸 그림과 같음)"""
    w, h = 32, 40
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()

    def put(x, y, c):
        if 0 <= x < w and 0 <= y < h:
            px[x, y] = c

    for x0 in (3, 27):                                   # 기둥
        for y in range(6, h - 2):
            put(x0, y, WOOD_HI)
            put(x0 + 1, y, WOOD)
            put(x0 + 2, y, WOOD_LO)
    for x in range(2, 30):                               # 가로대
        put(x, 5, WOOD_HI)
        put(x, 6, WOOD)
        put(x, 7, WOOD_LO)
    cx, cy, r = 16, 6, 5                                  # 도르래 바퀴
    for y in range(h):
        for x in range(w):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            if r - 1.3 <= d <= r:
                put(x, y, IRON_HI if y < cy else IRON)
            elif d < r - 1.3:
                put(x, y, WHEEL_INSIDE)
    for a in range(0, 360, 120):                          # 바퀴살 셋 (화면에서 시계 반대 방향으로 돎 — y가 아래로 커지니 sin을 뺌)
        rad = math.radians(a + turn * LIFT_TURN_STEP)
        t = 0.9
        while t <= r - 1.4:
            put(int(math.floor(cx + math.cos(rad) * t)), int(math.floor(cy - math.sin(rad) * t)), IRON_HI)
            t += 0.25
    for y in range(h):                                   # 굴대
        for x in range(w):
            if math.hypot(x + 0.5 - cx, y + 0.5 - cy) < 1.3:
                put(x, y, IRON)
    for x0, sign in ((12, -1), (20, 1)):                 # 밧줄: 왼쪽 무늬는 아래로 · 오른쪽은 위로 (바퀴가 시계 반대로 돌 때)
        for y in range(9, 27):
            put(x0, y, ROPE if (y + sign * turn) % 3 else ROPE_LO)
    for y in range(26, 37):                              # 발판 우리 (나무 난간)
        for x in range(6, 26):
            edge = y in (26, 36) or x in (6, 25)
            if edge:
                put(x, y, WOOD_HI if y == 26 else WOOD_LO if y == 36 else WOOD)
            elif y >= 33:
                put(x, y, WOOD if (x // 3) % 2 else WOOD_HI)  # 바닥 판자
            elif x in (11, 16, 21):
                put(x, y, WOOD_LO)                         # 난간 살
    for x in range(6, 26):                               # 발판 아래 그림자
        put(x, 37, OUTLINE)
    return outline(img)


def lift_turn_sheet():
    """돌아가는 도르래 승강기 (#326): lift_prop(0..5)를 가로로 이은 시트 (한 장 32×40) — 앞으로 넘기면 내려감, 거꾸로 넘기면 올라감"""
    frames = [lift_prop(i) for i in range(LIFT_TURN_FRAMES)]
    sheet = Image.new("RGBA", (32 * len(frames), 40), (0, 0, 0, 0))
    for i, frame in enumerate(frames):
        sheet.alpha_composite(frame, (32 * i, 0))
    return sheet


def station_prop():
    """레일역의 광차 (탈 수 있는 것 — 랜턴이 달려 반짝): 무너진 갱도 광차 그림 + 앞 기둥 랜턴"""
    path = os.path.join(PROPS, "minecart.png")
    base = Image.open(path).convert("RGBA") if os.path.exists(path) else Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    img = Image.new("RGBA", (16, 20), (0, 0, 0, 0))
    img.alpha_composite(base, (0, 4))
    px = img.load()
    for y in range(1, 7):                                # 랜턴 기둥
        px[13, y] = WOOD_LO
    for x, y, c in ((12, 1, OUTLINE), (14, 1, OUTLINE), (12, 2, FLAME[1]), (13, 2, FLAME[0]), (14, 2, FLAME[1]),
                    (12, 3, FLAME[2]), (13, 3, FLAME[1]), (14, 3, FLAME[2]), (13, 0, OUTLINE)):
        px[x, y] = c
    return img


def torch_sprites():
    """벽 횃불 (16×16 한 칸 — 벽 칸 아래쪽 절벽면에 걸림): 꺼짐 1장 + 켜짐 3장(불꽃 흔들림) 가로 시트"""
    def base():
        img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
        px = img.load()
        for y in range(9, 15):                           # 자루
            px[7, y] = WOOD_HI
            px[8, y] = WOOD_LO
        for x in range(5, 11):                           # 쇠 고리
            px[x, 12] = IRON_HI if x < 8 else IRON
        px[5, 11] = px[10, 11] = IRON_LO
        for x in (6, 7, 8, 9):                           # 머리 (감은 천)
            px[x, 8] = (70, 52, 40, 255)
            px[x, 9] = (54, 40, 32, 255)
        return img

    frames = []
    off = outline(base())
    shapes = [
        [(7, 7, 0), (8, 7, 0), (7, 6, 1), (8, 6, 0), (6, 7, 1), (9, 7, 1), (7, 5, 1), (8, 5, 1), (7, 4, 2), (8, 3, 2), (6, 6, 2), (9, 6, 2)],
        [(7, 7, 0), (8, 7, 0), (7, 6, 0), (8, 6, 1), (6, 7, 1), (9, 7, 1), (8, 5, 1), (7, 5, 1), (8, 4, 2), (7, 3, 2), (9, 5, 2), (6, 6, 2)],
        [(7, 7, 0), (8, 7, 0), (7, 6, 1), (8, 6, 1), (6, 7, 2), (9, 7, 1), (7, 5, 1), (8, 5, 2), (7, 4, 2), (6, 5, 2), (9, 6, 2), (8, 4, 3)],
    ]
    for shape in shapes:
        img = base()
        px = img.load()
        for x, y, k in shape:
            px[x, y] = FLAME[k]
        frames.append(outline(img))
    sheet = Image.new("RGBA", (16 * len(frames), 16), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.paste(f, (i * 16, 0))
    return off, sheet


def shaft_texture():
    """승강기 연출의 흙·돌 벽 (위아래로 이어지는 32×32): 흙 바탕 + 박힌 돌 + 가로 지층"""
    rr = random.Random(324)
    img = Image.new("RGBA", (32, 32), (92, 72, 60, 255))
    px = img.load()
    for y in range(32):
        for x in range(32):
            band = (y * 3 + int(4 * math.sin(x / 5.0))) % 16
            c = (98, 77, 64, 255) if band < 5 else (86, 67, 56, 255) if band < 11 else (78, 61, 52, 255)
            if rr.random() < 0.06:
                c = (110, 88, 72, 255)
            px[x, y] = c
    for _ in range(9):                                   # 박힌 돌
        cx, cy, r = rr.randrange(32), rr.randrange(32), rr.uniform(1.6, 3.2)
        for y in range(-4, 5):
            for x in range(-4, 5):
                if x * x + y * y <= r * r:
                    c = ROCK_HI if x + y < -r * 0.6 else ROCK_LO if x + y > r * 0.6 else ROCK
                    px[(cx + x) % 32, (cy + y) % 32] = c
    return img


def word_ore_relic():
    """성유물 '낱말 원석' (#324 갉아먹지네 보상 안): 거친 돌덩이 속에 빛나는 보라 결정 + 글자 획 하나 (16px)"""
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    rock_blob(img, 8, 9.5, 6.4, 5.2, 9)
    px = img.load()
    gem = [(7, 5), (8, 5), (6, 6), (7, 6), (8, 6), (9, 6), (6, 7), (7, 7), (8, 7), (9, 7), (10, 7), (7, 8), (8, 8), (9, 8), (8, 9)]
    for x, y in gem:
        px[x, y] = (176, 120, 232, 255)
    for x, y in ((7, 5), (6, 6), (7, 6)):
        px[x, y] = (226, 196, 255, 255)
    for x, y in ((9, 8), (10, 7), (8, 9)):
        px[x, y] = (112, 70, 170, 255)
    for x, y in ((8, 6), (8, 7)):                         # 글자 획 (반짝)
        px[x, y] = (255, 246, 220, 255)
    px[12, 4] = (255, 246, 220, 255)                      # 반짝임
    px[13, 3] = px[11, 3] = (200, 170, 240, 255)
    return outline(img)


GEM, GEM_HI, GEM_LO, GLYPH = (176, 120, 232, 255), (226, 196, 255, 255), (112, 70, 170, 255), (255, 246, 220, 255)
BITE, BITE_HI, BITE_LO = (168, 160, 158, 255), (206, 200, 196, 255), (92, 84, 96, 255)   # 막 물려 나간 자리 — 새 돌이라 밝음


def gnawed_ore():
    """보스 방 가운데 '갉아 먹다 만 낱말석 더미' (#346 사용자 — 보스 등장을 감추기): 3×2칸(48×32).
    큰 낱말석 덩이들(회색 돌 + 보라 결정 + 옛 글자 획)에 둥근 이빨 자국이 크게 파이고, 둘레에 부스러기"""
    w, h = 48, 32
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    blobs = [(9, 22, 8.0, 7.0, 21), (39, 22.5, 7.8, 6.6, 22), (17, 12.5, 7.6, 7.2, 23), (31.5, 11, 8.6, 8.4, 24),
             (24, 20.5, 11.5, 9.8, 25), (14.5, 26, 5.2, 4.0, 26), (34, 26.2, 5.4, 4.0, 27)]
    for cx, cy, rx, ry, seed in blobs:                    # 덩이마다 테두리를 둘러 겹친 모양이 보이게
        one = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        rock_blob(one, cx, cy, rx, ry, seed)
        img.alpha_composite(outline(one))
    px = img.load()
    # 이빨 자국: 큰 반원으로 베어 물고, 파인 가장자리는 톱니(밝은 새 돌 + 안쪽 그늘)
    for cx, cy, r, teeth in ((35.5, 3.5, 6.6, 5), (12.0, 7.0, 4.6, 4), (44.5, 17.0, 4.2, 4)):
        for y in range(h):
            for x in range(w):
                dx, dy = x + 0.5 - cx, y + 0.5 - cy
                d, a = math.hypot(dx, dy), math.atan2(dy, dx)
                edge = r - 1.1 * abs(math.sin(a * teeth))  # 물린 자리 = 톱니 모양 반원
                if px[x, y][3] == 0:
                    continue
                if d < edge - 1.6:
                    px[x, y] = (0, 0, 0, 0)
                elif d < edge:
                    px[x, y] = BITE_LO if dy < 0 else BITE
                elif d < edge + 1.0:
                    px[x, y] = BITE_HI
    # 가운데 덩이에 나란히 긁힌 이빨 자국 셋
    for x0, y0, n in ((18, 17, 6), (21, 16, 8), (24, 17, 6)):
        for i in range(n):
            x, y = x0 + i // 2, y0 + i
            px[x, y], px[x + 1, y] = BITE_LO, BITE_HI
    # 결정: 돌 틈의 보라 빛 (낱말 원석과 같은 색)
    for cx, cy in ((14, 16), (31, 20), (39, 25), (7, 20), (30, 27)):
        for x, y, c in ((0, -1, GEM_HI), (-1, 0, GEM_HI), (0, 0, GEM), (1, 0, GEM), (0, 1, GEM), (1, 1, GEM_LO), (-1, 1, GEM_LO)):
            if 0 <= cx + x < w and 0 <= cy + y < h and px[cx + x, cy + y][3] and px[cx + x, cy + y] != OUTLINE:
                px[cx + x, cy + y] = c
    # 새겨진 옛 글자 획 (희미하게 빛남): 'ㄱ' · 'ㅁ' 반쪽(물려 나감) · 'ㅅ'
    for pts in (((19, 25), (20, 25), (21, 25), (22, 25), (22, 26), (22, 27), (21, 28)),
                ((33, 15), (34, 15), (35, 15), (33, 16), (33, 17), (33, 18), (34, 18)),
                ((6, 23), (6, 24), (5, 25), (7, 25))):
        for x, y in pts:
            if px[x, y][3]:
                px[x, y] = GLYPH
    img = outline(img)
    px = img.load()
    rr = random.Random(31)                                # 둘레에 흩어진 부스러기
    for x, y in ((1, 28), (4, 30), (46, 28), (43, 30), (1, 23), (46, 22), (9, 30), (38, 30)):
        if px[x, y][3] == 0:
            px[x, y] = GEM if rr.random() < 0.3 else ROCK_HI
            if y + 1 < h and px[x, y + 1][3] == 0:
                px[x, y + 1] = ROCK_LO
    return img


HOLE, HOLE_RIM, HOLE_RIM_HI = (12, 11, 16, 255), (58, 56, 68, 255), (88, 86, 100, 255)


def hole_into(img, cx, cy, rx, ry):
    """바닥·벽에 뚫린 구멍 (가운데가 까맣고 둘레는 바위 테 — 위쪽 테가 밝음)"""
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            d = ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2
            if d <= 0.62:
                px[x, y] = HOLE
            elif d <= 1.0:
                px[x, y] = HOLE_RIM_HI if y + 0.5 < cy else HOLE_RIM


def ladder_rails(img, top, bottom, rung_from, dark_below=None):
    """나무 사다리: 두 기둥(x 3·4 / 11·12) + 6px마다 가로대. dark_below = 이 줄부터는 구멍 속이라 어둡게"""
    px = img.load()
    for y in range(top, bottom):
        dim = dark_below is not None and y >= dark_below
        for x, c in ((3, WOOD_HI), (4, WOOD_LO), (11, WOOD_HI), (12, WOOD_LO)):
            px[x, y] = (WOOD_LO if c == WOOD_HI else OUTLINE) if dim else c
    for y in range(rung_from, bottom - 1, 6):
        dim = dark_below is not None and y >= dark_below
        for x in range(5, 11):
            px[x, y] = WOOD_LO if dim else WOOD
            px[x, y + 1] = OUTLINE if dim else WOOD_LO


def ladder_sprites():
    """광산 보스 추격 끝 (#328 사용자: 이긴 뒤 사다리로 올라감).
    mine_ladder = 깊은 갱도 막다른 곳 위 벽에 걸친 사다리 (16×72 — 위 10줄 = 천장으로 난 구멍, 아래 = 사다리 4칸 남짓) ·
    mine_ladder_top = 광산 끝 역 옆 바닥 구멍으로 삐죽 나온 사다리 끝 (16×16, 주인공이 여기서 올라옴)"""
    tall = Image.new("RGBA", (16, 72), (0, 0, 0, 0))
    hole_into(tall, 8, 5.5, 7.5, 5.5)
    tall = outline(tall)
    ladder_rails(tall, 3, 72, 8)
    side_lines(tall, 3, 72)
    top = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    hole_into(top, 8, 10.5, 7.5, 5)
    top = outline(top)
    ladder_rails(top, 1, 15, 3, dark_below=10)
    side_lines(top, 1, 10)
    return tall, top


def side_lines(img, top, bottom):
    """사다리 바깥쪽만 진한 테 (안쪽 칸은 비워 두어 사다리 사이로 벽이 보이게 — outline()을 쓰면 안이 까맣게 참)"""
    px = img.load()
    for y in range(top, bottom):
        for x in (2, 13):
            if px[x, y][3] == 0:
                px[x, y] = OUTLINE


def build_mine_region(ground):
    na.save_if_changed(track_atlas(), os.path.join(TILES, "Cave_Track_auto.png"))
    na.save_if_changed(track_cell(E | W), os.path.join(TILES, "Cave_Track.png"))
    na.save_if_changed(chasm_atlas(), os.path.join(TILES, "Cave_Chasm_auto.png"))
    na.save_if_changed(chasm_cell(N | E | S | W), os.path.join(TILES, "Cave_Chasm.png"))
    station = station_prop()
    na.save_if_changed(station, os.path.join(TILES, "Cave_Station_prop.png"))     # 게임 = 레일 바닥 + 이 그림
    whole = track_cell(E | W)
    whole.alpha_composite(station.crop((0, 4, 16, 20)))
    na.save_if_changed(whole, os.path.join(TILES, "Cave_Station.png"))
    lift = lift_prop()
    na.save_if_changed(lift, os.path.join(TILES, "Cave_Lift_prop.png"))           # 게임 = 벽 바탕 + 이 그림
    small = Image.new("RGBA", (16, 16), (40, 42, 52, 255))
    small.alpha_composite(lift.resize((16, 20), Image.NEAREST).crop((0, 4, 16, 20)))
    na.save_if_changed(small, os.path.join(TILES, "Cave_Lift.png"))
    for variant, suffix in ((0, ""), (1, "_v1")):
        tile = ground.copy()
        tile.alpha_composite(boulder_sprite(variant))
        na.save_if_changed(tile, os.path.join(TILES, f"Cave_Boulder{suffix}.png"))
    na.save_if_changed(boulder_done(ground), os.path.join(TILES, "Cave_Boulder_done.png"))
    off, lit = torch_sprites()
    os.makedirs(FIELD, exist_ok=True)
    na.save_if_changed(off, os.path.join(FIELD, "torch_off.png"))
    na.save_if_changed(lit, os.path.join(FIELD, "torch_lit.png"))
    wall = Image.new("RGBA", (16, 16), (40, 42, 52, 255))
    na.save_if_changed(Image.alpha_composite(wall, off), os.path.join(TILES, "Cave_Torch.png"))
    na.save_if_changed(Image.alpha_composite(wall, lit.crop((0, 0, 16, 16))), os.path.join(TILES, "Cave_Torch_done.png"))
    na.save_if_changed(shaft_texture(), os.path.join(FIELD, "lift_shaft.png"))
    na.save_if_changed(lift, os.path.join(FIELD, "lift_platform.png"))
    na.save_if_changed(lift_turn_sheet(), os.path.join(FIELD, "lift_turn.png"))   # 돌아가는 바퀴·밧줄 6장 (#326)
    ladder, ladder_top = ladder_sprites()                                          # 이긴 뒤 사다리 (#328)
    na.save_if_changed(ladder, os.path.join(FIELD, "mine_ladder.png"))
    na.save_if_changed(ladder_top, os.path.join(FIELD, "mine_ladder_top.png"))
    na.save_if_changed(gnawed_ore(), os.path.join(FIELD, "gnawed_ore.png"))        # 보스 방의 갉아 먹다 만 낱말석 더미 (#346)
    os.makedirs(RELICS, exist_ok=True)
    na.save_if_changed(word_ore_relic(), os.path.join(RELICS, "relic_word_ore.png"))
    print("mine region: Track·Chasm·Station·Lift·Boulder·Torch + Field/torch·lift_shaft + Relics/relic_word_ore")


def main():
    ground = Image.open(os.path.join(TILES, "Cave_Lawn.png")).convert("RGBA")
    os.makedirs(TILES, exist_ok=True)
    for variant in (0, 1, 2):
        suffix = "" if variant == 0 else f"_v{variant}"
        na.save_if_changed(atlas(ground, variant), os.path.join(TILES, f"Cave_Rail{suffix}_auto.png"))
        na.save_if_changed(single(ground, variant), os.path.join(TILES, f"Cave_Rail{suffix}.png"))
        print("tile", f"Cave_Rail{suffix}(_auto).png")
    for kind in ("Rubble", "Timber", "Wreck"):
        for suffix in ("", "_v1", "_v2", "_v3"):
            img = prop_tile(ground, kind.lower() + suffix)
            if img is not None:
                na.save_if_changed(img, os.path.join(TILES, f"Cave_{kind}{suffix}.png"))
                print("tile", f"Cave_{kind}{suffix}.png")
    cart = os.path.join(PROPS, "minecart.png")
    if os.path.exists(cart):
        sprite = Image.open(cart).convert("RGBA")
        na.save_if_changed(sprite, os.path.join(TILES, "Cave_Minecart_prop.png"))   # 게임 = 레일 바닥 + 이 그림
        whole = single(ground, 0)
        whole.alpha_composite(sprite)
        na.save_if_changed(whole, os.path.join(TILES, "Cave_Minecart.png"))         # 한 장짜리 (그림 검사·예비)
        print("prop", "Cave_Minecart(_prop).png")
    build_mine_region(ground)


if __name__ == "__main__":
    main()
