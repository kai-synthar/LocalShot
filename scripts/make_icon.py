# scripts/make_icon.py
"""Генерує src/LocalShot/Assets/LocalShot.ico: кутики рамки виділення та крапка всередині.

Запуск: python scripts/make_icon.py  (потрібен пакет pillow)
"""
from pathlib import Path

from PIL import Image, ImageDraw

SIZES = [16, 20, 24, 32, 48, 64, 256]


def draw(size: int) -> Image.Image:
    k = 8  # Малюємо збільшено й зменшуємо: так краї лишаються гладкими на малих розмірах.
    n = size * k
    image = Image.new("RGBA", (n, n))
    d = ImageDraw.Draw(image)
    d.rounded_rectangle((0, 0, n - 1, n - 1), radius=n * 0.2, fill=(21, 101, 192, 255))
    a, b, w, leg = n * 0.2, n * 0.8, n * 0.1, n * 0.22
    for x, sx in ((a, 1), (b, -1)):
        for y, sy in ((a, 1), (b, -1)):
            xs = sorted((x, x + sx * leg))
            ys = sorted((y, y + sy * w))
            d.rectangle((xs[0], ys[0], xs[1], ys[1]), fill="white")
            xs = sorted((x, x + sx * w))
            ys = sorted((y, y + sy * leg))
            d.rectangle((xs[0], ys[0], xs[1], ys[1]), fill="white")
    r = n * 0.11
    d.ellipse((n / 2 - r, n / 2 - r, n / 2 + r, n / 2 + r), fill=(255, 213, 79, 255))
    return image.resize((size, size), Image.LANCZOS)


if __name__ == "__main__":
    target = Path(__file__).resolve().parent.parent / "src/LocalShot/Assets/LocalShot.ico"
    images = [draw(s) for s in SIZES]
    images[-1].save(target, format="ICO", sizes=[(s, s) for s in SIZES], append_images=images[:-1])
    print(target)
