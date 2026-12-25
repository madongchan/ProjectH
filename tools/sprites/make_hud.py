# 화면 창과 버튼에 늘려 쓰는 둥근 흰 판. 색은 장면에서 입힌다
from pathlib import Path

from PIL import Image, ImageDraw

SIZE, RADIUS = 24, 8
OUT = Path(__file__).resolve().parents[2] / "game/Assets/Sprites/Board/round.png"

image = Image.new("RGBA", (SIZE, SIZE), (255, 255, 255, 0))
ImageDraw.Draw(image).rounded_rectangle((0, 0, SIZE - 1, SIZE - 1), RADIUS, fill=(255, 255, 255, 255))
image.save(OUT)
