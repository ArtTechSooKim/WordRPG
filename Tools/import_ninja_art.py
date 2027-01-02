"""Ninja Adventure 에셋 팩(CC0)에서 이 게임이 쓰는 그림만 골라 프로젝트로 복사한다.

    python Tools/import_ninja_art.py ["팩 폴더 경로"]

- 몬스터: 시트에서 정면(첫 칸) 한 프레임만 잘라 Monsters/{speciesId}.png (파일 이름 = speciesId)
  → Unity 메뉴 WordRPG > Data > Link Monster Art 가 같은 이름의 몬스터 에셋에 연결한다
- 주인공: 4방향 × 걷기 4프레임 시트 그대로 (게임이 잘라 씀)
- 성유물: Relics/{relicId}.png (파일 이름 = relicId) — 게임이 RelicData.icon이 비어 있으면 이 그림을 쓴다
- 아이템 도트: Items/{itemId}.png — 모든 아이템 (#96부터 매끈한 UI/Icons/Items 그림은 없앰, 손본 것은 ITEM_BUILDERS)
필요한 Pillow: pip install pillow
"""
import os
import shutil
import sys

from PIL import Image

DEFAULT_PACK = r"F:\Unity\김수연습\Ninja Adventure - Asset Pack\Ninja Adventure - Asset Pack"
PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(PROJECT, "Assets", "Resources", "Art", "NinjaAdventure")

# speciesId: (팩 안의 시트 경로, 한 칸 크기) — 적 몬스터만 (아군 몬스터는 성유물로 바뀜)
MONSTERS = {
    "ink_slime": ("Actor/Monsters/Slime/Slime.png", 16),                 # 잉크 슬라임
    "scribble_bat": ("Actor/Monsters/BlueBat/SpriteSheet.png", 16),      # 낙서 박쥐
    "forget_goblin": ("Actor/Monsters/KappaGreen/SpriteSheet.png", 16),  # 까먹깨비
    "boss_forget_king": ("Actor/Boss/GiantSpirit/Idle.png", 50),         # 까먹대왕
    # 숲 (두 번째 지역)
    "spell_mushroom": ("Actor/Monsters/Mushroom/mushroom.png", 16),      # 철자버섯
    "squiggle_snake": ("Actor/Monsters/Snake2/Snake2.png", 16),          # 꼬부랑뱀
    "question_owl": ("Actor/Monsters/Owl/Owl.png", 16),                  # 물음표부엉이
    "boss_muddle_raccoon": ("Actor/Boss/GiantRacoon/Idle.png", 60),      # 헷갈너구리
    # 1.1 메아리 정글 (#80, 이름·그림 사용자 결정 — 받침갓파는 KappaGreen이 이미 까먹깨비라 같은 갓파의 빨간 그림)
    "tail_lizard": ("Actor/Monsters/Lizard/Lizard.png", 16),             # 말꼬리 도마뱀
    "batchim_kappa": ("Actor/Monsters/KappaRed/SpriteSheet.png", 16),    # 받침갓파
    "mimic_octopus": ("Actor/Monsters/GreenOctopus/SpriteSheet.png", 16),  # 흉내문어 (강·뗏목 길)
    "boss_blank_frog": ("Actor/Boss/GiantFrog/Idle40x40.png", 40),       # 빈칸두꺼비
    # 1.2 어두운 밀림 동굴 (#115, GDD 9-7 — 이름·그림 사용자 확정). 먹물도롱뇽은 파란 도롱뇽을 먹물색으로 (MONSTER_TINTS)
    "blink_ghost": ("Actor/Monsters/Spirit/SpriteSheet.png", 16),        # 깜빡유령
    "chew_larva": ("Actor/Monsters/Larva2/Larva2.png", 16),              # 곱씹애벌레
    "tangle_spider": ("Actor/Monsters/SpiderRed/SpriteSheet.png", 16),   # 엉킴거미
    "ink_newt": ("Actor/Monsters/AxolotBlue/SpriteSheet.png", 16),       # 먹물도롱뇽 (먹물 웅덩이에 숨었다 튀어나옴)
    "boss_ellipsis_vine": ("Actor/Boss/GiantBamboo/Idle.png", 62),       # 말줄임덩굴
    "vine_minion": ("Actor/Boss/GiantBamboo/Idle.png", 62),              # 말줄임덩굴이 키우는 덩굴 (#246 — 같은 그림)
    # 1.5 깊은 동굴 (#310 사용자: 해골·거미·박쥐 새로). 해골은 힐끔해골(Skeleton)과 헷갈리지 않게 SkeletonDemon, 거미·박쥐는 동굴·초원과 다른 색
    "oldword_skeleton": ("Actor/Characters/SkeletonDemon/SpriteSheet.png", 16),  # 옛말뼈다귀
    "veil_spider": ("Actor/Monsters/SpiderYellow/SpriteSheet.png", 16),  # 가림거미
    "echo_bat": ("Actor/Monsters/YellowsBat/SpriteSheet.png", 16),       # 되풀이박쥐
    # 파묻두더지(boss_burrow_mole)·꼬마두더지(mole_minion)는 PixelLab으로 그려 바로 넣음 (#311 사용자: 팩 두더지 16px는 심심함 —
    # 팩 보스를 예시로 48px → 40px로 줄이고 얼굴 손질). 팩에 맞는 그림이 없어 여기 표에 안 넣음 (다시 돌려도 덮어쓰지 않게)
}
# 같은 그림을 다른 색으로 (채널별 곱) — 먹물도롱뇽 = 서고 잉크 웅덩이 같은 남보라
MONSTER_TINTS = {
    "ink_newt": (0.62, 0.48, 0.92),
}
# 지울 줄 (맨 위 = 0): 떠 있는 유령 발밑의 그림자 줄은 전투 카드에서 빨간 줄로만 보여서 지운다
MONSTER_CLEAR_ROWS = {
    "blink_ghost": (15,),
}


# relicId: (그림 경로, 시트에서 자를 한 칸 크기 — None이면 그대로)
RELICS = {
    "relic_quill": ("Items/Resource/feather.png", None),                  # 깃펜 (예전 펜촉이)
    "relic_book": ("Items/Object/Book.png", None),                        # 백과사전 (예전 책껍질)
    "relic_lantern": ("Actor/Monsters/LanternRed/SpriteSheet.png", 16),   # 등불 (예전 등불이)
    "relic_wand": ("Items/Weapons/MagicWand/Sprite.png", None),           # 마법 지팡이
    "relic_grail": ("Items/Treasure/GoldCup.png", None),                  # 기억의 성배 (서고 보스 보상)
    "relic_whip": ("Items/Weapons/Whip/Sprite.png", None),                # 덩굴 채찍 (숲 상자)
    "relic_hourglass": ("Items/Object/Hourglass.png", None),              # 시간의 모래시계 (숲 상자)
    "relic_leaf": ("Items/Food/TeaLeaf.png", None),                       # 세계수 잎 (숲 보스 보상)
    # 1.1 메아리 정글 (#80)
    "relic_flute": ("Items/Object/PanFlute.png", None),                   # 메아리 피리 (유적 상자)
    "relic_gourd": ("Items/Object/Gourd.png", None),                      # 정글 조롱박 (강 위쪽 모래톱 상자)
    "relic_letter_gem": ("Items/Resource/GemGreen.png", None),            # 글자 구슬 (빈칸두꺼비 보상)
    # 1.2 어두운 밀림 동굴 (#115)
    "relic_period_seed": ("Items/Food/SeedBig3.png", None),               # 마침표 씨앗 (말줄임덩굴 보상) — 어둡게 (RELIC_TINTS)
}
RELIC_TINTS = {
    "relic_period_seed": (0.45, 0.4, 0.55),
}
# 타일 시트의 한 칸을 그대로: relicId → (시트, 열, 행)
RELIC_TILES = {
    "relic_glow_lamp": ("TilesetDungeon.png", 4, 2),  # 반딧돌 등잔 (동굴 반딧돌을 모두 밝힌 보상) = 밝힌 반딧돌의 받침 구슬
}

# itemId: 그림 경로 (도트 아이템)
ITEMS = {
    "potion": "Items/Potion/Medipack.png",       # 상처약
    "potion_large": "Items/Potion/LifePot.png",  # 큰 상처약
    # 특제 상처약·살금살금 물약·호기심 물약(potion_great·potion_quiet·potion_curious)은 PixelLab으로 그려 바로 넣음 (#147) — 팩에 없어서 여기 표에 안 넣음
    "keepsake_forest": "Items/Food/Nut.png",     # 도토리 책갈피 (숲 도감 완성 징표)
    "keepsake_library": "Items/Resource/feather.png",  # 깃털 책갈피 (서고 도감 완성 징표, #62)
    # 기술문서 (두루마리)
    "skilldoc_cram": "Items/Scroll/ScrollThunder.png",     # 벼락치기 (서고 보스)
    "skilldoc_highlight": "Items/Scroll/ScrollPlant.png",  # 형광펜 긋기 (숲 보스)
    "skilldoc_pencilcase": "Items/Scroll/ScrollRock.png",  # 필통 방패 (초원 숨은 상자)
    # 보스 방 열쇠 (#76): 맵 'K' 받침대에서 찾음
    "library_key": "Items/Treasure/GoldKey.png",
    "forest_key": "Items/Treasure/SilverKey.png",
    # 1.1 메아리 정글 (#80)
    "jungle_key": "Items/Treasure/GoldKey.png",            # 이끼빛으로 물들임 (ITEM_TINTS)
    "keepsake_jungle": "Items/Resource/Grass.png",         # 메아리 풀잎 책갈피 (정글 도감 완성 징표)
    "vine_fiber": "Items/Resource/Branch.png",             # 덩굴 섬유 (정글 성유물 강화 재료)
    "skilldoc_fill_blank": "Items/Scroll/ScrollEmpty.png", # 기술문서: 빈칸 채우기 (빈칸두꺼비) — 빈 두루마리
    # 1.2 어두운 밀림 동굴 (#115)
    "glow_moss": "Items/Resource/Grass.png",               # 빛이끼 (동굴 성유물 강화 재료) — 청록으로 물들임
    # 누군가의 기록 (#200) — 책 그림에 색을 입힘
    "journal_diary": "Items/Object/Book.png",
    "journal_survival": "Items/Object/Book.png",
    "cave_key": "Items/Treasure/SilverKey.png",            # 동굴 열쇠 — 푸른 수정빛으로 물들임
    "keepsake_cave": "Items/Resource/GemYellow.png",       # 반딧불 책갈피 (동굴 도감 완성 징표)
    "skilldoc_finish_sentence": "Items/Scroll/Scroll.png", # 기술문서: 문장 끝맺기 (말줄임덩굴)
    # 1.5 깊은 동굴 (#310 때 빠져서 가방이 빈칸이었음 → #356)
    "skilldoc_pickaxe": "Items/Tool/Pickaxe.png",          # 기술문서: 곡괭이질 — 팩 곡괭이 그대로 (단어마이트처럼 도구 그림)
    "deep_cave_key": "Items/Treasure/SilverKey.png",       # 깊은 동굴 열쇠 — 낡은 쇠빛으로 물들임
    # 1.5 광산 (#324)
    "skilldoc_wordmite": "Items/Projectile/Dynamite.png",  # 기술문서: 단어마이트 — 팩 다이너마이트 그대로
    "mine_key": "Items/Treasure/GoldKey.png",              # 광산 열쇠 — 녹슨 구릿빛으로 물들임
}
# 같은 그림을 다른 색으로 (채널별 곱)
ITEM_TINTS = {
    "jungle_key": (0.75, 1.0, 0.62),
    "glow_moss": (0.55, 1.0, 1.6),
    "cave_key": (0.78, 0.92, 1.12),
    "journal_diary": (0.85, 0.62, 0.7),
    "journal_survival": (0.72, 0.9, 0.48),
    "deep_cave_key": (0.82, 0.74, 0.68),
    "mine_key": (1.05, 0.72, 0.5),
}
# 직접 손본 도트 아이템 (#96): 처음 넣은 매끈한 256px 아이콘(초원 재료 3개 + 초원 징표)이 다른 도트 아이템과 그림체가 달라
# 팩 그림을 고쳐 쓰거나(색 바꾸기·반짝임) 팩과 같은 색·외곽선으로 그림. 함수는 아래 build_item_* (copy_relics_and_items에서 저장)
ITEM_BUILDERS = ("hard_cover", "shiny_ink", "sparkle_dust", "keepsake_meadow")

# 동료 (#77, 1.1 메아리 정글): companionId → 팩 캐릭터 폴더. 얼굴(Faceset) → Companions/{id}.png, 걷기 시트 → Companions/{id}_sheet.png
# 메일함 (#275): 메일 목록의 봉투 (안 읽음 = 봉인된 편지) — 팩 그림 그대로 Art/Event로
EVENT_ART = {
    "letter": "Items/Other/Letter.png",
}


def copy_event_art(pack_root=DEFAULT_PACK):
    folder = os.path.join(PROJECT, "Assets", "Resources", "Art", "Event")
    os.makedirs(folder, exist_ok=True)
    for name, rel in EVENT_ART.items():
        save_if_changed(Image.open(os.path.join(pack_root, rel)).convert("RGBA"), os.path.join(folder, name + ".png"))
    print("event art", len(EVENT_ART), "->", folder)


# 비밀의 숲 황금 너구리 (#292): 걷기 시트(4방향 × 4장, 주인공과 같은 배치) · 도는 동전(10px × 4장) → Field/
FIELD_EXTRAS = {
    "gold_raccoon": "Actor/Monsters/GoldRacoon/SpriteSheet.png",
    "coin_spin": "Items/Treasure/Coin2.png",
}


def copy_field_extras(pack_root=DEFAULT_PACK):
    folder = os.path.join(OUT, "Field")
    os.makedirs(folder, exist_ok=True)
    for name, rel in FIELD_EXTRAS.items():
        save_if_changed(Image.open(os.path.join(pack_root, rel)).convert("RGBA"), os.path.join(folder, name + ".png"))
    print("field extras", len(FIELD_EXTRAS), "->", folder)


COMPANIONS = {
    "ara": "Actor/Characters/Cavegirl",  # 아라 — 유적에 갇혀 고대 단어를 지키던 정글 소녀
}


def copy_companions(pack_root=DEFAULT_PACK):
    folder = os.path.join(OUT, "Companions")
    os.makedirs(folder, exist_ok=True)
    for companion_id, rel in COMPANIONS.items():
        shutil.copyfile(os.path.join(pack_root, rel, "Faceset.png"), os.path.join(folder, companion_id + ".png"))
        shutil.copyfile(os.path.join(pack_root, rel, "SpriteSheet.png"), os.path.join(folder, companion_id + "_sheet.png"))
    print("companions", len(COMPANIONS), "->", folder)


# 주인공 모습 (#124 사용자: 처음에 8명 중에서 고름 — 모습만 다름): lookId → 팩 캐릭터 폴더.
# 걷기 시트 → Player/{id}_sheet.png, 얼굴(Faceset) → Player/{id}_face.png. 순서·이름표는 hero.asset의 looks
# 말을 잃어 가는 사람들 (#209, GDD 9-10): Art/NinjaAdventure/Npcs/{npcId}.png
NPC_SHEETS = {
    "npc_chief": "Actor/Characters/Master/SpriteSheet.png",
    "npc_elder": "Actor/Characters/OldMan2/SpriteSheet.png",  # #225 사용자: OldMan은 아저씨 같음 → 하얀 수염 할아버지
    "npc_child": "Actor/Characters/EggBoy/SpriteSheet.png",
    "npc_librarian": "Actor/Characters/Monk/SpriteSheet.png",
    "npc_woodcutter": "Actor/Characters/ManGreen/SpriteSheet.png",
    "npc_pilgrim": "Actor/Characters/Shaman/SpriteSheet.png",
    "npc_miner": "Actor/Characters/Caveman/SpriteSheet.png",
    "npc_old_miner": "Actor/Characters/OldMan/SpriteSheet.png",  # 깊은 동굴 뿌리 쉼터의 늙은 광부 (#310)
    "npc_mule": "Actor/Animals/Donkey/SpriteSheeGreySide.png",  # 23×16 두 장
    "npc_frog": "Actor/Animals/Frog/SpriteSheet.png",           # 16×16 두 장
    # 상점 가판대 안의 상인 (#210)
    "npc_merchant_meadow": "Actor/Characters/Woman/SpriteSheet.png",
    "npc_merchant_forest": "Actor/Characters/OldMan3/SpriteSheet.png",
    "npc_merchant_jungle": "Actor/Characters/Monkey/SpriteSheet.png",
    # 힐끔해골 (#281 — 의학 용어 확인문제를 내는 해골, 보스를 이긴 자리 옆): 몸 시트 + 문제 창 얼굴
    "exam_skull": "Actor/Characters/Skeleton/SpriteSheet.png",
    "exam_skull_face": "Actor/Characters/Skeleton/Faceset.png",
}

HERO_LOOKS = {
    "boy": "Actor/Characters/Boy",               # 소년 (1.0부터의 주인공)
    "eskimo": "Actor/Characters/Eskimo",         # 에스키모
    "villager": "Actor/Characters/Villager",     # 마을 아이
    "princess": "Actor/Characters/Princess",     # 공주
    "hunter": "Actor/Characters/Hunter",         # 사냥꾼
    "sorcerer": "Actor/Characters/SorcererOrange",  # 마법사
    "knight": "Actor/Characters/Knight",         # 기사
    "villager4": "Actor/Characters/Villager4",   # 시골 소년
}


def copy_hero_looks(pack_root=DEFAULT_PACK):
    folder = os.path.join(OUT, "Player")
    os.makedirs(folder, exist_ok=True)
    npc_folder = os.path.join(os.path.dirname(folder), "Npcs")
    os.makedirs(npc_folder, exist_ok=True)
    for npc_id, rel in NPC_SHEETS.items():
        shutil.copyfile(os.path.join(pack_root, rel), os.path.join(npc_folder, npc_id + ".png"))
    for look_id, rel in HERO_LOOKS.items():
        shutil.copyfile(os.path.join(pack_root, rel, "SpriteSheet.png"), os.path.join(folder, look_id + "_sheet.png"))
        shutil.copyfile(os.path.join(pack_root, rel, "Faceset.png"), os.path.join(folder, look_id + "_face.png"))
    print("hero looks", len(HERO_LOOKS), "->", folder)


# 소리: 파일 이름 = 게임 코드의 이름(Music·Sfx 열거형을 소문자로)
MUSIC = {
    "title": "Audio/Musics/1 - Adventure Begin.ogg",
    "meadow": "Audio/Musics/5 - Peaceful.ogg",
    "library": "Audio/Musics/13 - Mystical.ogg",
    "battle": "Audio/Musics/17 - Fight.ogg",
    "boss": "Audio/Musics/28 - Tension.ogg",
    "forest": "Audio/Musics/11 - Clearing.ogg",
    "jungle": "Audio/Musics/30 - Ruins.ogg",  # 1.1 메아리 정글 (#80) — 고대 유적이 있는 정글
    "cave": "Audio/Musics/2 - The Cave.ogg",  # 1.2 어두운 밀림 동굴 (#115)
    # #133 사용자: 입장 영상은 이야기를 보여 주니 따로 · 캐릭터 고르기는 신나게. 사용자가 찾은 곡은 Audio/Licensed/{이름}에 두면 먼저 쓰임
    "intro": "Audio/Musics/6 - Story.ogg",          # 입장 영상 (임시 — 사용자가 곡을 찾는 중)
    "heroselect": "Audio/Musics/20 - Good Time.ogg",  # 캐릭터 고르기
}
# preempt.wav(선제공격 '카칭')는 팩에 없어서 Tools/make_preempt_sfx.py가 만듦 (#147) — 이 표에 넣지 말 것
# skill*.wav(기술마다 다른 소리)는 팩 소리를 겹쳐 Tools/make_skill_sfx.py가 만듦 (#164) — 이 표에 넣지 말 것
SFX = {
    "click": "Audio/Sounds/Menu/Move2.wav",  # 가벼운 찰칵 (0.04초)
    "correct": "Audio/Sounds/Bonus/Bonus.wav",
    "wrong": "Audio/Sounds/Alert/Alert.wav",
    "hit": "Audio/Sounds/Hit & Impact/Hit1.wav",
    "critical": "Audio/Sounds/Hit & Impact/Impact.wav",
    "heal": "Audio/Sounds/Magic & Skill/Heal.wav",
    "shield": "Audio/Sounds/Magic & Skill/Magic1.wav",
    "fail": "Audio/Sounds/Menu/Cancel.wav",
    "faint": "Audio/Sounds/Hit & Impact/Hit5.wav",
    "encounter": "Audio/Sounds/Whoosh & Slash/Whoosh.wav",
    "victory": "Audio/Jingles/Success1.wav",
    "defeat": "Audio/Jingles/GameOver.wav",
    "levelup": "Audio/Jingles/LevelUp1.wav",
    "newword": "Audio/Sounds/Menu/Accept3.wav",  # 새 단어 발견 — 대신 쓰는 소리. 실제 게임은 Audio/Licensed/newword (Envato, 깃 제외, #66)
    "coin": "Audio/Sounds/Bonus/Coin.wav",
    "fountain": "Audio/Sounds/Magic & Skill/Heal2.wav",
    "evolvelight": "Audio/Sounds/Magic & Skill/Spirit.wav",
    "evolve": "Audio/Jingles/Secret1.wav",
    "dexcomplete": "Audio/Jingles/Success3.wav",
    "door": "Audio/Sounds/Whoosh & Slash/Whoosh2.wav",
    "gateopen": "Audio/Jingles/Secret3.wav",  # 보스를 물리쳐 새 길이 열릴 때 (#66: 예전 새 단어 징글 — 사용자 '길이 열릴 때 어울림')
    "combo": "Audio/Sounds/Bonus/PowerUp1.wav",  # 연속 정답 콤보 (단계마다 음높이를 올려 재생)
    "respawn": "Audio/Sounds/Magic & Skill/Heal3.wav",  # 지고 나서 시작 지점에서 빛과 함께 다시 일어남
    "flee": "Audio/Sounds/Jump & Bounce/Jump2.wav",  # 전투에서 도망침 (#53)
}
AUDIO_OUT = os.path.join(PROJECT, "Assets", "Resources", "Audio")

# 전투 효과: (시트, 프레임 수[, 첫 프레임[, "gray"]]). 프레임을 정사각형으로 맞춰 가로로 다시 붙인다 → 게임은 높이 = 한 칸 크기로 자름.
# "gray" = 회색조로 바꿔 저장 (가장 밝은 점 = 흰색) → 게임이 색을 곱해 입힌다 (흙먼지 = 밟은 바닥 색, FieldArt.DustColor)
FX = {
    "slash": ("FX/SlashFx/Slash/SpriteSheet.png", 4),          # 아군 공격
    "claw": ("FX/SlashFx/Claw/SpriteSheet.png", 4),            # 적 공격
    "explosion": ("FX/Elemental/Explosion/SpriteSheet.png", 9),  # 크리티컬
    "heal": ("FX/Magic/Circle/SpriteSheetSpark.png", 6),       # 회복
    "shield": ("FX/Magic/Shield/SpriteSheetBlue.png", 6),      # 보호막 · 막음
    "smoke": ("FX/Smoke/Smoke/SpriteSheet.png", 6),            # 쓰러짐
    "sparkle": ("FX/Magic/Spark/SpriteSheet.png", 10),         # 다시 일어날 때 반짝이 (필드)
    "dust": ("FX/Elemental/Explosion/SpriteSheet.png", 9, 6, "gray"),  # 달릴 때 뒤로 튀는 흙먼지 — 폭발의 마지막 3칸 (#51 사용자 지정), 색은 바닥 따라 (#53)
    # 기술마다 다른 효과 (#137, 표 = UI SkillLooks). 흰·밝은 그림은 게임에서 색을 입힘
    "thunder": ("FX/Elemental/Thunder/SpriteSheet.png", 8),        # 번개
    "water": ("FX/Elemental/Water/SpriteSheet.png", 11),           # 물 · 잉크(보라를 입힘)
    "plant": ("FX/Elemental/Plant/SpriteSheet.png", 8),            # 덩굴
    "rock": ("FX/Elemental/Rock/SpriteSheet.png", 14, 7),          # 돌이 부서짐 (뒤쪽 7칸)
    "rockfly": ("FX/Projectile/SpriteSheetRock.png", 4),           # 날아가는 돌
    "boost": ("FX/Magic/Boost/SpriteSheet.png", 8),                # 반짝이 (빛·글자)
    "ring": ("FX/Magic/Circle/SpriteSheetWhite.png", 4),           # 흰 고리 (소리·메아리)
    "circle": ("FX/Magic/Circle/SpriteSheetSpark2.png", 5),        # 마법진 (회복 발밑·시전)
    "shieldgold": ("FX/Magic/Shield/SpriteSheetYellow.png", 6),    # 금빛 방패 (책·필통)
    "spirit": ("FX/Magic/Spirit/SpriteSheet.png", 5),              # 소용돌이 (모래시계·뒤죽박죽)
    "slashcurved": ("FX/SlashFx/SlashCurved/SpriteSheet.png", 4),  # 휘감는 줄 (혀·꼬리·형광펜)
    "slashdouble": ("FX/SlashFx/SlashDouble/SpriteSheet.png", 4),  # 크게 덮침 (방망이)
    "clawdouble": ("FX/SlashFx/ClawDouble/SpriteSheet.png", 4),    # 적의 할퀴기
    "smokering": ("FX/Smoke/SmokeCircular/SpriteSheet.png", 8),    # 포자·안개
    "waterpillar": ("FX/Elemental/WaterPillar/SpriteSheet.png", 9),  # 물로 회복
    "leaf": ("FX/Particle/Leaf.png", 6),                           # 잎 알갱이 (칸마다 모양이 다름 — 회복 때 솟음)
    "spark": ("FX/Particle/Spark.png", 7),                         # 빛 알갱이
}


# 타이틀 배경 (Figma '타이틀 (#27)'): 초원 타일로 그린 14×24칸 풍경 — 위는 숲, 가운데 길이 넓어진 공터(주인공 자리),
# 오른쪽 위 호수, 아래 강과 풀숲. 길·물은 자동 테두리. Title/title_scene.png (16px = 1칸, 게임이 화면을 덮게 키움)
TITLE_SCENE = [
    "##############",
    "#####::#######",
    "###::::::#####",
    "##::,,,:::~~##",
    "#::,,,,::~~~~#",
    "#::,,,:.:~~~~#",
    "##:::::.:~~~~#",
    "###::::.:::~##",
    "##,,::..:::::#",
    "#,,,::.::,,,:#",
    "#,,::..::,,,,#",
    "#:::...:::,,:#",
    "##::.....::::#",
    "#:::.....:::##",
    "#::...:...::::",
    "::...:::...:::",
    ":::.::,,::..::",
    "~~~.~~~~~~~.~~",
    "~~~.~~~~~~~.~~",
    "::,.,,,::,,.::",
    ":,,.,,,::,,.,:",
    "##,.,##::##.##",
    "###.#####::.##",
    "###.######:.##",
]


def build_title_scene():
    tiles = os.path.join(OUT, "Tiles")
    floor = Image.open(os.path.join(tiles, "Meadow_Floor_auto.png")).convert("RGBA")
    water = Image.open(os.path.join(tiles, "Meadow_Water_auto.png")).convert("RGBA")
    plain = {k: Image.open(os.path.join(tiles, f"Meadow_{v}.png")).convert("RGBA")
             for k, v in ((":", "Lawn"), (",", "Grass"), ("#", "Wall"))}
    h, w = len(TITLE_SCENE), len(TITLE_SCENE[0])
    dirs = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)]
    img = Image.new("RGBA", (w * 16, h * 16))
    for y in range(h):
        for x in range(w):
            ch = TITLE_SCENE[y][x]
            if ch in ".~":
                mask = 0
                for i, (dx, dy) in enumerate(dirs):
                    nx, ny = x + dx, y + dy
                    inside = 0 <= nx < w and 0 <= ny < h
                    if (inside and TITLE_SCENE[ny][nx] == ch) or not inside:
                        mask |= 1 << i
                mask = auto_normalize(mask)
                atlas = floor if ch == "." else water
                t = atlas.crop(((mask % 16) * 16, (mask // 16) * 16, (mask % 16) * 16 + 16, (mask // 16) * 16 + 16))
            else:
                t = plain[ch]
            img.alpha_composite(t, (x * 16, y * 16))
    folder = os.path.join(OUT, "Title")
    os.makedirs(folder, exist_ok=True)
    img.save(os.path.join(folder, "title_scene.png"))
    print("title scene ->", folder)



# 수련용 허수아비 (#44): 팩 TilesetElement의 (15,0) 칸 허수아비 (16×16)
SCARECROW = ("Backgrounds/Tilesets/TilesetElement.png", 15, 0)


def build_scarecrow(pack_root=DEFAULT_PACK):
    rel, col, row = SCARECROW
    sheet = Image.open(os.path.join(pack_root, rel)).convert("RGBA")
    sheet.crop((col * 16, row * 16, col * 16 + 16, row * 16 + 16)).save(os.path.join(OUT, "Monsters", "training_scarecrow.png"))
    print("monster training_scarecrow <-", rel, (col, row))


# 말풍선 (#46): 주인공 머리 위 말풍선 — 팩 Ui/Dialog/DialogInfo(20×16 4칸: 빈 풍선 · . · .. · ...) 그대로,
# 느낌표는 Emote 22(빨간 !)의 살구색 풍선을 DialogInfo와 같은 흰색으로 바꿔서
def build_bubbles(pack_root=DEFAULT_PACK):
    folder = os.path.join(OUT, "Ui")
    os.makedirs(folder, exist_ok=True)
    shutil.copyfile(os.path.join(pack_root, "Ui", "Dialog", "DialogInfo.png"), os.path.join(folder, "bubble.png"))
    emote = Image.open(os.path.join(pack_root, "Ui", "Emote", "emote22.png")).convert("RGBA")
    px = emote.load()
    for y in range(emote.height):
        for x in range(emote.width):
            if px[x, y] == (252, 226, 202, 255):
                px[x, y] = (255, 255, 255, 255)
    emote.save(os.path.join(folder, "bubble_exclaim.png"))
    # 안내 화살표 (#61 GuideHints): 아래를 가리키는 흰 화살표 13×13
    shutil.copyfile(os.path.join(pack_root, "Ui", "Arrow.png"), os.path.join(folder, "arrow.png"))
    print("bubbles + arrow ->", folder)


def build_fx(pack):
    folder = os.path.join(OUT, "Fx")
    os.makedirs(folder, exist_ok=True)
    for name, spec in FX.items():
        rel, count = spec[0], spec[1]
        first = spec[2] if len(spec) > 2 else 0  # 시트의 앞쪽 프레임을 건너뛸 때
        sheet = pack.image(rel)
        fw, fh = sheet.width // count, sheet.height
        size = max(fw, fh)
        used = count - first
        strip = Image.new("RGBA", (size * used, size), (0, 0, 0, 0))
        for i in range(used):
            frame = sheet.crop(((first + i) * fw, 0, (first + i) * fw + fw, fh))
            strip.alpha_composite(frame, (i * size + (size - fw) // 2, (size - fh) // 2))
        if len(spec) > 3 and spec[3] == "gray":
            strip = to_gray(strip)
        strip.save(os.path.join(folder, name + ".png"))
    print("fx", len(FX), "->", folder)


# 밝기만 남긴 흰~회색 그림 (가장 밝은 점이 흰색). 투명도는 그대로
def to_gray(image):
    pixels = image.load()
    w, h = image.size
    lum = lambda r, g, b: 0.299 * r + 0.587 * g + 0.114 * b
    brightest = max((lum(*pixels[x, y][:3]) for x in range(w) for y in range(h) if pixels[x, y][3] > 0), default=255) or 255
    out = Image.new("RGBA", image.size, (0, 0, 0, 0))
    dst = out.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = pixels[x, y]
            if a:
                v = min(255, round(255 * lum(r, g, b) / brightest))
                dst[x, y] = (v, v, v, a)
    return out


def copy_audio(pack):
    for folder, table in (("Music", MUSIC), ("Sfx", SFX)):
        os.makedirs(os.path.join(AUDIO_OUT, folder), exist_ok=True)
        for name, rel in table.items():
            ext = os.path.splitext(rel)[1]
            shutil.copyfile(os.path.join(pack, rel), os.path.join(AUDIO_OUT, folder, name + ext))
    print("audio", len(MUSIC), "music +", len(SFX), "sfx ->", AUDIO_OUT)

TILESETS = "Backgrounds/Tilesets/"


def crop_front(src, size, dst, mul=None, clear_rows=()):
    sheet = Image.open(src).convert("RGBA")
    front = sheet.crop((0, 0, size, size))
    for y in clear_rows:
        for x in range(size):
            front.putpixel((x, y), (0, 0, 0, 0))
    save_if_changed(tint(front, mul) if mul else front, dst)


# ------------------------------------------------------------------ 필드 타일
# 맵 글자 한 칸 = 16×16 한 장. 바닥 위에 물건을 겹쳐 그린 결과를 Tiles/{테마}_{종류}[_done].png 로 저장
# (_done: 연 보물상자, 쓰러뜨린 보스 자리). 보스는 그림이 커서 3·4배(48·64px) 타일로 만든다
# 출입구: Door_locked = 보스를 물리쳐야 열리는 막힌 길, Door_{도착 테마} = 그 지역으로 가는 출입구만 다른 그림

class Pack:
    def __init__(self, root):
        self.root = root
        self.cache = {}

    def image(self, rel):
        if rel not in self.cache:
            self.cache[rel] = Image.open(os.path.join(self.root, rel)).convert("RGBA")
        return self.cache[rel]

    def tile(self, sheet, col, row):
        return self.image(TILESETS + sheet).crop((col * 16, row * 16, col * 16 + 16, row * 16 + 16))

    def frame(self, rel, index, width, height=None):
        img = self.image(rel)
        height = height or img.height
        return img.crop((index * width, 0, index * width + width, height))


def over(base, top, scale=1):
    """base(16×16) 위에 top을 가운데·아래 맞춰 겹친다. scale>1이면 바닥을 키워서(도트 유지) 큰 그림을 올린다"""
    out = base.resize((16 * scale, 16 * scale), Image.NEAREST) if scale > 1 else base.copy()
    x = (out.width - top.width) // 2
    y = max(0, out.height - top.height - (1 if top.height < out.height else 0))
    out.alpha_composite(top, (x, y) if top.height < out.height else (x, (out.height - top.height) // 2))
    return out


def ink(tile):
    """물 타일을 어두운 잉크색으로 다시 칠한다 (서고의 잉크 웅덩이)"""
    dark, light = (26, 20, 52), (110, 86, 150)
    out = tile.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            t = (r + g + b) / (3 * 255)
            px[x, y] = tuple(int(dark[i] + (light[i] - dark[i]) * t) for i in range(3)) + (a,)
    return out


def tint(tile, mul):
    """색을 채널별로 곱해 어둡게·물들인다 (숲의 짙은 나무·늪)"""
    out = tile.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            px[x, y] = (min(255, int(r * mul[0])), min(255, int(g * mul[1])), min(255, int(b * mul[2])), a)
    return out


def shade_top(tile, rows, mul):
    """윗부분 몇 줄을 어둡게(mul<1: 나무 그늘이 드리운 숲길 입구) 또는 밝게(mul>1: 햇빛 드는 출구)"""
    out = tile.copy()
    px = out.load()
    for y in range(rows):
        k = mul + (1 - mul) * y / rows
        for x in range(out.width):
            r, g, b, a = px[x, y]
            px[x, y] = (min(255, int(r * k)), min(255, int(g * k)), min(255, int(b * k)), a)
    return out


# ------------------------------------------------------------------ 자동 테두리 (길·물가)
# 팩의 바닥·물 블록(11×5칸)은 47가지 이음 모양 조각이 같은 배치로 들어 있다 (3×3 덩어리, 1칸 폭 세로·가로, 한 칸짜리, 안쪽 모서리 조각들).
# 흙길(연두) 블록의 조각마다 8방향(위·오른위·오른·오른아래·아래·왼아래·왼·왼위)이 흙인지 픽셀로 읽어 '방향표'를 만들고,
# 같은 배치의 다른 블록(진초록 흙길, 물가)에도 그대로 쓴다. 이웃 마스크 256가지 → 조각을 골라 16×16칸 아틀라스
# Tiles/{테마}_{종류}_auto.png 로 저장 → 게임(FieldArt.AutoTile)이 맵 글자의 이웃 모양으로 칸을 고른다
AUTO_REGIONS = [(6, 0, 9, 2), (13, 0, 15, 2), (13, 6, 15, 9), (13, 13, 15, 15),
                (6, 13, 9, 15), (0, 13, 2, 15), (0, 6, 2, 9), (0, 0, 2, 2)]  # 위 오른위 오른 오른아래 아래 왼아래 왼 왼위
AUTO_N, AUTO_NE, AUTO_E, AUTO_SE, AUTO_S, AUTO_SW, AUTO_W, AUTO_NW = (1 << i for i in range(8))


def auto_normalize(mask):
    """모서리는 맞닿은 두 변이 모두 이어질 때만 센다 (게임의 FieldAutotile.Normalize와 같은 규칙)"""
    for corner, a, b in ((AUTO_NE, AUTO_N, AUTO_E), (AUTO_SE, AUTO_S, AUTO_E),
                         (AUTO_SW, AUTO_S, AUTO_W), (AUTO_NW, AUTO_N, AUTO_W)):
        if not (mask & a and mask & b):
            mask &= ~corner
    return mask


def auto_template(pack):
    floor = pack.image(TILESETS + "TilesetFloor.png")

    def is_dirt(px):
        r, g, b, a = px
        return a > 0 and r > g + 25 and r > 110

    template = []
    cells = [(c, r) for r in range(4) for c in range(11)] + [(c, 4) for c in range(4, 11)]
    for c, r in cells:
        t = floor.crop((c * 16, (7 + r) * 16, c * 16 + 16, (8 + r) * 16))
        if t.getbbox() is None:
            continue
        px = t.load()
        sig = 0
        for bit, (x0, y0, x1, y1) in enumerate(AUTO_REGIONS):
            area = [(x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1)]
            if sum(1 for xy in area if is_dirt(px[xy])) * 2 >= len(area):
                sig |= 1 << bit
        template.append(((c, r), auto_normalize(sig)))
    return template


def auto_atlas(pack, template, sheet, col0, row0, recolor=None):
    img = pack.image(TILESETS + sheet)

    def cost(mask, sig):
        diff = mask ^ sig
        edges = bin(diff & (AUTO_N | AUTO_E | AUTO_S | AUTO_W)).count("1")
        return edges * 4 + bin(diff).count("1") - edges

    out = Image.new("RGBA", (256, 256))
    for mask in range(256):
        m = auto_normalize(mask)
        (c, r), _ = min(template, key=lambda e: cost(m, e[1]))
        t = img.crop(((col0 + c) * 16, (row0 + r) * 16, (col0 + c + 1) * 16, (row0 + r + 1) * 16))
        if recolor:
            t = recolor(t)
        out.alpha_composite(t, ((mask % 16) * 16, (mask // 16) * 16))
    return out


MEADOW_BUSH_TINT = (0.66, 0.8, 0.6)


def shade_wall_atlas(pack, template, col0, row0, tree, dark, light):
    """초원 덤불·숲 나무 벽 (#100 사용자: 덤불 칸 바탕이 잔디와 같은 색이라 벽·땅이 헷갈리고 바닥이 네모로 갈라져 보임 · #141 숲도 초원처럼):
    흙길 조각(TilesetFloor col0,row0)의 흙을 짙은 그늘 풀로 칠하면 '그늘진 덤불숲 + 땅으로 번지는 둥근 풀 테두리'가 된다. 칸마다 나무를 위에"""

    def shade(t):
        out = t.copy()
        px = out.load()
        for y in range(out.height):
            for x in range(out.width):
                r, g, b, a = px[x, y]
                if a and r > g + 25 and r > 110:  # 흙 → 그늘 풀 (밝기 유지)
                    k = (r + g + b) / 765
                    px[x, y] = tuple(int(dark[i] + (light[i] - dark[i]) * k) for i in range(3)) + (a,)
        return out

    atlas = auto_atlas(pack, template, "TilesetFloor.png", col0, row0, shade)
    for mask in range(256):
        box = ((mask % 16) * 16, (mask // 16) * 16, (mask % 16) * 16 + 16, (mask // 16) * 16 + 16)
        cell = atlas.crop(box)
        cell.alpha_composite(tree)
        atlas.paste(cell, box[:2])
    return atlas


def meadow_grass_atlas(pack, lawn, base, blades):
    """초원 풀숲 자동 테두리 (#102 사용자가 빨간 선으로 표시): 덩어리 안쪽은 지금처럼 짙은 바탕(풀 사이 그늘),
    풀숲이 아닌 쪽 3px 안에서는 풀잎이 아닌 곳을 잔디로 지우고 풀잎 둘레에 검은 외곽선. 아래가 열려 있으면 밑 2줄을 비워 둥근 밑변"""
    outline = (20, 27, 27, 255)
    bp, bs = blades.load(), base.load()

    def cell(mask, band=3):
        blade = [[bp[x, y][3] > 0 for x in range(16)] for y in range(16)]
        if not mask & AUTO_S:
            for y in (14, 15):
                for x in range(16):
                    blade[y][x] = False
            for x in (0, 1, 14, 15):
                blade[13][x] = False

        def open_near(x, y):
            return ((not mask & AUTO_N and y < band) or (not mask & AUTO_S and y > 15 - band)
                    or (not mask & AUTO_W and x < band) or (not mask & AUTO_E and x > 15 - band)
                    or (not mask & AUTO_NE and x > 15 - band and y < band) or (not mask & AUTO_SE and x > 15 - band and y > 15 - band)
                    or (not mask & AUTO_SW and x < band and y > 15 - band) or (not mask & AUTO_NW and x < band and y < band))
        keep = [[blade[y][x] or not open_near(x, y) for x in range(16)] for y in range(16)]
        # 위 칸도 풀숲이면 풀 그림을 8px 위로 올려 한 번 더 깔아 풀잎 위쪽 빈틈을 메운다 (#103 사용자: 덜 따진 느낌 — 빈틈 없게)
        under = base.copy()
        if mask & AUTO_N:
            back = Image.new("RGBA", (16, 16))
            back.alpha_composite(blades, (0, -8))
            under.alpha_composite(back)
        up = under.load()
        out = lawn.copy()
        op = out.load()
        for y in range(16):
            for x in range(16):
                if keep[y][x]:
                    op[x, y] = bp[x, y] if blade[y][x] else up[x, y]
        for y in range(16):
            for x in range(16):
                if not keep[y][x] and any(0 <= x + dx < 16 and 0 <= y + dy < 16 and keep[y + dy][x + dx]
                                          for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    op[x, y] = outline
        return out

    atlas = Image.new("RGBA", (256, 256))
    for mask in range(256):
        atlas.paste(cell(auto_normalize(mask)), ((mask % 16) * 16, (mask // 16) * 16))
    return atlas


def library_ink_rim(t, stone):
    """초원 호수 물가 조각 → 서고 잉크 웅덩이: 물은 잉크색, 물가(풀·흙)는 그 자리 돌바닥, 물에 닿은 한 줄만 젖은 돌(어둡게) — #98"""
    px, sp = t.load(), stone.load()
    w, h = t.size
    water = [[px[x, y][3] > 0 and px[x, y][2] > px[x, y][0] + 40 for x in range(w)] for y in range(h)]
    out = Image.new("RGBA", t.size)
    op = out.load()
    dark, light = (26, 20, 52), (110, 86, 150)
    for y in range(h):
        for x in range(w):
            if water[y][x]:
                r, g, b, _ = px[x, y]
                k = (r + g + b) / 765
                op[x, y] = tuple(int(dark[i] + (light[i] - dark[i]) * k) for i in range(3)) + (255,)
            else:
                s = sp[x, y]
                wet = any(0 <= x + dx < w and 0 <= y + dy < h and water[y + dy][x + dx]
                          for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                op[x, y] = (int(s[0] * 0.55), int(s[1] * 0.5), int(s[2] * 0.6), 255) if wet else (s[0], s[1], s[2], 255)
    return out


def forest_water(t):
    """연두 물가를 숲의 진초록으로, 물은 초록빛 늪으로"""
    out = t.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if b > r + 50:  # 물
                px[x, y] = (int(r * 0.55), int(g * 0.85), int(b * 0.7), a)
            elif g > r and g > b + 30:  # 연두 풀 → 이끼색
                px[x, y] = (int(r * 0.62), int(g * 0.82), int(b * 0.8), a)
    return out


def pond_on(base, pond):
    """작은 연못 그림에서 둘레 모래를 지우고 바닥 위에 올린다 (회복의 샘)"""
    cut = pond.copy()
    px = cut.load()
    for y in range(cut.height):
        for x in range(cut.width):
            r, g, b, a = px[x, y]
            if r > 200 and g > 120 and b < 150:  # 주황 모래
                px[x, y] = (0, 0, 0, 0)
    return over(base, cut)


_HEX = lambda h: tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)
_OUTLINE, _WHITE = _HEX("#141b1b"), _HEX("#f2eaf1")  # 팩 아이템 외곽선·흰색


def _swap(img, mapping):
    """정확히 같은 색만 바꾼다 (팩 그림의 몇 안 되는 색을 다른 팩 색으로)"""
    mapping = {_HEX(k)[:3]: _HEX(v) for k, v in mapping.items()}
    out = img.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            if px[x, y][3] and px[x, y][:3] in mapping:
                px[x, y] = mapping[px[x, y][:3]]
    return out


def _on16(img, dx=0, dy=0):
    canvas = Image.new("RGBA", (16, 16))
    canvas.alpha_composite(img, ((16 - img.width) // 2 + dx, (16 - img.height) // 2 + dy))
    return canvas


def _sparkle(img, x, y, big=True):
    """흰 점 + 금빛 십자 반짝임"""
    px = img.load()
    for a, b, c in [(x, y, _WHITE)] + ([(x - 1, y, None), (x + 1, y, None), (x, y - 1, None), (x, y + 1, None)] if big else []):
        if 0 <= a < 16 and 0 <= b < 16:
            px[a, b] = c or _HEX("#f1c471")
    return img


def build_item_hard_cover(pack):
    """단단한 표지: 팩 책을 가죽 갈색으로 (성유물 '책'은 주황 그대로라 구별됨)"""
    book = Image.open(os.path.join(pack, "Items/Object/Book.png")).convert("RGBA")
    return _swap(book, {"#ff8b62": "#b0663f", "#e66a3a": "#7c4030", "#abc2bc": "#d9c9a8"})


def build_item_shiny_ink(pack):
    """반짝 잉크: 팩 물병 안을 남색 잉크로 채우고 반짝임"""
    pot = Image.open(os.path.join(pack, "Items/Potion/WaterPot.png")).convert("RGBA")
    pot = _swap(pot, {"#79b8ce": "#3a4aa8", "#8feff1": "#7a90e8"})
    px = pot.load()
    for y in (4, 5):
        for x in range(2, 7):
            if px[x, y][3] == 0:
                px[x, y] = _HEX("#2b3580")
    return _sparkle(_on16(pot, -1, 1), 12, 3)


def build_item_sparkle_dust(pack):
    """반짝 가루: 팩 주머니를 모래빛으로 + 금빛 반짝임 두 개"""
    bag = Image.open(os.path.join(pack, "Items/Object/Bag.png")).convert("RGBA")
    bag = _swap(bag, {"#e66a3a": "#e8b35e", "#965340": "#a0683a"})
    return _sparkle(_sparkle(_on16(bag, 0, 1), 13, 2), 2, 3, big=False)


def build_item_keepsake_meadow(pack):
    """네잎클로버 책갈피 (초원 도감 완성 징표): 팩에 클로버가 없어 팩 풀잎 색(Grass·TeaLeaf)과 외곽선으로 그림 — 동그란 잎 네 장 + 줄기"""
    img = Image.new("RGBA", (16, 16))
    px = img.load()
    dark, mid, light = _HEX("#56864c"), _HEX("#74a334"), _HEX("#adbc3a")
    radius, centers = 2.6, [(4.9, 4.9), (10.1, 4.9), (4.9, 10.1), (10.1, 10.1)]
    leaf = {}
    for y in range(16):
        for x in range(16):
            for cx, cy in centers:
                dx, dy = x + 0.5 - cx, y + 0.5 - cy
                if dx * dx + dy * dy <= radius * radius and (x, y) not in leaf:
                    t = (dx + dy) / (2 * radius)  # 왼위 밝게 → 오른아래 어둡게
                    leaf[(x, y)] = light if t < -0.25 else (dark if t > 0.3 else mid)
    for (x, y), c in leaf.items():
        px[x, y] = c
    for x in range(16):  # 잎마다 외곽선 (잎 사이에도 → 네 장이 또렷)
        for y in range(16):
            if (x, y) not in leaf and any((x + a, y + b) in leaf for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                px[x, y] = _OUTLINE
    px[7, 7] = px[8, 8] = dark
    for x, y in ((12, 12), (13, 13), (13, 14)):  # 줄기
        px[x, y] = dark
        for a, b in ((1, 0), (0, 1), (-1, 0)):
            if 0 <= x + a < 16 and 0 <= y + b < 16 and px[x + a, y + b][3] == 0:
                px[x + a, y + b] = _OUTLINE
    return img


def copy_relics_and_items(pack):
    for folder in ("Relics", "Items"):
        os.makedirs(os.path.join(OUT, folder), exist_ok=True)
    for relic_id, (rel, size) in RELICS.items():
        dst = os.path.join(OUT, "Relics", relic_id + ".png")
        if size:
            crop_front(os.path.join(pack, rel), size, dst)
        elif relic_id in RELIC_TINTS:
            save_if_changed(tint(Image.open(os.path.join(pack, rel)).convert("RGBA"), RELIC_TINTS[relic_id]), dst)
        else:
            shutil.copyfile(os.path.join(pack, rel), dst)
    art = Pack(pack)
    for relic_id, (sheet, col, row) in RELIC_TILES.items():
        save_if_changed(art.tile(sheet, col, row), os.path.join(OUT, "Relics", relic_id + ".png"))
    for item_id, rel in ITEMS.items():
        dst = os.path.join(OUT, "Items", item_id + ".png")
        if item_id in ITEM_TINTS:
            save_if_changed(tint(Image.open(os.path.join(pack, rel)).convert("RGBA"), ITEM_TINTS[item_id]), dst)
        else:
            shutil.copyfile(os.path.join(pack, rel), dst)
    for item_id in ITEM_BUILDERS:
        save_if_changed(globals()["build_item_" + item_id](pack), os.path.join(OUT, "Items", item_id + ".png"))
    print("relics", len(RELICS) + len(RELIC_TILES), "+ items", len(ITEMS) + len(ITEM_BUILDERS), "->", OUT)


def save_if_changed(img, path):
    """픽셀이 같으면 다시 쓰지 않는다 (PNG를 다시 저장하면 바이트가 달라져 LFS 파일이 괜히 바뀜)"""
    if os.path.exists(path):
        old = Image.open(path).convert("RGBA")
        if old.size == img.size and old.tobytes() == img.convert("RGBA").tobytes():
            return
    img.save(path)


def build_tiles(pack):
    boss = pack.frame("Actor/Boss/GiantSpirit/Idle.png", 0, 50).crop((1, 1, 49, 49))
    raccoon = pack.frame("Actor/Boss/GiantRacoon/Idle.png", 0, 60)
    raccoon = raccoon.crop(raccoon.getbbox())
    brambles = pack.tile("TilesetNature.png", 4, 9)  # 엉킨 마른 덤불 = 막힌 길
    book = pack.image("Items/Object/Book.png")
    big_chest = [pack.frame("Items/Treasure/BigTreasureChest.png", i, 16) for i in range(2)]
    small_chest = [pack.frame("Items/Treasure/LittleTreasureChest.png", i, 16) for i in range(2)]
    gem = pack.tile("TilesetNature.png", 2, 15)
    stall = pack.tile("TilesetElement.png", 14, 0)
    pedestal = pack.tile("TilesetDungeon.png", 2, 3)  # 가운데가 빈 돌 받침 = 사전 받침대 (#45)
    keyhole = [pack.tile("TilesetDungeon.png", 0, 0), pack.tile("TilesetDungeon.png", 1, 0)]  # 열쇠 구멍 블록 = 보스 방 문 (#76)
    gold_key = pack.image("Items/Treasure/GoldKey.png")
    silver_key = pack.image("Items/Treasure/SilverKey.png")

    def lectern(base, with_book):
        """받침대를 2배로(도트 유지) 깔고, 사전이 놓였으면 책(원래 크기)을 위에 올린다 → 32×32 한 칸"""
        out = base.resize((32, 32), Image.NEAREST)
        out.alpha_composite(pedestal.resize((32, 32), Image.NEAREST), (0, 0))
        if with_book:
            out.alpha_composite(book, (8, 1))
        return out

    def key_stand(base, key):
        """사전 받침대와 같은 돌 받침 위에 열쇠(2배)를 올린다 (#76) — 가져가면 빈 받침대(Key_done)"""
        out = lectern(base, False)
        big = key.resize((key.width * 2, key.height * 2), Image.NEAREST)
        out.alpha_composite(big, ((32 - big.width) // 2, 3))
        return out

    themes = {}
    autos = {}
    template = auto_template(pack)
    pond = pack.tile("TilesetWater.png", 3, 3)
    # 초원: 흙길(연두 풀 테두리 — 자동), 짧은 잔디, 진한 풀숲(긴 풀잎), 덤불 벽, 물가(자동), 굴 입구, 작은 연못(회복의 샘).
    # 상자·제단·상점·보스는 잔디 위 (길이 아닌 칸이라 길 테두리가 둘레를 감싼다)
    sand = pack.tile("TilesetFloor.png", 1, 1)
    lime = pack.tile("TilesetField.png", 1, 4)
    meadow_bush = tint(pack.tile("TilesetNature.png", 1, 10), MEADOW_BUSH_TINT)  # #100: 잔디(연두)보다 짙게 → 벽이 한눈에
    path = pack.tile("TilesetFloor.png", 1, 8)  # 흙길 가운데 조각
    themes["Meadow"] = {
        "Floor": path,
        "Lawn": lime,  # 짧은 잔디 (조우 없음)
        "Grass": over(pack.tile("TilesetField.png", 1, 7), pack.tile("TilesetNature.png", 7, 10)),
        "Wall": over(lime, meadow_bush),  # 자동 테두리(Meadow_Wall_auto)가 없을 때만
        "Water": pack.tile("TilesetWater.png", 1, 7),
        "Door": over(lime, pack.tile("TilesetNature.png", 7, 13)),
        "Door_locked": over(lime, brambles),
        "Door_Forest": shade_top(path, 9, 0.45),  # 그늘진 숲길 입구
        "Fountain": pond_on(lime, pond),
        "Chest": over(lime, big_chest[0]),
        "Chest_done": over(lime, big_chest[1]),
        "Altar": over(lime, gem),
        "Shop": over(lime, stall),
        "Boss": over(lime, boss, scale=3),
        "Boss_done": lime.copy(),  # 사전은 쉼터 받침대로 옮겨져 빈자리 (#45)
        "Lectern": lectern(lime, False),
        "Lectern_done": lectern(lime, True),
        "Gate": keyhole[0],
        "Gate_done": path,
        "Key": key_stand(lime, gold_key),
        "Key_done": lectern(lime, False),
    }
    autos["Meadow_Floor_auto"] = auto_atlas(pack, template, "TilesetFloor.png", 0, 7)
    autos["Meadow_Water_auto"] = auto_atlas(pack, template, "TilesetWater.png", 0, 6)
    autos["Meadow_Wall_auto"] = shade_wall_atlas(pack, template, 0, 7, meadow_bush, (47, 77, 44), (79, 125, 62))
    library_stone = pack.tile("Interior/TilesetInteriorFloor.png", 16, 13)
    autos["Library_Water_auto"] = auto_atlas(pack, template, "TilesetWater.png", 0, 6, lambda t: library_ink_rim(t, library_stone))
    # 초원 풀숲 테두리 따기 (#102 사용자: 풀숲 바탕이 네모라 어색 — 풀잎 모양대로 테두리를)
    autos["Meadow_Grass_auto"] = meadow_grass_atlas(pack, pack.tile("TilesetField.png", 1, 4), pack.tile("TilesetField.png", 1, 7),
                                                    pack.tile("TilesetNature.png", 7, 10))
    # 서고: 어두운 돌바닥(책장과 잘 구분되게), 책장 벽, 잉크 웅덩이, 나무 문,
    #       둥근 연못(회복의 샘 — 다른 지역과 같음, #218), 작은 트렁크. 풀숲 = 바닥에 흩어진 바랜 종이 조각
    # #98 다듬기 (사용자: 서고가 가장 아쉬움): 하얀 지그재그(흰 풀 그림)가 400칸 넘게 깔려 시끄럽던 것 → 양피지색으로 바랜 종이 조각 3가지,
    #     책장 3가지(_v1·_v2 — 게임이 칸 위치로 섞음), 열람실 카펫에 옅은 무늬, 잉크 웅덩이 물가 테두리(Library_Water_auto)
#     #101~103: 바랜 종이도 '가시밭길 같다'(사용자) → 몬스터 칸은 바닥 안개 한 장 (게임의 FieldFog/FogMap)
    stone = pack.tile("Interior/TilesetInteriorFloor.png", 16, 13)
    carpet = pack.tile("Interior/TilesetInteriorFloor.png", 12, 7)
    rug = Image.blend(carpet, pack.tile("Interior/TilesetInteriorFloor.png", 20, 9), 0.35)
    themes["Library"] = {
        "Floor": stone,
        "Lawn": rug,  # 열람실 카펫 + 옅은 꽃무늬 (조우 없음)
        "Grass": stone.copy(),  # 몬스터 칸 = 돌바닥 + 게임이 위에 얹는 바닥 안개 한 장 (FieldFog/FogMap, #103 — 사용자 참고 그림)
        "Wall": over(stone, pack.tile("TilesetElement.png", 3, 8)),
        "Wall_v1": over(stone, pack.tile("TilesetElement.png", 8, 8)),  # 넓은 책장 왼쪽
        "Wall_v2": over(stone, pack.tile("TilesetElement.png", 9, 8)),  # 넓은 책장 오른쪽
        "Water": ink(pack.tile("TilesetWater.png", 11, 2)),
        "Door": over(stone, pack.tile("TilesetElement.png", 8, 13)),
        "Door_locked": over(stone, pack.tile("TilesetElement.png", 1, 11)),  # 쇠창살
        "Fountain": pond_on(rug, pond),  # #218 사용자: 구슬은 샘처럼 안 보임. 샘 둘레가 카펫이라 카펫 위에 (돌바닥이면 네모로 보임)
        "Chest": over(stone, small_chest[0]),
        "Chest_done": over(stone, small_chest[1]),
        "Altar": over(stone, gem),
        "Shop": over(stone, stall),
        "Boss": over(stone, boss, scale=3),
        "Boss_done": rug.copy(),  # 사전은 쉼터 받침대로 옮겨져 빈자리 (#45). 보석이 놓이는 자리 — 둘레 카펫과 이어지게 (#254 사용자)
        "Lectern": lectern(stone, False),
        "Lectern_done": lectern(stone, True),
        "Gate": keyhole[1],  # 서고 돌바닥에 어울리는 옅은 블록
        "Gate_done": stone,
        "Key": key_stand(pack.tile("Interior/TilesetInteriorFloor.png", 12, 7), gold_key),  # 열람실 카펫 위
        "Key_done": lectern(pack.tile("Interior/TilesetInteriorFloor.png", 12, 7), False),
    }

    # 숲: 흙길, 진한 풀 위 고사리(조우), 짙은 덤불 벽, 초록빛 늪, 햇빛 드는 출구(초원으로)
    dirt = pack.tile("TilesetFloor.png", 12, 8)
    moss = pack.tile("TilesetField.png", 1, 7)
    deep = tint(moss, (0.62, 0.72, 0.62))
    themes["Forest"] = {
        "Floor": dirt,
        "Lawn": moss,  # 이끼 낀 땅 (조우 없음)
        "Grass": over(moss, pack.tile("TilesetNature.png", 4, 11)),
        "Wall": over(deep, tint(pack.tile("TilesetNature.png", 10, 9), (0.55, 0.75, 0.55))),
        "Water": forest_water(pack.tile("TilesetWater.png", 1, 7)),
        "Door": shade_top(sand, 16, 1.25),  # 밝은 모래길 = 초원으로 나가는 길
        "Door_locked": over(moss, brambles),
        "Fountain": pond_on(moss, pond),
        "Chest": over(moss, big_chest[0]),
        "Chest_done": over(moss, big_chest[1]),
        "Altar": over(moss, gem),
        "Shop": over(moss, stall),
        "Boss": over(moss, raccoon, scale=4),
        "Boss_done": moss.copy(),  # 사전은 쉼터 받침대로 옮겨져 빈자리 (#45)
        "Lectern": lectern(moss, False),
        "Lectern_done": lectern(moss, True),
        "Gate": tint(keyhole[0], (0.78, 0.9, 0.7)),  # 이끼 낀 열쇠 구멍 블록
        "Gate_done": dirt,
        "Key": key_stand(moss, silver_key),
        "Key_done": lectern(moss, False),
    }
    # 숲: 흙길(진초록 테두리), 늪 물가(연두를 이끼색으로)
    autos["Forest_Floor_auto"] = auto_atlas(pack, template, "TilesetFloor.png", 11, 7)
    autos["Forest_Water_auto"] = auto_atlas(pack, template, "TilesetWater.png", 0, 6, forest_water)
    # 숲 → 정글 출입구: 덩굴이 드리운 그늘진 길 (#80)
    themes["Forest"]["Door_Jungle"] = over(shade_top(tint(dirt, (0.8, 0.95, 0.8)), 10, 0.4), pack.tile("TilesetFloorDetail.png", 7, 2))

    build_jungle(pack, themes, autos, template, lectern, key_stand, keyhole, big_chest, gem, stall, brambles, pond, gold_key)
    build_cave(pack, themes, autos, template, lectern, key_stand, keyhole, big_chest, gem, stall, pond, gold_key)

    # 초원·숲 다듬기 (#99, 사용자: 나무가 한 그림만 되풀이·빈 잔디가 밋밋): 나무·풀숲 3가지씩 섞기(_v1·_v2 — 게임이 칸 위치로 고름)
    # + 잔디에 작은 흩뿌림(초원 = 클로버·풀 포기·작은 꽃, 숲 = 낙엽·잔가지·돌멩이·짙은 풀). 흰 데이지·해바라기처럼 튀는 것은 뺌 (은은하게 #95)
    nature = lambda c, r: pack.tile("TilesetNature.png", c, r)
    floor_detail = lambda c, r: pack.tile("TilesetFloorDetail.png", c, r)
    lime, field_grass = pack.tile("TilesetField.png", 1, 4), pack.tile("TilesetField.png", 1, 7)
    # 초원은 나무·풀숲을 섞지 않음 (#100 사용자: 섞으니 벽과 땅이 헷갈림) — 대신 덤불을 짙게 + 그늘 바탕 자동 테두리(Meadow_Wall_auto)
    for i, sprite in enumerate([nature(2, 11)] + [floor_detail(c, 2) for c in (0, 1, 3, 5, 6)]):
        themes["Meadow"][f"Scatter_Lawn_{i}"] = sprite
    forest_ground, forest_tree = tint(field_grass, (0.62, 0.72, 0.62)), (0.55, 0.75, 0.55)
    themes["Forest"]["Wall_v1"] = over(forest_ground, tint(nature(1, 10), forest_tree))
    themes["Forest"]["Wall_v2"] = over(forest_ground, tint(nature(0, 10), forest_tree))
    # 숲 나무 벽 (#141 사용자: 초원처럼 누끼 따서 자연스럽게): 나무 3가지 그대로 + 짙은 그늘 바탕 + 이끼 땅으로 번지는 둥근 풀 테두리 (숲 흙길과 같은 조각)
    for name, sprite in (("Forest_Wall_auto", nature(10, 9)), ("Forest_Wall_v1_auto", nature(1, 10)), ("Forest_Wall_v2_auto", nature(0, 10))):
        autos[name] = shade_wall_atlas(pack, template, 11, 7, tint(sprite, forest_tree), (26, 52, 34), (48, 88, 50))
    themes["Forest"]["Grass_v1"] = over(field_grass, tint(nature(5, 11), (0.75, 0.85, 0.75)))
    themes["Forest"]["Grass_v2"] = over(field_grass, nature(4, 11).transpose(Image.FLIP_LEFT_RIGHT))
    dark_tuft = lambda c: tint(floor_detail(c, 2), (0.7, 0.85, 0.7))
    for i, sprite in enumerate([floor_detail(c, 0) for c in (0, 1, 5, 6, 15)] + [dark_tuft(0), dark_tuft(3)]):
        themes["Forest"][f"Scatter_Lawn_{i}"] = sprite

    folder = os.path.join(OUT, "Tiles")
    os.makedirs(folder, exist_ok=True)
    for theme, tiles in themes.items():
        for kind, img in tiles.items():
            save_if_changed(img, os.path.join(folder, f"{theme}_{kind}.png"))
    for name, img in autos.items():
        save_if_changed(img, os.path.join(folder, name + ".png"))
    print("tiles", sum(len(t) for t in themes.values()), "+ autotile", len(autos), "->", folder)


# ------------------------------------------------------------------ 1.1 메아리 정글 (#80, GDD 9-6)
# 진흙길(짙은 초록 테두리) · 짙은 이끼 땅 · 고사리 풀숲(보이는 몬스터 서식지) · 야자 덤불 벽 · 청록 깊은 강 · 옅은 얕은 강 ·
# 나루터 판자 · 레버(막대) · 덩굴 다리(놓기 전엔 물 위 희미한 판자 윤곽 — 사용자: 무엇이 생기는지 미리 보이게) ·
# 이끼 낀 유적 돌벽·바닥 · 단어 석판(풀면 금빛) · 잠든 석상(유적 제단 — 깨어나면 빈 받침) · 바리케이드 친 동굴 입구(1.2) · 빈칸두꺼비

def jungle_mud(t):
    """숲 흙길 조각을 정글 진흙길로: 흙은 붉은 진흙빛, 테두리 풀은 짙은 초록"""
    out = t.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if g > r:   # 풀 테두리 — 이끼 땅(Lawn)과 같은 비율로 (팩의 풀색이 같아서 경계가 안 보이게)
                px[x, y] = (int(r * 0.6), int(g * 0.8), int(b * 0.62), a)
            else:       # 흙
                px[x, y] = (int(r * 0.85), int(g * 0.72), int(b * 0.62), a)
    return out


def jungle_water(t):
    """깊은 강: 물은 짙은 청록, 물가 풀은 짙은 초록"""
    out = t.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if b > r + 50:
                px[x, y] = (int(r * 0.35), int(g * 0.62), int(b * 0.72), a)
            elif g >= r * 0.9 and g > b + 30:  # 물가 연두 → 이끼 땅 색 (173,188,58 → 69,130,32)
                px[x, y] = (int(r * 0.4), int(g * 0.69), int(b * 0.55), a)
    return out


def jungle_stream(t):
    """얕은 강: 깊은 강보다 옅은 물빛 (걸을 수 있다는 게 보이게 — 바닥 모래가 비치는 느낌), 물가는 정글 초록"""
    out = t.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if b > r + 50:
                px[x, y] = (int(r * 0.55 + 52), int(g * 0.72 + 40), int(b * 0.78 + 20), a)
            elif g >= r * 0.9 and g > b + 30:  # 물가 연두 → 이끼 땅 색 (173,188,58 → 69,130,32)
                px[x, y] = (int(r * 0.4), int(g * 0.69), int(b * 0.55), a)
    return out


def flagstones(t):
    """유적 바닥: 옛 돌판 줄눈(8칸마다 어두운 줄) + 군데군데 이끼"""
    out = t.copy()
    px = out.load()
    moss = {(3, 5), (4, 5), (12, 11), (13, 12), (11, 2)}
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if x in (7, 15) or y in (7, 15):
                px[x, y] = (int(r * 0.78), int(g * 0.8), int(b * 0.78), a)
            elif (x, y) in moss:
                px[x, y] = (int(r * 0.7), min(255, int(g * 1.08)), int(b * 0.65), a)
    return out


def mirror(img):
    return img.transpose(Image.FLIP_LEFT_RIGHT)


def faded(img, alpha):
    out = img.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, int(a * alpha))
    return out


def vine_rails(planks, vertical):
    """판자 다리 양옆에 덩굴 난간 (세로 다리 = 왼·오른쪽, 가로 다리 = 위·아래)"""
    out = planks.copy()
    px = out.load()
    leaf, dark = (92, 168, 64, 255), (40, 96, 44, 255)
    for i in range(16):
        for edge in (0, 15):
            x, y = (edge, i) if vertical else (i, edge)
            px[x, y] = dark
            inner = (1 if edge == 0 else 14)
            if i % 4 in (0, 1):
                ix, iy = (inner, i) if vertical else (i, inner)
                px[ix, iy] = leaf
    return out


def build_jungle(pack, themes, autos, template, lectern, key_stand, keyhole, big_chest, gem, stall, brambles, pond, gold_key):
    moss = tint(pack.tile("TilesetField.png", 1, 7), (0.6, 0.8, 0.62))       # 짙은 이끼 땅 (조우 없음) — 숲보다 어둡고 푸르게
    deep = tint(moss, (0.6, 0.72, 0.62))
    mud = jungle_mud(pack.tile("TilesetFloor.png", 12, 8))                  # 진흙길 가운데 조각
    water = jungle_water(pack.tile("TilesetWater.png", 1, 7))
    stream = jungle_stream(pack.tile("TilesetWater.png", 1, 7))
    ruin_floor = flagstones(pack.tile("Interior/TilesetInteriorFloor.png", 12, 7))  # 초록빛 옛 돌바닥
    ruin_wall = tint(pack.tile("TilesetReliefDetail.png", 1, 2), (0.92, 1.05, 0.88))  # 이끼 낀 돌벽
    planks = pack.tile("TilesetWater.png", 1, 13)                           # 세로 판자
    frog = pack.frame("Actor/Boss/GiantFrog/Idle40x40.png", 0, 40)
    frog = frog.crop(frog.getbbox())
    stele = pack.tile("TilesetElement.png", 5, 2)                           # 글자가 새겨진 비석 = 단어 석판
    lever = pack.tile("TilesetElement.png", 6, 4)                           # 받침에 꽂힌 막대 = 레버
    statue = pack.image(TILESETS + "TilesetVillageAbandoned.png").crop((0, 48, 32, 80))  # 이끼 낀 앉은 석상 (2×2)
    cave = pack.image(TILESETS + "TilesetReliefDetail.png").crop((0, 112, 48, 160))     # 판자로 막은 동굴 (3×3)
    fern = pack.tile("TilesetNature.png", 9, 11)                            # 밝은 고사리
    palm = pack.tile("TilesetNature.png", 5, 11)                            # 짙은 야자잎
    bush = tint(pack.tile("TilesetNature.png", 10, 9), (0.45, 0.78, 0.5))
    jungle_key = tint(gold_key, (0.75, 1.0, 0.62))                          # 이끼빛 열쇠

    wall = over(deep, bush)
    wall.alpha_composite(palm, (0, 0), (0, 3))  # 야자잎을 조금 위로
    themes["Jungle"] = {
        "Floor": mud,
        "Lawn": moss,
        "Grass": over(moss, fern),
        "Wall": wall,
        "Water": water,
        "Door": shade_top(tint(mud, (1.1, 1.05, 0.95)), 16, 1.2),          # 밝은 길 = 숲으로 돌아가는 길
        "Door_locked": over(moss, brambles),
        "Fountain": pond_on(moss, pond),
        "Chest": over(moss, big_chest[0]),
        "Chest_done": over(moss, big_chest[1]),
        "Altar": over(moss, gem),
        "Shop": over(moss, stall),
        "Boss": over(moss, frog, scale=3),
        "Boss_done": moss.copy(),
        "Lectern": lectern(moss, False),
        "Lectern_done": lectern(moss, True),
        "Gate": tint(keyhole[0], (0.7, 0.92, 0.62)),                        # 덩굴 낀 열쇠 구멍 블록
        "Gate_done": mud,
        "Key": key_stand(moss, jungle_key),
        "Key_done": lectern(moss, False),
        # 정글 칸
        "Stream": stream,
        "Dock": jungle_dock_atlas(water, planks)[1],                         # 나루터 한 칸 (네 변 모두 물 — 말뚝 넷). 여러 칸 부두는 Jungle_Dock_auto
        "Lever": over(moss, lever),
        "Lever_done": over(moss, tint(mirror(lever), (1.15, 1.1, 0.8))),     # 반대쪽으로 넘어간 막대
        "Bridge": over(water, faded(planks, 0.38)),                          # 놓이기 전: 희미한 다리 윤곽
        "Bridge_done": vine_rails(planks, True),                             # 세로로 건너는 덩굴 다리
        "Bridge_h": over(water, faded(planks.rotate(90), 0.38)),
        "Bridge_h_done": vine_rails(planks.rotate(90), False),               # 가로로 건너는 덩굴 다리
        "RuinWall": ruin_wall,
        "RuinFloor": ruin_floor,
        "Tablet": over(ruin_floor, stele),
        "Tablet_done": over(ruin_floor, tint(stele, (1.3, 1.12, 0.55))),     # 빈칸을 채워 금빛
        "Shrine": lectern(ruin_floor, False),                                # 받침 (위에 석상 그림 Shrine_prop)
        "Shrine_done": lectern(ruin_floor, False),                           # 깨어나 빈 받침
        "Door_Cave": moss.copy(),                                            # 동굴로 가는 출입구 'O'(#115)의 바닥 (위에 동굴 그림 Door_Cave_prop)
        # 큰 그림 (FieldArt.Prop — 16px = 1칸이라 칸보다 크게, 아래 가운데를 칸에 맞춰 그 위에 그림)
        "Shrine_prop": statue,                                               # 이끼 낀 앉은 석상 2×2 (잠든 아라)
        "Door_Cave_prop": cave,                                              # 간판을 단 동굴 입구 3×3 (1.2 동굴로)
    }
    # 꾸밈 'Q' (#86, 막힘): 둘레를 보고 종류를 고름 (FieldDecor.Variant) — 야영지 = 나무 상자·통·통나무 / 들판 = 그루터기·통나무·바위 /
    # 유적 = 이끼 기둥·부서진 석상(1×2 큰 그림) · 돌무더기 · 이끼 바위. 바닥은 이끼 땅(유적은 유적 바닥)
    def deco(base, top):
        return over(base, top)
    village = TILESETS + "TilesetVillageAbandoned.png"
    themes["Jungle"].update({
        "Decor": deco(moss, pack.tile("TilesetNature.png", 5, 8)),                       # 기본 = 통나무
        "Decor_Crate": deco(moss, pack.tile("TilesetElement.png", 0, 0)),
        "Decor_Barrel": deco(moss, pack.tile("TilesetElement.png", 1, 0)),
        "Decor_Log": deco(moss, pack.tile("TilesetNature.png", 5, 8)),
        "Decor_Stump": deco(moss, pack.tile("TilesetNature.png", 13, 13)),
        "Decor_Rock": deco(moss, pack.tile("TilesetReliefDetail.png", 4, 0)),
        "Decor_Rubble": deco(ruin_floor, pack.image(village).crop((32, 80, 48, 96))),
        "Decor_MossRock": deco(ruin_floor, pack.image(village).crop((112, 48, 128, 64))),
        "Decor_Pillar": ruin_floor.copy(),                                                # 위에 큰 그림 _prop
        "Decor_Pillar_prop": pack.image(village).crop((32, 48, 48, 80)),                  # 이끼 낀 기둥 1×2
        "Decor_Statue": ruin_floor.copy(),
        "Decor_Statue_prop": pack.image(village).crop((48, 48, 64, 80)),                  # 부서진 석상 1×2
    })
    # 흩뿌림 (#86, 걸을 수 있는 칸 위 그림일 뿐 — 막지 않음): 이끼 땅의 풀·꽃, 깊은 강의 연잎, 유적 바닥의 돌 부스러기
    detail = TILESETS + "TilesetFloorDetail.png"
    for i, col in enumerate((0, 1, 2, 3, 5, 6)):
        themes["Jungle"][f"Scatter_Lawn_{i}"] = pack.image(detail).crop((col * 16, 32, col * 16 + 16, 48))
    lily = pack.tile("TilesetWater.png", 11, 3)
    themes["Jungle"]["Scatter_Water_0"] = keep_green(lily)
    themes["Jungle"]["Scatter_Water_1"] = keep_green(lily).transpose(Image.FLIP_LEFT_RIGHT)
    themes["Jungle"]["Scatter_RuinFloor_0"] = pack.tile("TilesetReliefDetail.png", 0, 0)
    themes["Jungle"]["Scatter_RuinFloor_1"] = pack.tile("TilesetReliefDetail.png", 0, 2)
    autos["Jungle_Floor_auto"] = auto_atlas(pack, template, "TilesetFloor.png", 11, 7, jungle_mud)
    autos["Jungle_Water_auto"] = auto_atlas(pack, template, "TilesetWater.png", 0, 6, jungle_water)
    autos["Jungle_Stream_auto"] = auto_atlas(pack, template, "TilesetWater.png", 0, 6, jungle_stream)
    autos["Jungle_Dock_auto"] = jungle_dock_atlas(water, planks)[0]          # 2×2 나무 부두: 물 쪽만 말뚝 (#121)

    # 필드 위 그림 (#80·#81): 뗏목 · 물살 줄 — Field/raft.png, Field/ripple.png
    field = os.path.join(OUT, "Field")
    os.makedirs(field, exist_ok=True)
    save_if_changed(log_raft(planks), os.path.join(field, "raft.png"))
    save_if_changed(flow_streaks(), os.path.join(field, "ripple.png"))
    save_if_changed(boss_gem(pack), os.path.join(field, "boss_gem.png"))  # 이긴 보스 자리의 보라색 보석 (#251·#252)


# ------------------------------------------------------------------ 1.2 어두운 밀림 동굴 (#112, GDD 9-7)
# 시안(#111, Tools/cave_mockup.py)과 같은 조각: 회갈 바위 바닥(조우 없음) · 짙은 다져진 길(자동 테두리) · 은은한 청록 빛이끼(몬스터 서식지) ·
# 짙은 청회색 바위벽(바닥 쪽 밝은 테 + 아래가 바닥이면 절벽면 — 사용자 #100 벽·땅 구분) · 남보라 먹물(둥근 물가) · 받침 구슬 글자 반딧돌(꺼짐 회녹색 / 밝힘 푸른 빛) ·
# 출구 사다리(섬으로 올라감) · 말줄임덩굴(GiantBamboo). 어둠은 게임이 위에 얹는다 (FieldDarkness)
CAVE_TINT = (0.8, 0.79, 0.8)
CAVE_ROCK, CAVE_ROCK_LIGHT, CAVE_ROCK_DARK = (40, 43, 53), (52, 56, 68), (31, 33, 41)
CAVE_RIM, CAVE_RIM_INNER = (96, 104, 120), (66, 72, 86)


def cave_floor(t):
    return tint(t, CAVE_TINT)


def recolor(t, dark, light):
    """밝기만 남기고 두 색 사이로 다시 칠한다 (절벽면 청회색 등)"""
    out = t.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            k = (r + g + b) / 765
            px[x, y] = tuple(int(dark[i] + (light[i] - dark[i]) * k) for i in range(3)) + (a,)
    return out


def cave_rock_top(seed):
    import random
    rr = random.Random(seed)
    t = Image.new("RGBA", (16, 16), CAVE_ROCK + (255,))
    px = t.load()
    for _ in range(14):
        x, y = rr.randrange(16), rr.randrange(16)
        px[x, y] = (CAVE_ROCK_LIGHT if rr.random() < 0.6 else CAVE_ROCK_DARK) + (255,)
    return t


def cave_wall_atlas(face):
    """바위벽 256칸 (FieldAutotile 마스크 — 벽끼리 이어짐): 아래가 바닥이면 절벽면, 아니면 바위 윗면 + 바닥에 닿은 쪽(위·왼·오른)에 밝은 테 2px,
    안쪽 모서리(두 변은 벽인데 대각선이 바닥)엔 밝은 점"""
    out = Image.new("RGBA", (256, 256))
    for mask in range(256):
        m = auto_normalize(mask)
        if not m & AUTO_S:
            t = face.copy()
            px = t.load()
            if not m & AUTO_N:                       # 한 줄짜리 벽: 절벽면 위에도 테
                for x in range(16):
                    px[x, 0], px[x, 1] = CAVE_RIM + (255,), CAVE_RIM_INNER + (255,)
        else:
            t = cave_rock_top(mask % 5)
            px = t.load()
            for side, (bit, outer, inner) in enumerate(((AUTO_N, lambda i: (i, 0), lambda i: (i, 1)),
                                                        (AUTO_W, lambda i: (0, i), lambda i: (1, i)),
                                                        (AUTO_E, lambda i: (15, i), lambda i: (14, i)))):
                if not m & bit:
                    for i in range(16):
                        px[inner(i)] = CAVE_RIM_INNER + (255,)
                for i in range(16):
                    if not m & bit:
                        px[outer(i)] = CAVE_RIM + (255,)
            for corner, a, b, (cx, cy) in ((AUTO_NE, AUTO_N, AUTO_E, (14, 0)), (AUTO_NW, AUTO_N, AUTO_W, (0, 0)),
                                           (AUTO_SE, AUTO_S, AUTO_E, (14, 14)), (AUTO_SW, AUTO_S, AUTO_W, (0, 14))):
                if m & a and m & b and not mask & corner:
                    for dx in (0, 1):
                        for dy in (0, 1):
                            px[cx + dx, cy + dy] = CAVE_RIM_INNER + (255,)
        out.alpha_composite(t, ((mask % 16) * 16, (mask // 16) * 16))
    return out


def cave_exit(path):
    """출구 (섬으로 올라가는 길): 다져진 길이 아래쪽(바깥)으로 갈수록 따뜻한 빛으로 밝아진다"""
    out = path.copy()
    px = out.load()
    for y in range(16):
        k = 0.15 + 0.55 * (y / 15)
        for x in range(16):
            r, g, b, a = px[x, y]
            px[x, y] = (int(r + (236 - r) * k), int(g + (222 - g) * k), int(b + (186 - b) * k), a)
    return out


def cave_moss(lawn, seed):
    """빛이끼 덤불 (몬스터 서식지): 바위 바닥을 아주 살짝 청록으로 + 청록 이끼 포기 4개 (칸 전체를 칠하지 않음 — 네모로 보이지 않게)"""
    import random
    rr = random.Random(100 + seed)
    t = Image.blend(lawn, tint(lawn, (0.8, 1.02, 0.98)), 0.7)
    px = t.load()
    for _ in range(4):
        cx, cy = rr.randrange(2, 14), rr.randrange(3, 15)
        for dx, dy, col in ((0, 0, (150, 225, 196)), (-1, 0, (78, 168, 146)), (1, 0, (78, 168, 146)), (0, -1, (96, 190, 164)),
                            (-1, 1, (52, 120, 108)), (1, 1, (52, 120, 108)), (0, 1, (60, 140, 124))):
            if 0 <= cx + dx < 16 and 0 <= cy + dy < 16:
                px[cx + dx, cy + dy] = col + (255,)
    return t


def build_cave(pack, themes, autos, template, lectern, key_stand, keyhole, big_chest, gem, stall, pond, gold_key):
    lawn = cave_floor(pack.tile("TilesetFloor.png", 15, 19))                 # 회갈 바위 바닥 (조우 없음)
    path = cave_floor(pack.tile("TilesetFloor.png", 12, 15))                 # 다져진 길 가운데 조각
    face = recolor(pack.tile("TilesetRelief.png", 5, 1), (30, 34, 42), (112, 122, 136))  # 절벽면 (청회색 세로 줄무늬)
    water = ink(pack.tile("TilesetWater.png", 11, 2))                        # 먹물
    planks = pack.tile("TilesetWater.png", 1, 13)
    lever = pack.tile("TilesetElement.png", 6, 4)
    orb_off, orb_on = pack.tile("TilesetDungeon.png", 3, 2), pack.tile("TilesetDungeon.png", 4, 2)
    boulder = recolor(pack.tile("TilesetReliefDetail.png", 4, 0), (40, 42, 50), (130, 130, 140))
    bamboo = pack.frame("Actor/Boss/GiantBamboo/Idle.png", 0, 62)
    bamboo = bamboo.crop(bamboo.getbbox())
    cave_key = tint(gold_key, (0.72, 0.95, 1.12))                            # 푸른빛 열쇠
    nature = lambda c, r: pack.tile("TilesetNature.png", c, r)

    lit = over(lawn, orb_on)
    glow = lit.load()                                                        # 밝힌 반딧돌: 받침 둘레 바닥에 옅은 푸른 빛
    for y in range(16):
        for x in range(16):
            r, g, b, a = glow[x, y]
            d = ((x - 7.5) ** 2 + (y - 7) ** 2) ** 0.5
            k = max(0.0, 1 - d / 9) * 0.35
            glow[x, y] = (min(255, int(r + (150 - r) * k)), min(255, int(g + (230 - g) * k)), min(255, int(b + (245 - b) * k)), a)
    themes["Cave"] = {
        "Floor": path,
        "Lawn": lawn,
        "Grass": cave_moss(lawn, 0),
        "Grass_v1": cave_moss(lawn, 1),
        "Grass_v2": cave_moss(lawn, 2),
        "Wall": cave_rock_top(0),                                            # 자동 테두리(Cave_Wall_auto)가 없을 때만
        "Water": water,
        "Door": cave_exit(path),                                             # 바깥 빛이 드는 길 = 섬으로 올라가는 출구
        "Door_locked": over(lawn, boulder),                                  # 무너진 바위
        "Fountain": pond_on(lawn, pond),
        "Chest": over(lawn, big_chest[0]),
        "Chest_done": over(lawn, big_chest[1]),
        "Altar": over(lawn, gem),
        "Shop": over(lawn, stall),
        "Boss": over(lawn, bamboo, scale=3),
        "Boss_done": lawn.copy(),
        "Lectern": lectern(lawn, False),
        "Lectern_done": lectern(lawn, True),
        "Gate": tint(keyhole[0], (0.72, 0.84, 1.0)),                         # 푸른빛 열쇠 구멍 블록
        "Gate_done": path,
        "Key": key_stand(lawn, cave_key),
        "Key_done": lectern(lawn, False),
        "Lever": over(lawn, lever),
        "Lever_done": over(lawn, tint(mirror(lever), (1.15, 1.1, 0.8))),
        "Bridge": over(water, faded(planks, 0.38)),                          # 놓이기 전: 먹물 위 희미한 다리 윤곽
        "Bridge_done": vine_rails(planks, True),
        "Bridge_h": over(water, faded(planks.rotate(90), 0.38)),
        "Bridge_h_done": vine_rails(planks.rotate(90), False),
        "GlowStone": over(lawn, orb_off),                                    # 꺼진 반딧돌 (어둠 속에서 희미하게 깜빡 — 게임)
        "GlowStone_done": lit,                                               # 밝힌 반딧돌
        # 꾸밈 'Q' (FieldDecor.Variant): 쉼터 = 광부 상자·통·통나무 / 굴 = 푸른 수정·보석 박힌 바위·돌덩이 (이름은 정글과 같은 칸 종류)
        "Decor": over(lawn, nature(17, 17)),
        "Decor_Crate": over(lawn, pack.tile("TilesetElement.png", 0, 0)),
        "Decor_Barrel": over(lawn, pack.tile("TilesetElement.png", 1, 0)),
        "Decor_Log": over(lawn, nature(5, 15)),
        "Decor_Stump": over(lawn, nature(1, 14)),
        "Decor_Rock": over(lawn, nature(17, 17)),
    }
    for i, (c, r) in enumerate(((15, 18), (16, 18), (17, 18), (19, 17))):   # 흩뿌림: 바위 바닥의 자갈 (은은하게)
        themes["Cave"][f"Scatter_Lawn_{i}"] = tint(nature(c, r), (0.75, 0.75, 0.8))
    autos["Cave_Floor_auto"] = auto_atlas(pack, template, "TilesetFloor.png", 11, 14, cave_floor)
    autos["Cave_Water_auto"] = auto_atlas(pack, template, "TilesetWater.png", 0, 6, lambda t: library_ink_rim(t, lawn))
    autos["Cave_Wall_auto"] = cave_wall_atlas(face)


def keep_green(t):
    """연잎 타일에서 물(파랑)을 지우고 잎(초록)만 남긴다"""
    out = t.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if b > g or (b > r and g - b < 30):
                px[x, y] = (0, 0, 0, 0)
    return out


def jungle_dock_atlas(water, planks):
    """나루터 부두 (#121 사용자: 나루터인 것을 알 수 있도록 타일을 더 쓰자): 2×2 나무 부두의 자동 테두리 256칸.
    마스크에서 이어진 쪽(나루터·뭍)은 판자가 그대로 이어지고, 안 이어진 쪽(물)은 판자 끝에 그늘 한 줄 + 물이 1px 비치고
    그 변 양 끝에 말뚝(어두운 테두리 + 밝은 윗면). 판자 결은 예전 나루터와 같은 가로 판자"""
    deck = planks.rotate(90).convert("RGBA")
    colors = sorted({px for px in deck.getdata() if px[3] > 0}, key=lambda c: c[0] + c[1] + c[2])
    shade = colors[0]                                         # 판자 끝 그늘 = 판자에서 가장 어두운 색
    outline, post, top = (34, 22, 14, 255), (92, 58, 32, 255), (156, 108, 62, 255)

    def cell(mask):
        out = water.convert("RGBA").copy()
        o, d = out.load(), deck.load()
        n, e, s, w = not mask & AUTO_N, not mask & AUTO_E, not mask & AUTO_S, not mask & AUTO_W
        x0, x1 = (1 if w else 0), (14 if e else 15)
        y0, y1 = (1 if n else 0), (14 if s else 15)
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                edge = (n and y == y0) or (s and y == y1) or (w and x == x0) or (e and x == x1)
                o[x, y] = shade if edge else d[x, y]

        def peg(px, py):  # 3×3 말뚝: 테두리 + 가운데 + 왼위 밝은 점
            for dy in range(3):
                for dx in range(3):
                    o[px + dx, py + dy] = outline if dx in (0, 2) or dy in (0, 2) else post
            o[px + 1, py] = top
            o[px, py + 1] = outline

        if n:
            peg(1, 0); peg(12, 0)
        if s:
            peg(1, 13); peg(12, 13)
        if w:
            peg(0, 1); peg(0, 12)
        if e:
            peg(13, 1); peg(13, 12)
        return out

    atlas = Image.new("RGBA", (256, 256))
    for mask in range(256):
        atlas.paste(cell(auto_normalize(mask)), ((mask % 16) * 16, (mask // 16) * 16))
    return atlas, cell(0)


def boss_gem(pack):
    # 이긴 보스 자리에 남는 물건 (#251, #252 사용자가 고름, #253 사용자: 받침대 없이): 팩의 보라색 보석 한 칸
    # (후보 8가지를 지역 바닥 4종 위에서 비교. 모래시계·금잔·책은 성유물 그림과 같아서 쓰지 말 것)
    return pack.image("Items/Resource/GemPurple.png").copy()


def log_raft(planks):
    """통나무 뗏목 36×24 (가로, 16px = 1칸 → 2¼×1½칸): 나무 판자 색으로 통나무 4개 + 밧줄 두 줄 + 어두운 테두리.
    주인공(앞)과 동료(뒤)가 둘 다 올라선 게 보이게 캐릭터보다 넓게 (#81 캡처: 팩의 작은 배는 캐릭터에 가려 안 보였음)"""
    colors = sorted({px for px in planks.getdata() if px[3] > 0}, key=lambda c: c[0] + c[1] + c[2])
    dark, mid, light = colors[0], colors[len(colors) // 2], colors[-1]
    w, h = 36, 24
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()
    outline = (40, 26, 16, 255)
    rope = (222, 196, 140, 255)
    for i in range(4):                       # 통나무 4개 (위→아래), 각 5줄 + 줄 사이 1줄
        y0 = 2 + i * 5
        for y in range(y0, y0 + 5):
            inset = 1 if y in (y0, y0 + 4) else 0   # 통나무 끝을 둥글게
            for x in range(1 + inset, w - 1 - inset):
                edge = y in (y0, y0 + 4)
                shade = light if y == y0 + 1 else dark if y == y0 + 3 else mid
                px[x, y] = outline if edge else shade
            px[inset, y] = px[w - 1 - inset, y] = outline
    for x0 in (8, 26):                       # 밧줄
        for y in range(1, h - 1):
            for x in (x0, x0 + 1):
                if px[x, y][3]:
                    px[x, y] = rope if (y + x) % 3 else outline
    return img


def flow_streaks():
    """물살 줄 4프레임 (16×16 가로 이어 붙임, 투명 바탕): 흰 물결선 '∼'이 생겨 길어졌다 옅어진다 — 게임이 물살 방향으로 흘리고 돌린다"""
    frames = []
    for length, alpha in ((4, 150), (8, 220), (11, 220), (11, 120)):
        f = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
        x0 = (16 - length) // 2
        for i in range(length):
            y = 8 + (1 if (i // 2) % 2 else 0)   # 살짝 물결치는 선
            f.putpixel((x0 + i, y), (255, 255, 255, alpha))
            if 0 < i < length - 1:
                f.putpixel((x0 + i, y + 3), (255, 255, 255, alpha // 3))  # 아래 옅은 줄
        frames.append(f)
    sheet = Image.new("RGBA", (64, 16), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.alpha_composite(f, (i * 16, 0))
    return sheet


def main():
    pack = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_PACK
    if not os.path.isdir(pack):
        sys.exit(f"팩 폴더가 없습니다: {pack}")

    os.makedirs(os.path.join(OUT, "Monsters"), exist_ok=True)
    os.makedirs(os.path.join(OUT, "Player"), exist_ok=True)

    for species_id, (rel, size) in MONSTERS.items():
        crop_front(os.path.join(pack, rel), size, os.path.join(OUT, "Monsters", species_id + ".png"), MONSTER_TINTS.get(species_id),
                   MONSTER_CLEAR_ROWS.get(species_id, ()))
        print("monster", species_id, "<-", rel)
    build_scarecrow(pack)
    build_bubbles(pack)

    copy_hero_looks(pack)  # 주인공 모습 8가지 (#124 — 예전 Player/Boy.png 대신)

    copy_relics_and_items(pack)
    copy_companions(pack)
    copy_event_art(pack)
    copy_field_extras(pack)

    art = Pack(pack)
    build_tiles(art)
    build_title_scene()
    build_fx(art)
    copy_audio(pack)

    for name in ("LICENSE.txt", "README.md"):
        shutil.copyfile(os.path.join(pack, name), os.path.join(OUT, name))
    print("done ->", OUT)


if __name__ == "__main__":
    main()
