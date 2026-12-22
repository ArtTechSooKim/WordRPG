# 1.5 '광산' 맵 초안 (#324 — 사용자: 갱도 오른쪽 끝 도르래 승강기로 내려가는 새 지역, 레일 타기 · 단어마이트 · 쫓아오는 최종 보스)
#
#   python Tools/mine_map.py   → Builds/maps/MineMap.txt (글자 맵) + MineMap_preview.png (색 미리보기 · 레일 길 · 이름표)
#
# 설계 = Docs/GameStory/광산_시놉시스.md (사용자 답 #324). 결과를 SampleDataBuilder.MineMap 상수와 mine.asset map 칸에 옮김
# 모양: 위 = 승강기로 내려온 곳. 큰 낭떠러지를 사이에 두고 레일로만 건너다님 (걸어서는 못 감) →
#       동쪽 굴 → 경사 레일로 아래 굴 → 서쪽 보스 방. 보스를 건드리면 쫓아옴 → 보스 방 레일역에서 광차로 도망 (추격 레일) → 끝 승강장
# 글자 (동굴·깊은 동굴 글자 그대로 + 새 글자 — 게임이 읽게 되는 것은 만들기 단계에서):
#   '#' 바위벽  ':' 바위 바닥(조우 없음)  '.' 다져진 길  ',' 빛이끼 덤불(보이는 몬스터 서식지)  '~' 먹물 웅덩이
#   'F' 샘  'C' 상자  'B' 보스  'G' 보스 방 문  'K' 열쇠  'L' 사전 받침대  'P' 시작  'N' 인물  'Q' 꾸밈
#   갱도 꾸밈 (#324): 'j' 낡은 레일(걸음) · 'm' 광차 · 'o' 돌무더기 · 'b' 나무 버팀목 · 'w' 넘어진 광차 (막힘)
#   광산 칸: 'e' 도르래 승강기 (깊은 동굴 갱도 ↔ 광산 — [확인]하면 오르내림) · 'r' 달리는 레일 (광차만 — 걸어서는 못 감) ·
#            's' 레일역 ([확인] = 광차를 타고 레일 끝의 다른 역까지 — 막힌 칸) · 'c' 보스 추격 레일역 · '_' 낭떠러지 (막힘 — 레일만 위로 지나감) ·
#            '&' 큰 바위 더미 (단어마이트로 폭파 — 곡괭이로는 안 됨) · 't' 벽 횃불 (가까이 가면 저절로 켜짐 — 빛)
# 검사: 줄 길이 · P 하나 · 모든 물건이 시작에서 닿음(걷기 + 레일) · 문을 안 열면 보스에 못 감 · 열쇠는 문 없이 닿음 ·
#       바위 더미를 안 터뜨리면 열쇠에 못 감 · 가장자리는 바위만
import os
import sys
from collections import deque

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Builds", "maps")
W, H = 56, 72
WALK = set(".:,Pj")        # 레일역 s·c는 막힌 칸 (광차가 서 있음) — 옆에 서서 [확인]
BLAST = "&"
OBJECTS = set("FCBKLNesc")

g = [["#"] * W for _ in range(H)]
places = []


def rect(x0, y0, x1, y1, c, only=None):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if 1 <= x < W - 1 and 1 <= y < H - 1 and (only is None or g[y][x] in only):
                g[y][x] = c


def ellipse(cx, cy, rx, ry, c, only=None):
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0 and 1 <= x < W - 1 and 1 <= y < H - 1:
                if only is None or g[y][x] in only:
                    g[y][x] = c


def track(points, c="r"):
    """꺾은선 레일 (가로·세로만)"""
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        assert x0 == x1 or y0 == y1, ((x0, y0), (x1, y1))
        for x in range(min(x0, x1), max(x0, x1) + 1):
            for y in range(min(y0, y1), max(y0, y1) + 1):
                g[y][x] = c


# ---------------------------------------------------------------- 1) 승강장 (위 왼쪽) — 승강기로 내려온 곳 · 샘 · 사전 · 시작
ellipse(10, 8, 7, 4.6, ":")
rect(8, 4, 11, 4, ":")
g[3][9] = "e"                                   # 도르래 승강기 (위 = 깊은 동굴 갱도) — 한 칸, 그림은 벽 위로 2칸 너비
g[5][9] = "P"
g[8][4] = "F"
g[6][15] = "L"
track([(9, 4), (10, 4), (10, 6)], "j")          # 승강기에서 내려오는 낡은 레일 (꾸밈)
places += [("승강장", 10, 12.2)]

# ---------------------------------------------------------------- 2) 첫 갱도 → 첫 레일역 · 단어마이트 상자
rect(16, 7, 28, 9, ":")
rect(19, 10, 23, 12, ":")                       # 곁방 — 기술문서: 단어마이트 (상자)
g[12][21] = "C"
for x, y in ((18, 7), (22, 7), (26, 7)):
    g[y][x] = "b"                               # 버팀목
g[9][24] = "o"
g[8][29] = "s"                                  # 레일역 1
places += [("첫 갱도", 22, 6.2)]

# ---------------------------------------------------------------- 3) 큰 낭떠러지 — 레일로만 건넘
ellipse(39, 14, 9.5, 11.5, "_")
track([(30, 8), (46, 8)])                       # 낭떠러지 위 레일 (역 1 → 역 2)
g[8][47] = "s"
places += [("큰 낭떠러지", 39, 16)]

# ---------------------------------------------------------------- 4) 동쪽 굴 — 몬스터 · 바위 더미 뒤 곁방(상자) · 경사 레일역
ellipse(50, 11, 4.5, 8, ":", only="#")
rect(48, 4, 53, 19, ":", only="#")
rect(49, 13, 53, 17, ",", only=":")
g[6][52] = "C"
rect(44, 17, 47, 19, ":")                       # 곁방 (바위 더미 '&'로 막힘)
g[18][48] = "&"
g[19][48] = "&"
g[17][45] = "C"
g[20][51] = "s"                                 # 레일역 3 — 경사 레일 머리
track([(51, 21), (51, 43)])                     # 경사 레일 (바위 속 굴 — 광차만)
g[44][51] = "s"
places += [("동쪽 굴", 50, 3.2)]

# ---------------------------------------------------------------- 5) 아래 굴 — 넓은 굴 · 먹물 웅덩이 · 열쇠 방(바위 더미)
ellipse(40, 51, 13, 6.5, ":", only="#")
rect(30, 45, 53, 57, ":", only="#")
ellipse(36, 50, 5, 2.4, ",")
ellipse(44, 54, 4, 1.6, "~")
rect(45, 45, 53, 47, ":")
rect(35, 40, 40, 43, ":")                       # 열쇠 방 (아래 굴 북쪽 — 바위 더미로 막힘)
g[44][37] = g[44][38] = "&"
g[41][37] = "K"
g[55][50] = "C"
g[46][33] = "C"
for x, y in ((34, 57), (40, 57), (46, 57)):
    g[y][x] = "b"
places += [("아래 굴", 41, 59.2), ("열쇠 방", 38, 39)]

# ---------------------------------------------------------------- 6) 서쪽 길 → 보스 방 문 → 보스 방
rect(20, 52, 30, 54, ":")
rect(19, 52, 19, 54, "G")                       # 보스 방 문 — 바깥 1줄만 자물쇠 (#335 사용자: '지금은 자물쇠로 3줄인데 1줄만 자물쇠로')
rect(17, 52, 18, 54, "&")                       # 문 안쪽 2줄 = 큰 바위 더미 — 열쇠로 연 뒤 단어마이트로도 터뜨려야 보스 방 (#335 사용자)
ellipse(9, 54, 7, 6, ":", only="#")
g[52][9] = "B"                                  # 보스 — 큰 그림이 위로 5칸 (방 가운데쯤)
places += [("보스 방", 9, 46)]

# ---------------------------------------------------------------- 7) 추격 레일 — 보스 방 레일역 → 아래로 굽이굽이 → 끝 승강장 (보스를 떨쳐 냄)
g[59][9] = "c"                                  # 보스 추격 레일역 ('c' — 보스를 이기기 전엔 끝 역에서 거꾸로 못 옴)
track([(9, 60), (9, 66), (24, 66), (24, 62), (36, 62), (36, 68), (50, 68), (50, 64)])
g[63][50] = "s"
rect(48, 60, 53, 62, ":")                       # 끝 승강장 — 아래 굴과 이어짐
rect(51, 58, 52, 59, ":")
places += [("추격 레일", 30, 70.4), ("끝 승강장", 51, 59)]

# ---------------------------------------------------------------- 8) 지름길 — 승강장 방 ↔ 아래 굴 서쪽 (바위 더미 — #335 이어짐 · #336 아래에서만 터짐: FieldArea oneWayBoulders, 이 바위 더미를 옮기면 SampleDataBuilder.MineShortcutBoulder도)
rect(4, 13, 6, 44, ":")
rect(4, 12, 6, 12, ":")                         # 승강장 방과 바위 더미 사이 벽 한 줄을 틈 (#335 사용자: '여기 터뜨리면 지나갈 수 있도록' — 예전엔 벽에 막혀 지름길이 안 이어졌음)
rect(4, 44, 20, 46, ":")
rect(20, 46, 22, 52, ":")
g[13][5] = "&"
g[13][4] = "&"
g[13][6] = "&"
g[28][5] = "C"

# ---------------------------------------------------------------- 9) 벽 횃불 — 역·방 가까운 벽 (가까이 가면 켜짐)
TORCHES = [(7, 3), (12, 3), (27, 6), (47, 7), (53, 9), (50, 3), (52, 43), (31, 44), (21, 51), (9, 47), (8, 58), (50, 59)]
for tx, ty in TORCHES:                          # 가장 가까운 '바닥에 맞닿은 벽' 칸으로
    near = [(abs(x - tx) + abs(y - ty), x, y) for y in range(ty - 4, ty + 5) for x in range(tx - 4, tx + 5)
            if 1 <= x < W - 1 and 1 <= y < H - 1 and g[y][x] == "#" and g[y + 1][x] in ":,.sj"]
    if not near:
        print("횃불 자리 없음", tx, ty)
        continue
    _, x, y = min(near)
    g[y][x] = "t"

# ---------------------------------------------------------------- 9b) 광부의 기록 'R' (#339 사용자 — 갉아먹지네 낌새, 글 = FieldArea records 위→아래)
# ① 첫 갱도 버팀목 사이 벽 (승강장 가까이: 밤마다 사각사각) · ② 보스 방 자물쇠 문으로 가는 길의 횃불 옆 벽 (아무도 내려오지 마라)
for rx, ry in ((20, 6), (25, 51)):
    assert g[ry][rx] == "#" and g[ry + 1][rx] in ":,", ("기록은 바닥 바로 위 벽에", rx, ry)
    g[ry][rx] = "R"


# ---------------------------------------------------------------- 10) 검사
def rides(start):
    """레일역에서 광차로 갈 수 있는 다른 역 (레일 'r'을 따라)"""
    seen = {start}
    q = deque([start])
    ends = set()
    while q:
        x, y = q.popleft()
        for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if n in seen or not (0 <= n[0] < W and 0 <= n[1] < H):
                continue
            c = g[n[1]][n[0]]
            if c == "r":
                seen.add(n)
                q.append(n)
            elif c in "sc" and n != start:
                ends.add(n)
    return ends


def flood(start, open_gate=True, blast=True):
    """게임의 FieldReach.Flood와 같은 규칙: 걷기 + 레일역 옆에 서면 광차로 다른 역 옆까지. 추격 레일역 'c'로 가는 것은 문을 연(보스를 이긴) 뒤에만"""
    walk = set(WALK) | ({"G"} if open_gate else set()) | ({BLAST} if blast else set())
    seen = {start}
    q = deque([start])
    while q:
        x, y = q.popleft()
        for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if not (0 <= n[0] < W and 0 <= n[1] < H):
                continue
            c = g[n[1]][n[0]]
            if c in walk and n not in seen:
                seen.add(n)
                q.append(n)
            elif c in "sc":
                for end in rides(n):
                    if g[end[1]][end[0]] == "c" and not open_gate:
                        continue
                    ex, ey = end
                    for m in ((ex + 1, ey), (ex - 1, ey), (ex, ey + 1), (ex, ey - 1)):
                        if g[m[1]][m[0]] in walk and m not in seen:
                            seen.add(m)
                            q.append(m)
    return seen


def touches(cells, x, y):
    return any((x + dx, y + dy) in cells for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))


start = next((x, y) for y in range(H) for x in range(W) if g[y][x] == "P")
reach = flood(start)
problems = []
for y in range(H):
    for x in range(W):
        c = g[y][x]
        if c in OBJECTS and not touches(reach, x, y):
            problems.append((c, x, y))
        if (x in (0, W - 1) or y in (0, H - 1)) and c != "#":
            problems.append(("가장자리", c, x, y))
boss = next((x, y) for y in range(H) for x in range(W) if g[y][x] == "B")
key = next((x, y) for y in range(H) for x in range(W) if g[y][x] == "K")
if touches(flood(start, open_gate=False), *boss):
    problems.append(("문을 안 열어도 보스에 감",))
if not touches(flood(start, open_gate=False), *key):
    problems.append(("열쇠에 문 없이 못 감",))
if touches(flood(start, blast=False), *key):
    problems.append(("바위 더미를 안 터뜨려도 열쇠에 감",))
assert sum(r.count("P") for r in g) == 1
if problems:
    sys.exit(f"문제: {problems}")

text = "\n".join("".join(r) for r in g) + "\n"
os.makedirs(OUT, exist_ok=True)
with open(os.path.join(OUT, "MineMap.txt"), "w", encoding="utf-8") as f:
    f.write(text)
walk = sum(1 for y in range(H) for x in range(W) if g[y][x] in WALK)
counts = {c: text.count(c) for c in "CKGBFLNsce&tr_bjo"}
print(f"{W}x{H} 걸을 칸 {walk} · {counts}")

# ---------------------------------------------------------------- 미리보기
COLORS = {"#": (58, 62, 70), ":": (128, 118, 104), ".": (170, 150, 116), ",": (96, 150, 120), "~": (36, 32, 58),
          "P": (128, 118, 104), "G": (200, 40, 40), "Q": (92, 84, 74), "_": (14, 14, 20), "r": (190, 190, 200),
          "s": (230, 200, 90), "&": (150, 150, 150), "t": (255, 150, 60), "j": (150, 128, 108), "m": (120, 80, 50),
          "o": (90, 94, 92), "b": (110, 76, 50), "w": (120, 80, 50), "e": (240, 220, 120), "c": (240, 120, 90)}
OBJ_COLORS = {"C": (255, 220, 40), "B": (200, 0, 0), "F": (0, 200, 255), "K": (255, 170, 0), "N": (255, 255, 255), "L": (160, 110, 255)}
S = 13
LEGEND_W = 470
try:
    FONT_PATH = os.path.join(ROOT, "Assets", "Resources", "UI", "Fonts", "NotoSansKR-Bold.otf")
    font = ImageFont.truetype(FONT_PATH, 17)
    small = ImageFont.truetype(FONT_PATH, 14)
except OSError:
    font = small = None

img = Image.new("RGB", (W * S + LEGEND_W, H * S), (236, 234, 230))
d = ImageDraw.Draw(img)
for y, row in enumerate(g):
    for x, c in enumerate(row):
        x0, y0 = x * S, y * S
        if c in OBJ_COLORS:
            d.rectangle([x0, y0, x0 + S - 1, y0 + S - 1], fill=COLORS[":"])
            d.ellipse([x0 - 2, y0 - 2, x0 + S + 1, y0 + S + 1], fill=OBJ_COLORS[c], outline=(0, 0, 0))
        else:
            d.rectangle([x0, y0, x0 + S - 1, y0 + S - 1], fill=COLORS.get(c, (255, 0, 255)))
        if c == "r":
            d.line([x0 + 3, y0 + S // 2, x0 + S - 4, y0 + S // 2], fill=(90, 70, 50), width=2)
for name, x, y in places:
    d.text((x * S, y * S), name, font=font, fill=(0, 0, 0), anchor="mm", stroke_width=3, stroke_fill=(255, 255, 255))
lx, ly = W * S + 16, 16
d.text((lx, ly), f"광산 {W}×{H} (1.5)", font=font, fill=(0, 0, 0)); ly += 34
for c, label in [("C", "보물상자"), ("K", "보스 방 열쇠 (바위 더미 뒤)"), ("B", "보스 (건드리면 쫓아옴)"), ("F", "회복의 샘"),
                 ("L", "사전 받침대")]:
    d.ellipse([lx, ly, lx + 14, ly + 14], fill=OBJ_COLORS[c], outline=(0, 0, 0))
    d.text((lx + 22, ly - 3), label, font=font, fill=(0, 0, 0)); ly += 26
for c, label in [("e", "도르래 승강기 (깊은 동굴 갱도 ↔ 광산)"), ("s", "레일역 — [확인] = 광차 타기"), ("r", "달리는 레일 (광차만)"),
                 ("c", "보스 추격 레일역"), ("_", "낭떠러지 (레일만 지나감)"), ("&", "큰 바위 더미 (단어마이트로 폭파)"), ("t", "벽 횃불 (가까이 가면 켜짐)"),
                 (",", "빛이끼 덤불 (몬스터 서식지)"), (":", "바위 바닥"), ("~", "먹물 웅덩이"), ("G", "보스 방 문"),
                 ("j", "낡은 레일 (꾸밈)"), ("b", "나무 버팀목")]:
    d.rectangle([lx, ly, lx + 14, ly + 14], fill=COLORS[c], outline=(0, 0, 0))
    d.text((lx + 22, ly - 3), label, font=font, fill=(0, 0, 0)); ly += 26
ly += 8
for line in ["① 승강기로 내려옴 → 첫 갱도 곁방에서 단어마이트",
             "② 첫 레일역 → 큰 낭떠러지 위 레일 → 동쪽 굴",
             "③ 경사 레일로 아래 굴 → 바위 더미 폭파 → 열쇠",
             "④ 서쪽 보스 방 문 (열쇠 + 단어) → 문 안 바위 더미 폭파",
             "   → 보스를 건드리면 쫓아옴 → 보스 방 레일역에서 광차로",
             "⑤ 추격 레일: 문제를 맞힐 때마다 단어마이트 →",
             "   천장이 무너져 보스가 느려짐 → 끝 승강장 = 승리",
             "⑥ 지름길: 승강장 ↔ 아래 굴 서쪽 길 (바위 더미를",
             "   아래에서만 터뜨릴 수 있음 — #336)"]:
    d.text((lx, ly), line, font=small, fill=(40, 40, 40)); ly += 21
path = os.path.join(OUT, "MineMap_preview.png")
img.save(path)
print(path)
