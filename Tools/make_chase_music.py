"""광산 보스 추격 곡 (#341 사용자: "지네 보스전 노래 너무 유치한 소리야 … 진짜 공포스럽게 다가오면 좋겠어").

    python Tools/make_chase_music.py              → Assets/Resources/Audio/Music/bosschase.ogg
    python Tools/make_chase_music.py --out 폴더    → 후보 wav도 (들어 보기)

예전 곡(#330)은 AI로 만든 8비트 멜로디 — 밝고 통통 튐. 새 곡은 멜로디 없이 쫓기는 느낌만:
  바탕 = 'Orchestral Suspense Loop 3' (awrmacd, CC0 — https://freesound.org/people/awrmacd/sounds/387221/), 정확히 120BPM · 36마디(72초) + 잔향
  → 음높이는 그대로 140BPM으로 빠르게 → 조용한 마디를 눌러 고르게 → 코드로 만든 낮은 북(심장박동 같은 3-3-2) · 큰 북 · 지네 다리 '사각사각'을 박자에 얹음.
  + 아주 멀리: 낮게 늘인 쇳소리(4마디마다)와 괴물 숨소리(8마디마다 부풀어 오름) — 둘 다 CC0 녹음 (Builds/music_pilot/pickaxe·roar, #310·#330 때 받은 것).
  끝 잔향을 처음에 겹쳐 이음새 없이 반복. 높은음은 깎음 (사용자: 귀가 아픔), 폰 스피커가 내는 200~2000Hz가 살아 있게.
원본 = Builds/music_pilot/chase_cc0/aw3.mp3 (깃 밖, 라이선스 페이지 사본 _pages/). imageio-ffmpeg·numpy 필요. 우연수는 고정 — 다시 만들어도 같은 곡.
"""
import argparse
import os
import re
import subprocess
import tempfile
import wave

import imageio_ffmpeg
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FF = imageio_ffmpeg.get_ffmpeg_exe()
SRC = os.path.join(ROOT, "Builds", "music_pilot", "chase_cc0", "aw3.mp3")
METAL = os.path.join(ROOT, "Builds", "music_pilot", "pickaxe", "metalimpact", "bong1.wav")
SNARL = os.path.join(ROOT, "Builds", "music_pilot", "roar", "snarls", "monster-snarls_0.ogg")
OUT = os.path.join(ROOT, "Assets", "Resources", "Audio", "Music", "bosschase.ogg")
SR = 44100
SOURCE_BPM, BPM = 120.0, 140.0
SOURCE_START = 0.009   # 첫 박이 시작하는 자리 (mp3 앞 여백)
BARS = 36
TARGET = -19.0         # LUFS — 보스곡(-20)보다 조금 크게 (쫓기는 동안만)


def run(args, data=None):
    return subprocess.run([FF, "-nostdin", "-v", "error"] + args, input=data, capture_output=True, check=True).stdout


def decode(path, filters):
    raw = run(["-i", path, "-af", filters, "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"])
    return np.frombuffer(raw, dtype=np.float32).reshape(-1, 2).astype(np.float64)


def filtered(x, filters):
    raw = subprocess.run([FF, "-v", "error", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-", "-af", filters, "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"],
                         input=x.astype(np.float32).tobytes(), capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).reshape(-1, 2).astype(np.float64)


def write_wav(path, x):
    with wave.open(path, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype(np.int16).tobytes())


def lufs(path):
    log = subprocess.run([FF, "-nostdin", "-hide_banner", "-i", path, "-af", "ebur128", "-f", "null", "-"], capture_output=True).stderr.decode("utf8", "replace")
    return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", log)[-1])


def drum(low, high, decay, slap, drive, rng):
    """북 한 번: 높은 데서 낮은 데로 떨어지는 울림 + 가죽 치는 짧은 잡음. drive = 찌그러뜨려 폰 스피커가 내는 배음을 만듦"""
    n = int(decay * 5 * SR)
    t = np.arange(n) / SR
    f = low + (high - low) * np.exp(-t / 0.035)
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / decay)
    noise = rng.standard_normal(n)
    k = np.exp(-2 * np.pi * 1400 / SR)
    for i in range(1, n):
        if t[i] > 0.12:
            noise[i:] = 0
            break
        noise[i] = k * noise[i - 1] + (1 - k) * noise[i]
    y = np.tanh((body + slap * noise * np.exp(-t / 0.018)) * drive) / np.tanh(drive)
    y[: int(0.002 * SR)] *= np.linspace(0, 1, int(0.002 * SR))
    return y


def scuttle(rng):
    """지네 다리 하나가 돌을 긁는 '삭' (1~3kHz의 짧은 잡음)"""
    n = int(0.045 * SR)
    t = np.arange(n) / SR
    spectrum = np.fft.rfft(rng.standard_normal(n))
    f = np.fft.rfftfreq(n, 1 / SR)
    spectrum *= np.exp(-((np.log2(np.maximum(f, 1) / 1900)) ** 2) / 0.35)
    y = np.fft.irfft(spectrum, n) * np.minimum(t / 0.004, 1) * np.exp(-t / 0.012)
    return y / np.abs(y).max()


def add(mix, at, sound, gain, pan=0.0):
    """반복하는 곡에 얹음 — 끝을 넘으면 처음으로 이어짐"""
    index = (int(round(at)) + np.arange(len(sound))) % len(mix)
    left, right = np.sqrt((1 - pan) / 2) * np.sqrt(2), np.sqrt((1 + pan) / 2) * np.sqrt(2)
    np.add.at(mix[:, 0], index, sound * gain * left)
    np.add.at(mix[:, 1], index, sound * gain * right)


def build():
    rng = np.random.default_rng(341)
    ratio = BPM / SOURCE_BPM
    # 1) 바탕: 첫 박부터, 음높이는 그대로 빠르게. 낮은 웅웅거림·높은음을 덜고 조용한 마디를 들어 올림
    x = decode(SRC, f"atrim=start={SOURCE_START},asetpts=PTS-STARTPTS,atempo={ratio:.6f},highpass=f=45,"
                    "acompressor=threshold=-30dB:ratio=3.5:attack=12:release=220:makeup=8dB:knee=6dB,"
                    "equalizer=f=900:t=q:w=0.7:g=4.5,equalizer=f=2400:t=q:w=0.9:g=5,highshelf=f=6000:g=-4")
    beat = 60 / BPM * SR
    length = int(round(BARS * 4 * beat))
    base = x[:length].copy()
    tail = x[length:length + int(6 * SR)]
    base[: len(tail)] += tail                                # 끝 잔향을 처음에 겹침
    base /= np.sqrt((base ** 2).mean()) + 1e-9
    # 2) 북과 다리 소리
    beats = np.zeros_like(base)
    toms = [drum(82, 210, 0.11, 0.9, 3.4, rng), drum(72, 185, 0.12, 0.8, 3.4, rng)]
    ghost = drum(110, 220, 0.045, 0.6, 2.4, rng)
    boom = drum(48, 120, 0.42, 0.7, 3.0, rng)
    legs = [scuttle(rng) for _ in range(6)]
    sixteenth = beat / 4
    accents = {0: 1.0, 3: 0.72, 6: 0.86, 8: 0.95, 11: 0.70, 14: 0.82}   # 3-3-2: 심장이 점점 빨리 뛰는 느낌
    for bar in range(BARS):
        start = bar * 4 * beat
        rise = 0.86 + 0.14 * (bar % 4) / 3                                # 네 마디마다 조여 옴
        for s in range(16):
            at = start + s * sixteenth + rng.normal(0, 0.0025) * SR
            if s in accents:
                add(beats, at, toms[(s // 3) % 2], 0.95 * accents[s] * rise, -0.18 if s % 2 == 0 else 0.18)
            else:
                add(beats, at, ghost, 0.26 * rise, 0.3 if s % 4 == 1 else -0.3)
            if bar % 8 >= 4 or bar % 4 == 3:                               # 다리 '사각사각'이 왼쪽에서 오른쪽으로 지나감
                add(beats, at + rng.uniform(0, 0.4) * sixteenth, legs[rng.integers(len(legs))], 0.30 * rise, -0.8 + 1.6 * s / 15)
        if bar % 4 == 0:
            add(beats, start, boom, 1.15)
        if bar % 4 == 3:                                                   # 마지막 박에 몰아치는 넷
            for i in range(4):
                add(beats, start + (3 + i / 4) * beat, toms[i % 2], 0.7 + 0.12 * i, 0.25 - 0.15 * i)
    beats /= np.sqrt((beats ** 2).mean()) + 1e-9
    # 멀리서 들리는 것: 갱도 쇳소리(반 넘게 낮춤 + 메아리) · 괴물 숨소리(거꾸로 부풀어 오름)
    far = np.zeros_like(base)
    metal = decode(METAL, "asetrate=44100*0.46,aresample=44100,highpass=f=160,lowpass=f=2600,aecho=0.8:0.6:190|430:0.45|0.3").mean(axis=1)
    metal /= np.abs(metal).max()
    snarl = decode(SNARL, "atrim=9.75:12.3,asetpts=PTS-STARTPTS,asetrate=44100*0.62,aresample=44100,highpass=f=140,lowpass=f=2200,areverse,afade=t=in:d=2.6").mean(axis=1)
    snarl /= np.abs(snarl).max()
    for bar in range(BARS):
        if bar % 4 == 2:
            add(far, (bar * 4 + 2) * beat, metal, 0.9, -0.5 if bar % 8 == 2 else 0.5)
        if bar % 8 == 7:
            add(far, (bar + 1) * 4 * beat - len(snarl), snarl, 1.0, 0.2)   # 다음 마디 첫 박에서 뚝
    far /= np.sqrt((far ** 2).mean()) + 1e-9
    # 3) 섞고 다듬기: 두 바퀴를 이어 처리한 뒤 뒤 바퀴를 씀 (압축기가 처음과 끝에서 다르게 움직이지 않게)
    mix = base * 0.74 + beats * 0.42 + far * 0.24
    mix *= 0.18
    twice = filtered(np.concatenate([mix, mix]), "acompressor=threshold=-20dB:ratio=2.5:attack=8:release=140:makeup=3dB,"
                                                 "highshelf=f=6000:g=-3,alimiter=limit=0.82:attack=4:release=60:level=disabled")
    return twice[length:length * 2]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", help="wav로도 저장할 폴더 (들어 보기)")
    args = parser.parse_args()
    loop = build()
    with tempfile.TemporaryDirectory() as tmp:
        probe = os.path.join(tmp, "probe.wav")
        write_wav(probe, loop)
        loop = loop * 10 ** ((TARGET - lufs(probe)) / 20)
        write_wav(probe, loop)
        run(["-y", "-i", probe, "-c:a", "libvorbis", "-q:a", "5", OUT])
        jump = np.abs(loop[-1] - loop[0]).max()
        print(f"{OUT}\n  {len(loop) / SR:.2f}초 · {lufs(probe):.1f} LUFS · 최고 {20 * np.log10(np.abs(loop).max()):.1f}dB · 끝-처음 차이 {jump:.3f} · {os.path.getsize(OUT) // 1024}KB")
    if args.out:
        os.makedirs(args.out, exist_ok=True)
        write_wav(os.path.join(args.out, "추격음악_새곡.wav"), loop)
        six = 6 * SR
        write_wav(os.path.join(args.out, "추격음악_새곡_이음새확인.wav"), np.concatenate([loop[-six:], loop[:six]]))


if __name__ == "__main__":
    main()
