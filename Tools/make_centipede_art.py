"""갉아먹지네 추격용 그림 (#327 마디가 길 모양을 따라감 → #341 사용자: "지네가 너무 만만해보이네 … 진짜 공포스럽게").

    python Tools/make_centipede_art.py   (Pillow 필요)

몸은 #341에서 새로 그림: 점 크기 = 타일과 같은 16px 한 칸(예전엔 24px 그림을 1.6배로 늘려 점이 크고 동글동글했음), 뒤로 뾰족한 등딱지 · 마디가 꺾인 긴 다리 ·
톱니 집게턱 · 더듬이 · 빨간 눈 여섯 개 (적의 눈은 빨간색 — 사용자 #112). 색은 보스 그림(Monsters/boss_gnaw_centipede.png)의 보라·주황을 어둡게.
결과 1 = Field/centipede_body.png — 96×96칸 한 줄, 모두 오른쪽을 봄:
  0~3 머리(턱 벌림/다묾 × 더듬이 두 장) 4 자는 머리(눈 감음) 5~8 마디(다리 네 장) 9 다리를 접은 마디(자는 모습) 10~11 꼬리
  12 눈(어둠 위에 겹침) 13 눈빛(번짐) 14 벽에 남는 발톱 자국
결과 2 = Field/centipede_parts.png — 24×24칸 한 줄 (땅):
  0~1 흙 둔덕(땅속을 지나감) 2 구멍 3~4 불룩한 땅(갈라짐) 5 돌 그림자
결과 3 = Field/centipede_face.png · centipede_face_eyes.png — 160px 얼굴 클로즈업(깨어날 때·잡힐 때)과 그 눈만. 원본 = Tools/CentipedeArt/face.png
  (PixelLab — 직접 그린 구도 스케치 위에 도트, 1회. 눈만 빨갛게 고침)
결과 4 = 도감 그림 Monsters/boss_gnaw_centipede.png 색 맞추기 — python Tools/make_centipede_art.py --portrait (한 번만 — 모양은 그대로, 밝은 보라·노란 눈 → 검보라·빨간 눈)
화면 = UI/ChaseCentipede · CentipedeFace
"""
import math
import os
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FIELD = os.path.join(ROOT, "Assets", "Resources", "Art", "NinjaAdventure", "Field")
BODY_OUT = os.path.join(FIELD, "centipede_body.png")
PARTS_OUT = os.path.join(FIELD, "centipede_parts.png")
FACE_SRC = os.path.join(ROOT, "Tools", "CentipedeArt", "face.png")
PORTRAIT = os.path.join(ROOT, "Assets", "Resources", "Art", "NinjaAdventure", "Monsters", "boss_gnaw_centipede.png")
BIG = 96      # 몸 그림 한 칸 (다리가 길어서)
MID = BIG // 2
SIZE = 24     # 땅 그림 한 칸
CX, CY = 12, 12

OUTLINE = (9, 3, 8, 255)
# 등딱지 (밝은 등줄기 → 가장자리로 갈수록 검정)
SHELL = [(158, 128, 176, 255), (94, 62, 114, 255), (60, 36, 80, 255), (36, 20, 52, 255), (20, 9, 30, 255)]
RIM = (112, 18, 52, 255)  # 옆 가장자리의 검붉은 빛 (얼굴 클로즈업과 같은 색)
SEAM = (12, 5, 16, 255)
LEG_HI = (236, 142, 74, 255)
LEG = (190, 88, 56, 255)
LEG_LO = (120, 48, 48, 255)
CLAW = (62, 24, 32, 255)
BONE = (240, 206, 160, 255)
EYE = (255, 44, 32, 255)
EYE_HI = (255, 196, 150, 255)
MAW = (26, 6, 14, 255)
THROAT = (176, 232, 150, 255)
THROAT_LO = (92, 140, 84, 255)
# 광산 바닥 흙 (Tools/make_mine_art.py GROUND 둘레)
DIRT_HI = (168, 140, 118, 255)
DIRT = (132, 106, 90, 255)
DIRT_LO = (96, 78, 70, 255)
PIT = (22, 18, 24, 255)
CRACK = (44, 34, 36, 255)


def blank(size=BIG):
    return Image.new("RGBA", (size, size), (0, 0, 0, 0))


def put(img, x, y, c):
    x, y = int(x), int(y)
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), c)


def outline(layer, color=OUTLINE):
    """층에 그린 것 바깥 한 줄 테두리"""
    out = layer.copy()
    for y in range(layer.height):
        for x in range(layer.width):
            if layer.getpixel((x, y))[3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < layer.width and 0 <= ny < layer.height and layer.getpixel((nx, ny))[3]:
                    out.putpixel((x, y), color)
                    break
    return out


def disc(img, x, y, r, c):
    for py in range(int(y - r - 1), int(y + r + 2)):
        for px in range(int(x - r - 1), int(x + r + 2)):
            if (px + 0.5 - x) ** 2 + (py + 0.5 - y) ** 2 <= r * r:
                put(img, px, py, c)


def limb(img, points, widths, colors):
    """꺾인 다리·턱: 점들을 잇고 점마다 굵기 (굵기는 선형으로 줄어듦). colors = 구간마다 (밝은 쪽, 어두운 쪽)"""
    for i in range(len(points) - 1):
        (x0, y0), (x1, y1) = points[i], points[i + 1]
        n = int(max(abs(x1 - x0), abs(y1 - y0)) * 2) + 1
        hi, lo = colors[min(i, len(colors) - 1)]
        for s in range(n + 1):
            t = s / n
            x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            w = widths[i] + (widths[i + 1] - widths[i]) * t
            disc(img, x, y, w / 2, lo)
            if w > 1.6:
                disc(img, x + 0.6, y - (0.5 if y0 < MID else -0.5), w / 2 - 0.8, hi)


def polygon_mask(points):
    """꼭짓점(실수)을 채운 칸들"""
    cells = set()
    ys = [p[1] for p in points]
    for y in range(int(min(ys)) - 1, int(max(ys)) + 2):
        cross = []
        for (x0, y0), (x1, y1) in zip(points, points[1:] + points[:1]):
            cy = y + 0.5
            if (y0 <= cy < y1) or (y1 <= cy < y0):
                cross.append(x0 + (cy - y0) * (x1 - x0) / (y1 - y0))
        cross.sort()
        for a, b in zip(cross[::2], cross[1::2]):
            for x in range(int(math.ceil(a - 0.5)), int(math.floor(b - 0.5)) + 1):
                cells.add((x, y))
    return cells


def mirror(points):
    """위쪽 절반의 꼭짓점 → 아래까지 이어 닫힌 모양 (가운데 y = MID)"""
    return points + [(x, 2 * MID - y) for x, y in reversed(points)]


def shell(img, half, front, back, ridge=True):
    """등딱지 한 장: half = 위쪽 절반 꼭짓점 (앞 → 뒤). 등줄기는 밝고 옆으로 갈수록 검정, 뒤쪽 가장자리는 이음매"""
    cells = polygon_mask(mirror(half))
    top = max(MID - min(p[1] for p in half), 1)
    layer = blank()
    for x, y in cells:
        t = abs(y + 0.5 - MID) / top                      # 0 = 등줄기, 1 = 옆
        along = (x - back) / max(1, front - back)           # 0 = 뒤, 1 = 앞
        k = 1.2 + t * 3.6 + (0.9 if along < 0.25 else 0) + (0.6 if along > 0.86 else 0)
        # 판마다 짧은 반사광 (번들거리는 껍데기) — 앞쪽에만
        if 0.26 < t < 0.40 and 0.52 < along < 0.84:
            k -= 2.2 if 0.6 < along else 1.1
        if ridge and t < 0.08:
            k += 1.6                                        # 등 가운데 골
        put(layer, x, y, SHELL[max(0, min(4, int(k)))])
    # 뒤쪽 이음매 한 줄 · 옆 가장자리 검붉은 빛
    for x, y in cells:
        if (x - 1, y) not in cells:
            put(layer, x, y, SEAM)
        elif ((x, y - 1) not in cells or (x, y + 1) not in cells) and abs(y + 0.5 - MID) > top * 0.6:
            put(layer, x, y, RIM)
    img.alpha_composite(outline(layer))
    return cells


# 다리 네 장: (무릎 앞뒤, 끝 앞뒤) — 앞으로 뻗기 → 짚기 → 밀기 → 들어 옮기기
STEP = [(9, 15), (5, 2), (-1, -12), (4, 1)]
REACH = [40, 43, 40, 34]  # 몸 가운데에서 발끝까지 (들어 옮길 땐 짧게)


def leg_pair(img, phase, root=11, scale=1.0, x0=MID):
    """긴 다리 한 쌍 (위아래가 반 박자 어긋남): 몸 → 무릎(바깥 위로) → 발톱"""
    for side in (-1, 1):
        knee, tip = STEP[(phase + (0 if side < 0 else 2)) % 4]
        reach = REACH[(phase + (0 if side < 0 else 2)) % 4] * scale
        layer = blank()
        y = lambda d: MID + side * d
        pts = [(x0, y(root)), (x0 + knee, y(root + (reach - root) * 0.45)), (x0 + knee * 0.35 + tip * 0.6, y(root + (reach - root) * 0.8)), (x0 + tip, y(reach))]
        limb(layer, pts, [4.6, 3.6, 2.2, 1.0], [(LEG_HI, LEG), (LEG, LEG_LO), (LEG_LO, CLAW)])
        disc(layer, pts[1][0], pts[1][1], 1.9, LEG_HI)  # 무릎 마디
        img.alpha_composite(outline(layer))


def segment(phase):
    """마디 하나: 뒤쪽 모서리가 가시처럼 뻗은 등딱지 + 긴 다리 한 쌍. 마디 사이 15px → 판이 겹침"""
    img = blank()
    leg_pair(img, phase)
    half = [(MID + 9, MID - 9), (MID + 4, MID - 13), (MID - 4, MID - 14), (MID - 14, MID - 17), (MID - 9, MID - 9), (MID - 10, MID)]
    shell(img, half, MID + 9, MID - 10)
    # 옆 가시의 밝은 끝
    for side in (-1, 1):
        put(img, MID - 13, MID + side * 16 - (1 if side > 0 else 0), LEG)
        put(img, MID - 12, MID + side * 16 - (1 if side > 0 else 0), LEG_LO)
    return img


def curled():
    """자는 마디: 다리를 몸 밑으로 접음 (무릎만 살짝)"""
    img = blank()
    for side in (-1, 1):
        layer = blank()
        limb(layer, [(MID, MID + side * 11), (MID + 5, MID + side * 21), (MID - 3, MID + side * 23)], [4.6, 3.4, 1.4], [(LEG_HI, LEG), (LEG, LEG_LO)])
        img.alpha_composite(outline(layer))
    half = [(MID + 9, MID - 9), (MID + 4, MID - 13), (MID - 4, MID - 14), (MID - 14, MID - 17), (MID - 9, MID - 9), (MID - 10, MID)]
    shell(img, half, MID + 9, MID - 10)
    return img


def eye_cells():
    """빨간 눈 여섯: 치켜뜬 큰 눈 한 쌍(안쪽 앞이 낮고 바깥 뒤가 높음) + 작은 눈 두 쌍. (x, y, 밝은 점)"""
    cells = []
    for side in (-1, 1):
        at = lambda d: MID + side * d - (1 if side > 0 else 0)
        for x, d in ((MID + 11, 4), (MID + 10, 5), (MID + 9, 6), (MID + 8, 7), (MID + 7, 8),          # 앞 가장자리 (화난 눈꼬리)
                     (MID + 10, 4), (MID + 9, 5), (MID + 8, 6), (MID + 7, 7), (MID + 6, 8), (MID + 5, 9),
                     (MID + 8, 5), (MID + 7, 6), (MID + 6, 7)):
            cells.append((x, at(d), (x, d) in ((MID + 9, 5), (MID + 8, 6))))
        for x, d in ((MID + 1, 10), (MID + 2, 10), (MID + 1, 11), (MID + 2, 11), (MID - 4, 12), (MID - 3, 12), (MID + 13, 8), (MID + 13, 9)):
            cells.append((x, at(d), False))
    return cells


def head(open_jaw, sway, asleep=False):
    """머리: 넓적한 방패 + 톱니 집게턱(벌리면 머리보다 넓게) + 뒤로 넘긴 더듬이 + 입 속 초록 빛"""
    img = blank()
    # 뒤쪽 짧은 다리
    for side in (-1, 1):
        layer = blank()
        limb(layer, [(MID - 8, MID + side * 11), (MID - 9, MID + side * 23), (MID - 17, MID + side * 32)], [4.5, 3.2, 1.0], [(LEG_HI, LEG), (LEG, LEG_LO)])
        img.alpha_composite(outline(layer))
    # 더듬이: 앞으로 뻗어 휘는 긴 선 (두 장이 번갈아 까딱)
    for side in (-1, 1):
        bend = 4 if (sway == 0) == (side < 0) else -3
        layer = blank()
        limb(layer, [(MID + 12, MID + side * 9), (MID + 24, MID + side * (22 + bend)), (MID + 36, MID + side * (27 + bend)), (MID + 46, MID + side * (24 + bend * 2))],
             [2.4, 2.0, 1.5, 1.0], [(LEG, LEG_LO), (LEG_LO, CLAW), (CLAW, CLAW)])
        img.alpha_composite(outline(layer))
    # 입 속 (턱 사이): 넓고 어두운 목구멍 + 깊은 곳의 초록 빛
    layer = blank()
    for x, y in polygon_mask(mirror([(MID + 20, MID - 5), (MID + 16, MID - 10), (MID + 6, MID - 10), (MID + 6, MID)])):
        d = abs(y + 0.5 - MID)
        put(layer, x, y, THROAT if d < 1.6 and x < MID + 17 else THROAT_LO if d < 3.4 and x < MID + 18 else MAW)
    img.alpha_composite(outline(layer))
    # 작은 이빨 (입 가장자리)
    for side in (-1, 1):
        for d in (3, 6, 8):
            y = MID + side * d - (1 if side > 0 else 0)
            for k in range(3 if d > 3 else 2):
                put(img, MID + 19 - (d > 5) * 2 + k, y, BONE)
    # 집게턱: 머리 옆에서 크게 휘어 앞에서 만남. 벌림 = 옆으로 활짝
    for side in (-1, 1):
        layer = blank()
        if open_jaw:
            pts = [(MID + 3, MID + side * 13), (MID + 13, MID + side * 24), (MID + 25, MID + side * 24), (MID + 34, MID + side * 15), (MID + 37, MID + side * 8)]
        else:
            pts = [(MID + 3, MID + side * 12), (MID + 15, MID + side * 18), (MID + 26, MID + side * 14), (MID + 33, MID + side * 6), (MID + 34, MID + side * 0.5)]
        limb(layer, pts, [9.0, 7.6, 6.0, 3.6, 1.0], [(LEG_HI, LEG), (LEG_HI, LEG), (LEG, LEG_LO), (LEG_LO, CLAW)])
        img.alpha_composite(outline(layer))
        # 안쪽 톱니
        for t, i in ((0.25, 1), (0.8, 1), (0.35, 2), (0.9, 2)):
            (ax, ay), (bx, by) = pts[i], pts[i + 1]
            x, y = ax + (bx - ax) * t, ay + (by - ay) * t
            depth = 3 if i == 1 else 2
            for k in range(4):
                put(img, x - k * 0.6, y - side * (depth + k), BONE if k < 3 else CLAW)
                if k < 2:
                    put(img, x + 1 - k * 0.6, y - side * (depth + k), BONE)
    # 머리 방패 (앞이 넓고 뒤로 긴 뿔 둘)
    half = [(MID + 15, MID - 3), (MID + 14, MID - 9), (MID + 8, MID - 15), (MID - 4, MID - 16), (MID - 22, MID - 23), (MID - 12, MID - 11), (MID - 14, MID)]
    shell(img, half, MID + 15, MID - 14)
    # 이마 주름 (화난 눈썹)
    for side in (-1, 1):
        for i in range(10):
            y = MID + side * (3 + i) - (1 if side > 0 else 0)
            put(img, MID + 9 - i, y, SEAM)
            put(img, MID + 8 - i, y, SHELL[1])
    if asleep:  # 감은 눈: 어두운 실금
        for side in (-1, 1):
            for x, d in ((MID + 10, 4), (MID + 9, 5), (MID + 8, 6), (MID + 7, 7), (MID + 6, 8)):
                put(img, x, MID + side * d - (1 if side > 0 else 0), OUTLINE)
        return img
    for x, y, hi in eye_cells():
        put(img, x, y, EYE_HI if hi else EYE)
    return img


def eyes():
    """어둠 위에 겹치는 눈 (머리 그림과 같은 자리)"""
    img = blank()
    for x, y, hi in eye_cells():
        put(img, x, y, EYE_HI if hi else EYE)
    return img


def glow():
    """눈빛 번짐: 도트답게 세 겹"""
    img = blank()
    for y in range(BIG):
        for x in range(BIG):
            a = 0
            for side in (-1, 1):
                d = math.hypot(x + 0.5 - (MID + 8), y + 0.5 - (MID + side * 6.5))
                a = max(a, 96 if d < 7 else 54 if d < 12 else 24 if d < 18 else 0)
            if a:
                put(img, x, y, (255, 36, 24, a))
    return img


def tail(phase):
    """꼬리: 작은 판 + 뒤로 길게 끌리는 채찍 다리 둘"""
    img = blank()
    for side in (-1, 1):
        bend = 3 if (phase == 0) == (side < 0) else -2
        layer = blank()
        limb(layer, [(MID - 2, MID + side * 6), (MID - 20, MID + side * (14 + bend)), (MID - 45, MID + side * (17 + bend * 2))], [4.4, 3.0, 1.0], [(LEG_HI, LEG), (LEG, LEG_LO)])
        img.alpha_composite(outline(layer))
    leg_pair(img, phase * 2, root=8, scale=0.78, x0=MID + 4)
    shell(img, [(MID + 9, MID - 7), (MID + 2, MID - 11), (MID - 8, MID - 12), (MID - 6, MID - 5), (MID - 12, MID)], MID + 9, MID - 12)
    return img


def scratch():
    """벽·바닥에 남는 발톱 자국: 비스듬히 긁힌 세 줄"""
    img = blank()
    for i, (dx, length) in enumerate(((0, 9), (4, 12), (8, 8))):
        for t in range(length):
            x, y = MID - 8 + dx + t * 0.45, MID - 6 + i % 2 + t
            put(img, x, y, (14, 10, 16, 210))
            put(img, x + 1, y, (120, 104, 116, 120))
    return img


# ------------------------------------------------------------------ 땅 (24px — #327 그대로)

def mound(phase):
    """땅속을 지나가는 흙 둔덕 (위에서 본 불룩한 흙 + 흩어진 흙덩이)"""
    img = blank(SIZE)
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
    img = blank(SIZE)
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
    img = blank(SIZE)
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
    img = blank(SIZE)
    for y in range(SIZE):
        for x in range(SIZE):
            d = ((x + 0.5 - CX) / 6.5) ** 2 + ((y + 0.5 - CY) / 3.6) ** 2
            if d <= 1.0:
                put(img, x, y, (0, 0, 0, 150 if d < 0.6 else 100))
    return img


# ------------------------------------------------------------------ 얼굴 클로즈업 · 도감 그림

def reddened(c):
    """주황·노랑 눈빛 → 빨강 (밝기는 살림)"""
    k = (0.5 * c[0] + 0.4 * c[1] + 0.1 * c[2]) / 255
    if k > 0.72:
        return (255, 206, 170, 255)
    return (min(255, int(120 + 190 * k)), int(70 * k * k * 1.6), int(46 * k), 255)


def face():
    """PixelLab 얼굴 + 눈 빨갛게. 바탕(가장자리에서 이어진 어두운 점)은 투명하게 — 화면에 네모 테두리가 비치지 않게.
    눈 = 두 눈구멍 안의 밝은 점만"""
    src = Image.open(FACE_SRC).convert("RGBA")
    w, h = src.size
    todo = [(x, y) for x in range(w) for y in range(h) if x in (0, w - 1) or y in (0, h - 1)]
    seen = set()
    while todo:
        x, y = todo.pop()
        if (x, y) in seen or not (0 <= x < w and 0 <= y < h):
            continue
        seen.add((x, y))
        r, g, b, _ = src.getpixel((x, y))
        if max(r, g, b) > 26:
            continue
        src.putpixel((x, y), (0, 0, 0, 0))
        todo += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    out, only = src.copy(), Image.new("RGBA", src.size, (0, 0, 0, 0))
    for cx in (63, 99):
        for y in range(52, 80):
            for x in range(cx - 13, cx + 14):
                r, g, b, _ = src.getpixel((x, y))
                if math.hypot(x - cx, (y - 66) * 1.05) > 12.5 or r < 120 or r < b * 1.5:
                    continue
                c = reddened((r, g, b))
                out.putpixel((x, y), c)
                only.putpixel((x, y), c)
    folder = os.path.dirname(BODY_OUT)
    out.save(os.path.join(folder, "centipede_face.png"))
    only.save(os.path.join(folder, "centipede_face_eyes.png"))
    print("face", src.size, "바탕색", src.getpixel((0, 0)))


def portrait():
    """도감·카드 그림: 모양(투명한 자리)은 그대로 — 보스 몸 칸(BossBody)이 이 모양으로 정해짐"""
    img = Image.open(PORTRAIT).convert("RGBA")
    swap = {(151, 93, 154): (118, 84, 136), (117, 68, 140): (74, 46, 94), (79, 39, 100): (42, 24, 58), (56, 26, 72): (24, 11, 34)}
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = img.getpixel((x, y))
            if not a:
                continue
            near = min(swap, key=lambda c: (c[0] - r) ** 2 + (c[1] - g) ** 2 + (c[2] - b) ** 2)
            if sum((p - q) ** 2 for p, q in zip(near, (r, g, b))) < 900:
                img.putpixel((x, y), swap[near] + (a,))
            elif r > 200 and g > 200 and b < 180 and x < 34 and y < 20:   # 노란 눈 (입 속 초록 빛은 그대로)
                img.putpixel((x, y), (255, 60, 40, a))
    img.save(PORTRAIT)
    print("portrait", img.size)


def save(frames, path):
    size = frames[0].width
    sheet = Image.new("RGBA", (size * len(frames), size), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.paste(f, (i * size, 0))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    sheet.save(path)
    print(path, sheet.size)


def main():
    if "--portrait" in sys.argv:
        portrait()
        return
    save([head(True, 0), head(True, 1), head(False, 0), head(False, 1), head(False, 0, asleep=True),
          segment(0), segment(1), segment(2), segment(3), curled(), tail(0), tail(1), eyes(), glow(), scratch()], BODY_OUT)
    save([mound(0), mound(1), hole(), bulge(0), bulge(1), shadow()], PARTS_OUT)
    face()


if __name__ == "__main__":
    main()
