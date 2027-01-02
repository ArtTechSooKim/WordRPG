"""기술마다 다른 소리 만들기 (#164 사용자: "모든 스킬 이펙트에 사운드도 따로"). Ninja Adventure 팩(CC0) 소리를 겹쳐 만든다.

    python Tools/make_skill_sfx.py [팩 경로] [--only 이름,이름]   (pip install imageio-ffmpeg)

표 한 줄 = 소리 이름(Sfx 열거형을 소문자로): 겹칠 소리들((팩 Sounds 아래 파일, 크기 dB, 늦게 ms)) + 고음을 더 자르기 Hz(0 = TONE만) + 최고 음량 dB.
결과 = Assets/Resources/Audio/Sfx/skill*.wav (모노, 끝의 무음은 잘라냄). 숫자를 바꿔 다시 돌리면 됨.
쓰는 곳 = 표 SkillLooks의 Sound 칸 — 새 기술 연출 종류를 더하면 여기 한 줄 + Sfx 열거형 맨 뒤 + SkillLooks 한 줄 (SkillLooksTests·AudioArtTests가 잡음).
더 좋은 소리를 받으면 Resources/Audio/Licensed/{같은 이름}.wav에 두면 먼저 쓰임.
GuardBubble은 원래 있던 shield 소리를 그대로 씀 (막음과 같은 소리, 지금 이 연출을 쓰는 기술은 없음).
#165 사용자: "전체적으로 하이를 깎으면 좋겠어, 귀가 너무 아파" → 모든 소리에 TONE을 씀. 순서가 중요: 최고 음량을 맞춘 '다음에' 깎는다
(깎은 뒤에 맞추면 날카로운 소리만 도로 커져서 효과가 없음). 더 깎으려면 TONE 숫자만 바꿔 다시 돌리면 됨.
#167 사용자: "스킬 이펙트가 BGM에 많이 묻힘" → 깎은 뒤 LIFT_MAX까지 들어 올림 + 곡 음량을 낮춤(Tools/prepare_music.py).
"""
import os
import re
import subprocess
import sys

import imageio_ffmpeg

sys.stdout.reconfigure(encoding="utf-8")
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEFAULT_PACK = r"F:\Unity\김수연습\Ninja Adventure - Asset Pack\Ninja Adventure - Asset Pack"
OUT = os.path.join(ROOT, "Assets", "Resources", "Audio", "Sfx")
FF = imageio_ffmpeg.get_ffmpeg_exe()
# CC0 녹음 (#238): OpenGameArt '75 CC0 breaking / falling / hit sfx' (rubberduck) — 깃 밖 사본 (라이선스 페이지 사본도 그 위 폴더). 표의 폴더 칸에 이 값을 쓰면 .ogg를 그대로 읽음
CC0 = os.path.join(ROOT, "Builds", "music_pilot", "glass", "pack75")
# CC0 녹음 (#239): OpenGameArt 'Ice breaking/shattering' (IgnasD) — 얼음이 갈라지는 '저저적'. 깃 밖 사본 (라이선스 페이지 사본은 ice 폴더)
ICE = os.path.join(ROOT, "Builds", "music_pilot", "glass", "ice", "files", "IceShatters")
# CC0 녹음 (#318 곡괭이 '깡'): OpenGameArt '100 CC0 metal and wood SFX' (rubberduck) · 'Metal Impact Sounds' (BMacZero) · 'Breaking Rock' (themightyglider) —
# 깃 밖 사본, 라이선스 페이지 사본은 _license 폴더. 표의 폴더 칸에 이 값을 쓰면 .ogg/.wav를 그대로 읽음
PICK = os.path.join(ROOT, "Builds", "music_pilot", "pickaxe")
METAL100, METALIMPACT, ROCKBREAK = (os.path.join(PICK, d) for d in ("metal100", "metalimpact", "rockbreak"))
# 얇은 유리처럼 높은 소리는 덜 깎음 (#239 — 사용자가 이 깎기로 듣고 고름)
SOFT_TONE = "highshelf=f=3000:g=-6,lowpass=f=8000"
GLASS_TONE = "highshelf=f=5000:g=-4,lowpass=f=11000"  # 유리 깨짐 (#242 사용자: SOFT_TONE은 너무 작고 '탁' 같음) — 반짝임(2~5kHz)은 두고 아주 높은 쇳소리만 조금

# CC0 녹음 (#330 '쿠오오'·'쿠구구구'): OpenGameArt '80 CC0 creture SFX #2' (rubberduck) · 'Monster snarls' (Darsycho) · 'Cave In' (StarNinjas) · 'rumble fx' (cinameng) —
# 깃 밖 사본, 라이선스 페이지 사본은 _pages 폴더. 파일 칸 = 그 아래 경로 (creature2/roar_05 등, .ogg/.wav)
ROAR = os.path.join(ROOT, "Builds", "music_pilot", "roar")
CAVE_ECHO = "aecho=0.8:0.6:70|160:0.35|0.18"            # 동굴 울림 (짧은 반사 둘)
CAVE_ECHO_LONG = "aecho=0.8:0.7:90|210|380:0.4|0.25|0.12"  # 큰 동굴 울림 (셋)
ATTACK = "silenceremove=start_periods=1:start_threshold=-24dB,"  # 앞의 조용한 부분을 잘라 첫 순간부터 크게 (#352)

# 합성 층 (#327 도화선 '치이이익'): 폴더 칸에 SYNTH를 쓰면 파일 칸 = ffmpeg lavfi 소리 (잡음·낮은 쿵) — 녹음에 없는 소리만
SYNTH = "lavfi"
SLASH, HIT, MAGIC, ELEMENT, BONUS, ALERT, BOUNCE = "Whoosh & Slash", "Hit & Impact", "Magic & Skill", "Elemental", "Bonus", "Alert", "Jump & Bounce"
PEAK = -7.0  # 팩 소리들의 최고 음량과 같게
TONE = "highshelf=f=1800:g=-10,lowpass=f=5500"  # 2kHz 위(귀가 가장 예민한 곳)를 깎음 — #165. #166에 1.2배 더 깎았더니 음악에 묻혀서 되돌림 (#167 사용자)
LIFT_MAX = 3.0  # 깎아서 작아진 소리를 최고 음량까지 되돌리되 이만큼(dB)까지만 — 더 올리면 날카로운 소리가 도로 커짐 (#167)

SOUNDS = {
    # 공격: 베는 소리 + 맞는 소리
    "skillslash": ([(SLASH, "Slash", 0, 0), (HIT, "Hit1", -8, 30)], 0, PEAK),
    "skillclaw": ([(SLASH, "Slash3", 0, 0), (HIT, "Hit9", -8, 20)], 4500, PEAK),
    "skillheavy": ([(HIT, "Impact5", 0, 0), (HIT, "Hit3", -6, 0)], 0, -5.0),
    "skillthunder": ([(ELEMENT, "Explosion4", 0, 0), (ELEMENT, "Fireball", -8, 0)], 0, -5.0),
    "skillink": ([(ELEMENT, "Water4", 0, 0), (ELEMENT, "Bubble2", -8, 40)], 0, PEAK),
    "skillwater": ([(ELEMENT, "Water1", 0, 0), (ELEMENT, "WaterDrop", -8, 120)], 0, PEAK),
    "skillplant": ([(ELEMENT, "Grass", 10, 0), (SLASH, "Slash", -6, 0)], 4500, PEAK),
    "skillwhip": ([(SLASH, "Slash5", 0, 0), (HIT, "Hit9", -6, 50)], 4500, PEAK),
    "skillrock": ([(HIT, "Hit7", 0, 0), (HIT, "Impact2", -6, 0)], 0, PEAK),
    "skilllight": ([(MAGIC, "Magic2", 0, 0), (BONUS, "Coin3", -12, 60)], 0, PEAK),
    "skillletters": ([(BONUS, "Coin2", 0, 0), (BONUS, "Coin2", -4, 100), (BONUS, "Coin2", -8, 200)], 0, PEAK),  # 글자가 쏟아짐
    "skillhighlight": ([(SLASH, "Slash4", 0, 0), (ALERT, "Alert6", -10, 0)], 4500, PEAK),
    "skillsound": ([(ALERT, "Alert2", 0, 0), (ALERT, "Alert2", -6, 130), (ALERT, "Alert2", -12, 260)], 0, PEAK),  # 소리 고리 세 겹
    "skillspore": ([(SLASH, "Whoosh", 6, 0), (ELEMENT, "Bubble2", -8, 40)], 0, PEAK),
    "skillswirl": ([(MAGIC, "Fx", 0, 0)], 0, PEAK),
    # 회복
    "skillheallight": ([(MAGIC, "Heal", 0, 0)], 0, PEAK),
    "skillhealleaf": ([(MAGIC, "Heal2", 0, 0), (ELEMENT, "Grass", 4, 40)], 0, PEAK),
    "skillhealwater": ([(ELEMENT, "Water9", -2, 0), (MAGIC, "Heal", -6, 60)], 0, PEAK),
    "skilldrain": ([(MAGIC, "Magic5", 0, 0)], 0, PEAK),
    # 보호막
    "skillguardecho": ([(MAGIC, "Magic2", 0, 0), (MAGIC, "Magic2", -6, 110), (MAGIC, "Magic2", -12, 220)], 0, PEAK),
    "skillguardbook": ([(HIT, "Impact4", 0, 0), (MAGIC, "Magic1", -8, 40)], 0, PEAK),
    "skillguardtime": ([(MAGIC, "Magic4", 0, 0)], 0, PEAK),
    "skillguardseed": ([(BOUNCE, "Bounce5", 0, 0), (MAGIC, "Magic1", -8, 40)], 0, PEAK),
    # 필드 (기술이 아닌 소리도 같은 방식으로)
    # 덩굴 다리가 한 칸씩 놓임 (#232 사용자: 예전 Spirit 소리는 유령 웃음 같음 → #238 후보 D3: 나무 '탁' + 풀). 칸마다 울려서 조금 작게
    "vinegrow": ([(CC0, "bfh1_wood_hit_01", -2, 0), (ELEMENT, "Grass2", -4, 20)], 0, -0.5),  # #245·#247 사용자: 작음 (-9 → -3 → -0.5)
    # 일반 정답 타격 (#238 사용자 ③ 후보 A7): 크리티컬보다 가벼운 '탁' — 크리티컬은 기술 소리 + 쾅 그대로
    "hitlight": ([(CC0, "bfh1_hit_03", 0, 0)], 0, 2.5),  # #245·#247·#251 사용자: 더 크게 (-9 → -5 → -2.5 → +2.5). 높은음을 깎아 실제 최고 음량은 이 값보다 6dB 아래
    # 강도 ×1.2·×1.5·×2 글자가 뜰 때 (#238 사용자 ㉕ 후보 B27): '띵' — 진짜 '쾅'은 맞을 때만
    "intensityup": ([(BONUS, "PowerUp2", 0, 0)], 0, -8.0),
    # 보호막이 깨질 때 (#239 사용자 ⑳: 얇은 유리 glass_breaking_03 + 앞에 '저저적' 갈라지는 얼음 → #240: 금 간 뒤 0.7초에 깨짐
    # → #241: 금 소리 앞을 잘라 '저 저 적' 대신 '저적'만 — 0.18초부터 = 둘째·셋째 금
    # → #242 후보 H3: 너무 작고 '탁' 같음 → 크게(유리가 최고 음량) · GLASS_TONE · 유리 조각이 짤랑 떨어지는 꼬리).
    # 유리가 깨지는 때(700ms)를 바꾸면 BattleScreen.SkillFx의 ShatterDelay(유리 조각이 튀는 때)도 같이
    "shieldbreak": ([(ICE, "LedasLuzta5", -10, 0, "atrim=0.18:0.38,asetpts=PTS-STARTPTS,highpass=f=900,afade=t=in:d=0.005,afade=t=out:st=0.160:d=0.04"),
                     (CC0, "bfh1_glass_breaking_03", 0, 700, "atrim=0:0.9,afade=t=out:st=0.78:d=0.12,highpass=f=700,acompressor=threshold=0.025:ratio=6:attack=1:release=70:makeup=4"),
                     (CC0, "bfh1_glass_falling_02", -8, 950, "atrim=0:0.82,afade=t=out:st=0.6:d=0.22,highpass=f=1200")],
                    0, 3.5, {"tone": GLASS_TONE + ",alimiter=limit=0.89:attack=1:release=40:level=0", "lift": False}),  # #245·#247 사용자: 작음 → 유리를 압축 + 소리 전체를 리미터로 눌러 평균을 키움 (최고는 -1dB로 고정)
    # 보호막이 막아 낼 때 (#239 사용자: 깨짐과 다른 소리 → #240 후보 E7 두꺼운 막 '둥') — 맞는 소리와 같이 나므로 작게
    "shieldabsorb": ([(HIT, "Impact4", 0, 0, "atrim=0:0.35,asetpts=PTS-STARTPTS,afade=t=out:st=0.250:d=0.1,lowpass=f=1800")], 0, -2.5),  # #245·#247 사용자: 작음 (-10 → -5 → -2.5)
    # 살금살금 물약 (#245 사용자: 유령 소리 대신 은밀한 '스스슥') — 후보 S1 (#247 사용자가 고름)
    "sneakpotion": ([(ELEMENT, "Grass", 8, 0, "atrim=0:0.16,asetpts=PTS-STARTPTS,afade=t=out:st=0.100:d=0.06,highpass=f=500"),
                     (ELEMENT, "Grass", 5, 130, "atrim=0:0.16,asetpts=PTS-STARTPTS,afade=t=out:st=0.100:d=0.06,highpass=f=500"),
                     (ELEMENT, "Grass", 2, 260, "atrim=0:0.16,asetpts=PTS-STARTPTS,afade=t=out:st=0.100:d=0.06,highpass=f=500")], 0, -6.5),  # #247 사용자: 조금 더 크게
    # 빈칸두꺼비 혀 날름 힘 모으기 (#266 사용자: 유령 소리 같음 → #270 후보 F2): 물방울을 굵게 늦춘 '꾸르륵' 두 번 — 목이 울림. 힘 모으기 연출(0.9초) 안에 끝남
    "frogcharge": ([(ELEMENT, "Bubble", 0, 0, "asetrate=44100*0.6,aresample=44100,atrim=0:0.45,asetpts=PTS-STARTPTS,afade=t=out:st=0.33:d=0.12"),
                    (ELEMENT, "Bubble", -3, 260, "asetrate=44100*0.55,aresample=44100,atrim=0:0.5,asetpts=PTS-STARTPTS,afade=t=out:st=0.38:d=0.12")], 0, -9.0),
    # 1.5 깊은 동굴 (#310 사용자): 곡괭이질 — 맞히면 '깡'(쇠가 바위를 때리고 울림), 틀리면 '틱'(가볍게 긁히고 부스러기가 조금)
    # #319 사용자: 후보 B(CC0 쇠 소리 + 돌 맞는 소리) + 예전 '둥'(팩 Impact4·Hit3·Coin3 — 예전처럼 TONE으로 깎은 채) + 더 크게(리미터로 평균을 키움)
    "pickaxeclang": ([(METAL100, "metal_hit_03", 0, 0), (CC0, "bfh1_rock_hit_01", -6, 0),
                      (HIT, "Impact4", -2, 0, "atrim=0:0.3,asetpts=PTS-STARTPTS," + TONE), (HIT, "Hit3", -6, 0, TONE),
                      (BONUS, "Coin3", -18, 15, "asetrate=44100*0.7,aresample=44100,atrim=0:0.35,asetpts=PTS-STARTPTS,afade=t=out:st=0.2:d=0.15")],
                     0, 10.0, {"tone": SOFT_TONE + ",alimiter=limit=0.977:attack=1:release=40:level=0", "lift": False}),  # #323 사용자: 2dB 더 — 리미터를 더 세게(5 → 10) + 최고 -1 → -0.2dB = 평균 -12.9 → -10.9dB
    # #321 사용자: 틀리면 '팅' 하고 곡괭이가 튕겨 나옴 (처음부터) — 후보 1: CC0 짧은 쇠 '팅'(clink2) + 돌 부스러기 조금. 예전 '틱' = 팩 Hit9 + Grass2 (-10)
    "pickaxetick": ([(METALIMPACT, "clink2", 0, 0),
                     (ROCKBREAK, "rock_break", -16, 60, "atrim=0:0.3,asetpts=PTS-STARTPTS,afade=t=out:st=0.2:d=0.1")], 0, -5.0, {"tone": SOFT_TONE}),
    # 파묻두더지 (#310): 흙을 파헤치는 '사바박' — 풀 소리를 낮춰 흙처럼 + 둔탁한 '퍽'
    "moledig": ([(ELEMENT, "Grass", 2, 0, "asetrate=44100*0.75,aresample=44100,atrim=0:0.3,asetpts=PTS-STARTPTS,afade=t=out:st=0.2:d=0.1"),
                 (ELEMENT, "Grass", -2, 140, "asetrate=44100*0.7,aresample=44100,atrim=0:0.3,asetpts=PTS-STARTPTS,afade=t=out:st=0.2:d=0.1"),
                 (HIT, "Impact2", -10, 60, "lowpass=f=1500")], 0, -7.0),
    # 1.5 광산 (#324 Claude 초안 — 사용자가 듣고 고를 것): 단어마이트 '펑' = 팩 폭발 + 둔탁한 쾅 + CC0 돌 무너짐 꼬리 (전투 기술·필드 폭파·추격 같이)
    "skillblast": ([(ELEMENT, "Explosion5", 0, 0), (HIT, "Impact5", -4, 0, "lowpass=f=1200"),
                    (CC0, "bfh1_rock_breaking_01", -8, 90, "atrim=0:0.9,afade=t=out:st=0.6:d=0.3")], 0, -4.0),
    # 불발 '피식…' = 도화선 불이 꺼지는 짧은 쉿 소리 + 작은 거품
    "blastfizzle": ([(ELEMENT, "Fire2", 0, 0, "atrim=0:0.45,asetpts=PTS-STARTPTS,highpass=f=600,afade=t=out:st=0.25:d=0.2"),
                     (ELEMENT, "Bubble2", -10, 120, "asetrate=44100*0.8,aresample=44100")], 0, -10.0),
    # 광차 '덜컹덜컹' = 레일 이음새를 지나는 둔탁한 소리 두 번 (달리는 동안 이어서 울림)
    "cartrumble": ([(METAL100, "metal_hit_01", -6, 0, "lowpass=f=1400,atrim=0:0.18,afade=t=out:st=0.12:d=0.06"),
                    (HIT, "Hit7", -4, 0, "lowpass=f=1000"),
                    (METAL100, "metal_hit_01", -9, 170, "lowpass=f=1400,atrim=0:0.18,afade=t=out:st=0.12:d=0.06"),
                    (HIT, "Hit7", -7, 170, "lowpass=f=1000")], 0, -9.0),
    # 도르래 승강기 '삐걱' = CC0 나무 삐걱 + 쇠사슬 짤랑
    "liftcreak": ([(METAL100, "wood_squeak_01", 0, 0), (METAL100, "keys_02", -14, 120, "lowpass=f=3000")], 0, -8.0, {"tone": SOFT_TONE}),
    # 횃불 '화르륵'
    "torchignite": ([(ELEMENT, "Fireball", -2, 0), (ELEMENT, "Fire", -6, 40, "atrim=0:0.6,afade=t=out:st=0.4:d=0.2")], 0, -9.0),
    # 갉아먹지네 깨어남 = 낮게 늘인 기묘한 소리 + 땅울림 (사람 목소리는 쓰지 않음)
    # 1.5 광산 #327 사용자: "불붙일까? 치이이익 하는 소리 필요, 펑! 하는소리 필요"
    # 도화선 '치이이익' = 쉬익 잡음(분홍 잡음을 3~6kHz로) + 타닥 튀는 불티 + 팩 불꽃 소리 — 문제를 푸는 동안 이어서 반복 (Sound.PlayLoop, 2초)
    "fusehiss": ([(SYNTH, "anoisesrc=color=pink:duration=2.0:amplitude=0.7:seed=7", 0, 0,
                   "highpass=f=2200,lowpass=f=6500,tremolo=f=11:d=0.35,afade=t=in:d=0.03,afade=t=out:st=1.97:d=0.03"),
                  (SYNTH, "anoisesrc=color=white:duration=2.0:amplitude=0.9:seed=3", -4, 0,
                   r"aeval='val(0)*gt(random(0)\,0.993)',highpass=f=900,lowpass=f=5000"),
                  (ELEMENT, "Fire2", -10, 0, "highpass=f=1500,atrim=0:1.2,afade=t=out:st=0.9:d=0.3")], 0, -15.0, {"tone": SOFT_TONE}),
    # 단어마이트 '펑!' (#328 사용자가 후보 셋 중 B를 고름) = 둥근 폭발 두 겹 + 낮은 쿵(가슴이 울리는 저음) — 필드 폭파·추격 폭탄 (전투 기술 소리는 그대로 skillblast)
    # (#327 첫 판 = 큰 폭발 Explosion6 + Impact5 + 낮은 쿵 + CC0 돌 부스러기 — 후보 A)
    "wordmitebang": ([(ELEMENT, "Explosion2", 0, 0), (ELEMENT, "Explosion4", -3, 30),
                      (SYNTH, "sine=f=60:duration=0.45", -2, 0, "afade=t=out:st=0.02:d=0.4,volume=1.6")], 0, -3.0),
    # 지네 큰 포효 '쿠오..!!!' (#330 사용자: 현장감이 없음 → 실제 녹음, 후보 A) = CC0 괴물 으르렁(가장 큰 2.5초)을 조금 낮게 + 큰 동굴 울림 + 둔탁한 쿵.
    # 깨어남·페이즈가 바뀔 때만 (자주 나는 곳은 짧은 centipedegrowl). 예전 = 팩 Strange를 낮게 늘임 + Impact2 + Grass (#324)
    "centipederoar": ([(ROAR, "snarls/monster-snarls_0", 0, 0, "atrim=9.75:12.3,asetpts=PTS-STARTPTS,asetrate=44100*0.85,aresample=44100,highpass=f=90,"
                        "afade=t=in:d=0.02,afade=t=out:st=2.3:d=0.7," + CAVE_ECHO_LONG),
                       (HIT, "Impact2", -8, 0, "lowpass=f=700")], 0, -3.0),
    # 지네 짧은 으르렁 (#330 후보 B) = CC0 짧은 포효 두 겹을 낮게 + 울림 — 틀렸을 때·잡혔을 때·땅속으로 들어갈 때·튀어나올 때
    "centipedegrowl": ([(ROAR, "creature2/roar_05", 0, 0, "asetrate=44100*0.8,aresample=44100,highpass=f=90," + CAVE_ECHO),
                        (ROAR, "creature2/roar_06", -3, 160, "asetrate=44100*0.75,aresample=44100,highpass=f=90," + CAVE_ECHO),
                        (ROAR, "creature2/monster_20", -8, 60, "asetrate=44100*0.85,aresample=44100,highpass=f=120")], 0, -3.0),
    # 1.5 광산 #328 사용자: "카트 굴러가는 소리 · 펑 터지고 동굴 천장 무너지는 '쿠구구구' 소리 · 내가 놓친 효과음들"
    # 광차 '드르르르' = 바퀴가 구르는 울림(갈색 잡음, 바퀴 떨림) + 0.4초마다 레일 이음새 '덜컹' — 달리는 동안 반복 (Sound.PlayRolling, 1.6초)
    # #334 사용자: '광차 지나가는 소리를 더 키워줘 지금은 너무 작아' → 후보 B: 울림을 폰 스피커가 내는 대역(160~1000Hz)으로 올리고 덜덜 떨림 한 겹 + 덜컹을 키움, 최고 -8 → -3.
    # 폰 대역(250Hz~4kHz) 평균: 예전 -32.3dB(광산 음악보다 5dB 작음) → -23.9dB(음악보다 3dB 큼). 예전 = 갈색 잡음 lowpass 420 · 덜컹 쇠 -13 · Hit7 -11, 최고 -8.0
    # #338 사용자: '광차는 소리 더 키워줘' (두 번째) → 리미터로 눌러 평균을 키움 (최고 +3 → 리미터 -1dB, 깎은 뒤 다시 올리지 않음):
    # 파일 폰 대역 평균 -17.9 → -12.7dB (+5.2) — 그리고 재생 음량도 효과음 설정 × 1.5 (Sound.RollingBoost, +3.5dB). #334 B = 최고 -3.0, 리미터 없음
    "cartroll": ([(SYNTH, "anoisesrc=color=brown:duration=1.6:amplitude=0.9:seed=5", 0, 0,
                   "highpass=f=160,lowpass=f=1000,tremolo=f=13:d=0.45,afade=t=in:d=0.02,afade=t=out:st=1.58:d=0.02"),
                  (SYNTH, "anoisesrc=color=pink:duration=1.6:amplitude=0.5:seed=9", -10, 0,
                   "highpass=f=300,lowpass=f=1500,tremolo=f=26:d=0.6,afade=t=in:d=0.02,afade=t=out:st=1.58:d=0.02")]
                 + [(METAL100, "metal_hit_01", -9, ms, "lowpass=f=1300,atrim=0:0.12,asetpts=PTS-STARTPTS,afade=t=out:st=0.07:d=0.05")
                    for ms in (0, 400, 800, 1200)]
                 + [(HIT, "Hit7", -7, ms + 70, "lowpass=f=900") for ms in (0, 400, 800, 1200)], 0, 3.0,
                 {"tone": TONE + ",alimiter=limit=0.89:attack=1:release=40:level=0", "lift": False}),
    # 천장이 무너짐 '쿠구구구' (펑 바로 뒤 · 바닥·벽이 무너질 때) — #330 사용자: 안 들림 → 실제 동굴 붕괴 녹음(후보 A) + 땅울림 녹음을 조금.
    # 예전(#328)은 260Hz 아래 합성 땅울림이 대부분이라 폰 스피커가 거의 못 냄 (폰 대역에서 음악보다 3dB 작았음 → 이 소리는 +15dB, Sound.DucksMusic 포함)
    # 예전 층: 갈색 잡음 lowpass 260 + tremolo 8 · sine 38Hz · CC0 bfh1_rock_falling_01(-5, 120ms)·04(-8, 520ms), 최고 -4.0
    "cavein": ([(ROAR, "caves/cave_in_starninjas", 0, 0, "atrim=0.25:2.9,asetpts=PTS-STARTPTS,afade=t=out:st=2.0:d=0.65"),
                (ROAR, "caves/rumble_cinameng", -6, 0, "atrim=1:3.6,asetpts=PTS-STARTPTS,highpass=f=70,afade=t=in:d=0.05,afade=t=out:st=1.7:d=0.9")], 0, -2.0),
    # 선로가 바뀜 '철컥' = 쇠 걸쇠 + 둔탁한 쇠 맞부딪힘 (예전엔 곡괭이 '깡'을 빌려 씀)
    "railswitch": ([(METAL100, "lock_open_01", 0, 0, "lowpass=f=3500"), (METAL100, "metal_hit_02", -7, 60, "lowpass=f=2200,atrim=0:0.25,asetpts=PTS-STARTPTS"),
                    (HIT, "Hit7", -8, 60, "lowpass=f=1000")], 0, -6.0),
    # 떨어짐 '휘이익' = 바람 소리를 낮게 늘임 (바닥이 꺼져 갱도로 · 끊긴 레일에서)
    "fallwhoosh": ([(SLASH, "Whoosh2", 0, 0, "asetrate=44100*0.6,aresample=44100"), (SLASH, "Whoosh", -6, 150, "asetrate=44100*0.5,aresample=44100")], 0, -8.0),
    # 광차가 막이에 부딪혀 멈춤 '덜컹 쿵'
    "cartstop": ([(METAL100, "metal_slam_01", -2, 0, "lowpass=f=1800"), (HIT, "Impact2", -4, 0, "lowpass=f=800"),
                  (HIT, "Hit7", -8, 110, "lowpass=f=900")], 0, -6.0),
    # 사다리 한 칸 '톡' = 나무 가로대를 밟는 짧은 소리 (올라가는 동안 칸마다)
    "ladderstep": ([(CC0, "bfh1_wood_hit_01", 0, 0, "lowpass=f=2500,atrim=0:0.18,asetpts=PTS-STARTPTS,afade=t=out:st=0.1:d=0.08")], 0, -12.0),
    # 지네 다리 '사사삭' = 짧은 딸깍 넷을 빠르게 (바짝 따라붙었을 때)
    "centipedeskitter": ([(HIT, "Hit9", -2, ms, "asetrate=44100*1.25,aresample=44100,highpass=f=500,lowpass=f=3500,atrim=0:0.06,asetpts=PTS-STARTPTS")
                          for ms in (0, 55, 110, 165)]
                         + [(ELEMENT, "Grass", -10, 0, "asetrate=44100*1.2,aresample=44100,atrim=0:0.25,asetpts=PTS-STARTPTS,afade=t=out:st=0.15:d=0.1")], 0, -13.0),
    # #341 사용자 '진짜 공포스럽게 다가오면 좋겠어' ------------------------------------------------
    # 심장박동 '쿵-쿵' (가까울수록 빨라짐): 낮은 쿵 둘 + 폰 스피커가 낼 수 있는 170~260Hz 배음 (낮은 음만으로는 폰에서 안 들림 — #330)
    "heartbeat": ([(SYNTH, "sine=f=62:duration=0.16", 0, 0, "afade=t=in:d=0.006,afade=t=out:st=0.03:d=0.13"),
                   (SYNTH, "sine=f=185:duration=0.11", -3, 0, "afade=t=in:d=0.004,afade=t=out:st=0.012:d=0.095"),
                   (SYNTH, "sine=f=262:duration=0.06", -9, 0, "afade=t=in:d=0.003,afade=t=out:st=0.006:d=0.05"),
                   (SYNTH, "sine=f=56:duration=0.18", -2, 200, "afade=t=in:d=0.006,afade=t=out:st=0.03:d=0.15"),
                   (SYNTH, "sine=f=160:duration=0.12", -5, 200, "afade=t=in:d=0.004,afade=t=out:st=0.012:d=0.105")], 0, -9.0),
    # 벽을 타고 오르며 내는 '쉬이이익—칵칵' = CC0 괴물 소리를 낮게 늘임 + 턱을 딱딱거리는 벌레 소리 + 동굴 울림
    "centipedehiss": ([(ROAR, "creature2/monster_19", 0, 0, "asetrate=44100*0.68,aresample=44100,highpass=f=200,lowpass=f=3800," + CAVE_ECHO),
                       (ROAR, "creature2/bug_10", -5, 120, "asetrate=44100*0.55,aresample=44100,highpass=f=250,lowpass=f=3200"),
                       (ROAR, "creature2/bug_10", -8, 620, "asetrate=44100*0.5,aresample=44100,highpass=f=250,lowpass=f=3200," + CAVE_ECHO)], 0, 3.0,
                      {"tone": "highshelf=f=2500:g=-6,lowpass=f=5500,alimiter=limit=0.42:attack=2:release=60:level=0", "lift": False}),  # 리미터로 평균을 키움
    # 턱이 닫힘 '콱!' (잡혔을 때 얼굴이 덮치며) = CC0 물어뜯는 소리를 낮게 + 둔탁한 쿵 + 딱
    "centipedebite": ([(ROAR, "creature2/attack_01", 0, 0, "asetrate=44100*0.6,aresample=44100,highpass=f=120"),
                       (HIT, "Impact5", -2, 20, "lowpass=f=1600"),
                       (CC0, "bfh1_wood_hit_01", -4, 25, "asetrate=44100*0.7,aresample=44100,lowpass=f=2500")], 0, -4.0),
    # 잡힘 점프스케어 '크아아악!' (#352 사용자: 잡혔을 때 괴물 소리가 안 나고 모양만 확대됨 → 놀래키는 소리). 예전엔 짧은 으르렁이 얼굴보다 0.4초 먼저 작게 났고,
    # 얼굴이 덮치는 순간엔 아무 소리도 없었음. = CC0 포효(낮게) + CC0 비명(낮게 — 날카로운 쇳소리는 깎음) + 거친 괴물 소리 + 둔탁한 쿵.
    # 앞의 조용한 부분을 잘라 첫 순간부터 크게, 리미터로 평균을 키움 — 얼굴이 덮치기 시작할 때 재생 (CentipedeFace.Bite)
    "centipedescreech": ([(ROAR, "creature2/roar_04", 0, 0, ATTACK + "asetrate=44100*0.8,aresample=44100,highpass=f=110," + CAVE_ECHO),
                          (ROAR, "creature1/scream_02", -5, 0, ATTACK + "asetrate=44100*0.62,aresample=44100,highpass=f=200,lowpass=f=3500," + CAVE_ECHO),
                          (ROAR, "creature1/monster_06", -4, 40, ATTACK + "asetrate=44100*0.7,aresample=44100,highpass=f=130"),
                          (HIT, "Impact5", -3, 0, "lowpass=f=1200")], 0, 5.0,
                         {"tone": "highshelf=f=2500:g=-7,lowpass=f=5500,alimiter=limit=0.89:attack=1:release=50:level=0", "lift": False}),
    # 지네의 최후 시네마틱 (#357): 폭탄 셋이 0 · 0.2 · 0.42초에 잇달아 (BlastPainter.Bangs와 같음) → 낮게 늘인 큰 폭발 + CC0 굴 무너짐이 길게 이어짐 (약 4초)
    "tunnelblast": ([(ELEMENT, "Explosion2", 0, 0), (ELEMENT, "Explosion4", -2, 200), (ELEMENT, "Explosion2", 0, 420, "asetrate=44100*0.8,aresample=44100"),
                     (ELEMENT, "Explosion2", 1, 430, "asetrate=44100*0.45,aresample=44100," + CAVE_ECHO_LONG),
                     (HIT, "Impact5", 0, 0, "lowpass=f=1200"), (HIT, "Impact5", 0, 420, "asetrate=44100*0.7,aresample=44100,lowpass=f=1200"),
                     (SYNTH, "sine=f=58:duration=1.1", -3, 420, "afade=t=out:st=0.05:d=1.0,volume=1.5"),
                     (ROAR, "caves/cave_in_starninjas", -3, 500, "atrim=0.25:3.6,asetpts=PTS-STARTPTS,afade=t=out:st=2.2:d=1.1"),
                     (ROAR, "caves/rumble_cinameng", -4, 350, "atrim=1:4.6,asetpts=PTS-STARTPTS,highpass=f=70,afade=t=in:d=0.05,afade=t=out:st=2.0:d=1.5")], 0, 3.0,
                    {"tone": "highshelf=f=2500:g=-7,lowpass=f=5500,alimiter=limit=0.89:attack=1:release=80:level=0", "lift": False}),
}


def source(folder, file, sounds):
    if folder == SYNTH:
        return file
    if folder in (CC0, ICE):
        return os.path.join(folder, file + ".ogg")
    if folder in (METAL100, METALIMPACT, ROCKBREAK, ROAR):
        ogg = os.path.join(folder, file + ".ogg")
        return ogg if os.path.exists(ogg) else os.path.join(folder, file + ".wav")
    return os.path.join(sounds, folder, file + ".wav")


# 층 = (폴더, 파일, 크기 dB, 늦게 ms[, 그 층에만 거는 거르개 — 자르기·음높이·저음 빼기 등 ffmpeg 글])
def build(name, layers, cut, peak, sounds, tone=None, lift=True):
    args, parts = [], []
    for i, layer in enumerate(layers):
        folder, file, gain, delay = layer[:4]
        own = layer[4] + "," if len(layer) > 4 and layer[4] else ""
        args += (["-f", "lavfi"] if folder == SYNTH else []) + ["-i", source(folder, file, sounds)]
        parts.append(f"[{i}:a]aformat=sample_rates=44100:channel_layouts=mono,{own}volume={gain}dB,adelay={delay}:all=1[a{i}]")
    mix = "".join(f"[a{i}]" for i in range(len(layers)))
    chain = f"{mix}amix=inputs={len(layers)}:duration=longest:normalize=0"
    if cut:
        chain += f",lowpass=f={cut}"
    chain += ",areverse,silenceremove=start_periods=1:start_threshold=-55dB,areverse"
    graph = ";".join(parts) + ";" + chain

    def render(extra, target):
        full = graph + extra + "[out]"
        return subprocess.run([FF, "-nostdin", "-y", "-hide_banner"] + args + ["-filter_complex", full, "-map", "[out]", "-c:a", "pcm_s16le"] + target,
                              capture_output=True, text=True, encoding="utf-8", errors="replace", check=True).stderr

    # 한 번 재서 최고 음량을 맞춘 뒤 고음을 깎음 (TONE 설명 참고)
    log = render(",volumedetect", ["-f", "null", "-"])
    found = float(re.search(r"max_volume: (-?[\d.]+) dB", log).group(1))
    path = os.path.join(OUT, name + ".wav")
    chain = f",volume={peak - found:.2f}dB,{tone or TONE}"
    after = float(re.search(r"max_volume: (-?[\d.]+) dB", render(chain + ",volumedetect", ["-f", "null", "-"])).group(1))
    render(chain + (f",volume={max(0.0, min(LIFT_MAX, peak - after)):.2f}dB" if lift else ""), [path])
    return path


if __name__ == "__main__":
    # --only 이름,이름 = 그 소리만 다시 만듦 (#310 — 나머지 파일은 그대로)
    args = sys.argv[1:]
    only = None
    if "--only" in args:
        at = args.index("--only")
        only = set(args[at + 1].split(","))
        del args[at:at + 2]
    pack = args[0] if args else DEFAULT_PACK
    sounds = os.path.join(pack, "Audio", "Sounds")
    for name, entry in SOUNDS.items():
        if only is not None and name not in only:
            continue
        layers, cut, peak = entry[:3]
        options = entry[3] if len(entry) > 3 else {}  # {"tone": 높은음 깎기, "lift": False = 깎은 뒤 다시 올리지 않음}
        path = build(name, layers, cut, peak, sounds, options.get("tone"), options.get("lift", True))
        print(f"{name}.wav  {os.path.getsize(path) / 44100 / 2:.2f}초  {os.path.getsize(path) // 1024}KB")
