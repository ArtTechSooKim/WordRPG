"""광고 시안 11 (#297, 1.4): 원하는 단어장을 골라 외운다 — 사용자: '이게 제일 중요함'
시안 10(12초)의 한 문장 흐름에 단어장 고르기를 맨 앞에 — 평균 4초에 넘기므로 가장 중요한 말을 첫 장면에:
'외우고 싶은 단어를 골라서 → 정답을 맞히면 → 공격할 수 있다! → 영단어RPG'
내 컴퓨터에서 합성 (Higgsfield를 쓰지 않음, 크레딧 0).

    python Tools/ad_motion/make_v11.py           → Builds/ad/wordrpg_ad_motion_v11.mp4
    python Tools/ad_motion/make_v11.py --sheet   → 확인용 한 장 (Builds/ad/v11_sheet.png)
    가로판 = python Tools/ad_motion/make_landscape.py Builds/ad/wordrpg_ad_motion_v11.mp4 Builds/ad/wordrpg_ad_motion_v11_landscape.mp4
    (pip install imageio-ffmpeg numpy pillow)

입력 = 실제 게임 화면:
  PlayMode AdCapture.CourseClips → python Tools/ad_motion/pack_real.py Builds/ad/course → course_courses · course_quiz_business · course_quiz_medical
  PlayMode AdCapture.RealClips (시안 10과 같음) → real_quiz · real_finisher
  마지막 화면 = 시안 8 완성본의 601번 프레임부터 75장 (make_v10.py와 같음)
다시 찍으면 장면의 시작 초·효과 시각을 Builds/ad/course/marks.txt·sfx.txt에 맞출 것.
"""
import os
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_v9 import (AD, BEAT, CH, CW, FF, FPS, GOLD, H, JUA, MUSIC, NAVY, OUTLINE, SFX, V8, V8_TAIL, V8_WIPE_AT, W, WHITE,  # noqa: E402
                     burst, draw_stamp, draw_wipe, overshoot, punch_at, read_frames)
from make_v10 import GREEN, RED, SCRIM, SOLID, band, shake_at, t_of  # noqa: E402

OUT = os.path.join(AD, "wordrpg_ad_motion_v11.mp4")
SILENT = os.path.join(AD, "wordrpg_ad_motion_v11_silent.mp4")
END_FRAMES = 75
SOFT = ((0, 0.98), (0.88, 0.98), (1, 0))

# 찍은 시각 (Builds/ad/course/marks.txt · Builds/ad/real/marks.txt)
COURSE_BUSINESS, COURSE_MEDICAL = 1.032, 2.052           # 카드를 누른 시각 (courses)
BIZ_ANSWER, MED_ANSWER = 1.222, 1.217                   # 정답을 누른 시각 (quiz_business · quiz_medical)
REAL_ANSWER = 2.206                                  # real_quiz 첫 문제에 정답을 누른 시각 (Builds/ad/real/marks.txt)

# 카드 가운데 (게임 화면 1080×2346 기준 y — 카드 영역 0.40~0.87, 3장)
CARD_Y = [round(2346 * (1 - (0.87 - (i + 0.5) * 0.47 / 3))) for i in range(3)]
COURSE_Z, COURSE_Y = 1.06, 150                        # 게임 제목은 위 띠 아래로 숨기고 카드 3장을 크게 (카드 폭 ≈ 화면 폭)

# 장면: (영상, 영상 안 시작 초, 끝 박자(누적), 확대, 위치 y, 밀기, 띠, 효과)
# 박자 = 120BPM. 장면 경계 = 박자, 누르는 순간도 박자에
SHOTS = [
    # 1 '외우고 싶은 단어를 골라서' — 수능·내신이 골라진 채 시작 → 2박에 비즈니스 → 4박에 의학 용어 (7박 = 3.5초)
    ("course_courses", COURSE_BUSINESS - t_of(2), 7, COURSE_Z, COURSE_Y, 0.03, [(470, True, SOLID)],
     [("punch", COURSE_BUSINESS, 1.025), ("burst", COURSE_BUSINESS, 540, COURSE_Y + CARD_Y[1] * COURSE_Z, 61, 18, 380, (GOLD, WHITE)),
      ("punch", COURSE_MEDICAL, 1.025), ("burst", COURSE_MEDICAL, 540, COURSE_Y + CARD_Y[2] * COURSE_Z, 63, 18, 380, (GOLD, WHITE))]),
    # 2 '정답을 맞히면' — 단어장마다 한 문제씩 (3박씩, 2박째에 정답). 화면 배치는 시안 10 첫 장면과 같음
    ("real_quiz", REAL_ANSWER - t_of(2), 10, 1.03, -835, 0, [(470, True, SOLID)],
     [("punch", REAL_ANSWER, 1.03), ("burst", REAL_ANSWER, 540, 1071, 11, 16, 360, (GREEN, WHITE, GOLD))]),
    ("course_quiz_business", BIZ_ANSWER - t_of(2), 13, 1.03, -835, 0, [(470, True, SOLID)],
     [("punch", BIZ_ANSWER, 1.03), ("burst", BIZ_ANSWER, 540, 1071, 13, 16, 360, (GREEN, WHITE, GOLD))]),
    ("course_quiz_medical", MED_ANSWER - t_of(2), 16, 1.03, -835, 0, [(470, True, SOLID)],
     [("punch", MED_ANSWER, 1.03), ("burst", MED_ANSWER, 540, 1071, 17, 16, 360, (GREEN, WHITE, GOLD))]),
    # 3 '공격할 수 있다!' — 시안 10 그대로 (크리티컬 2박 → 결정타 6박)
    ("real_quiz", 3.571, 18, 1.6, 216, 0, [(470, True, SCRIM), (380, False, SCRIM)],
     [("shake", 4.070, 46, "x", 1.2), ("punch", 4.070, 1.08), ("flash", 4.070, GOLD, 0.45, 0.2),
      ("burst", 4.070, 255, 960, 32, 26, 560, (RED, GOLD, WHITE))]),
    ("real_finisher", 1.865, 24, 1.04, 324, 0, [(470, True, SOLID), (380, False, SCRIM)],
     [("flash", 1.865, WHITE, 0.35, 0.12), ("shake", 2.864, 52, "xy", 1.5), ("shake", 3.265, 20, "y", 1.0), ("punch", 2.864, 1.09),
      ("burst", 2.864, 540, 844, 41, 44, 760, (GOLD, RED, WHITE))]),
]
J = t_of(SHOTS[-1][2])                               # 마지막 화면으로 넘어가는 시각


def shot_at(i):
    return t_of(SHOTS[i - 1][2]) if i else 0.0


# 글: (문구, cx, cy, 크기, 색, 시작 초, 끝 초, 처음 배율)
STAMPS = [
    ("외우고 싶은 단어를", 540, 178, 92, WHITE, -0.08, shot_at(1) - 0.02, 1.3),   # 첫 장면(미리보기)부터 글이 보이게
    ("골라서", 540, 322, 132, GOLD, 0.04, shot_at(1) - 0.02, 1.6),
    ("정답을 맞히면", 540, 300, 120, GOLD, shot_at(1) + 0.05, shot_at(4) - 0.02, 2.1),
    ("공격할 수 있다!", 540, 280, 124, GOLD, shot_at(4) + 0.05, J - 0.02, 2.1),
]
# 단어장 이름표 (문제 장면마다) — 게임의 카드 이름과 같은 말
PILLS = [("수능·내신", shot_at(1) + 0.12, shot_at(2) - 0.02),
         ("비즈니스", shot_at(2) + 0.05, shot_at(3) - 0.02),
         ("의학 용어", shot_at(3) + 0.05, shot_at(4) - 0.02)]
PILL_Y = 128                                         # 큰 글 위 — 주인공 카드를 가리지 않게
# 바둑판 (seed, 시작 초) — 덮은 동안(시작 + 0.21~0.30초)에 장면이 바뀜. 마지막은 시안 8의 601번 프레임과 이어지게
WIPES = [(21, shot_at(1) - 0.25), (23, shot_at(4) - 0.22), (25, J - (V8_TAIL / FPS - V8_WIPE_AT))]
TOTAL = round(J * FPS) + END_FRAMES

_pills = {}


def pill_image(text, size=54):
    if text not in _pills:
        # Jua에는 가운뎃점(·)이 없음 → 글자는 Jua로 나눠 쓰고 점은 동그라미로
        font = ImageFont.truetype(JUA, size)
        parts = text.split("·")
        dot = round(size * 0.42)
        widths = [font.getlength(s) for s in parts]
        inner = sum(widths) + dot * (len(parts) - 1)
        box = font.getbbox("가", anchor="mm")
        w, h = round(inner) + 76, box[3] - box[1] + 34
        img = Image.new("RGBA", (w + 8, h + 8), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        d.rounded_rectangle((4, 4, w + 3, h + 3), radius=(h // 2), fill=OUTLINE + (235,), outline=GOLD, width=5)
        x, cy = (w + 8 - inner) / 2, (h + 8) / 2
        for i, (s, sw) in enumerate(zip(parts, widths)):
            d.text((x, cy), s, font=font, fill=WHITE, anchor="lm")
            x += sw
            if i < len(parts) - 1:
                r = size * 0.07
                d.ellipse((x + dot / 2 - r, cy - r, x + dot / 2 + r, cy + r), fill=WHITE)
                x += dot
        _pills[text] = img
    return _pills[text]


def draw_pill(canvas, text, cx, cy, t, dur):
    if t < 0 or t >= dur:
        return
    base = pill_image(text)
    scale, alpha = 1.0, 1.0
    if t < 0.18:
        scale = 1.5 + (1 - 1.5) * overshoot(t / 0.18)
    if t > dur - 0.08:
        k = (t - (dur - 0.08)) / 0.08
        scale, alpha = 1 + 0.06 * k, 1 - k
    w, h = max(1, round(base.width * scale)), max(1, round(base.height * scale))
    img = base.resize((w, h), Image.BICUBIC)
    if alpha < 1:
        img.putalpha(img.getchannel("A").point(lambda v: int(v * alpha)))
    canvas.alpha_composite(img, (round(cx - w / 2), round(cy - h / 2)))


def clip_frames(name, start, count):
    first = round(start * FPS)
    out = 0
    for n, img in enumerate(read_frames(os.path.join(AD, name + ".mp4"), CW, CH)):
        if first <= n < first + count:   # 끝까지 읽음 — 중간에 끊으면 ffmpeg가 Broken pipe를 찍음
            yield img
            out += 1
    assert out == count, (name, start, count, out)


def shot_frames(index):
    clip, start, end_beat, z, y, push, bands, effects = SHOTS[index]
    at = shot_at(index)
    count = round(t_of(end_beat) * FPS) - round(at * FPS)
    dur = count / FPS
    effects = [(e[0], e[1] - start) + tuple(e[2:]) for e in effects]   # 영상 안 시각 → 장면 안 시각
    layers = [band(h, top, stops) for h, top, stops in bands]
    for i, frame in enumerate(clip_frames(clip, start, count)):
        t = i / FPS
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


def compose():
    enc = subprocess.Popen([FF, "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
                            "-vf", "scale=out_color_matrix=bt709:out_range=tv", "-c:v", "libx264", "-crf", "16", "-preset", "medium",
                            "-pix_fmt", "yuv420p", "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", SILENT],
                           stdin=subprocess.PIPE)
    written = 0
    for k in range(len(SHOTS)):
        for t, canvas in shot_frames(k):
            for text, cx, cy, size, color, a, b, start in STAMPS:
                draw_stamp(canvas, text, cx, cy, size, color, t - a, b - a, start=start)
            for text, a, b in PILLS:
                draw_pill(canvas, text, 540, PILL_Y, t - a, b - a)
            canvas = canvas.convert("RGB")
            for seed, at in WIPES:
                draw_wipe(canvas, seed, at, t)
            enc.stdin.write(canvas.tobytes())
            written += 1
    assert written == round(J * FPS), (written, J)
    for n, img in enumerate(read_frames(V8, W, H)):
        if V8_TAIL <= n < V8_TAIL + END_FRAMES:
            enc.stdin.write(img.tobytes())
            written += 1
    enc.stdin.close()
    enc.wait()
    assert written == TOTAL, (written, TOTAL)
    print("화면", written, "프레임", f"{written / FPS:.2f}초")


def mix():
    """게임에서 그 순간 나는 소리 (시안 10과 같은 팩 소리·음량) + 카드를 누르는 딸깍"""
    def at(shot, clip_t):
        return shot_at(shot) + clip_t - SHOTS[shot][1]
    v8_end = V8_TAIL / FPS
    ev = [("click", at(0, COURSE_BUSINESS), .8, 1), ("click", at(0, COURSE_MEDICAL), .8, 1),
          ("correct", at(1, REAL_ANSWER + 0.008), 1, 1), ("correct", at(2, BIZ_ANSWER + 0.010), 1, 1), ("correct", at(3, MED_ANSWER + 0.002), 1, 1),
          ("combo", at(4, 4.070), .45, 1),
          ("combo", at(5, 1.873), .6, 1), ("critical", at(5, 2.864), .9, 1), ("hit", at(5, 2.864), .9, 1), ("faint", at(5, 4.427), .6, 1),
          ("levelup", J + (5.39 + 14.75) - v8_end, 1, 1), ("click", J + (5.39 + 15.6) - v8_end, .7, 1)]
    total = TOTAL / FPS
    args = [FF, "-nostdin", "-y", "-v", "error", "-i", SILENT, "-stream_loop", "-1", "-i", MUSIC]
    fc = [f"[1:a]atrim=0:{total},afade=t=out:st={total - 1.0}:d=1.0,volume=0.62,aresample=44100,aformat=channel_layouts=stereo[m]"]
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
    out = os.path.join(AD, "v11_sheet.png")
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
