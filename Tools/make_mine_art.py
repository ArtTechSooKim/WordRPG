"""무너진 갱도 꾸미기 (#324, 1.5 — 사용자: '갱도를 광산처럼, 돌과 끊긴 레일과 레일 탈것') 필드 타일.

    python Tools/make_mine_art.py      (Pillow 필요)

  - 낡은 레일 'j' (FieldTile.Rail, 걸을 수 있음): 이웃 레일·광차로 모양을 고르는 자동 이음 아틀라스 Cave_Rail_auto.png (16×16칸, 칸 번호 = FieldAutotile 마스크)
    — 곧은 길·굽은 길·갈림길·끊긴 끝. 변형 둘(_v1 = 레일이 끊김 · _v2 = 침목이 빠지고 녹슮)을 칸 위치로 섞음 (FieldDecor.TileVariant)
  - 광차 'm' (FieldTile.Minecart, 막힘): 바닥은 레일 그대로(레일과 이어짐) + 위에 광차 그림 Cave_Minecart_prop.png (FieldArt.Prop)
  - 돌무더기 'o' (FieldTile.Rubble) · 나무 버팀목 'b' (FieldTile.Timber) · 넘어진 광차 'w' (FieldTile.Wreck): 막힘, 바위 바닥 위에 그림
    소품 그림 = Tools/MineArt/{종류}.png (PixelLab — 팩 동굴 꾸밈 4장을 예시로 만든 16px 후보에서 고르고 색을 줄인 것, 작업메모 #324)

바닥은 동굴 바위 바닥(Cave_Lawn — import_ninja_art.py가 만든 것)을 그대로 깔고 그 위에 그린다.
효과는 은은하게 (사용자 #95): 레일은 바닥보다 한두 톤 밝은 쇠색, 침목은 어두운 나무색.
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


if __name__ == "__main__":
    main()
