"""사막 입장 영상 (2.0, #309) — 새 컷 구도 스케치 + 가편집 영상.

컷·자막 = Docs/GameStory/깊은동굴_시놉시스.md 6장. 그림 = Builds/cinematic_desert/ (저장소 밖, #187 그림 + 새 컷).

    python Tools/desert_cinematic.py sketch     → Builds/cinematic_desert/sketch/ : 새 컷 ①·②의 구도 스케치
                                                    (1080×1920 + PixelLab img2img 입력 224×400 — 작업메모 #128 방법)
    python Tools/desert_cinematic.py [animatic] → Builds/cinematic_desert/animatic.mp4 : 가편집
                                                    (컷마다 천천히 다가가기·흐르기 + 자막 + 곡 storydesert — 크레딧 안 듦)

컷 영상이 생기면 Builds/cinematic_desert/clips/{컷 이름}.mp4 에 두면 가편집이 그림 대신 그 영상을 씀 (없으면 그림).
필요: Pillow, imageio-ffmpeg (ffmpeg가 들어 있음)
"""
import math
import os
import random
import shutil
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import cinematic_storyboard as cs  # noqa: E402  (하늘·빛·사람 실루엣 그리기 도우미 — 입장 영상 스케치와 같은 손)

DIR = os.path.join(ROOT, "Builds", "cinematic_desert")
FONT = os.path.join(ROOT, "Assets", "Resources", "UI", "Fonts", "Jua-Regular.ttf")  # 게임의 입장 영상 자막과 같은 글꼴 (IntroCinematicView)
MUSIC = os.path.join(ROOT, "Builds", "music_pilot", "later", "storydesert.wav")
W, H = 1080, 1920
SMALL = (224, 400)

# (컷 이름 = 그림 파일 이름, 길이 초, 움직임, 자막) — 시놉시스 6장. 움직임: in = 천천히 다가감, out = 물러남, up/down = 위·아래로 흐름
CUTS = [
    ("0_첫기록", 3.0, "down", "가장 깊은 곳에 새겨진 첫 기록이\n모래가 되어 흘러내리고 있었습니다."),
    ("0_빛의틈", 4.0, "in", "모래가 흘러가는 곳에는\n눈부신 빛이 있었습니다."),
    ("2_절벽", 5.0, "up", "빛 너머에는\n끝없는 모래의 땅이 펼쳐져 있었습니다."),
    ("3_모래바람", 4.0, "in", "지워진 글자들이 바람에 깎여\n모래가 되었다는 곳."),
    ("4_발자국", 4.0, "down", "처음 '말'이 생겨났다는 땅,\n말모래 사막입니다."),
    ("5_석양", 6.0, "in", "모래 너머 어딘가,\n잊힌 문자의 신전이 잠들어 있습니다."),
]
FADE = 0.6       # 컷 사이 겹침 (초)
TAIL = 3.0       # 곡 꼬리 — 마지막 컷이 하얗게 사라진 뒤
FPS = 24


# ---------------------------------------------------------------- 구도 스케치 (새 컷 ①·②)
def rock_wall(im, rng, top, bottom, bands):
    """가로 줄무늬 바위벽 (어두운 청회색 + 갈색 띠)"""
    d = ImageDraw.Draw(im)
    for i in range(bands):
        y0 = H * i / bands
        c = cs.lerp(top, bottom, i / bands)
        jitter = rng.randint(-8, 8)
        d.rectangle((0, y0, W, y0 + H / bands + 2), fill=c + (255,))
        for _ in range(6):                                   # 바위 결
            x = rng.randint(0, W)
            d.line((x, y0 + jitter + 10, x + rng.randint(80, 260), y0 + jitter + 14), fill=cs.lerp(c, (0, 0, 0), 0.25) + (255,), width=4)


def glyph_rows(im, rng, rows, top, gap, crumble_from, glow_col):
    """벽에 새긴 옛 글자 줄 — 읽을 수 있는 글자가 아니라 짧은 획 조각 (AI가 엉터리 글자를 쓰지 않게).
    crumble_from 줄부터 아래는 부서져 모래 알갱이로 흩어짐"""
    carve = Image.new("RGBA", im.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(carve)
    grains = []
    for r in range(rows):
        y = top + r * gap
        x = 120
        while x < W - 140:
            w = rng.randint(34, 70)
            broken = r >= crumble_from and rng.random() < 0.35 + 0.2 * (r - crumble_from)
            strokes = [((x, y), (x + w, y)), ((x + w // 2, y - 22), (x + w // 2, y + 22)), ((x, y + 20), (x + w * 0.7, y - 18))]
            for a, b in rng.sample(strokes, rng.randint(1, 3)):
                if broken:
                    for _ in range(10):
                        t = rng.random()
                        grains.append((a[0] + (b[0] - a[0]) * t + rng.randint(-14, 14), a[1] + (b[1] - a[1]) * t + rng.randint(0, 90)))
                else:
                    d.line((a, b), fill=glow_col + (255,), width=9)
            x += w + rng.randint(28, 60)
    halo = carve.filter(ImageFilter.GaussianBlur(14))
    im.alpha_composite(halo)
    im.alpha_composite(halo)
    im.alpha_composite(carve)
    d2 = ImageDraw.Draw(im)
    for gx, gy in grains:                                    # 부서진 글자 → 모래 알갱이
        s = rng.randint(4, 9)
        d2.rectangle((gx, gy, gx + s, gy + s), fill=(232, 196, 132, 255))


def sand_stream(im, rng, x0, y0, y1, width, color, sway=40):
    """위에서 흘러내리는 가는 모래 줄기"""
    d = ImageDraw.Draw(im)
    for i in range(int(y1 - y0)):
        y = y0 + i
        x = x0 + sway * math.sin(i / 160) + rng.randint(-3, 3)
        w = width * (0.7 + 0.5 * i / (y1 - y0))
        d.line((x - w / 2, y, x + w / 2, y), fill=color + (255,))


def sketch_record():
    """① 첫 기록 — 높은 바위벽에 오래된 긁힌 새김(읽을 수 있는 글자가 아님 — AI가 엉터리 글자·숫자를 그리지 않게)이 희미한 금빛,
    위에서 흘러내린 모래가 새김을 가로질러 깎아 냄. 아래 왼쪽에 벽을 올려다보는 작은 실루엣"""
    rng = random.Random(1203)
    im = Image.new("RGBA", (W, H))
    rock_wall(im, rng, (40, 46, 66), (24, 24, 34), 14)
    cs.glow(im, (-500, H * 0.05, W * 0.55, H * 0.95), (255, 196, 120, 80), 150)          # 왼쪽에서 드는 따뜻한 빛
    carve = Image.new("RGBA", im.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(carve)
    grains = []
    for _ in range(420):                                                                 # 새김 띠 — 짧은 긁힘이 모인 무늬
        x, y = rng.uniform(W * 0.30, W * 0.95), rng.uniform(H * 0.14, H * 0.62)
        a, l = rng.uniform(0, math.pi), rng.uniform(16, 46)
        worn = y > H * 0.45 and rng.random() < 0.6                                       # 아래쪽은 깎여 알갱이로
        if worn:
            grains += [(x + rng.randint(-10, 10), y + rng.randint(0, 120)) for _ in range(3)]
        else:
            d.line((x, y, x + math.cos(a) * l, y + math.sin(a) * l), fill=(255, 214, 140, 200), width=5)
    halo = carve.filter(ImageFilter.GaussianBlur(16))
    im.alpha_composite(halo)
    im.alpha_composite(carve)
    d2 = ImageDraw.Draw(im)
    for gx, gy in grains:
        s = rng.randint(4, 8)
        d2.rectangle((gx, gy, gx + s, gy + s), fill=(226, 188, 124, 255))
    sand_stream(im, rng, W * 0.66, 0, H * 0.84, 24, (236, 198, 128))                    # 모래 줄기가 새김을 가로질러 흐름
    d2.polygon([(0, H), (0, H * 0.88), (W * 0.40, H * 0.85), (W * 0.66, H * 0.82), (W, H * 0.88), (W, H)], fill=(176, 138, 90, 255))
    d2.polygon([(0, H), (0, H * 0.95), (W * 0.5, H * 0.92), (W, H * 0.96), (W, H)], fill=(120, 92, 64, 255))
    cs.person(im, int(W * 0.24), int(H * 0.87), 1.5, (14, 14, 24, 255), look_up=True)   # 벽을 올려다보는 작은 뒷모습
    return im


def sketch_crack():
    """② 빛의 틈 — 어두운 동굴 안에서 본 눈부신 세로 틈, 모래가 폭포처럼 흘러내려 작은 모래 언덕, 실루엣이 빛 쪽으로 걸어감"""
    rng = random.Random(1204)
    im = cs.sky((14, 16, 30), (34, 30, 40), 1.0)
    cx = W * 0.5
    cs.rays(im, (cx, H * 0.30), range(55, 130, 9), 1700, (255, 214, 150, 46), blur=40)     # 틈에서 아래로 퍼지는 빛줄기
    cs.glow(im, (cx - 330, H * 0.10, cx + 330, H * 0.55), (255, 214, 150, 150), 110, 2)
    d = ImageDraw.Draw(im)
    d.polygon([(cx - 70, H * 0.12), (cx + 40, H * 0.10), (cx + 95, H * 0.30), (cx + 60, H * 0.50), (cx - 85, H * 0.52), (cx - 110, H * 0.30)],
              fill=(255, 246, 214, 255))                                                 # 틈 (가장 밝은 곳)
    sand_stream(im, rng, cx - 5, H * 0.46, H * 0.70, 70, (246, 214, 150), sway=12)          # 모래 폭포
    d.polygon([(W * 0.08, H), (W * 0.22, H * 0.76), (cx - 60, H * 0.68), (cx + 70, H * 0.68), (W * 0.80, H * 0.76), (W * 0.94, H)],
              fill=(214, 172, 108, 255))                                                 # 빛 받은 모래 언덕
    d.polygon([(W * 0.08, H), (W * 0.22, H * 0.80), (W * 0.40, H * 0.86), (W * 0.30, H)], fill=(120, 92, 70, 255))
    # 앞쪽 동굴 벽 (양옆에서 틈 쪽으로 좁아지는 액자)
    d.polygon([(0, 0), (W * 0.34, 0), (W * 0.40, H * 0.20), (W * 0.30, H * 0.55), (W * 0.18, H * 0.80), (W * 0.10, H), (0, H)], fill=(22, 24, 38, 255))
    d.polygon([(W, 0), (W * 0.64, 0), (W * 0.60, H * 0.22), (W * 0.72, H * 0.52), (W * 0.84, H * 0.78), (W * 0.92, H), (W, H)], fill=(20, 22, 34, 255))
    d.polygon([(0, 0), (W, 0), (W, H * 0.06), (cx + 120, H * 0.09), (cx - 140, H * 0.10), (0, H * 0.05)], fill=(18, 20, 32, 255))
    for _ in range(70):                                                                  # 빛 속 먼지
        x, y = rng.gauss(cx, 170), rng.uniform(H * 0.15, H * 0.75)
        s = rng.randint(3, 7)
        d.rectangle((x, y, x + s, y + s), fill=(255, 236, 190, 255))
    cs.person(im, int(cx + 10), int(H * 0.86), 2.3, (16, 16, 26, 255))                    # 뒷모습 실루엣 (얼굴·옷 없음)
    return im


def sketch():
    out = os.path.join(DIR, "sketch")
    os.makedirs(out, exist_ok=True)
    for name, im in [("0_첫기록", sketch_record()), ("0_빛의틈", sketch_crack())]:
        cs.pixelate(im).save(os.path.join(out, name + ".png"))
        im.convert("RGB").resize(SMALL, Image.LANCZOS).save(os.path.join(out, name + "_224.png"))
        print("saved", name)


# ---------------------------------------------------------------- 가편집
def ffmpeg():
    import imageio_ffmpeg
    return imageio_ffmpeg.get_ffmpeg_exe()


def caption_layer(text, font):
    """자막 — 입장 영상(IntroCinematicView)처럼 아래에서 15% 자리 가운데, 흰 글자 + 어두운 테두리"""
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.multiline_text((W / 2, H * 0.85), text, font=font, fill=(255, 252, 240, 255), anchor="mm", align="center", spacing=18,
                     stroke_width=6, stroke_fill=(10, 10, 18, 230))
    return layer


def still_frames(path, seconds, move):
    """그림 한 장 → 천천히 움직이는 프레임 (도트가 뭉개지지 않게 NEAREST로 키움)"""
    im = Image.open(path).convert("RGB").resize((W, H), Image.NEAREST)
    n = int(round(seconds * FPS))
    for i in range(n):
        t = i / max(1, n - 1)
        e = t * t * (3 - 2 * t)
        if move == "in":
            z, ox, oy = 1.0 + 0.08 * e, 0.5, 0.45
        elif move == "out":
            z, ox, oy = 1.08 - 0.08 * e, 0.5, 0.5
        elif move == "up":
            z, ox, oy = 1.10, 0.5, 0.75 - 0.5 * e
        else:  # down
            z, ox, oy = 1.10, 0.5, 0.25 + 0.5 * e
        cw, ch = W / z, H / z
        x0, y0 = (W - cw) * ox, (H - ch) * oy
        yield im.resize((W, H), Image.NEAREST, box=(x0, y0, x0 + cw, y0 + ch))


def clip_frames(path, seconds):
    """컷 영상 → 1080×1920 프레임 (길이가 모자라면 마지막 프레임을 늘림)"""
    raw = subprocess.run([ffmpeg(), "-loglevel", "error", "-i", path, "-vf", f"fps={FPS},scale={W}:{H}:flags=lanczos",
                          "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], check=True, capture_output=True).stdout
    frames = [Image.frombytes("RGB", (W, H), raw[i:i + W * H * 3]) for i in range(0, len(raw) - W * H * 3 + 1, W * H * 3)]
    n = int(round(seconds * FPS))
    for i in range(n):
        yield frames[min(len(frames) - 1, i)]


def animatic():
    font = ImageFont.truetype(FONT, 54)
    frames_dir = os.path.join(DIR, "_animatic_frames")
    shutil.rmtree(frames_dir, ignore_errors=True)
    os.makedirs(frames_dir)
    # 컷마다 프레임을 만들고 FADE만큼 겹쳐 섞음
    timeline = []   # (시작 프레임, 프레임 목록, 자막)
    start = 0
    missing = []
    for name, sec, move, text in CUTS:
        clip = os.path.join(DIR, "clips", name + ".mp4")
        still = os.path.join(DIR, name + ".png")
        if os.path.exists(clip):
            frames = list(clip_frames(clip, sec + FADE))
        elif os.path.exists(still):
            frames = list(still_frames(still, sec + FADE, move))
        else:
            missing.append(name)
            frames = [Image.new("RGB", (W, H), (20, 20, 28))] * int((sec + FADE) * FPS)
        timeline.append((start, frames, caption_layer(text, font), name))
        start += int(round(sec * FPS))
    total = start + int(round(FADE * FPS)) + int(round(TAIL * FPS))
    fade_n = int(round(FADE * FPS))
    white = Image.new("RGB", (W, H), (255, 252, 240))
    for f in range(total):
        layers = [(s, fr, cap) for s, fr, cap, _ in timeline if s <= f < s + len(fr)]
        if layers:
            s, fr, cap = layers[0]
            img = fr[f - s]
            alpha_cap = 1.0
            if len(layers) > 1:                                 # 겹침 = 다음 컷으로 녹아듦
                s2, fr2, cap2 = layers[1]
                a = (f - s2) / fade_n
                img = Image.blend(img, fr2[f - s2], a)
                alpha_cap = 1 - a
            local = f - s
            cap_in = min(1.0, max(0.0, (local - 6) / 8))           # 자막은 컷 시작 0.25초 뒤 살짝 떠오름
            img = img.convert("RGBA")
            c = cap.copy()
            c.putalpha(c.getchannel("A").point(lambda v: int(v * cap_in * alpha_cap)))
            img.alpha_composite(c)
            img = img.convert("RGB")
        else:
            img = white
        last_end = timeline[-1][0] + len(timeline[-1][1])
        if last_end - fade_n <= f < last_end:                    # 마지막 컷 → 하얗게
            img = Image.blend(img, white, (f - (last_end - fade_n)) / fade_n)
        img.save(os.path.join(frames_dir, f"{f:05d}.png"))
    out = os.path.join(DIR, "animatic.mp4")
    cmd = [ffmpeg(), "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", os.path.join(frames_dir, "%05d.png")]
    if os.path.exists(MUSIC):
        cmd += ["-i", MUSIC, "-c:a", "aac", "-b:a", "160k", "-af", f"afade=t=out:st={total / FPS - 1.5}:d=1.5", "-shortest"]
    cmd += ["-vf", "scale=720:1280:flags=neighbor", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "20", out]
    subprocess.run(cmd, check=True)
    shutil.rmtree(frames_dir, ignore_errors=True)
    # 한눈에 보는 컷 표
    thumbs = [Image.open(os.path.join(DIR, n + ".png")).convert("RGB").resize((216, 384), Image.NEAREST)
              if os.path.exists(os.path.join(DIR, n + ".png")) else Image.new("RGB", (216, 384), (40, 40, 50)) for n, *_ in CUTS]
    sheet = Image.new("RGB", (len(thumbs) * 226 + 10, 394), (20, 22, 30))
    for i, t in enumerate(thumbs):
        sheet.paste(t, (10 + i * 226, 5))
    sheet.save(os.path.join(DIR, "_contact_309.png"))
    print(out, f"{total / FPS:.1f}초", "그림 없는 컷:" if missing else "", missing or "")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    (sketch if sys.argv[1:2] == ["sketch"] else animatic)()
