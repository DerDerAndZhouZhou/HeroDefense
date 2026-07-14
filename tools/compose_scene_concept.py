from __future__ import annotations

import argparse
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


CANVAS = (1080, 1920)
FONT_CANDIDATES = (
    Path(r"C:\Windows\Fonts\msyh.ttc"),
    Path(r"C:\Windows\Fonts\simhei.ttf"),
)
SCENE_TEXT = {
    "entry": [(540, 180, "守桥大战", 72), (300, 470, "挑战次数 12", 36), (780, 470, "通关次数 5", 36), (540, 1660, "挑战", 58)],
    "rope": [(360, 112, "攻击 10", 32), (810, 112, "射速 4.0", 32)],
    "bridge": [(360, 112, "攻击 18", 32), (810, 112, "射速 4.8", 32)],
    "reward": [(540, 410, "获得 强化弹芯", 38)],
    "gate": [(760, 610, "攻击 +18", 46)],
    "boss": [(540, 140, "终局首领", 42)],
    "victory": [(540, 690, "通关", 72), (540, 825, "通关次数 6", 38), (540, 1440, "再次挑战", 52)],
    "failure": [(540, 690, "挑战失败", 68), (540, 825, "挑战次数 13", 38), (540, 1440, "再次挑战", 52), (540, 1585, "返回", 42)],
}


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--scene", required=True, choices=sorted(SCENE_TEXT))
    return parser.parse_args()


def load_font(size: int) -> ImageFont.FreeTypeFont:
    for candidate in FONT_CANDIDATES:
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size=size)
    raise FileNotFoundError("Microsoft YaHei or SimHei was not found in C:\\Windows\\Fonts")


def aspect_fill(image: Image.Image) -> Image.Image:
    target_w, target_h = CANVAS
    scale = max(target_w / image.width, target_h / image.height)
    resized = image.resize(
        (round(image.width * scale), round(image.height * scale)),
        Image.Resampling.LANCZOS,
    )
    left = (resized.width - target_w) // 2
    top = (resized.height - target_h) // 2
    return resized.crop((left, top, left + target_w, top + target_h))


def draw_centered_text(
    draw: ImageDraw.ImageDraw,
    x: int,
    y: int,
    value: str,
    size: int,
) -> None:
    font = load_font(size)
    stroke = max(2, size // 14)
    bounds = draw.textbbox((0, 0), value, font=font, stroke_width=stroke)
    width = bounds[2] - bounds[0]
    height = bounds[3] - bounds[1]
    draw.text(
        (x - width / 2, y - height / 2 - bounds[1]),
        value,
        font=font,
        fill=(255, 244, 213, 255),
        stroke_width=stroke,
        stroke_fill=(67, 33, 20, 255),
    )


def main() -> None:
    args = parse_args()
    source = Image.open(args.input).convert("RGBA")
    canvas = aspect_fill(source)
    draw = ImageDraw.Draw(canvas)
    for x, y, value, size in SCENE_TEXT[args.scene]:
        draw_centered_text(draw, x, y, value, size)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    canvas.convert("RGB").save(args.output, format="PNG", optimize=True)
    with Image.open(args.output) as check:
        if check.size != CANVAS:
            raise RuntimeError(f"Unexpected output size: {check.size}")


if __name__ == "__main__":
    main()
