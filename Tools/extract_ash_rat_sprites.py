"""Convert the Owner's ten numbered reference GIFs to game sprite sheets."""
import argparse
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

NAMES = ("Tail", "Pounce", "Spit", "Claws", "Slam", "Pulse", "Call", "Burrow", "Drum", "Defeat")


def strip_black_plate(frame):
    # Flood only dark pixels connected to the outside. Dark fur in the enclosed silhouette survives.
    rgba = frame.convert("RGBA")
    r, g, b, original_alpha = rgba.split()
    value = ImageChops.lighter(ImageChops.lighter(r, g), b)
    candidate = value.point(lambda x: 255 if x <= 12 else 0)
    bordered = Image.new("L", (frame.width + 2, frame.height + 2), 255)
    bordered.paste(candidate, (1, 1))
    ImageDraw.floodfill(bordered, (0, 0), 128)
    exterior = bordered.crop((1, 1, frame.width + 1, frame.height + 1)).point(lambda x: 255 if x == 128 else 0)
    edge = ImageChops.subtract(exterior.filter(ImageFilter.MaxFilter(3)), exterior)
    matte = ImageChops.subtract(Image.new("L", rgba.size, 255), exterior)
    fringe = value.point(lambda x: max(0, min(255, int((x - 10) * 255 / 38))))
    alpha = ImageChops.multiply(original_alpha, Image.composite(fringe, matte, edge))
    rgba.putalpha(alpha)
    return rgba


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("sources", type=Path)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    args.destination.mkdir(parents=True, exist_ok=True)
    files = {int(p.stem.rsplit("-", 1)[-1]): p for p in args.sources.glob("*.gif")
             if "rat" in p.name.lower() and p.stem.rsplit("-", 1)[-1].isdigit()}
    for number, name in enumerate(NAMES, 1):
        with Image.open(files[number]) as animation:
            width, height = animation.size
            sheet = Image.new("RGBA", (4 * width, ((animation.n_frames + 3) // 4) * height))
            for index in range(animation.n_frames):
                animation.seek(index)
                sheet.paste(strip_black_plate(animation), (index % 4 * width, index // 4 * height))
            sheet.save(args.destination / f"{name}.png", optimize=True)


if __name__ == "__main__":
    main()
