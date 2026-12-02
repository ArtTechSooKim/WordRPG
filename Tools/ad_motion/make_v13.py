"""광고 시안 13 (#300, 1.4): 설치 전환(CVR)을 노린 15초 — 사용자 지시서 '내가 고른 단어가 게임에 나온다'를 첫 4초 안에
흐름 (120BPM, 30박):
  0~2초   후킹      '내가 고른 단어가 / 게임에 나온다!'      글자만 크게 + 주인공(통통 뜀) + '영단어RPG' 이름표 — 게임 화면 없이 (#306 사용자)
  2~5초   차별점    '원하는 단어장을 / 선택하고'            단어장 고르기 화면 1초 → 비즈니스 카드를 누름 → '비즈니스 영단어로 시작할까요?' → [시작]
  5~8     증명      '그 단어로 / 몬스터와 싸워요!'          [비즈니스 단어장] salary → [의학 용어 단어장] hepat/itis (게임 화면 그대로)
  8~11.5  재미      '게임하면서 / 영단어를 익혀요!'          정답 → 크리티컬 → 까먹대왕 결정타 → 뗏목·동굴
  11.5~15 설치 유도  아이콘 · 영단어RPG · '나만의 영단어 RPG, 지금 시작!' · [앱스토어에서 무료로 시작] · 실제 화면 3장
  (위 글은 feature 카피. #306: 후킹과 단어장 고르기를 다른 화면으로 나눔 — 예전엔 고르기 화면 위에 두 글이 이어서 나옴)
글은 위쪽 안전 영역(위 200px 아래)에, 설치 문구는 화면 아래 1/3 위에 (릴스 아래쪽 글·버튼에 가리지 않게).
배경음악 = 팩 34 Fight (CC0, #299 사용자가 고름). 내 컴퓨터에서 합성, 크레딧 0.

    python Tools/ad_motion/make_v13.py [--copy=empathy|feature|game]  → Builds/ad/wordrpg_ad_motion_v13_{카피}.mp4 + v13_{카피}_sheet.png
    (카피 3종 = 아래 COPIES — 화면·소리는 같고 글만 다름, A/B 테스트용. 기본 = empathy 공감형)

입력 = 실제 게임 화면 (모두 PlayMode AdCapture):
  course_choice_choose (CourseChoiceClip → pack_real.py Builds/ad/course_choice)
  course_quiz_business · course_quiz_medical (CourseClips → pack_real.py Builds/ad/course)
  real_quiz · real_finisher (RealClips) · adv_raft · adv_cave (Adventure) · meadow_encounter (MeadowEncounter, make_v12.py가 묶음)
"""
import math
import os
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_v9 import (AD, CH, CW, FF, FPS, GOLD, H, JUA, NAVY, OUTLINE, SFX, W, WHITE,  # noqa: E402
                     burst, draw_stamp, draw_wipe, overshoot, punch_at, read_frames)
from make_v10 import GREEN, RED, SCRIM, band, shake_at, t_of  # noqa: E402
from make_v11 import BIZ_ANSWER, MED_ANSWER, REAL_ANSWER, pill_image  # noqa: E402
from make_v12 import MUSICS  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(AD))
ICON = os.path.join(ROOT, "Assets", "Branding", "AppIcon.png")
NOTO_BOLD = os.path.join(ROOT, "Assets", "Resources", "UI", "Fonts", "NotoSansKR-Bold.otf")
HERO_SHEET = os.path.join(ROOT, "Assets", "Resources", "Art", "NinjaAdventure", "Player", "boy_sheet.png")   # 앱 아이콘의 주인공
MUSIC, MUSIC_VOLUME = MUSICS["A_pack34fight"][0], MUSICS["A_pack34fight"][1]

# 릴스 안전 영역 (Meta 권장: 위 약 14% = 270px, 아래 약 35% = 670px에 핵심 글·화면을 두지 않음) — 글은 270px 아래, 문제·보기는 1250px 위
TOP = 620                                            # 위 글 띠 높이 (글 두 줄 + 단어장 이름표)
LINE1, LINE2, PILL_Y = 330, 468, 578
HOOK1, HOOK2 = 410, 590                              # 후킹 화면 글 두 줄 (더 크게)
HERO_X, HERO_Y, HERO_SCALE = 527, 930, 26            # 주인공 16px × 26 = 416px (정수 배율 — 도트가 뭉개지지 않게, 그림이 반 칸 오른쪽이라 x를 당김)
LOGO_Y = 1176                                        # '영단어RPG' 이름표 — 아이콘처럼 발끝에 겹침 (아래 안전 영역 1250 위)
SOLID = ((0, 1.0), (0.9, 1.0), (1, 0))
SOFT = ((0, 0.98), (0.9, 0.98), (1, 0))

# 찍은 시각 (Builds/ad/course_choice/marks.txt)
PICK, START, CONFIRM = 0.624, 1.332, 2.146

# 확인 창 '비즈니스 영단어로 시작할까요?' 옮기기 (#306 사용자: 깔끔하지 못한 곳에 있음 — 게임은 폰 화면 가운데라 광고에선 아래쪽, 비즈니스 카드를 반쯤 가림)
#   창이 떠 있는 동안: 뒤는 창이 뜨기 직전 화면을 어둡게·흐리게 세워 두고, 창(실제 화면에서 오려 냄)을 글 띠 아래 가운데로 톡 띄움
#   값은 course_choice_choose.mp4 (1080×2346)에서 잰 것: 창 41~63번째 프레임 · 창 테두리 · [시작] 버튼 가운데
MODAL = {"shot": 1, "frames": (41, 63), "before": 40, "box": (74, 834, 1006, 1511), "radius": 28,
         "scale": 1.1, "ad_cy": 955, "dim": 0.8, "blur": 8, "start_button": (770, 1406)}

# 장면: (영상, 영상 안 시작 초, 끝 박자(누적), 확대, 위치 y, 밀기, 띠, 효과, 처음 멈춤 초)
#   처음 멈춤 = 영상 첫 장면을 그만큼 세워 둠 (단어장 고르기 화면은 누르기 전까지 움직임이 없음)
SHOTS = [
    # 1 후킹 (4박): 게임 화면 없이 글자 + 주인공 + 이름표만 (#306 사용자) — hook_frames가 그림
    ("hook", 0.0, 4, 1, 0, 0, [], [], 0),
    # 2 차별점 (6박): 세 단어장을 1초 보여 준 뒤(2박째) 비즈니스를 누름 → 확인 창 → [시작]
    ("course_choice_choose", 0.0, 10, 0.82, 350, 0, [(TOP, True, SOLID)],
     [("punch", PICK, 1.03), ("burst", PICK, 540, 1208, 61, 18, 380, (GOLD, WHITE)),
      ("punch", CONFIRM, 1.03), ("burst", CONFIRM, 0, 0, 63, 16, 300, (GOLD, WHITE))], t_of(2) - PICK),   # 자리는 modal_button_at
    # 3 증명 (3박씩): 고른 단어장의 단어가 실제 전투 문제로 — 2박째에 정답
    ("course_quiz_business", BIZ_ANSWER - t_of(2), 13, 0.84, -672, 0, [(TOP, True, SOLID)],
     [("punch", BIZ_ANSWER, 1.03), ("burst", BIZ_ANSWER, 540, 907, 13, 16, 360, (GREEN, WHITE, GOLD))], 0),
    ("course_quiz_medical", MED_ANSWER - t_of(2), 16, 0.84, -672, 0, [(TOP, True, SOLID)],
     [("punch", MED_ANSWER, 1.03), ("burst", MED_ANSWER, 540, 1189, 17, 16, 360, (GREEN, WHITE, GOLD))], 0),
    # 4 재미 (7박): 정답 → 크리티컬 (2박) → 결정타 (3박) → 뗏목 · 동굴 (1박씩)
    ("real_quiz", 3.571, 18, 1.6, 366, 0, [(TOP, True, SCRIM), (380, False, SCRIM)],
     [("shake", 4.070, 46, "x", 1.2), ("punch", 4.070, 1.08), ("flash", 4.070, GOLD, 0.45, 0.2),
      ("burst", 4.070, 255, 1110, 32, 26, 560, (RED, GOLD, WHITE))], 0),
    ("real_finisher", 2.364, 21, 1.04, 474, 0, [(TOP, True, SOLID), (380, False, SCRIM)],
     [("shake", 2.864, 52, "xy", 1.5), ("shake", 3.265, 20, "y", 1.0), ("punch", 2.864, 1.09),
      ("burst", 2.864, 540, 994, 41, 44, 760, (GOLD, RED, WHITE))], 0),
    ("adv_raft", 0.5, 22, 1.3, -500, 0.04, [(TOP, True, SOFT), (320, False, SCRIM)], [], 0),
    ("adv_cave", 0.3, 23, 1.3, -500, 0.05, [(TOP, True, SOFT), (320, False, SCRIM)], [], 0),
]
J = t_of(SHOTS[-1][2])                               # 마지막 화면 (설치 유도)이 시작되는 시각
END_BEATS = 7                                        # #306: 후킹을 따로 떼며 한 박 줄임 (전체 15초 그대로)
TOTAL = round(t_of(SHOTS[-1][2] + END_BEATS) * FPS)


def shot_at(i):
    return t_of(SHOTS[i - 1][2]) if i else 0.0


# 카피 3종 (A/B 테스트용 — 화면·소리는 같고 글만 다름). 장면 4개마다 (흰 글 위 줄, 금색 큰 줄, 큰 줄 크기)
#   '내가 고른 단어만 게임에 등장'의 '만'은 쓰지 않음: 전투·퀴즈 문제는 고른 단어장에서만 나오지만 12월 크리스마스 선물 퀴즈는 따로 단어가 있음
COPIES = {
    "empathy": [("영어 단어,", "아직도 무작정 외우세요?", 100), ("내가 원하는 단어장을", "선택!", 140),
                ("고른 단어장의 단어가", "문제로 나와요!", 124), ("게임하면서", "영단어를 익혀요!", 124)],   # 공감형 (추천)
    "feature": [("내가 고른 단어가", "게임에 나온다!", 124), ("원하는 단어장을", "선택하고", 140),
                ("그 단어로", "몬스터와 싸워요!", 124), ("게임하면서", "영단어를 익혀요!", 124)],          # 기능 직관형
    "game": [("영어 단어 외우면서", "RPG까지 즐긴다고?", 112), ("내가 원하는 단어장을", "선택!", 140),
             ("고른 단어장의 단어가", "문제로 나와요!", 124), ("정답을 맞혀야", "공격할 수 있어요!", 124)],    # 게임 결합형
}
COPY = next((a.split("=", 1)[1] for a in sys.argv if a.startswith("--copy=")), "empathy")
OUT = os.path.join(AD, f"wordrpg_ad_motion_v13_{COPY}.mp4")
SILENT = os.path.join(AD, f"wordrpg_ad_motion_v13_{COPY}_silent.mp4")


def fit_size(text, want, max_w=1000):
    """글자 크기: want에서 시작해 테두리까지 max_w 안에 들어갈 때까지 줄임"""
    size = want
    while size > 60:
        font = ImageFont.truetype(JUA, size)
        box = font.getbbox(text, stroke_width=max(5, round(size * 0.075)), anchor="mm")
        if box[2] - box[0] <= max_w:
            break
        size -= 4
    return size


def build_stamps(copy):
    """글: (문구, cx, cy, 크기, 색, 시작 초, 끝 초, 처음 배율). 첫 장면(후킹)은 첫 프레임(미리보기)부터 보이게, 더 크게"""
    spans = [(-0.08, 0.05, shot_at(1)), (shot_at(1) + 0.05, shot_at(1) + 0.17, shot_at(2)),
             (shot_at(2) + 0.05, shot_at(2) + 0.17, shot_at(4)), (shot_at(4) + 0.05, shot_at(4) + 0.17, J)]
    out = []
    for k, ((small, big, size), (a1, a2, end)) in enumerate(zip(COPIES[copy], spans)):
        if k == 0:
            out.append((small, 540, HOOK1, fit_size(small, 128), WHITE, a1, end - 0.02, 1.3))
            out.append((big, 540, HOOK2, fit_size(big, 176), GOLD, a2, end - 0.02, 1.5))
            continue
        out.append((small, 540, LINE1, 96, WHITE, a1, end - 0.02, 1.8))
        out.append((big, 540, LINE2, size, GOLD, a2, end - 0.02, 2.1))
    return out


STAMPS = build_stamps(COPY)
# 단어장 이름표 (문제 장면마다 — 그 단어가 어느 단어장에서 나왔는지)
PILLS = [("비즈니스 단어장", shot_at(2) + 0.25, shot_at(3) - 0.02),
         ("의학 용어 단어장", shot_at(3) + 0.05, shot_at(4) - 0.02)]
# 바둑판 (seed, 시작 초) — 덮은 동안(시작 + 0.21~0.30초)에 장면이 바뀜
WIPES = [(21, shot_at(1) - 0.22), (23, shot_at(2) - 0.22), (25, shot_at(4) - 0.22), (27, J - 0.22)]


def clip_frames(name, start, count, hold=0.0):
    """영상의 start초부터 count장. hold초 동안은 첫 장면을 세워 둠. 영상이 먼저 끝나면 마지막 장면을 그대로 (0.4초까지)"""
    held = round(hold * FPS)
    first = round(start * FPS)
    want = count - held
    out, last, head = 0, None, None
    for n, img in enumerate(read_frames(os.path.join(AD, name + ".mp4"), CW, CH)):
        if n == first:
            head = img
            for _ in range(held):
                yield img
        if first <= n < first + want:   # 끝까지 읽음 — 중간에 끊으면 ffmpeg가 Broken pipe를 찍음
            yield img
            out += 1
        last = img
    assert head is not None and want - out <= 12, (name, start, count, out)
    for _ in range(want - out):
        yield last


def hero_cell(col, row):
    """boy 시트 한 칸 (열 = 방향 아래·위·왼쪽·오른쪽, 행 0~3 걷기 · 5 점프)"""
    sheet = Image.open(HERO_SHEET).convert("RGBA")
    cell = sheet.crop((col * 16, row * 16, col * 16 + 16, row * 16 + 16))
    return cell.resize((16 * HERO_SCALE, 16 * HERO_SCALE), Image.NEAREST)


def hook_background():
    """앱 아이콘처럼: 위가 밝은 남색 → 아래 짙은 남색 + 주인공 뒤 따뜻한 빛"""
    import numpy as np
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    f = (yy / (H - 1))[..., None]
    top, bottom = np.array((0x26, 0x2A, 0x52), np.float32), np.array((0x0D, 0x0F, 0x1E), np.float32)
    rgb = top * (1 - f) + bottom * f
    d = np.sqrt((xx - HERO_X) ** 2 + ((yy - HERO_Y) * 1.1) ** 2) / 560
    glow = np.clip(1 - d, 0, 1) ** 1.8 * 0.42
    rgb = rgb * (1 - glow[..., None]) + np.array((0xB8, 0x86, 0x48), np.float32) * glow[..., None]
    return Image.fromarray(rgb.astype(np.uint8), "RGB").convert("RGBA")


def logo_pill():
    """앱 아이콘 아래 '영단어' 이름표와 같은 모양: 금색 알약 + 남색 글자"""
    font = ImageFont.truetype(JUA, 86)
    w = round(font.getlength("영단어RPG")) + 120
    img = Image.new("RGBA", (w, 136), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((0, 0, w - 1, 135), radius=68, fill=GOLD, outline=OUTLINE, width=8)
    d.text((w / 2, 72), "영단어RPG", font=font, fill=NAVY, anchor="mm")
    return img


def hook_frames():
    """후킹 (#306 사용자): 게임 화면 없이 큰 글자 + 주인공 + 이름표. 주인공은 첫 박에 톡 나타나고 박자마다 통통 뜀"""
    count = round(t_of(SHOTS[0][2]) * FPS)
    bg = hook_background()
    stand = hero_cell(0, 0)
    pill = logo_pill()
    size = stand.width
    for i in range(count):
        t = i / FPS
        canvas = bg.copy()
        hop, sprite = 0.0, stand
        for k in (1, 2, 3):                                  # 2~4박째에 한 번씩 뜀 (서 있는 그림 그대로 — 팩 점프 그림은 발차기처럼 보임)
            p = (t - t_of(k)) / 0.3
            if 0 <= p < 1:
                hop = 56 * math.sin(math.pi * p)
        if t < 0.18:                                         # 첫 박: 아래에서 톡 솟아오름 (배율은 그대로 — 도트가 뭉개지지 않게)
            hop = -90 * (1 - overshoot(t / 0.18))
        canvas.alpha_composite(sprite, (HERO_X - size // 2, round(HERO_Y - size / 2 - hop)))
        burst(canvas, 540, HOOK2, t - 0.05, seed=19, n=22, spread=520, colors=(GOLD, WHITE))
        draw_pop(canvas, pill, 540, LOGO_Y, t - 0.25)
        yield t, canvas


def modal_raw_box():
    """옮긴 창의 자리 (영상 원본 좌표): 가운데 x 그대로, 광고 화면에서 가운데가 ad_cy에 오게"""
    x0, y0, x1, y1 = MODAL["box"]
    z, y = SHOTS[MODAL["shot"]][3], SHOTS[MODAL["shot"]][4]
    w, h = round((x1 - x0) * MODAL["scale"]), round((y1 - y0) * MODAL["scale"])
    cy = (MODAL["ad_cy"] - y) / z
    return round(CW / 2 - w / 2), round(cy - h / 2), w, h


def modal_button_at():
    """[시작] 버튼의 새 자리 (광고 화면 좌표) — 누를 때 튀는 조각"""
    x0, y0, _, _ = MODAL["box"]
    bx, by = MODAL["start_button"]
    nx, ny, _, _ = modal_raw_box()
    z, y = SHOTS[MODAL["shot"]][3], SHOTS[MODAL["shot"]][4]
    rx, ry = nx + (bx - x0) * MODAL["scale"], ny + (by - y0) * MODAL["scale"]
    return round(W / 2 + (rx - CW / 2) * z), round(y + ry * z)


def modal_parts():
    """뒤 배경(창이 뜨기 직전 화면을 어둡게·흐리게)과 창 모양 틀"""
    before = frame_at(SHOTS[MODAL["shot"]][0], MODAL["before"] / FPS).convert("RGB")
    dim = before.filter(ImageFilter.GaussianBlur(MODAL["blur"]))
    dim = Image.blend(dim, Image.new("RGB", dim.size, (4, 4, 8)), MODAL["dim"])
    x0, y0, x1, y1 = MODAL["box"]
    mask = Image.new("L", (x1 - x0, y1 - y0), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, x1 - x0 - 1, y1 - y0 - 1), radius=MODAL["radius"], fill=255)
    return before, dim, mask


def modal_frame(frame, k, parts):
    """창이 뜬 지 k프레임째: 어두워지는 배경 위에 창을 톡 띄움 (0.15초)"""
    before, dim, mask = parts
    a = min(1.0, (k + 1) / 4)
    base = Image.blend(before, dim, a) if a < 1 else dim.copy()
    panel = frame.convert("RGB").crop(MODAL["box"])
    nx, ny, w, h = modal_raw_box()
    pop = 0.86 + 0.14 * overshoot(min(1.0, (k + 1) / 5))
    pw, ph = max(1, round(w * pop)), max(1, round(h * pop))
    base.paste(panel.resize((pw, ph), Image.LANCZOS), (round(nx + (w - pw) / 2), round(ny + (h - ph) / 2)),
               mask.resize((pw, ph), Image.LANCZOS))
    return base


def shot_frames(index):
    clip, start, end_beat, z, y, push, bands, effects, hold = SHOTS[index]
    if clip == "hook":
        yield from hook_frames()
        return
    at = shot_at(index)
    count = round(t_of(end_beat) * FPS) - round(at * FPS)
    dur = count / FPS
    effects = [(e[0], e[1] - start + hold) + tuple(e[2:]) for e in effects]   # 영상 안 시각 → 장면 안 시각
    if index == MODAL["shot"]:
        bx, by = modal_button_at()
        effects = [e[:2] + (bx, by) + e[4:] if e[0] == "burst" and e[1] == CONFIRM - start + hold else e for e in effects]
        parts = modal_parts()
    layers = [band(h, top, stops) for h, top, stops in bands]
    held, first = round(hold * FPS), round(start * FPS)
    for i, frame in enumerate(clip_frames(clip, start, count, hold)):
        t = i / FPS
        n = first + max(0, i - held)                         # 영상 안 프레임 번호
        if index == MODAL["shot"] and MODAL["frames"][0] <= n <= MODAL["frames"][1]:
            frame = modal_frame(frame, n - MODAL["frames"][0], parts)
        fill = frame.getpixel((8, CH - 4))
        s = 1 + push * t / dur
        ox = oy = 0.0
        for e in effects:
            if e[0] == "punch":
                s *= punch_at(t, e[1], e[2])
            elif e[0] == "shake":
                dx, dy = shake_at(t, e[1], e[2], e[3], e[4])
                ox, oy = ox + dx, oy + dy
        cx, cy = W / 2 + ox, y + CH * z / 2 + oy
        st = z * s
        x0, y0 = cx - CW * st / 2, cy - CH * st / 2
        canvas = frame.transform((W, H), Image.AFFINE, (1 / st, 0, -x0 / st, 0, 1 / st, -y0 / st),
                                 resample=Image.BICUBIC, fillcolor=fill).convert("RGBA")
        for e in effects:
            if e[0] == "burst":
                burst(canvas, e[2], e[3], t - e[1], seed=e[4], n=e[5], spread=e[6], colors=e[7])
            elif e[0] == "flash" and e[1] <= t < e[1] + e[4]:
                o = e[3] * (1 - (t - e[1]) / e[4])
                canvas.alpha_composite(Image.new("RGBA", (W, H), e[2] + (int(255 * o),)))
        for img, top in layers:
            canvas.alpha_composite(img, (0, top))
        yield at + t, canvas


def draw_pop(canvas, img, cx, cy, t, start=1.5, dur=0.2):
    """톡 튀며 자리 잡음 (draw_stamp와 같은 움직임, 그림용)"""
    if t < 0:
        return
    scale = start + (1 - start) * overshoot(t / dur) if t < dur else 1.0
    w, h = max(1, round(img.width * scale)), max(1, round(img.height * scale))
    canvas.alpha_composite(img.resize((w, h), Image.BICUBIC), (round(cx - w / 2), round(cy - h / 2)))


def rounded(img, radius, outline=None, width=0):
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, img.width - 1, img.height - 1), radius=radius, fill=255)
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    out.paste(img.convert("RGBA"), (0, 0), mask)
    if outline:
        ImageDraw.Draw(out).rounded_rectangle((0, 0, img.width - 1, img.height - 1), radius=radius, outline=outline, width=width)
    return out


def frame_at(name, seconds):
    want = round(seconds * FPS)
    found = None
    for n, img in enumerate(read_frames(os.path.join(AD, name + ".mp4"), CW, CH)):
        if n == want:
            found = img.copy()
    return found


def end_card_parts():
    """마지막 화면 재료: 배경(실제 전투 화면을 흐리게) · 아이콘 · 실제 화면 3장 · 글 · 설치 버튼"""
    quiz = frame_at("course_quiz_business", BIZ_ANSWER + 0.25)       # 비즈니스 단어 문제 (정답)
    choose = frame_at("course_choice_choose", START - 0.1)          # 비즈니스를 고른 단어장 화면
    field = frame_at("meadow_encounter", 1.0)                       # 초원
    bg = quiz.resize((W, round(CH * W / CW))).crop((0, 200, W, 200 + H)).filter(ImageFilter.GaussianBlur(18)).convert("RGBA")
    bg.alpha_composite(Image.new("RGBA", (W, H), NAVY + (225,)))
    icon = rounded(Image.open(ICON).convert("RGB").resize((270, 270), Image.LANCZOS), 60, GOLD, 8)
    shots = [rounded(img.resize((240, round(CH * 240 / CW)), Image.LANCZOS), 28, GOLD, 5) for img in (choose, quiz, field)]
    font = ImageFont.truetype(JUA, 64)
    w = round(font.getlength("앱스토어에서 무료로 시작")) + 120
    cta = Image.new("RGBA", (w, 132), (0, 0, 0, 0))
    d = ImageDraw.Draw(cta)
    d.rounded_rectangle((0, 0, w - 1, 131), radius=66, fill=GOLD, outline=OUTLINE, width=6)
    d.text((w / 2, 66), "앱스토어에서 무료로 시작", font=font, fill=NAVY, anchor="mm")
    note_font = ImageFont.truetype(NOTO_BOLD, 34)       # Jua에는 가운뎃점(·)이 없음
    note = Image.new("RGBA", (W, 60), (0, 0, 0, 0))
    ImageDraw.Draw(note).text((W / 2, 30), "초원·서고 무료  |  숲부터 정식판 (앱 내 구매)", font=note_font, fill=(0xC8, 0xCC, 0xE0), anchor="mm")
    return bg, icon, shots, cta, note


def end_frames():
    bg, icon, shots, cta, note = end_card_parts()
    count = TOTAL - round(J * FPS)
    for i in range(count):
        t = i / FPS
        canvas = bg.copy()
        draw_pop(canvas, icon, 540, 420, t - 0.05)
        draw_stamp(canvas, "영단어RPG", 540, 650, 150, GOLD, t - 0.2, 99, start=1.8)
        draw_stamp(canvas, "나만의 영단어 RPG, 지금 시작!", 540, 780, 76, WHITE, t - 0.4, 99, start=1.5)
        pulse = 1 + 0.04 * max(0.0, 1 - abs(((t - 1.6) % 1.0) - 0.15) / 0.15) if t > 1.6 else 1.0
        if t >= 0.65:
            c = cta.resize((round(cta.width * pulse), round(cta.height * pulse)), Image.BICUBIC)
            draw_pop(canvas, c, 540, 930, t - 0.65)
        if t >= 0.85:
            draw_pop(canvas, note, 540, 1035, t - 0.85, start=1.0)
        for k, img in enumerate(shots):
            draw_pop(canvas, img, 260 + 280 * k, 1390, t - (1.0 + 0.12 * k), start=1.25)
        yield J + t, canvas


def compose():
    enc = subprocess.Popen([FF, "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
                            "-vf", "scale=out_color_matrix=bt709:out_range=tv", "-c:v", "libx264", "-crf", "16", "-preset", "medium",
                            "-pix_fmt", "yuv420p", "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", SILENT],
                           stdin=subprocess.PIPE)
    written = 0

    def frames():
        for k in range(len(SHOTS)):
            yield from shot_frames(k)
        yield from end_frames()

    for t, canvas in frames():
        for text, cx, cy, size, color, a, b, start in STAMPS:
            draw_stamp(canvas, text, cx, cy, size, color, t - a, b - a, start=start)
        for text, a, b in PILLS:
            if a <= t < b:
                img = pill_image(text)
                canvas.alpha_composite(img, (540 - img.width // 2, PILL_Y - img.height // 2))
        canvas = canvas.convert("RGB")
        for seed, at in WIPES:
            draw_wipe(canvas, seed, at, t)
        enc.stdin.write(canvas.tobytes())
        written += 1
    enc.stdin.close()
    enc.wait()
    assert written == TOTAL, (written, TOTAL)
    print("화면", written, "프레임", f"{written / FPS:.2f}초")


def mix():
    """게임에서 그 순간 나는 소리 (팩 소리) + 배경음악 팩 34 Fight"""
    def at(shot, clip_t):
        return shot_at(shot) + clip_t - SHOTS[shot][1] + SHOTS[shot][8]
    ev = [("preempt", 0.05, .5, 1),                                                       # 후킹 글이 찍히는 순간 '카칭'
          ("click", at(1, PICK), .8, 1), ("click", at(1, START), .6, 1), ("click", at(1, CONFIRM), .8, 1),
          ("correct", at(2, BIZ_ANSWER + 0.010), 1, 1), ("correct", at(3, MED_ANSWER + 0.002), 1, 1),
          ("combo", at(4, 4.070), .45, 1), ("critical", at(5, 2.864), .9, 1), ("hit", at(5, 2.864), .9, 1), ("faint", at(5, 3.6), .5, 1),
          ("levelup", J + 0.25, .9, 1), ("click", J + 0.7, .7, 1)]
    total = TOTAL / FPS
    args = [FF, "-nostdin", "-y", "-v", "error", "-i", SILENT, "-stream_loop", "-1", "-i", MUSIC]
    fc = [f"[1:a]atrim=0:{total},asetpts=PTS-STARTPTS,afade=t=out:st={total - 1.0}:d=1.0,volume={MUSIC_VOLUME},"
          "aresample=44100,aformat=channel_layouts=stereo[m]"]
    labels = ["[m]"]
    for i, (name, t, vol, pitch) in enumerate(ev):
        args += ["-i", os.path.join(SFX, name + ".wav")]
        ms = int(t * 1000)
        fc.append(f"[{i + 2}:a]aresample=44100,aformat=channel_layouts=stereo,volume={vol},adelay={ms}|{ms}[s{i}]")
        labels.append(f"[s{i}]")
    fc.append("".join(labels) + f"amix=inputs={len(labels)}:duration=first:normalize=0,alimiter=limit=0.95[a]")
    args += ["-filter_complex", ";".join(fc), "-map", "0:v", "-map", "[a]", "-c:v", "copy", "-c:a", "aac", "-b:a", "192k",
             "-t", f"{total:.3f}", "-movflags", "+faststart", OUT]
    subprocess.run(args, check=True)
    os.remove(SILENT)
    print("완성", OUT, os.path.getsize(OUT) // (1024 * 1024), "MB", f"{total:.2f}초")
    for name, t, *_ in ev:
        print(f"  소리 {name} {t:.3f}")


def sheet():
    out = os.path.join(AD, f"v13_{COPY}_sheet.png")
    frames = [img.resize((216, 384)) for n, img in enumerate(read_frames(OUT, W, H)) if n % 8 == 0]
    cols = 8
    rows = (len(frames) + cols - 1) // cols
    s = Image.new("RGB", (216 * cols, 384 * rows), (255, 255, 255))
    for i, f in enumerate(frames):
        s.paste(f, (216 * (i % cols), 384 * (i // cols)))
        ImageDraw.Draw(s).text((216 * (i % cols) + 4, 384 * (i // cols) + 370), f"{i * 8 / FPS:.2f}", fill=(255, 0, 0))
    s.save(out)
    print("확인용", out)


if __name__ == "__main__":
    if "--sheet" in sys.argv:
        sheet()
    else:
        compose()
        mix()
        sheet()
