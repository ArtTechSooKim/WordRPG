"""1.5 광산 몬스터 4종 (#324 사용자: '깊은 동굴 몬스터와 똑같은데 더 센 버전' — 색 바꾼 센 판 + 새 이름).

    python Tools/make_mine_monsters.py      (Pillow 필요)

깊은 동굴 몬스터 그림(Monsters/{원래 id}.png — import_ninja_art.py가 만든 것)의 색만 바꿔 Monsters/{새 id}.png로.
테두리(아주 어두운 점)는 그대로 두고, 색 있는 점은 색상을 돌리고, 흰 뼈는 따로 물들임.
  되풀이박쥐 echo_bat → 돌림노래박쥐 round_bat (청록)
  옛말뼈다귀 oldword_skeleton → 곡괭이뼈다귀 pick_skeleton (흙먼지 묻은 누런 뼈 + 녹슨 주황)
  가림거미 veil_spider → 덮어쓰기거미 overwrite_spider (보라 몸 · 청록 다리)
  먹물도롱뇽 ink_newt → 녹물도롱뇽 rust_newt (녹물 주황 갈색)
"""
import colorsys
import os

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MONSTERS = os.path.join(ROOT, "Assets", "Resources", "Art", "NinjaAdventure", "Monsters")

# 새 id: (원래 id, 색상 돌리기(0~1), 채도 배, 밝기 배, 흰 뼈 물들이기 (r, g, b 배) 또는 None)
RECOLOR = {
    "round_bat": ("echo_bat", 0.47, 0.9, 0.95, None),
    "pick_skeleton": ("oldword_skeleton", -0.12, 1.3, 0.95, (0.95, 0.82, 0.62)),
    "overwrite_spider": ("veil_spider", 0.62, 0.95, 0.9, None),
    "rust_newt": ("ink_newt", 0.42, 0.75, 1.15, None),
}


def recolor(img, shift, sat_k, val_k, bone):
    out = img.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if v < 0.2:                       # 테두리
                continue
            if s < 0.45 and bone is not None:  # 흰·누런 뼈 → 흙먼지 묻은 색
                nr, ng, nb = (min(255, int(c * k)) for c, k in zip((r, g, b), bone))
                px[x, y] = (nr, ng, nb, a)
                continue
            if s < 0.12:                      # 흰 점(눈빛 등)은 그대로
                continue
            h = (h + shift) % 1.0
            s = min(1.0, s * sat_k)
            v = min(1.0, v * val_k)
            nr, ng, nb = colorsys.hsv_to_rgb(h, s, v)
            px[x, y] = (int(nr * 255), int(ng * 255), int(nb * 255), a)
    return out


def main():
    for new_id, (old_id, shift, sat_k, val_k, bone) in RECOLOR.items():
        src = Image.open(os.path.join(MONSTERS, old_id + ".png")).convert("RGBA")
        dst = os.path.join(MONSTERS, new_id + ".png")
        recolor(src, shift, sat_k, val_k, bone).save(dst)
        print(old_id, "→", new_id)


if __name__ == "__main__":
    main()
