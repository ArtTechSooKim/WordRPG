"""성유물 '옛말 화석'(relic_fossil) 그림 — 16px 도트를 코드로 찍음 (#312).

파묻두더지가 굴을 파다 캐낸 보물. 팩에 화석 그림이 없어 팩 TilesetDesert 모래 색 돌(사암)에 흰 뼈색 암모나이트 나선을 새김
— 사막(2.0)과 이어지게 모래빛으로 (#312 사용자: 사막과의 연결성. 처음엔 팩 Rock 회색 돌이었음).
다른 성유물 아이콘처럼 16×16 · 진한 테두리 · 왼쪽 위 빛 · 색 9개 안쪽.

    python Tools/make_fossil_relic.py            # Assets/Resources/Art/NinjaAdventure/Relics/relic_fossil.png
    python Tools/make_fossil_relic.py 결과.png
"""
import math
import os
import sys

from PIL import Image

OUTLINE = (20, 27, 27, 255)  # 팩 아이템 테두리
STONE = [(236, 213, 173, 255), (210, 179, 125, 255), (189, 121, 89, 255), (150, 87, 70, 255)]  # 팩 TilesetDesert 모래 색 (밝음 → 어두움)
SHELL = [(250, 246, 236, 255), (226, 222, 214, 255), (176, 168, 160, 255)]  # 흰 뼈색 암모나이트 (밝음 → 어두움)
SIZE = 16


def draw():
    img = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    px = img.load()
    cx, cy, rx, ry = 7.6, 8.2, 7.2, 6.4      # 돌덩이 (타원)
    scx, scy, radius, turns, band = 7.4, 8.0, 5.0, 1.75, 0.75  # 나선
    tmax = turns * 2 * math.pi
    k = (radius - 0.4) / tmax

    def stone_at(x, y):
        if (x >= 12 and y <= 3) or (x <= 1 and y >= 13):  # 울퉁불퉁하게 두 모서리를 깎음
            return False
        dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
        return dx * dx + dy * dy <= 1.0

    def spiral_at(x, y):  # (나선 줄에서 떨어진 거리, 나선 위치 각도)
        dx, dy = x + 0.5 - scx, y + 0.5 - scy
        r, th = math.hypot(dx, dy), math.atan2(dy, dx)
        best = (9.0, 0.0)
        for n in range(-1, 4):
            t = th + 2 * math.pi * n
            if 0 <= t <= tmax and abs(r - k * t) < best[0]:
                best = (abs(r - k * t), t)
        return best

    for y in range(SIZE):
        for x in range(SIZE):
            if not stone_at(x, y):
                continue
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            light = (-dx * 0.8 - dy) / (ry * 1.3)
            color = STONE[0] if light > 0.6 else STONE[1] if light > 0.0 else STONE[2] if light > -0.55 else STONE[3]
            dist, t = spiral_at(x, y)
            if (dist < band and t > 0.5) or math.hypot(x + 0.5 - scx, y + 0.5 - scy) < 0.9:
                sdx, sdy = x + 0.5 - scx, y + 0.5 - scy
                shade = (-sdx - sdy) / (radius * 1.1)
                i = 0 if shade > 0.35 else 1 if shade > -0.35 else 2
                if int(t / (math.pi / 3)) % 2 == 1 and i < 2:  # 마디(갈비) — 한 칸씩 어둡게
                    i += 1
                color = SHELL[i]
            px[x, y] = color

    # 나선 오른쪽·아래의 돌 = 홈 그림자 (나선이 또렷하게)
    src = img.copy()
    s = src.load()
    for y in range(SIZE):
        for x in range(SIZE):
            c = s[x, y]
            if c[3] == 0 or c in SHELL:
                continue
            if (x > 0 and s[x - 1, y] in SHELL) or (y > 0 and s[x, y - 1] in SHELL):
                px[x, y] = STONE[3]

    # 테두리
    src = img.copy()
    s = src.load()
    for y in range(SIZE):
        for x in range(SIZE):
            if s[x, y][3]:
                continue
            if any(0 <= x + a < SIZE and 0 <= y + b < SIZE and s[x + a, y + b][3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                px[x, y] = OUTLINE
    return img


def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(root, "Assets", "Resources", "Art", "NinjaAdventure", "Relics", "relic_fossil.png")
    draw().save(out)
    print("saved", out)


if __name__ == "__main__":
    main()
