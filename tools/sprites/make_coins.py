"""임시 동전 그림을 게임 도트 크기로 만든다.

사용: python tools/sprites/make_coins.py <k01.webp ... k10.webp 가 있는 폴더>
"""
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

PPU = 60
RADII = [0.40, 0.50, 0.64, 0.80, 0.98, 1.20, 1.44, 1.70, 2.00, 2.33]
VALUES = [1, 5, 10, 50, 100, 500, 1000, 5000, 10000, 50000]
COLORS = 24
OUTLINE = (58, 32, 26, 255)
TEXT = (58, 32, 26, 255)
HALO = (255, 248, 230, 255)

GLYPHS = {
    "0": "01110 10001 10011 10101 11001 10001 01110",
    "1": "00100 01100 00100 00100 00100 00100 01110",
    "5": "11111 10000 11110 00001 00001 10001 01110",
    ",": "00 00 00 00 00 01 10",
}


def find_circle(image):
    """바탕은 밝은 크림색이고 동전 테두리는 어두우므로, 어두운 점의 둘레가 동전이다."""
    dark = image.convert("L").point(lambda v: 255 if v < 140 else 0)
    left, top, right, bottom = dark.getbbox()
    width, height = right - left, bottom - top
    if abs(width - height) > 0.04 * max(width, height):
        raise SystemExit(f"동전이 둥글게 잡히지 않는다: {width}x{height}")
    return (left + right) / 2, (top + bottom) / 2, (width + height) / 4


def disc(size, inset=0):
    mask = Image.new("L", (size * 8, size * 8), 0)
    ImageDraw.Draw(mask).ellipse([inset * 8, inset * 8, (size - inset) * 8 - 1, (size - inset) * 8 - 1], fill=255)
    return mask.resize((size, size), Image.BOX).point(lambda v: 255 if v >= 128 else 0)


def amount_mask(value, scale):
    rows = [""] * 7
    for index, char in enumerate(f"{value:,}"):
        for y, bits in enumerate(GLYPHS[char].split()):
            rows[y] += ("0" if index else "") + bits
    mask = Image.new("L", (len(rows[0]), 7), 0)
    mask.putdata([255 if bit == "1" else 0 for row in rows for bit in row])
    return mask.resize((mask.width * scale, mask.height * scale), Image.NEAREST)


def make_coin(source, tier):
    size = 2 * round(RADII[tier] * PPU)
    image = Image.open(source).convert("RGB")
    cx, cy, r = find_circle(image)
    face = image.resize((size, size), Image.BOX, box=(cx - r, cy - r, cx + r, cy + r))
    coin = face.quantize(COLORS, method=Image.MEDIANCUT, dither=Image.NONE).convert("RGBA")

    shape = disc(size)
    ring = ImageChops.subtract(shape, disc(size, 1 if size < 100 else 2))
    coin.paste(OUTLINE, (0, 0), ring)
    coin.putalpha(shape)

    scale = 2 if size < 100 else 3 if size < 180 else 4
    text = amount_mask(VALUES[tier], scale)
    x = (size - text.width) // 2
    y = size - text.height - max(4, round(size * 0.07))
    # 짙은 글자 둘레를 밝게 둘러 동물 그림 위에서도 읽히게 한다
    halo = 1 if size < 180 else 2
    for dx in range(-halo, halo + 1):
        for dy in range(-halo, halo + 1):
            coin.paste(HALO, (x + dx, y + dy), text)
    coin.paste(TEXT, (x, y), text)
    return coin


def main():
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    source = Path(sys.argv[1])
    art = Path(__file__).resolve().parents[2] / "game" / "Assets" / "Art"
    coins = art / "Coins" / "temp"
    board = art / "Board"
    coins.mkdir(parents=True, exist_ok=True)
    board.mkdir(parents=True, exist_ok=True)
    for tier in range(len(RADII)):
        make_coin(source / f"k{tier + 1:02d}.webp", tier).save(coins / f"coin{tier:02d}.png")
    # 벽, 바닥, 선은 흰 점 하나를 늘리고 색을 입혀 그린다
    Image.new("RGBA", (4, 4), (255, 255, 255, 255)).save(board / "pixel.png")


if __name__ == "__main__":
    main()
