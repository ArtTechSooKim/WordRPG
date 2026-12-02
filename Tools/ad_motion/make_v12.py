"""광고 시안 12 (#298, 1.4): 사용자 문구 세 줄
  '외우고 싶은 단어장을 고르고' (시안 11과 같은 단어장 고르기 화면)
  → '나만의 영단어RPG를 즐겨봐요!' (초원을 걷다 풀숲에서 몬스터를 만나 전투로)
  → '즐거운 모험이 여러분을 기다리고 있습니다!' (시안 8의 모험 장면: 숲 상자 · 뗏목 · 동굴 · 선제공격)
  → 영단어RPG 마지막 화면 (시안 8 것)
내 컴퓨터에서 합성 (Higgsfield를 쓰지 않음, 크레딧 0).

    python Tools/ad_motion/make_v12.py           → Builds/ad/wordrpg_ad_motion_v12.mp4
    python Tools/ad_motion/make_v12.py --sheet   → 확인용 한 장 (Builds/ad/v12_sheet.png)
    (pip install imageio-ffmpeg numpy pillow)

입력 = 실제 게임 화면:
  course_courses (make_v11.py와 같음 — AdCapture.CourseClips → pack_real.py Builds/ad/course)
  meadow_encounter (AdCapture.MeadowEncounter, 30fps 고정 프레임 → 이 스크립트가 Builds/ad/meadow/encounter를 묶음)
  real_chest (AdCapture.RealClips → pack_real.py) · adv_raft · adv_cave · adv_preempt (AdCapture.Adventure → pack_adventure.py)
다시 찍으면 시각을 Builds/ad/meadow/marks.txt 등에 맞출 것.
"""
import os
import subprocess
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_v9 import (AD, CH, CW, FF, FPS, GOLD, H, MUSIC, SFX, V8, V8_TAIL, V8_WIPE_AT, W, WHITE,  # noqa: E402
                     burst, draw_stamp, draw_wipe, punch_at, read_frames)
from make_v10 import SCRIM, SOLID, band, shake_at, t_of  # noqa: E402
from make_v11 import CARD_Y, COURSE_BUSINESS, COURSE_MEDICAL, COURSE_Y, COURSE_Z  # noqa: E402

OUT = os.path.join(AD, "wordrpg_ad_motion_v12.mp4")
SILENT = os.path.join(AD, "wordrpg_ad_motion_v12_silent.mp4")
ENCOUNTER_DIR = os.path.join(AD, "meadow", "encounter")
ENCOUNTER = os.path.join(AD, "meadow_encounter.mp4")
END_FRAMES = 75
SOFT = ((0, 0.98), (0.88, 0.98), (1, 0))

# 찍은 시각 (Builds/ad/meadow/marks.txt: battle=48 — 49~53 하얗게 두 번 번쩍 → 54부터 전투 화면)
ENCOUNTER_AT, BATTLE_SHOWN = 48 / FPS, 54 / FPS
CHEST_OPEN = 1.724                                   # real_chest confirm (Builds/ad/real/marks.txt)
PREEMPT_CLICK, PREEMPT_ANSWER = 5 / FPS, 27 / FPS    # adv_preempt (pack_adventure.py가 24번 프레임부터 씀)

# 장면: (영상, 영상 안 시작 초, 끝 박자(누적), 확대, 위치 y, 밀기, 띠, 효과) — 효과 시각은 영상 안 초
SHOTS = [
    # 1 '외우고 싶은 단어장을 고르고' — 시안 11 첫 장면 그대로 (7박)
    ("course_courses", COURSE_BUSINESS - t_of(2), 7, COURSE_Z, COURSE_Y, 0.03, [(470, True, SOLID)],
     [("punch", COURSE_BUSINESS, 1.025), ("burst", COURSE_BUSINESS, 540, COURSE_Y + CARD_Y[1] * COURSE_Z, 61, 18, 380, (GOLD, WHITE)),
      ("punch", COURSE_MEDICAL, 1.025), ("burst", COURSE_MEDICAL, 540, COURSE_Y + CARD_Y[2] * COURSE_Z, 63, 18, 380, (GOLD, WHITE))]),
    # 2 '나만의 영단어RPG를 즐겨봐요!' — 마을에서 초원 길로 걸어 풀숲에 들어가면 (3박) → 번쩍 → 전투 (3박)
    #   번쩍이는 동안은 걷는 화면 그대로, 전투 화면이 뜬 프레임에서 장면을 바꿈 (확대가 바뀌는 게 안 보이게)
    ("meadow_encounter", BATTLE_SHOWN - t_of(3), 10, 1.3, -420, 0.03, [(470, True, SOFT), (320, False, SCRIM)], []),
    ("meadow_encounter", BATTLE_SHOWN, 13, 1.0, 330, 0, [(470, True, SOLID), (380, False, SCRIM)],
     [("punch", BATTLE_SHOWN, 1.04), ("shake", BATTLE_SHOWN, 16, "y", 1.0)]),
    # 3 '즐거운 모험이 여러분을 기다리고 있습니다!' — 시안 8의 모험: 숲 상자 → 뗏목 → 동굴 → 선제공격
    ("real_chest", CHEST_OPEN - t_of(1), 15, 1.3, -650, 0.05, [(470, True, SOFT), (320, False, SCRIM)],
     [("punch", CHEST_OPEN, 1.05), ("burst", CHEST_OPEN, 769, 562, 51, 30, 420, (GOLD, WHITE))]),
    ("adv_raft", 0.4, 17, 1.3, -650, 0.04, [(470, True, SOFT), (320, False, SCRIM)], [("shake", 0.6, 12, "y", 1.0)]),
    ("adv_cave", 0.05, 19, 1.3, -650, 0.05, [(470, True, SOFT), (320, False, SCRIM)], []),
    ("adv_preempt", 0.0, 22, 1.15, -380, 0, [(470, True, SOFT), (320, False, SCRIM)],
     [("punch", PREEMPT_ANSWER, 1.04), ("burst", PREEMPT_ANSWER, 540, 1240, 71, 22, 460, (GOLD, WHITE))]),
]
J = t_of(SHOTS[-1][2])                               # 마지막 화면으로 넘어가는 시각


def shot_at(i):
    return t_of(SHOTS[i - 1][2]) if i else 0.0


# 글: (문구, cx, cy, 크기, 색, 시작 초, 끝 초, 처음 배율) — 각 줄은 위 흰 글 + 아래 큰 금색 글
STAMPS = [
    ("외우고 싶은 단어장을", 540, 178, 92, WHITE, -0.08, shot_at(1) - 0.02, 1.3),   # 첫 장면(미리보기)부터 글이 보이게
    ("고르고", 540, 322, 132, GOLD, 0.04, shot_at(1) - 0.02, 1.6),
    ("나만의 영단어RPG를", 540, 178, 92, WHITE, shot_at(1) + 0.05, shot_at(3) - 0.02, 1.8),
    ("즐겨봐요!", 540, 322, 132, GOLD, shot_at(1) + 0.17, shot_at(3) - 0.02, 2.1),
    ("즐거운 모험이 여러분을", 540, 178, 92, WHITE, shot_at(3) + 0.05, J - 0.02, 1.8),
    ("기다리고 있습니다!", 540, 320, 124, GOLD, shot_at(3) + 0.17, J - 0.02, 2.1),
]
# 바둑판 (seed, 시작 초) — 덮은 동안(시작 + 0.21~0.30초)에 장면이 바뀜. 마지막은 시안 8의 601번 프레임과 이어지게
WIPES = [(21, shot_at(1) - 0.25), (23, shot_at(3) - 0.22), (25, J - (V8_TAIL / FPS - V8_WIPE_AT))]
TOTAL = round(J * FPS) + END_FRAMES


def pack_encounter():
    """AdCapture.MeadowEncounter 프레임(30fps 고정) → meadow_encounter.mp4"""
    if os.path.exists(ENCOUNTER) and os.path.getmtime(ENCOUNTER) >= os.path.getmtime(os.path.join(ENCOUNTER_DIR, "f0000.jpg")):
        return
    subprocess.run([FF, "-nostdin", "-y", "-v", "error", "-framerate", str(FPS), "-i", os.path.join(ENCOUNTER_DIR, "f%04d.jpg"),
                    "-c:v", "libx264", "-crf", "17", "-preset", "medium", "-pix_fmt", "yuv420p", ENCOUNTER], check=True)


def clip_frames(name, start, count):
    """영상의 start초부터 count장. 영상이 먼저 끝나면 마지막 장면을 그대로 둠 (전투 화면은 기술을 고르는 채로 멈춰 있음)"""
    first = round(start * FPS)
    out, last = 0, None
    for n, img in enumerate(read_frames(os.path.join(AD, name + ".mp4"), CW, CH)):
        if first <= n < first + count:   # 끝까지 읽음 — 중간에 끊으면 ffmpeg가 Broken pipe를 찍음
            yield img
            out += 1
        last = img
    assert count - out <= 12, (name, start, count, out)   # 0.4초까지만 멈춰 둠
    for _ in range(count - out):
        yield last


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
        for img, top in layers:
            canvas.alpha_composite(img, (0, top))
        yield at + t, canvas


def compose():
    pack_encounter()
    enc = subprocess.Popen([FF, "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
                            "-vf", "scale=out_color_matrix=bt709:out_range=tv", "-c:v", "libx264", "-crf", "16", "-preset", "medium",
                            "-pix_fmt", "yuv420p", "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", SILENT],
                           stdin=subprocess.PIPE)
    written = 0
    for k in range(len(SHOTS)):
        for t, canvas in shot_frames(k):
            for text, cx, cy, size, color, a, b, start in STAMPS:
                draw_stamp(canvas, text, cx, cy, size, color, t - a, b - a, start=start)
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


# 배경음악 후보 (#299 사용자: 신나는 전투음악으로) — 이름: (파일, 음량, 시작 초, 설명)
#   음량은 지금 곡(팩 17 Fight, -21dB × 0.62)과 비슷한 크기로 들리게 곡마다 맞춤. 장면은 120BPM 박자 그대로 (곡 빠르기와는 안 맞을 수 있음)
PACK_MUSIC = r"F:\Unity\김수연습\Ninja Adventure - Asset Pack\Ninja Adventure - Asset Pack\Audio\Musics"
LATER = os.path.join(AD, "..", "music_pilot", "later")      # 2.0용으로 만들어 둔 AI 곡 (prepare_music.py --later, 깃 밖)
MUSICS = {
    "A_pack34fight": (os.path.join(PACK_MUSIC, "34  - Fight.ogg"), 0.34, 0.0, "팩 34 Fight (CC0)"),
    "B_desert": (os.path.join(LATER, "battledesert.wav"), 0.52, 0.0, "사막 전투곡 (2.0용 AI 곡)"),
    "C_forest3": (os.path.join(LATER, "battlespare.wav"), 0.52, 0.0, "숲 전투곡 3 (AI 곡, 남겨 둔 곡)"),
}


def mix(video=None, music=MUSIC, volume=0.62, start=0.0, out=OUT):
    """게임에서 그 순간 나는 소리 (시안 8·10과 같은 팩 소리·음량). video가 없으면 방금 만든 소리 없는 영상"""
    def at(shot, clip_t):
        return shot_at(shot) + clip_t - SHOTS[shot][1]
    v8_end = V8_TAIL / FPS
    ev = [("click", at(0, COURSE_BUSINESS), .8, 1), ("click", at(0, COURSE_MEDICAL), .8, 1),
          ("encounter", at(1, ENCOUNTER_AT), .8, 1),
          ("evolve", at(3, CHEST_OPEN + 0.007), .7, 1),
          ("preempt", at(6, PREEMPT_CLICK), .45, 1), ("correct", at(6, PREEMPT_ANSWER), .9, 1),
          ("levelup", J + (5.39 + 14.75) - v8_end, 1, 1), ("click", J + (5.39 + 15.6) - v8_end, .7, 1)]
    total = TOTAL / FPS
    args = [FF, "-nostdin", "-y", "-v", "error", "-i", video or SILENT, "-stream_loop", "-1", "-i", music]
    fc = [f"[1:a]atrim={start}:{start + total},asetpts=PTS-STARTPTS,afade=t=out:st={total - 1.0}:d=1.0,volume={volume},"
          "aresample=44100,aformat=channel_layouts=stereo[m]"]
    labels = ["[m]"]
    for i, (name, t, vol, pitch) in enumerate(ev):
        args += ["-i", os.path.join(SFX, name + ".wav")]
        ms = int(t * 1000)
        fc.append(f"[{i + 2}:a]aresample=44100,aformat=channel_layouts=stereo,volume={vol},adelay={ms}|{ms}[s{i}]")
        labels.append(f"[s{i}]")
    fc.append("".join(labels) + f"amix=inputs={len(labels)}:duration=first:normalize=0,alimiter=limit=0.95[a]")
    args += ["-filter_complex", ";".join(fc), "-map", "0:v", "-map", "[a]", "-c:v", "copy", "-c:a", "aac", "-b:a", "192k",
             "-t", f"{total:.3f}", "-movflags", "+faststart", out]
    subprocess.run(args, check=True)
    if video is None:
        os.remove(SILENT)
    print("완성", out, os.path.getsize(out) // (1024 * 1024), "MB", f"{total:.2f}초")
    for name, t, *_ in ev:
        print(f"  소리 {name} {t:.3f}")


def sheet():
    out = os.path.join(AD, "v12_sheet.png")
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
    elif "--music" in sys.argv:
        # 화면은 이미 만든 영상 그대로, 배경음악만 바꿔 곡마다 한 편씩 (듣고 고르기)
        for name, (path, volume, start, label) in MUSICS.items():
            mix(video=OUT, music=path, volume=volume, start=start, out=OUT.replace(".mp4", f"_{name}.mp4"))
            print("  ↑", label)
    else:
        compose()
        path, volume, start, _ = MUSICS["A_pack34fight"]     # #299 사용자가 A곡으로 정함
        mix(music=path, volume=volume, start=start)
        sheet()
