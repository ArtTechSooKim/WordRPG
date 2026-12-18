# 1.5 '깊은 동굴' 맵 초안 (48×76, GDD 9-18) — 말줄임덩굴 방 뒤 계단으로 내려가는 새 지역. 2.0에 맨 아래 '빛의 틈'이 사막으로 열림
#
#   python Tools/deep_cave_map.py   → Builds/maps/DeepCaveMap.txt (글자 맵) + DeepCaveMap_preview.png (색 미리보기, 이름표, 동굴 보스 방 뒤 계단)
#                                      + DeepCaveMap_dark.png (어둠 미리보기: 1.5 틈에서 새는 빛 / 2.0 틈이 열린 뒤)
#
# 모양: 지그재그 계단식 — 넓은 단(테라스) 넷을 왼↔오른으로 걷고, 단 끝의 계단으로 한 층씩 내려감 (위 = 얕은 곳, 아래 = 가장 깊은 곳).
#       맨 위 출입구 = 동굴 보스 방 뒤에서 내려오는 계단. 맨 아래 출입구 = 빛의 틈 (1.5엔 모래에 막혀 빛만 샘 → 2.0에 사막으로)
#
# 글자 (동굴 글자 그대로 + 새 글자 둘 — 게임이 읽게 되는 것은 만들기 단계에서):
#   '#' 바위벽  ':' 바위 바닥(조우 없음)  '.' 다져진 길(큰길)  ',' 빛이끼 덤불(보이는 몬스터 서식지)  '~' 먹물 웅덩이(먹물도롱뇽)
#   'D' 출입구  'P' 시작  'F' 샘  'C' 상자  'B' 보스(후보)  'G' 보스 방 문  'K' 열쇠  'I' 글자 반딧돌  'N' 인물  'Q' 꾸밈
#   새: '=' 계단 (걸을 수 있음 — 단과 단 사이, 몬스터는 안 올라옴)
#   새 (#310): '%' 갈라진 틈 (숨은 틈 = 열쇠 방 들머리 — 곡괭이질로 벌림) · '*' 빛의 틈 (맨 아래, 1.5엔 막힘 — 2.0에 사막 출입구)
#              'L' 사전 받침대 (뿌리 쉼터)
#   새: 'R' 첫 기록 (벽에 새긴 옛 글자 — [확인] = 한 줄. 깊이 갈수록 또렷, 빛의 틈 쪽은 모래에 깎여 흐림)
#       ※ 사막 맵 초안(desert_map.py)의 랜드마크 글자 'R'은 사막을 만들 때 다른 글자로 바꿀 것
#   새 (#324 무너진 갱도): 'j' 낡은 레일 (걸을 수 있음) · 'm' 광차 · 'o' 돌무더기 · 'b' 나무 버팀목 · 'w' 넘어진 광차 (막힘)
# 검사: 줄 길이 · P 하나 · 모든 물건이 시작에서 닿음 · 문을 안 열면 보스·빛의 틈에 못 감 · 열쇠는 문 없이 닿음 ·
#       단은 계단으로만 이어짐 · 가장자리는 바위·출입구만
import math
import os
import random
import sys
from collections import deque

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Builds", "maps")
W, H = 48, 76
WALK = set(".:,PD=%j")  # % = 벌린 뒤의 틈 (검사는 벌렸다고 보고, 따로 "틈 없이 열쇠에 못 감"을 봄) · j = 낡은 레일 (#324)
OBJECTS = set("FCBKIRNLe")  # e = 도르래 승강기 (#324 광산)
BLOCK_DECOR = "Q"
HERO_LIGHT = 3.5      # 동굴과 같음 (아라와 함께면 +1)
STONE_LIGHT = 6.0
CAMP_LIGHT = 7.5      # 뿌리 쉼터 모닥불
CRACK_SEALED = 13.0   # 1.5: 모래에 막힌 틈에서 새는 빛이 닿는 거리
CRACK_OPEN = 30.0     # 2.0: 틈이 열린 뒤

g = [["#"] * W for _ in range(H)]
rng = random.Random(20261203)
places = []   # (이름, x, y) — 미리보기 이름표


def inside(x, y, margin=1):
    return margin <= x < W - margin and margin <= y < H - margin


def rect(x0, y0, x1, y1, c, only=None):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if inside(x, y) and (only is None or g[y][x] in only):
                g[y][x] = c


def ellipse(cx, cy, rx, ry, c, only=None):
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0 and inside(x, y):
                if only is None or g[y][x] in only:
                    g[y][x] = c


def cavern(cx, cy, rx, ry, c=":", wobble=0.16, only="#"):
    # 울퉁불퉁한 동굴 방 (cave_map.py와 같은 방법 — 씨앗 고정이라 늘 같은 모양)
    p = [rng.random() * math.tau for _ in range(3)]
    for y in range(int(cy - ry * 1.3) - 1, int(cy + ry * 1.3) + 2):
        for x in range(int(cx - rx * 1.3) - 1, int(cx + rx * 1.3) + 2):
            nx, ny = (x - cx) / rx, (y - cy) / ry
            a = math.atan2(ny, nx)
            edge = 1 + wobble * (0.5 * math.sin(3 * a + p[0]) + 0.3 * math.sin(5 * a + p[1]) + 0.2 * math.sin(7 * a + p[2]))
            if nx * nx + ny * ny <= edge * edge and inside(x, y, 2) and (only is None or g[y][x] in only):
                g[y][x] = c


def bezier(p0, p1, p2, n=40):
    return [((1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0], (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1])
            for t in (i / n for i in range(n + 1))]


def curve(points, radius, c, only=None, step=0.25):
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        n = max(1, int(math.hypot(x1 - x0, y1 - y0) / step))
        for i in range(n + 1):
            x = x0 + (x1 - x0) * i / n
            y = y0 + (y1 - y0) * i / n
            for py in range(int(y - radius) - 1, int(y + radius) + 2):
                for px in range(int(x - radius) - 1, int(x + radius) + 2):
                    if (px + 0.5 - x) ** 2 + (py + 0.5 - y) ** 2 <= radius * radius and inside(px, py, 2):
                        if only is None or g[py][px] in only:
                            g[py][px] = c


def tunnel(points, radius=1.5, c=":", only="#,"):
    pts = [points[0]]
    for i in range(1, len(points) - 1):
        a = ((points[i - 1][0] + points[i][0]) / 2, (points[i - 1][1] + points[i][1]) / 2)
        b = ((points[i][0] + points[i + 1][0]) / 2, (points[i][1] + points[i + 1][1]) / 2)
        pts += bezier(a, points[i], b, n=16)
    pts.append(points[-1])
    curve(pts, radius, c, only)


def blob(cx, cy, size, c, only):
    cells = {(cx, cy)}
    frontier = [(cx, cy)]
    while len(cells) < size and frontier:
        x, y = rng.choice(frontier)
        nx, ny = x + rng.choice((-1, 0, 1)), y + rng.choice((-1, 0, 1))
        if inside(nx, ny, 2) and (nx, ny) not in cells:
            cells.add((nx, ny))
            frontier.append((nx, ny))
    for x, y in cells:
        if g[y][x] in only:
            g[y][x] = c


# 단(테라스)마다 차지하는 줄 — 단 사이 두세 줄은 바위 턱(절벽면으로 그려짐), 계단으로만 내려감
TERRACES = [("첫째 단", 2, 15), ("둘째 단", 19, 32), ("셋째 단", 36, 49), ("넷째 단", 53, 73)]


def in_terrace(y, k):
    return TERRACES[k][1] <= y <= TERRACES[k][2]


def carve_in(k, fn, *args, **kw):
    # 그 단의 줄 안에서만 파기 (턱을 뚫지 않게)
    global g
    before = [row[:] for row in g]
    fn(*args, **kw)
    for y in range(H):
        if not in_terrace(y, k):
            g[y] = before[y]


# ---------------------------------------------------------------- 1) 첫째 단 (왼 → 오른) — 뿌리 쉼터
carve_in(0, cavern, 10, 8.5, 6.5, 4.2)          # 뿌리 쉼터 (내려오자마자 — 모닥불·샘, 늘 밝음)
carve_in(0, cavern, 30, 5.5, 5, 2.6)            # 뿌리 굴 (북쪽 곁방)
carve_in(0, cavern, 40, 10, 5, 4)               # 늘어진 뿌리 방 (단 끝)
carve_in(0, tunnel, [(15, 10), (21, 8), (28, 10.5), (35, 10)], 2.0)
carve_in(0, tunnel, [(29, 9), (30, 6.5)], 1.3)
places += [("뿌리 쉼터", 10, 2.6), ("뿌리 굴", 30, 1.9), ("늘어진 뿌리 방", 40, 4.6)]

# ---------------------------------------------------------------- 2) 둘째 단 (오른 → 왼) — 메아리 회랑
carve_in(1, cavern, 41, 22.5, 4.5, 3.2)         # 계단 아래 층계참
carve_in(1, cavern, 24, 26, 9, 4.5)             # 메아리 회랑 (가운데 — 먹물 웅덩이)
carve_in(1, cavern, 9, 25.5, 5, 4.2)            # 왼쪽 끝 방
carve_in(1, cavern, 30, 31, 3.5, 1.8)           # 무너진 갱도 (남쪽 곁방 — 상자)
carve_in(1, tunnel, [(38, 23.5), (34, 25)], 1.8)
carve_in(1, tunnel, [(15, 26), (13, 25.5)], 1.8)
carve_in(1, tunnel, [(29, 28), (30, 30)], 1.2)
ellipse(24, 27.5, 3.2, 1.6, "~")                # 먹물 웅덩이
places += [("메아리 회랑", 24, 19.6), ("무너진 갱도", 36, 31.4)]

# ---------------------------------------------------------------- 3) 셋째 단 (왼 → 오른) — 글자 화석 굴
carve_in(2, cavern, 7, 39, 4.5, 3.2)            # 계단 아래 층계참
carve_in(2, cavern, 20, 42, 7, 4.5)             # 글자 화석 굴 (벽에 첫 기록)
carve_in(2, cavern, 39, 44.5, 5.5, 4.2)         # 수정 웅덩이 방 (단 끝)
carve_in(2, cavern, 44, 38.5, 2.6, 2.2)         # 숨은 틈 (열쇠 — 가장 먼 곳)
carve_in(2, tunnel, [(10, 40.5), (14, 41.5)], 1.8)
carve_in(2, tunnel, [(26, 42.5), (30, 44), (34, 44.5)], 1.9)
carve_in(2, tunnel, [(41, 41), (43, 39.5)], 1.2)
blob(39, 46, 7, "~", only=":")                  # 작은 먹물 웅덩이
places += [("글자 화석 굴", 20, 36.4), ("수정 웅덩이 방", 37, 50.6), ("숨은 틈 (열쇠)", 41, 35.4)]

# ---------------------------------------------------------------- 4) 넷째 단 (오른 → 왼) — 첫 기록의 방 · 보스 · 빛의 틈
carve_in(3, cavern, 40, 56, 4.5, 3)             # 계단 아래 층계참
carve_in(3, cavern, 23, 58.5, 9, 4.8)           # 첫 기록의 방 (가장 깊은 곳 — 큰 벽 기록)
carve_in(3, cavern, 8, 58, 5.5, 4.5, wobble=0.1)   # 보스 방 (후보)
carve_in(3, tunnel, [(36, 56.5), (31, 58)], 2.0)
rect(14, 57, 14, 59, "G")                       # 보스 방 문 (3칸)
rect(15, 57, 16, 59, ":")
rect(12, 57, 13, 59, ":")
# 빛의 틈 — 보스 방 아래에서 굽이굽이 내려가 맨 아래 출입구로 (갈수록 환해짐)
carve_in(3, tunnel, [(8, 61), (9, 65), (15, 68), (22, 70), (26, 72.5)], 1.6)
rect(25, 73, 27, 74, ":")
g[H - 1][26] = "D"                              # 사막으로 (2.0 — 1.5엔 모래에 막힌 틈)
places += [("첫 기록의 방", 25, 51.6), ("보스 방 (후보)", 7, 51.8), ("빛의 틈 (2.0 사막)", 33, 70.2)]

# ---------------------------------------------------------------- 5) 계단 — 단 끝마다 하나 (3칸 너비), 지그재그
g[0][8] = "D"                                   # 동굴 보스 방 뒤에서 내려오는 계단 (맨 위 출입구)
rect(7, 1, 9, 3, "=")
rect(7, 4, 9, 4, ":")
STAIRS = [(39, 41, 14, 19), (6, 8, 30, 36), (38, 40, 48, 53)]
for x0, x1, y0, y1 in STAIRS:
    rect(x0, y0, x1, y1, "=")
places += [("계단", 45, 16.6), ("계단", 2, 33.4), ("계단", 44, 50.6), ("동굴 보스 방에서", 16, 0.9)]

# ---------------------------------------------------------------- 6) 큰길 '.' · 빛이끼 덤불 ','
curve([(8.5, 4.5), (10.5, 9), (16, 10), (21, 8.5), (28, 10.5), (35, 10.2), (39.5, 11.5), (40, 13.5)], 0.8, ".", only=":")
curve([(40, 20), (40, 22.5), (35, 24.5), (28, 24), (20, 24), (14, 26), (9, 26.5), (7, 29)], 0.8, ".", only=":")
curve([(7, 37), (8, 40), (14, 41.5), (21, 41), (27, 42.8), (33, 44.5), (38, 45), (39, 47)], 0.8, ".", only=":")
curve([(39, 54), (38, 56.5), (32, 58), (24, 58.5), (17, 58)], 0.8, ".", only=":")
NO_BRUSH = [(2, 2, 17, 15), (35, 19, 46, 25), (2, 36, 12, 42), (35, 53, 46, 59), (2, 52, 16, 75), (18, 60, 30, 75)]


def free(x, y):
    return not any(x0 <= x <= x1 and y0 <= y <= y1 for x0, y0, x1, y1 in NO_BRUSH)


for cx, cy in [(24, 9), (31, 11), (42, 9), (30, 5), (18, 24), (28, 29), (10, 24), (19, 44), (24, 40), (34, 46), (41, 43),
               (27, 56), (21, 61), (31, 59)]:
    if free(cx, cy):
        blob(cx, cy, rng.randrange(10, 20), ",", only=":")


# 바위 사이 한 칸 틈 → 두 칸으로 (#67 규칙 — 계단·문·물·턱은 건드리지 않음)
def blocked(x, y):
    return not (0 <= x < W and 0 <= y < H) or g[y][x] not in WALK


def ledge(y):
    return not any(in_terrace(y, k) for k in range(len(TERRACES)))


for _ in range(4):
    for y in range(2, H - 2):
        for x in range(2, W - 2):
            if g[y][x] not in ":,.":
                continue
            if blocked(x, y - 1) and blocked(x, y + 1) and not (blocked(x - 1, y) and blocked(x + 1, y)):
                for ny in (y + 1, y - 1):
                    if g[ny][x] == "#" and 2 <= ny < H - 2 and not ledge(ny):
                        g[ny][x] = ":"
                        break
            if blocked(x - 1, y) and blocked(x + 1, y) and not (blocked(x, y - 1) and blocked(x, y + 1)):
                for nx in (x + 1, x - 1):
                    if g[y][nx] == "#" and 2 <= nx < W - 2:
                        g[y][nx] = ":"
                        break


# ---------------------------------------------------------------- 7) 물건
def obj(c, x, y):
    if g[y][x] not in ":.,":
        near = [(abs(xx - x) + abs(yy - y), xx, yy) for yy in range(y - 5, y + 6) for xx in range(x - 5, x + 6)
                if inside(xx, yy, 2) and g[yy][xx] in ":,"]
        assert near, (c, x, y, g[y][x])
        _, x, y = min(near)
    g[y][x] = c


def wall_obj(c, x, y):
    # 벽에 새긴 기록 'R' — 바닥과 맞닿은 벽 칸 (가장 가까운 곳)
    near = [(abs(xx - x) + abs(yy - y), xx, yy) for yy in range(y - 4, y + 5) for xx in range(x - 4, x + 5)
            if inside(xx, yy, 2) and g[yy][xx] == "#" and any(g[yy + dy][xx + dx] in ":.," for dx, dy in ((0, 1), (1, 0), (-1, 0)))
            and g[yy + 1][xx] in ":.,"]
    assert near, (c, x, y)
    _, x, y = min(near)
    g[y][x] = c


obj("P", 9, 9); obj("F", 6, 7); obj("N", 13, 6)                 # 뿌리 쉼터 — 시작 · 샘 · 인물(옛 광부, 안)
g[58][7] = "B"                                                    # 보스 (후보) — 문 안
obj("K", 44, 38)                                                  # 열쇠 — 셋째 단 숨은 틈
obj("L", 5, 10)                                                   # 사전 받침대 — 뿌리 쉼터 (#310, 보스가 있는 맵마다)
for x in (40, 41):                                                # 갈라진 틈 — 숨은 틈(열쇠 방) 들머리, 곡괭이질로 벌림 (#310 사용자)
    assert g[40][x] == ":", (x, g[40][x])
    g[40][x] = "%"
STONES = [(40, 7), (9, 23), (24, 39), (41, 47), (38, 57), (21, 62)]
for x, y in STONES:                                               # 글자 반딧돌 6 (단마다 한두 개)
    obj("I", x, y)
STONES = [(x, y) for y in range(H) for x in range(W) if g[y][x] == "I"]
for x, y in [(31, 5), (8, 28), (31, 31), (17, 44), (44, 46), (28, 61)]:
    obj("C", x, y)                                                # 상자 6
RECORDS = [(22, 22), (19, 38), (24, 54), (12, 66)]               # 첫 기록 4 — 회랑 · 화석 굴 · 첫 기록의 방(큰 기록) · 빛의 틈(모래에 깎임)
for x, y in RECORDS:
    wall_obj("R", x, y)
RECORDS = [(x, y) for y in range(H) for x in range(W) if g[y][x] == "R"]


def open_around(x, y):
    return all(g[y + dy][x + dx] in ":," for dy in (-1, 0, 1) for dx in (-1, 0, 1))


placed = 0
for _ in range(900):                                              # 석순·버섯·늘어진 뿌리
    if placed >= 16:
        break
    x, y = rng.randrange(3, W - 3), rng.randrange(3, H - 3)
    if any(g[yy][xx] in BLOCK_DECOR + "ICKFPNRB=G%L" for yy in range(y - 3, y + 4) for xx in range(x - 3, x + 4)
           if 0 <= xx < W and 0 <= yy < H):
        continue
    if open_around(x, y):
        g[y][x] = BLOCK_DECOR
        placed += 1


# ---------------------------------------------------------------- 7.5) 계단 앞 층계참 (#317 사용자: '길이 직관적이지 않아 — 지나갈 곳을 넓혀야, 계단 전에 한 칸 늘려야')
# 셋째 계단: 작은 먹물 웅덩이(위 blob)가 계단 머리를 막아 옆 한 칸으로 돌아 들어가야 했음 →
#   웅덩이를 오른쪽(반딧돌 옆)으로 비키고, 계단을 한 줄 줄여(49~53) 그 자리에 3칸 너비 층계참 — 큰길이 곧장 계단으로 이어짐
# 둘째 계단: 왼쪽 열 위가 바위라 두 칸으로만 들어갔음 → 세 칸 다 열림
# (blob·석순은 난수를 쓰므로 위에서 옮기면 맵 전체가 바뀜 → 다 만든 뒤 여기서 손질)
for x, y in ((38, 47), (39, 47), (39, 46), (40, 46)):
    assert g[y][x] == "~", (x, y, g[y][x])
    g[y][x] = "."
assert g[46][42] in ":,", g[46][42]
g[46][42] = "~"
assert g[47][40] == ":", g[47][40]
g[47][40] = "."
for x in (38, 39, 40):
    assert g[48][x] == "=", (x, g[48][x])
    g[48][x] = "."
STAIRS[2] = (38, 40, 49, 53)
assert g[29][6] == "#", g[29][6]
g[29][6] = "."


# ---------------------------------------------------------------- 7.6) 무너진 갱도 꾸미기 (#324 사용자: '갱도가 너무 부실 — 광산처럼, 돌과 끊긴 레일과 레일 탈것')
# 먹물 웅덩이 아래 남쪽 곁방(상자)을 오른쪽 끝까지 늘린 네 줄 갱도:
#   위 줄(29) = 천장을 받치던 나무 버팀목 'b' · 무너진 돌 'o' — 가운데 두 줄(30·31) = 늘 열린 걷는 길 (두 칸 너비 #67) —
#   아래 줄(32) = 끊긴 레일 'j' · 레일을 끊어 놓은 돌무더기 · 레일 위 광차 'm' · 레일 끝에서 굴러떨어진 넘어진 광차 'w'.
#   오른쪽 끝(x 42~45)은 비워 둠 = 광산으로 내려가는 도르래 승강기 자리 (#324 다음 단계)
MINE_X = 26
MINE_ROWS = {
    29: ":,,,,:b:::b:o::b::::",
    30: ":,,,:::::::j::::::::",
    31: "#::,:C:::::j::::::::",
    32: "#wjjjjjjoojjmjjj::::",
}
assert g[31][31] == "C"                                           # 상자 자리는 그대로 (상자 id = 위치)
for y, row in MINE_ROWS.items():
    for i, c in enumerate(row):
        x = MINE_X + i
        assert g[y][x] in "#:,C", (x, y, g[y][x])
        assert c != "C" or g[y][x] == "C"
        g[y][x] = c
# 도르래 승강기 'e' (#324 광산 — 갱도 오른쪽 끝 위 벽): 아래 칸(44,29)에서 [확인] = 광산으로. 그림은 벽 위로 2칸 너비 큰 그림
assert g[28][44] == "#" and g[29][44] == ":", (g[28][44], g[29][44])
g[28][44] = "e"
places += [("도르래 승강기", 44, 26.6)]


# ---------------------------------------------------------------- 8) 검사
def flood(start, open_gate=True, walk=None):
    walk = set(walk or WALK) | ({"G"} if open_gate else set())
    seen = {start}
    q = deque([start])
    while q:
        x, y = q.popleft()
        for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if n not in seen and 0 <= n[0] < W and 0 <= n[1] < H and g[n[1]][n[0]] in walk:
                seen.add(n)
                q.append(n)
    return seen


start = next((x, y) for y in range(H) for x in range(W) if g[y][x] == "P")
reach = flood(start)
for y in range(H):                     # 못 가는 땅은 바위로
    for x in range(W):
        if g[y][x] in ":.," and (x, y) not in reach:
            g[y][x] = "#"
reach = flood(start)


def touches(cells, x, y):
    return any((x + dx, y + dy) in cells for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))


problems = []
for y in range(H):
    for x in range(W):
        c = g[y][x]
        if (c in OBJECTS or c in "G") and not touches(reach, x, y):
            problems.append((c, x, y))
        if (x in (0, W - 1) or y in (0, H - 1)) and c not in "#D":
            problems.append(("가장자리", c, x, y))
closed = flood(start, open_gate=False)
boss = next((x, y) for y in range(H) for x in range(W) if g[y][x] == "B")
key = next((x, y) for y in range(H) for x in range(W) if g[y][x] == "K")
crack = (26, H - 1)
if touches(closed, *boss) or crack in closed:
    problems.append(("문을 안 열어도 보스·빛의 틈에 감",))
if not touches(closed, *key):
    problems.append(("열쇠에 문 없이 못 감",))
if touches(flood(start, walk=set(WALK) - {"%"}), *key):
    problems.append(("틈을 안 벌려도 열쇠에 감",))
no_stairs = flood(start, walk=set(WALK) - {"="})
if any(c[1] > TERRACES[0][2] for c in no_stairs):
    problems.append(("계단 없이 아래 단으로 감",))
assert sum(r.count("P") for r in g) == 1
if problems:
    sys.exit(f"문제: {problems}")

g[H - 1][26] = "*"                     # 맨 아래 출입구 자리 = 빛의 틈 (1.5엔 막힘 — 2.0에 다시 'D'로, #310)
text = "\n".join("".join(r) for r in g) + "\n"
os.makedirs(OUT, exist_ok=True)
with open(os.path.join(OUT, "DeepCaveMap.txt"), "w", encoding="utf-8") as f:
    f.write(text)
walk = sum(1 for y in range(H) for x in range(W) if g[y][x] in WALK)
counts = {c: text.count(c) for c in "CIKGBRNL%*=Q~,"}
print(f"{W}x{H} 걸을 칸 {walk} (동굴 약 1,320칸의 {walk / 1320:.2f}배) · {counts}")

# ---------------------------------------------------------------- 미리보기 (색 + 이름표)
COLORS = {"#": (58, 62, 70), ":": (128, 118, 104), ".": (170, 150, 116), ",": (96, 150, 120), "~": (36, 32, 58),
          "P": (170, 150, 116), "D": (90, 60, 40), "G": (200, 40, 40), "Q": (92, 84, 74), "=": (196, 176, 140),
          "%": (30, 30, 36), "*": (250, 226, 160),
          "j": (150, 128, 108), "m": (120, 80, 50), "o": (90, 94, 92), "b": (110, 76, 50), "w": (120, 80, 50), "e": (240, 220, 120)}
OBJ_COLORS = {"C": (255, 220, 40), "I": (120, 220, 255), "B": (200, 0, 0), "F": (0, 200, 255), "K": (255, 170, 0),
              "R": (255, 140, 200), "N": (255, 255, 255), "L": (160, 110, 255)}
S = 13
LEGEND_W = 430
try:
    FONT_PATH = os.path.join(ROOT, "Assets", "Resources", "UI", "Fonts", "NotoSansKR-Bold.otf")
    font = ImageFont.truetype(FONT_PATH, 17)
    small = ImageFont.truetype(FONT_PATH, 14)
except OSError:
    font = small = None


def draw_cells(d, grid, ox=0, oy=0, s=S):
    for y, row in enumerate(grid):
        for x, c in enumerate(row):
            x0, y0 = ox + x * s, oy + y * s
            if c in OBJ_COLORS:
                d.rectangle([x0, y0, x0 + s - 1, y0 + s - 1], fill=COLORS["#"] if c == "R" else COLORS[":"])
                d.ellipse([x0 - 2, y0 - 2, x0 + s + 1, y0 + s + 1], fill=OBJ_COLORS[c], outline=(0, 0, 0))
            else:
                d.rectangle([x0, y0, x0 + s - 1, y0 + s - 1], fill=COLORS.get(c, (255, 0, 255)))
            if c == "=":                                  # 계단 줄무늬
                for i in range(1, s, 4):
                    d.line([x0, y0 + i, x0 + s - 1, y0 + i], fill=(120, 100, 76))


img = Image.new("RGB", (W * S + LEGEND_W, H * S), (236, 234, 230))
d = ImageDraw.Draw(img)
draw_cells(d, g)
for name, x, y in places:
    d.text((x * S, y * S), name, font=font, fill=(0, 0, 0), anchor="mm", stroke_width=3, stroke_fill=(255, 255, 255))
for k, (name, y0, y1) in enumerate(TERRACES):     # 단 표시 (왼쪽 가장자리 띠)
    d.rectangle([0, y0 * S, 5, (y1 + 1) * S - 1], fill=[(230, 210, 120), (210, 170, 90), (170, 120, 70), (120, 80, 60)][k])
lx, ly = W * S + 16, 16
d.text((lx, ly), f"깊은 동굴 {W}×{H} (1.5)", font=font, fill=(0, 0, 0)); ly += 34
for c, label in [("I", f"글자 반딧돌 ({len(STONES)})"), ("R", f"첫 기록 — 벽에 새긴 옛 글자 ({len(RECORDS)})"), ("C", "보물상자 (6)"),
                 ("K", "보스 방 열쇠"), ("B", "보스 (파묻두더지)"), ("F", "회복의 샘"), ("N", "인물 (옛 광부)"), ("L", "사전 받침대")]:
    d.ellipse([lx, ly, lx + 14, ly + 14], fill=OBJ_COLORS[c], outline=(0, 0, 0))
    d.text((lx + 22, ly - 3), label, font=font, fill=(0, 0, 0)); ly += 26
for c, label in [("=", "계단 (단과 단 사이)"), (",", "빛이끼 덤불 (몬스터 서식지)"), (".", "다져진 길 (큰길)"), (":", "바위 바닥 (조우 없음)"),
                 ("#", "바위벽 · 단 사이 턱 (막힘)"), ("~", "먹물 웅덩이 (먹물도롱뇽)"), ("G", "보스 방 문"), ("D", "출입구"),
                 ("%", "갈라진 틈 (곡괭이질 — 열쇠 방)"), ("*", "빛의 틈 (1.5엔 막힘)"),
                 ("j", "낡은 레일 (무너진 갱도)"), ("m", "광차 · 넘어진 광차"), ("o", "돌무더기"), ("b", "나무 버팀목")]:
    d.rectangle([lx, ly, lx + 14, ly + 14], fill=COLORS[c], outline=(0, 0, 0))
    d.text((lx + 22, ly - 3), label, font=font, fill=(0, 0, 0)); ly += 26
ly += 6
for line in ["맨 위 = 동굴 보스 방 뒤 계단으로 내려옴", "지그재그로 단 넷을 걸어 한 층씩 내려감",
             "(왼쪽 띠 색 = 단, 아래로 갈수록 깊음)", "가장 깊은 넷째 단 = 첫 기록의 방 → 보스 방 →",
             "빛의 틈 (맨 아래 출입구 = 2.0에 사막으로).", "1.5엔 틈이 모래에 막혀 빛만 새어 나옴"]:
    d.text((lx, ly), line, font=small, fill=(40, 40, 40)); ly += 21

# 동굴 보스 방 뒤 계단 (동굴 맵 위쪽만 잘라 보여 줌 — 맨 위 바위 세 줄을 파서 출입구 하나 더)
cave_txt = os.path.join(OUT, "CaveMap.txt")
if os.path.exists(cave_txt):
    with open(cave_txt, encoding="utf-8") as f:
        cave = [list(r) for r in f.read().splitlines()]
    for y in (1, 2):
        for x in (24, 25, 26):
            cave[y][x] = "="
    cave[0][25] = "D"
    crop = [row[14:38] for row in cave[0:22]]
    ly += 14
    d.text((lx, ly), "동굴(1.2) 보스 방 뒤 — 새 계단", font=font, fill=(0, 0, 0)); ly += 32
    s2 = 15
    draw_cells(d, crop, lx, ly, s2)
    d.text((lx + 11.5 * s2, ly + 8 * s2 + 6), "말줄임덩굴", font=small, fill=(255, 255, 255), anchor="mm", stroke_width=2, stroke_fill=(0, 0, 0))
    d.text((lx + 13.5 * s2, ly + 1.5 * s2), "← 계단 → 깊은 동굴로", font=small, fill=(255, 210, 120), anchor="lm", stroke_width=2, stroke_fill=(0, 0, 0))
img.save(os.path.join(OUT, "DeepCaveMap_preview.png"))


# ---------------------------------------------------------------- 어둠 미리보기 — 왼쪽 1.5(틈은 막힘), 오른쪽 2.0(틈이 열림)
def lightmap(lights, crack_reach):
    lm = [[0.0] * W for _ in range(H)]
    for lx_, ly_, r in lights:
        for y in range(max(0, int(ly_ - r) - 2), min(H, int(ly_ + r) + 3)):
            for x in range(max(0, int(lx_ - r) - 2), min(W, int(lx_ + r) + 3)):
                dist = math.hypot(x - lx_, y - ly_)
                lm[y][x] = max(lm[y][x], min(1.0, max(0.0, (r - dist) / 1.5)))
    # 빛의 틈: 걸어서 잰 거리로 — 굽은 길을 따라 점점 환해짐 (벽 너머로 새지 않게)
    dist = {crack: 0}
    q = deque([crack])
    while q:
        x, y = q.popleft()
        for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if n not in dist and 0 <= n[0] < W and 0 <= n[1] < H and g[n[1]][n[0]] in WALK | {"G"}:
                dist[n] = dist[(x, y)] + 1
                q.append(n)
    for (x, y), dd in dist.items():
        t = max(0.0, 1 - dd / crack_reach)
        v = t ** 0.7                                # 출구 쪽으로 갈수록 점점 환하게
        for yy in range(y - 1, y + 2):              # 바로 옆 벽도 비춤
            for xx in range(x - 1, x + 2):
                if 0 <= xx < W and 0 <= yy < H:
                    lm[yy][xx] = max(lm[yy][xx], v * (1.0 if (xx, yy) == (x, y) else 0.8))
    return lm


def dark_panel(lights, crack_reach, title):
    S2 = 8
    base = Image.new("RGB", (W * S, H * S))
    draw_cells(ImageDraw.Draw(base), g)
    base = base.resize((W * S2, H * S2), Image.BILINEAR)
    lm = lightmap(lights, crack_reach)
    mask = Image.new("L", (W, H))
    mask.putdata([int(255 * (0.08 + 0.92 * lm[y][x])) for y in range(H) for x in range(W)])
    mask = mask.resize((W * S2, H * S2), Image.BILINEAR).filter(ImageFilter.GaussianBlur(3))
    dark = Image.new("RGB", base.size, (8, 8, 14))
    out = Image.composite(base, dark, mask)
    warm = Image.new("RGB", base.size, (255, 226, 160))        # 틈의 빛은 따뜻한 모래빛
    wm = Image.new("L", (W, H))
    wm.putdata([int(90 * max(0.0, lm[y][x] - 0.5) * 2 if y > 60 else 0) for y in range(H) for x in range(W)])
    wm = wm.resize(base.size, Image.BILINEAR).filter(ImageFilter.GaussianBlur(4))
    out = Image.composite(warm, out, wm)
    dd = ImageDraw.Draw(out)
    dd.text((8, 6), title, font=small, fill=(255, 255, 255), stroke_width=2, stroke_fill=(0, 0, 0))
    return out


camp = (9, 8, CAMP_LIGHT)
hero = (21, 41, HERO_LIGHT)
a = dark_panel([camp, hero], CRACK_SEALED, "1.5: 쉼터 모닥불 + 주인공 빛 · 막힌 틈에서 새는 빛")
b = dark_panel([camp, hero] + [(x, y, STONE_LIGHT) for x, y in STONES], CRACK_OPEN, "2.0: 반딧돌을 밝히고 · 틈이 열려 사막 빛")
both = Image.new("RGB", (a.width * 2 + 12, a.height), (236, 234, 230))
both.paste(a, (0, 0)); both.paste(b, (a.width + 12, 0))
both.save(os.path.join(OUT, "DeepCaveMap_dark.png"))
print(os.path.join(OUT, "DeepCaveMap_preview.png"))
print(os.path.join(OUT, "DeepCaveMap_dark.png"))
