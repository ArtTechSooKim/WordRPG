"""1.5 깊은 동굴 (#310, GDD 9-18) 필드 타일: 돌계단 '=' · 첫 기록 'R' · 갈라진 틈 '%'(+ 벌어진 모습) · 빛의 틈 '*' ·
동굴 ↔ 깊은 동굴 출입구(계단 — Cave_Door_Cave).

    python Tools/make_deep_cave_art.py [팩 경로]   (Pillow 필요)

동굴 타일(import_ninja_art.py build_cave)과 같은 바닥·절벽면 위에 그린다. 결과 = Assets/Resources/Art/NinjaAdventure/Tiles/Cave_*.png
글자처럼 보이는 무늬는 진짜 글자가 아니라 긁은 자국 (AI 그림에 글자가 찍혔던 #309 교훈과 별개로 — 읽히는 글은 게임의 말풍선이 맡음).
효과는 은은하게 (사용자 #95): 빛의 틈만 따뜻하게 밝고, 나머지는 주변 색 ± 한두 톤.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import import_ninja_art as na  # noqa: E402

TILES = os.path.join(na.OUT, "Tiles")


def shade(c, k):
    """k > 0 밝게 · k < 0 어둡게"""
    if k >= 0:
        return tuple(int(v + (255 - v) * k) for v in c[:3]) + (c[3] if len(c) > 3 else 255,)
    return tuple(int(v * (1 + k)) for v in c[:3]) + (c[3] if len(c) > 3 else 255,)


def stairs(path, fade_top=False):
    """돌계단: 4px마다 한 단 — 윗면 밝은 줄 · 단 앞면 · 아래 그림자 줄, 양옆은 살짝 어둡게.
    fade_top = 출입구(맵 위 끝) — 위로 갈수록 어둠 속으로 이어짐"""
    out = path.copy()
    px = out.load()
    for y in range(16):
        for x in range(16):
            c = px[x, y]
            k = 0.0
            if y % 4 == 0:
                k = 0.22
            elif y % 4 == 3:
                k = -0.32
            if x in (0, 15):
                k -= 0.25
            elif x in (1, 14):
                k -= 0.1
            c = shade(c, k)
            if fade_top:
                c = shade(c, -0.55 * (1 - y / 15))
            px[x, y] = c
    return out


def record(face, seed):
    """첫 기록: 절벽면에 새긴 옛 무늬 세 줄 — 파인 홈(어둡게) + 홈 아래 가장자리에 옅은 청록 (#309 시놉시스: 깊을수록 또렷)"""
    import random
    rr = random.Random(seed)
    out = face.copy()
    px = out.load()
    groove = (28, 32, 40, 255)
    glow = (128, 186, 186, 255)
    for row in (3, 8, 13):
        x = 2
        while x < 14:
            kind = rr.randrange(4)
            pts = {0: [(0, 0), (1, 0), (2, 0)], 1: [(0, -1), (0, 0), (0, 1)], 2: [(0, 0), (1, -1), (2, 0)], 3: [(0, -1), (1, 0), (0, 1)]}[kind]
            for dx, dy in pts:
                if 0 <= x + dx < 16 and 0 <= row + dy < 16:
                    px[x + dx, row + dy] = groove
                    if row + dy + 1 < 16 and (x + dx, row + dy + 1) not in [(x + a, row + b) for a, b in pts]:
                        px[x + dx, row + dy + 1] = glow
            x += 4
    return out


def crack(face):
    """갈라진 틈: 절벽면을 위아래로 가르는 들쭉날쭉한 틈 + 틈 사이에 반짝이는 작은 점 (열쇠)"""
    out = face.copy()
    px = out.load()
    dark = (14, 15, 20, 255)
    edge = (70, 76, 90, 255)
    xs = [7, 7, 8, 8, 9, 9, 8, 7, 7, 6, 6, 7, 8, 8, 9, 9]
    for y, x in enumerate(xs):
        w = 2 if 4 <= y <= 11 else 1
        for i in range(w):
            px[x + i, y] = dark
        px[x - 1, y] = edge
    px[8, 7] = (255, 232, 150, 255)   # 반짝 (게임에서도 은은하게 반짝임 — FieldScreen.Sparkles)
    px[8, 8] = (220, 190, 110, 255)
    return out


def crack_open(path, face):
    """벌어진 틈: 길이 이어지고 양옆에 부서진 돌 부스러기"""
    out = path.copy()
    px = out.load()
    fpx = face.load()
    for x, y in ((0, 3), (1, 4), (0, 9), (1, 12), (14, 2), (15, 6), (14, 10), (15, 13), (2, 14), (13, 1)):
        px[x, y] = fpx[x, y]
        px[min(15, x + 1), y] = shade(fpx[x, y], -0.3)
    return out


def light_crack(face):
    """빛의 틈 (1.5 — 모래에 막힘): 절벽면 가운데 세로로 갈라진 틈에서 따뜻한 빛이 새고, 아래엔 흘러내린 모래가 쌓임"""
    out = face.copy()
    px = out.load()
    core = (255, 246, 214)
    warm = (236, 200, 140)
    sand = (206, 176, 118)
    for y in range(16):
        for x in range(16):
            d = abs(x - 7.5)
            width = 0.9 + 1.4 * (y / 15)          # 아래로 갈수록 넓어짐
            r, g, b, a = px[x, y]
            if d <= width:
                px[x, y] = core + (255,)
            elif d <= width + 2.5:
                k = 1 - (d - width) / 2.5
                px[x, y] = tuple(int(c + (w - c) * k * 0.8) for c, w in zip((r, g, b), warm)) + (a,)
    for y in range(11, 16):                    # 흘러내린 모래 더미
        half = (y - 10) * 1.6
        for x in range(16):
            if abs(x - 7.5) <= half:
                px[x, y] = shade(sand + (255,), -0.12 if (x + y) % 3 == 0 else 0)
    return out


def main():
    pack = na.Pack(sys.argv[1] if len(sys.argv) > 1 else na.DEFAULT_PACK)
    path = na.cave_floor(pack.tile("TilesetFloor.png", 12, 15))
    face = na.recolor(pack.tile("TilesetRelief.png", 5, 1), (30, 34, 42), (112, 122, 136))
    tiles = {
        "Stairs": stairs(path),
        "Record": record(face, 310),
        "Crack": crack(face),
        "Crack_done": crack_open(path, face),
        "LightCrack": light_crack(face),
        "Door_Cave": stairs(path, fade_top=True),   # 동굴 ↔ 깊은 동굴 출입구 = 어둠 속으로 이어지는 계단
    }
    os.makedirs(TILES, exist_ok=True)
    for kind, img in tiles.items():
        na.save_if_changed(img, os.path.join(TILES, f"Cave_{kind}.png"))
        print("tile", f"Cave_{kind}.png")


if __name__ == "__main__":
    main()
