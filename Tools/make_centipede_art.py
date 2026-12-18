"""갉아먹지네 추격용 마디 그림 (#327 사용자: "지렁이가 땅을 파듯이 길 모양 따라서 길게, 다리가 움직이게").

    python Tools/make_centipede_art.py   (Pillow 필요)

보스 그림(Monsters/boss_gnaw_centipede.png — 웅크린 보라 지네)과 같은 색으로 위에서 본 마디를 손으로 찍는다 (팩에 없음).
결과 = Assets/Resources/Art/NinjaAdventure/Field/centipede_parts.png — 24×24칸 한 줄, 모두 오른쪽을 봄 (화면에서 90°씩 돌려 씀):
  0 머리(턱 벌림) 1 머리(턱 다묾) 2~4 마디(다리 세 장 — 앞·가운데·뒤) 5 꼬리 6~7 흙 둔덕(땅속을 지나감) 8 구멍 9~10 불룩한 땅(갈라짐) 11 돌 그림자
화면 = UI/ChaseCentipede (머리 자취를 마디가 따라감 · 다리는 간 거리로 넘김)
"""
import math
import os

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "Art", "NinjaAdventure", "Field", "centipede_parts.png")
SIZE = 24
CX, CY = 12, 12

# 보스 그림의 색
OUTLINE = (12, 4, 7, 255)
BODY = (117, 68, 140, 255)
BODY_HI = (151, 93, 154, 255)
BODY_LO = (79, 39, 100, 255)
SEAM = (56, 26, 72, 255)
LEG = (202, 113, 84, 255)
LEG_HI = (232, 149, 80, 255)
LEG_LO = (133, 69, 82, 255)
EYE = (241, 242, 137, 255)
GLOW = (214, 245, 191, 255)
GLOW_LO = (152, 179, 127, 255)
# 광산 바닥 흙 (Tools/make_mine_art.py GROUND 둘레)
DIRT_HI = (168, 140, 118, 255)
DIRT = (132, 106, 90, 255)
DIRT_LO = (96, 78, 70, 255)
PIT = (22, 18, 24, 255)
CRACK = (44, 34, 36, 255)


def frame():
    return Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))


def put(img, x, y, c):
    if 0 <= x < SIZE and 0 <= y < SIZE:
        img.putpixel((x, y), c)


def ellipse(img, cx, cy, rx, ry, fill, shade=None):
    """채운 타원 + 바깥 테두리. shade(dy) → 색 (등줄기 밝게·가장자리 어둡게)"""
    inside = set()
    for y in range(SIZE):
        for x in range(SIZE):
            if ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1.0:
                inside.add((x, y))
    for (x, y) in inside:
        put(img, x, y, shade(y + 0.5 - cy, x + 0.5 - cx) if shade else fill)
    for (x, y) in inside:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + dx, y + dy) not in inside:
                put(img, x + dx, y + dy, OUTLINE)
    return inside


def body_shade(ry):
    def shade(dy, dx):
        t = abs(dy) / ry
        if t < 0.28:
            return BODY_HI
        if t > 0.72:
            return BODY_LO
        return BODY
    return shade


def outlined(img, layer):
    """층(layer)에 그린 것 둘레에 테두리를 두르고 img 위에 얹음 (다리·턱이 바닥 위에서 또렷하게)"""
    for y in range(SIZE):
        for x in range(SIZE):
            if layer.getpixel((x, y))[3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < SIZE and 0 <= ny < SIZE and layer.getpixel((nx, ny))[3] and layer.getpixel((nx, ny)) != OUTLINE:
                    if not img.getpixel((x, y))[3]:
                        img.putpixel((x, y), OUTLINE)
                    break
    img.alpha_composite(layer)


def leg(img, x0, y0, side, swing):
    """옆으로 뻗은 다리 하나: 몸에서 바깥으로 두 칸(밑동은 두껍게) → 끝 두 칸은 앞(+)/뒤(-)로 swing만큼 꺾임. side = -1 위 · +1 아래"""
    layer = frame()
    half = (swing + (1 if swing > 0 else -1 if swing < 0 else 0)) // 2
    points = ((x0, y0), (x0, y0 + side), (x0 + half, y0 + 2 * side), (x0 + swing, y0 + 3 * side))
    for i, (x, y) in enumerate(points):
        put(layer, x, y, LEG_LO if i == len(points) - 1 else (LEG_HI if i == 1 else LEG))
        if i == 0:
            put(layer, x - 1, y, LEG)  # 밑동은 두 칸 두께
    if abs(swing) == 2:  # 꺾인 사이를 메움 (끊겨 보이지 않게)
        put(layer, x0 + swing // 2, y0 + 3 * side, LEG)
    outlined(img, layer)


def segment(swing):
    """마디: 길이(가로) 11 · 두께(세로) 12. 앞쪽 테두리는 다음 마디가 덮음. 다리 한 쌍 — 위아래가 엇갈려 걷는 모습"""
    img = frame()
    rx, ry = 5.6, 6.2
    ellipse(img, CX, CY, rx, ry, BODY, body_shade(ry))
    for y in range(SIZE):  # 마디 이음매: 뒤쪽 테두리 안쪽 한 줄 더 어둡게
        x = CX - 4
        if img.getpixel((x, y))[3] and img.getpixel((x, y)) != OUTLINE:
            put(img, x, y, SEAM)
    leg(img, CX, CY - 7, -1, swing)      # 위 다리
    leg(img, CX, CY + 6, 1, -swing)      # 아래 다리 (엇갈림)
    return img


def curve(points, steps=24):
    """꺾은선 세 점을 지나는 부드러운 곡선 위의 칸들"""
    (x0, y0), (x1, y1), (x2, y2) = points
    cells = []
    for i in range(steps + 1):
        t = i / steps
        x = (1 - t) ** 2 * x0 + 2 * (1 - t) * t * x1 + t * t * x2
        y = (1 - t) ** 2 * y0 + 2 * (1 - t) * t * y1 + t * t * y2
        cell = (int(round(x)), int(round(y)))
        if cell not in cells:
            cells.append(cell)
    return cells


def head(open_jaw):
    img = frame()
    rx, ry = 5.8, 6.6
    ellipse(img, CX - 1, CY, rx, ry, BODY, body_shade(ry))
    # 머리 옆 짧은 다리 한 쌍
    leg(img, CX - 3, CY - 7, -1, 1)
    leg(img, CX - 3, CY + 6, 1, 1)
    # 턱 (주황 집게 — 보스 그림처럼 굵게 휜 낫 모양): 벌림 = 끝이 벌어짐 / 다묾 = 끝이 가운데서 거의 만남
    layer = frame()
    tip_y = 3.5 if open_jaw else 0.8
    for side in (-1, 1):
        cells = curve(((CX + 2, CY + side * 5.2), (CX + 9, CY + side * 6.0), (CX + 9.5, CY + side * tip_y)))
        for i, (x, y) in enumerate(cells):
            if side > 0:
                y -= 1  # 아래 턱: 가운데(11.5) 기준으로 대칭
            put(layer, x, y, LEG_LO if i >= len(cells) - 1 else LEG)
            if i < len(cells) - 2:
                put(layer, x, y - side, LEG_HI)  # 바깥쪽 한 칸 더 = 두께 2
    outlined(img, layer)
    # 입 속 초록 빛
    for x in range(CX + 4, CX + 7):
        for y in (CY - 1, CY):
            put(img, x, y, GLOW if x < CX + 6 else GLOW_LO)
    # 눈 (노랑 + 까만 눈동자)
    for ey in (CY - 4, CY + 2):
        put(img, CX + 1, ey, EYE)
        put(img, CX + 2, ey, EYE)
        put(img, CX + 1, ey + 1, EYE)
        put(img, CX + 2, ey + 1, OUTLINE)
    return img


def tail():
    img = frame()
    rx, ry = 4.4, 4.8
    ellipse(img, CX + 1, CY, rx, ry, BODY, body_shade(ry))
    # 꼬리 가시 두 개 (뒤로 벌어짐)
    for i in range(5):
        x = CX - 3 - i
        y = CY - 2 - (i + 1) // 2
        put(img, x, y, LEG if i < 4 else LEG_LO)
        put(img, x, 2 * CY - y - 1, LEG if i < 4 else LEG_LO)
    leg(img, CX + 1, CY - 5, -1, -1)
    leg(img, CX + 1, CY + 4, 1, 1)
    return img


def mound(phase):
    """땅속을 지나가는 흙 둔덕 (위에서 본 불룩한 흙 + 흩어진 흙덩이)"""
    img = frame()
    rx, ry = 6.5 + phase * 0.5, 5.0
    inside = set()
    for y in range(SIZE):
        for x in range(SIZE):
            if ((x + 0.5 - CX) / rx) ** 2 + ((y + 0.5 - CY) / ry) ** 2 <= 1.0:
                inside.add((x, y))
    for (x, y) in inside:
        dy = y + 0.5 - CY
        dx = x + 0.5 - CX
        c = DIRT_HI if dy < -1.5 and abs(dx) < rx - 2 else DIRT_LO if dy > 2 else DIRT
        put(img, x, y, c)
    for (x, y) in inside:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + dx, y + dy) not in inside:
                put(img, x + dx, y + dy, DIRT_LO)
    clods = [(CX - 8, CY + 3), (CX + 8, CY - 2), (CX - 5, CY - 6), (CX + 6, CY + 5)] if phase == 0 else \
            [(CX - 9, CY - 1), (CX + 9, CY + 2), (CX - 3, CY + 6), (CX + 4, CY - 6)]
    for x, y in clods:
        put(img, x, y, DIRT)
        put(img, x + 1, y, DIRT_LO)
    # 가운데 갈라진 금 (들쭉날쭉 가로로 길게)
    for x, y in ((CX - 4, CY), (CX - 3, CY), (CX - 2, CY - 1), (CX - 1, CY - 1), (CX, CY), (CX + 1, CY), (CX + 2, CY + 1), (CX + 3, CY + 1)):
        put(img, x, y, CRACK)
    return img


def hole():
    """파고 들어간·튀어나온 구멍 (어두운 속 + 흙 테두리)"""
    img = frame()
    rx, ry = 7.0, 5.6
    for y in range(SIZE):
        for x in range(SIZE):
            d = ((x + 0.5 - CX) / rx) ** 2 + ((y + 0.5 - CY) / ry) ** 2
            if d <= 0.55:
                put(img, x, y, PIT)
            elif d <= 1.0:
                put(img, x, y, DIRT_HI if y < CY else DIRT if d < 0.8 else DIRT_LO)
    for x, y in ((CX - 9, CY + 2), (CX + 9, CY - 3), (CX - 2, CY + 7), (CX + 3, CY - 7), (CX + 8, CY + 4)):
        put(img, x, y, DIRT)
    return img


def bulge(phase):
    """땅속 앞지르기 경고: 불룩하게 솟은 흙 + 갈라진 금 몇 줄 (phase 1 = 더 크게 — 곧 튀어나옴)"""
    img = frame()
    r = 6.0 + phase * 2.0
    inside = set()
    for y in range(SIZE):
        for x in range(SIZE):
            if ((x + 0.5 - CX) / r) ** 2 + ((y + 0.5 - CY) / (r * 0.75)) ** 2 <= 1.0:
                inside.add((x, y))
    for (x, y) in inside:
        dy = y + 0.5 - CY
        put(img, x, y, DIRT_HI if dy < -r * 0.25 else DIRT_LO if dy > r * 0.35 else DIRT)
    for (x, y) in inside:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + dx, y + dy) not in inside:
                put(img, x + dx, y + dy, DIRT_LO)
    for a in (0.5, 2.3, 3.9, 5.4):
        for t in range(1, int(r + 1 + phase)):
            jitter = 1 if t % 3 == 2 else 0
            put(img, int(round(CX + math.cos(a) * t)) + jitter, int(round(CY + math.sin(a) * t * 0.75)), CRACK)
    for x in range(CX - 1, CX + 2):
        put(img, x, CY, PIT)
    return img


def shadow():
    """떨어지는 돌의 그림자 (반투명 검정 타원)"""
    img = frame()
    for y in range(SIZE):
        for x in range(SIZE):
            d = ((x + 0.5 - CX) / 6.5) ** 2 + ((y + 0.5 - CY) / 3.6) ** 2
            if d <= 1.0:
                put(img, x, y, (0, 0, 0, 150 if d < 0.6 else 100))
    return img


def main():
    frames = [head(True), head(False), segment(2), segment(0), segment(-2), tail(),
              mound(0), mound(1), hole(), bulge(0), bulge(1), shadow()]
    sheet = Image.new("RGBA", (SIZE * len(frames), SIZE), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.paste(f, (i * SIZE, 0))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    sheet.save(OUT)
    print(OUT, sheet.size)


if __name__ == "__main__":
    main()
