"""갉아먹지네 얼굴 클로즈업 (#342 — 깨어날 때·잡힐 때 화면 가득).

    python Tools/make_centipede_face.py [--preview 그림.png]   (Pillow·numpy 필요)

사용자가 고른 것 = 후보 A(투구 무사)의 얼굴 + 후보 B의 입(톱니 달린 집게 + 작은 턱판). 가로로 넓은 얼굴을 살짝 아래에서 올려다봄,
  무섭기보다 멋있게 (#341의 사람 얼굴 같은 그림은 흉측해서 뺌). 배는 빼고 얼굴과 턱만(배 자리는 검게) · 뿔은 위로 세우고 끝이 보는 쪽으로 굽어 오게.
그리는 법: 게임 에셋처럼 점이 굵게 = 가로 72점(팩 보스가 40~62점), 부드러운 처리 없음(점 가운데가 도형 안이면 칠함), 색은 게임 안 지네와 같은 계열,
  부품마다 진한 테두리 1점. 오른쪽 반만 그리고 왼쪽은 뒤집음. 좌표 = 가로 240 기준(가운데 0) → 3.33이 한 점.
결과 = Field/centipede_face.png(바탕은 투명 — 화면의 검은 막과 같은 색) · centipede_face_eyes.png(눈만 — 어둠 속에서 먼저 뜸). 화면 = UI/CentipedeFace
"""
import math
import os
import sys

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FIELD = os.path.join(ROOT, "Assets", "Resources", "Art", "NinjaAdventure", "Field")
SIZE = 72
SCALE = SIZE / 240
TOP = 40  # 머리 위 여백 (뿔 자리)


def rgb(code):
    return tuple(int(code[i:i + 2], 16) for i in (0, 2, 4))


BACK = (6, 2, 5)  # CentipedeFace.Black과 같은 색
LINE = rgb("0c0510")
SHELL_LO, SHELL_MID, SHELL, SHELL_HI = rgb("241434"), rgb("3c2450"), rgb("5e3e72"), rgb("9e80b0")
RIM = rgb("701234")
JAW_LO, JAW, JAW_HI = rgb("783030"), rgb("be5838"), rgb("ec8e4a")
BONE = rgb("f0cea0")
EYE, EYE_HI = rgb("ff2c20"), rgb("ffc496")


class Canvas:
    def __init__(self):
        self.a = np.zeros((SIZE, SIZE, 3), int)
        self.a[:] = BACK
        ys, xs = np.mgrid[0:SIZE, 0:SIZE]
        self.x = (xs + .5) / SCALE - 120
        self.y = (ys + .5) / SCALE - TOP

    def mask(self, points):
        inside = np.zeros(self.x.shape, bool)
        for (x1, y1), (x2, y2) in zip(points, points[1:] + points[:1]):
            if y1 != y2:
                inside ^= ((y1 > self.y) != (y2 > self.y)) & (self.x < (x2 - x1) * (self.y - y1) / (y2 - y1) + x1)
        return inside

    def part(self, base, color, planes=(), outline=True):
        m = self.mask(base)
        if outline:
            g = m.copy()
            g[1:] |= m[:-1]; g[:-1] |= m[1:]; g[:, 1:] |= m[:, :-1]; g[:, :-1] |= m[:, 1:]
            self.a[g] = LINE
        self.a[m] = color
        for points, c in planes:
            self.a[self.mask(points) & m] = c

    def image(self):
        half = SIZE // 2
        self.a[:, :half] = self.a[:, half:][:, ::-1]
        return self.a.astype("uint8")


def curve(p0, p1, p2, p3, n=40):
    return [tuple((1 - t) ** 3 * a + 3 * (1 - t) ** 2 * t * b + 3 * (1 - t) * t * t * c + t ** 3 * d for a, b, c, d in zip(p0, p1, p2, p3))
            for t in (i / n for i in range(n + 1))]


def band(points, w0, w1, a=0., b=1., lo=-1., hi=1.):
    """선을 따라 굵기가 w0 → w1로 줄어드는 띠. a~b = 길이 구간, lo~hi = 너비 구간"""
    n = len(points)
    left, right = [], []
    for i in range(int(a * (n - 1)), int(round(b * (n - 1))) + 1):
        p, q = points[max(0, i - 1)], points[min(n - 1, i + 1)]
        dx, dy = q[0] - p[0], q[1] - p[1]
        m = math.hypot(dx, dy)
        nx, ny = -dy / m, dx / m
        w = (w0 + (w1 - w0) * (i / (n - 1)) ** 1.15) / 2
        x, y = points[i]
        left.append((x + nx * w * lo, y + ny * w * lo))
        right.append((x + nx * w * hi, y + ny * w * hi))
    return left + right[::-1]


def joint(p, q, w0, w1, bulge, lo=-1., hi=1.):
    """볼록한 마디 하나 (p → q)"""
    dx, dy = q[0] - p[0], q[1] - p[1]
    m = math.hypot(dx, dy)
    nx, ny = -dy / m, dx / m
    mid = (w0 + w1) / 2 * bulge
    steps = ((0, w0), (.28, mid), (.72, mid * .45 + w1 * .55), (1, w1))

    def at(k, w):
        return p[0] + dx * k + nx * w, p[1] + dy * k + ny * w
    return [at(k, w * lo) for k, w in steps] + [at(k, w * hi) for k, w in reversed(steps)]


def draw():
    s = Canvas()
    dot = 1 / SCALE
    # 입 (후보 B) — 안쪽 턱판 네 장
    s.a[s.mask([(-9, 84), (58, 80), (44, 112), (-9, 120)])] = LINE
    s.part([(33, 84), (52, 80), (44, 104), (38, 108)], SHELL_MID, (([(33, 80), (52, 76), (48, 92), (35, 94)], SHELL),))
    s.part([(dot * .95, 96), (28, 88), (24, 108), (12, 117), (dot * .95, 117)], SHELL_MID,
           (([(0, 88), (30, 82), (27, 100), (0, 107)], SHELL),))
    # 집게턱 — 볼록한 마디 넷, 끝은 낫처럼
    joints = [(66, 76), (94, 98), (92, 132), (66, 162), (10, 188)]
    widths = [(9, 12), (12, 12), (11.5, 9.5), (9.5, 2)]
    for n in (3, 2, 1, 0):
        args = (joints[n], joints[n + 1], *widths[n], 1.22 if n < 3 else 1.05)
        s.part(joint(*args), JAW, ((joint(*args, .25, 1.2), JAW_LO), (joint(*args, -1.2, -.35), JAW_HI)))
    for (x, y), (tx, ty) in (((82, 111), (60, 111)), ((80, 129), (57, 129)), ((69, 147), (47, 143)), ((53, 163), (35, 153))):  # 톱니
        m = math.hypot(tx - x, ty - y)
        nx, ny = -(ty - y) / m * 6, (tx - x) / m * 6
        s.part([(x + nx, y + ny), (tx, ty), (x - nx, y - ny)], BONE)
    # 투구 (후보 A) — 납작하고 넓은 얼굴, 볼 끝이 날개처럼 위로 뾰족
    s.part([(-9, 24), (18, 26), (46, 36), (73, 49), (97, 30), (97, 50), (90, 68), (78, 81), (58, 87), (30, 91), (-9, 97)], SHELL_MID, (
        ([(12, 24), (46, 35), (75, 50), (50, 58), (22, 68)], SHELL),
        ([(99, 24), (99, 50), (91, 69), (78, 83), (70, 84), (85, 64), (91, 47)], SHELL),
        ([(20, 83), (60, 80), (80, 72), (80, 90), (20, 98)], SHELL_LO)))
    # 이마판 — 가운데 도드라진 판, 아래로 갈수록 넓어져 미간을 덮음
    s.part([(-9, 24), (14, 25), (17, 50), (22, 74), (22, 80), (-9, 86)], SHELL, (
        ([(-9, 28), (8, 28), (9.5, 44), (6, 47.5), (-9, 47.5)], SHELL_HI),
        ([(-9, 53), (7, 53), (7, 62), (-9, 62)], SHELL_HI),
        ([(-9, 67), (30, 67), (30, 90), (-9, 90)], SHELL_MID)))
    s.part([(-9, 82), (11, 80), (24, 75), (30, 83), (21, 91), (9, 97), (-9, 97)], SHELL_MID, (
        ([(-9, 81), (11, 79), (26, 73), (30, 80), (13, 85.5), (-9, 87)], SHELL),))
    # 눈
    s.part([(24, 79), (24, 72), (50, 63), (80, 51), (78, 68), (66, 76)], LINE, outline=False)
    s.part([(28, 77), (28, 73.5), (50, 66), (76, 56), (73, 67), (64, 73)], EYE, (([(44, 69), (54, 65), (62, 63), (60, 70), (47, 73)], EYE_HI),), outline=False)
    # 뿔 — 이마 양옆에서 굵게 서고 끝(밝은 쪽)이 보는 쪽으로 굽어 내려옴
    horn, w = curve((33, 46), (84, 38), (112, -44), (62, -10), 60), (31, 7)
    s.part(band(horn, *w), SHELL_MID, ((band(horn, *w, lo=-1.3, hi=.15), SHELL), (band(horn, *w, a=.62, lo=-1.3, hi=.6), SHELL_HI),
                                       (band(horn, *w, b=.66, lo=.55, hi=1.4), RIM)))
    for t in (.24, .4, .54):  # 뿔 마디
        m = s.mask(band(horn, *w, a=t, b=t + .05))
        s.a[m & np.logical_or.reduce([(s.a == c).all(2) for c in (SHELL_MID, SHELL, SHELL_HI)])] = SHELL_LO
    return s.image()


def layer(a, keep):
    out = np.zeros((SIZE, SIZE, 4), "uint8")
    out[..., :3] = a
    out[..., 3] = keep * 255
    out[~keep] = 0
    return Image.fromarray(out)


def main():
    a = draw()
    eyes = np.logical_or((a == EYE).all(2), (a == EYE_HI).all(2))
    layer(a, ~(a == BACK).all(2)).save(os.path.join(FIELD, "centipede_face.png"))
    layer(a, eyes).save(os.path.join(FIELD, "centipede_face_eyes.png"))
    print("face", a.shape, "색", len({tuple(c) for c in a.reshape(-1, 3)}), "눈 점", int(eyes.sum()))
    if "--preview" in sys.argv:
        Image.fromarray(a).resize((SIZE * 16, SIZE * 16), Image.NEAREST).save(sys.argv[sys.argv.index("--preview") + 1])


if __name__ == "__main__":
    main()
