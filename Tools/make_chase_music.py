"""광산 보스 추격 곡 = 메탈 밴드 (#345 사용자가 비교 페이지에서 고름: "메탈밴드로 가자" — 후보 E).

    python Tools/make_chase_music.py              → Assets/Resources/Audio/Music/bosschase.ogg
    python Tools/make_chase_music.py --out 폴더    → 같은 곡의 wav와 이음새 확인용(끝 6초 + 처음 6초)도

바탕 = 'Boss Battle #9 Metal' (nene, CC0 — https://opengameart.org/content/boss-battle-9-metal). 지은이가 나눠 둔 여는 부분 + 반복 부분을 이어 한 바퀴 59.5초.
  → 낮은 웅웅거림을 덜고 조금 고르게, 폰 스피커가 내는 1.1kHz를 살리고 날카로운 3.6kHz·6.5kHz 위를 깎음 (사용자: 높은음은 귀가 아픔) → -19 LUFS.
  사용자가 비교 페이지에서 들은 것과 같은 셈 (_캡처/344_메탈후보/make_metal.py) — 숫자를 바꾸면 고른 소리가 아니게 됨.
원본 = Builds/music_pilot/metal_cc0/raw (깃 밖, 라이선스 페이지 사본 _pages/). imageio-ffmpeg·numpy 필요.
예전 곡 (#341 관현악 반복곡 + 코드로 만든 북)을 만드는 법은 깃 기록의 이 파일 (커밋 436933a).
"""
import argparse
import os
import subprocess
import tempfile

import numpy as np

from prepare_music import FF, decode, lufs, write_wav

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RAW = os.path.join(ROOT, "Builds", "music_pilot", "metal_cc0", "raw")
PARTS = ["boss_battle_9_metal_opening.wav", "boss_battle_9_metal_loop.wav"]
OUT = os.path.join(ROOT, "Assets", "Resources", "Audio", "Music", "bosschase.ogg")
SR = 44100
TARGET = -19.0   # LUFS — 보스곡(-20)보다 조금 크게 (쫓기는 동안만)
PEAK = 0.89
SHAPE = ("highpass=f=45,acompressor=threshold=-22dB:ratio=2.2:attack=15:release=200:makeup=2dB,"
         "equalizer=f=1100:t=q:w=0.8:g=2.5,equalizer=f=3600:t=q:w=1.0:g=-2.5,highshelf=f=6500:g=-5")


def looped(x, filters):
    """두 바퀴를 이어 다듬고 뒤 바퀴를 씀 — 압축기가 처음과 끝에서 다르게 움직이지 않게"""
    twice = np.concatenate([x, x]).astype(np.float32)
    raw = subprocess.run([FF, "-v", "error", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-", "-af", filters,
                          "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"], input=twice.tobytes(), capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2)[len(x):len(x) * 2].copy()


def build():
    x = np.concatenate([decode(os.path.join(RAW, part)) for part in PARTS])
    y = looped(x / np.abs(x).max() * 0.5, SHAPE)
    with tempfile.TemporaryDirectory() as tmp:
        probe = os.path.join(tmp, "probe.wav")
        for _ in range(2):
            write_wav(probe, y)
            y = y * 10 ** ((TARGET - lufs(probe)) / 20)
            if np.abs(y).max() > PEAK:
                y = looped(y, "alimiter=limit=0.88:attack=4:release=60:level=disabled")
    return y


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", help="wav로도 저장할 폴더 (들어 보기)")
    args = parser.parse_args()
    loop = build()
    with tempfile.TemporaryDirectory() as tmp:
        probe = os.path.join(tmp, "probe.wav")
        write_wav(probe, loop)
        subprocess.run([FF, "-nostdin", "-v", "error", "-y", "-i", probe, "-c:a", "libvorbis", "-q:a", "5", OUT], check=True)
        jump = np.abs(loop[-1] - loop[0]).max()
        print(f"{OUT}\n  {len(loop) / SR:.2f}초 · {lufs(probe):.1f} LUFS · 최고 {20 * np.log10(np.abs(loop).max()):.1f}dB"
              f" · 끝-처음 차이 {jump:.3f} · {os.path.getsize(OUT) // 1024}KB")
    if args.out:
        os.makedirs(args.out, exist_ok=True)
        write_wav(os.path.join(args.out, "추격음악.wav"), loop)
        six = 6 * SR
        write_wav(os.path.join(args.out, "추격음악_이음새확인.wav"), np.concatenate([loop[-six:], loop[:six]]))


if __name__ == "__main__":
    main()
