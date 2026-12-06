# 도트 그림을 더 작은 캔버스로 줄이기 (#311 — PixelLab 48px 파묻두더지를 40px로: 점이 커져서 팩 보스와 그림체가 비슷해짐)
#
#   python Tools/pixel_downscale.py 원본.png 40 결과.png [--dark-bias 1.35]
#
# - 색은 원본 팔레트 그대로 (새 색을 만들지 않음): 새 칸마다 원본에서 넓이로 가장 많이 덮인 색
# - 진한 색(선·눈)은 조금 우선해서 사라지지 않게 (--dark-bias)
# - 마지막에 바깥 테두리 한 줄을 원본에서 가장 진한 색으로 다시 그음
# 줄이면 얼굴(눈·코)이 뭉개질 수 있음 → 결과를 크게 보고 손으로 몇 점 고칠 것 (#311은 눈썹·눈·코를 다시 찍음)
import argparse
from collections import defaultdict

from PIL import Image


def lum(c):
    return 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]


def downscale(src, size, dark_bias=1.35):
    src = src.convert("RGBA")
    w = src.size[0]
    s = w / size
    p = src.load()
    opaque = [c for c in src.getdata() if c[3] > 0]
    outline = min(opaque, key=lum) if opaque else (0, 0, 0, 255)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    q = out.load()
    for ty in range(size):
        for tx in range(size):
            x0, x1, y0, y1 = tx * s, (tx + 1) * s, ty * s, (ty + 1) * s
            weight = defaultdict(float)
            for sy in range(int(y0), min(w, int(y1 + 0.999))):
                hy = min(y1, sy + 1) - max(y0, sy)
                if hy <= 0:
                    continue
                for sx in range(int(x0), min(w, int(x1 + 0.999))):
                    hx = min(x1, sx + 1) - max(x0, sx)
                    if hx <= 0:
                        continue
                    c = p[sx, sy]
                    key = c if c[3] > 0 else None
                    k = hx * hy
                    if key is not None and lum(key) < 40:
                        k *= dark_bias  # 선·눈이 사라지지 않게
                    weight[key] += k
            best = max(weight.items(), key=lambda kv: kv[1])[0]
            if best is not None:
                q[tx, ty] = best
    edge = []
    for y in range(size):
        for x in range(size):
            if q[x, y][3] == 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if not (0 <= nx < size and 0 <= ny < size) or q[nx, ny][3] == 0:
                    edge.append((x, y))
                    break
    for x, y in edge:
        q[x, y] = outline
    return out


def main():
    ap = argparse.ArgumentParser(description="도트 그림을 팔레트 그대로 더 작은 캔버스로")
    ap.add_argument("source")
    ap.add_argument("size", type=int, help="새 캔버스 한 변 (픽셀)")
    ap.add_argument("output")
    ap.add_argument("--dark-bias", type=float, default=1.35)
    a = ap.parse_args()
    img = Image.open(a.source)
    if img.size[0] != img.size[1]:
        raise SystemExit("정사각 그림만 (PixelLab 결과처럼)")
    downscale(img, a.size, a.dark_bias).save(a.output)
    print(a.output)


if __name__ == "__main__":
    main()
