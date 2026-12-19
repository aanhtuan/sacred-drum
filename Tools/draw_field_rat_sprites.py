"""Draw original 64 × 48 pixel frames for the Map 1 field rats."""
from pathlib import Path

from PIL import Image, ImageDraw


SIZE = (64, 48)
EDGE = "#1d1a22"
FUR = "#514551"
LIGHT = "#766572"
DARK = "#352e38"
WARM = "#ad756d"


def rat(stride=None, fallen=0):
    image = Image.new("RGBA", SIZE)
    draw = ImageDraw.Draw(image)
    stretched = stride in (2, 5)
    lift = (0, -2, -3, 0, -2, -3)[stride] if stride is not None else 0
    if fallen:
        lift = fallen * 2
    body_y = 26 + lift
    nose_x = 10 if stretched else 13
    tail = [(46, body_y + 1), (52, body_y + 2), (58, body_y - 1), (61, body_y - (stride or 0))]
    draw.line(tail, fill=EDGE, width=4)
    draw.line(tail, fill=WARM, width=2)
    foot = ((-5, 4), (0, 0), (5, -4), (4, -5), (0, 0), (-4, 5))[stride] if stride is not None else (0, 0)

    def leg(x, dx, ground, color):
        draw.line([(x, body_y + 4), (x + dx // 2, ground - 4), (x + dx, ground)], fill=EDGE, width=5)
        draw.line([(x, body_y + 4), (x + dx // 2, ground - 4), (x + dx, ground)], fill=color, width=3)
        draw.line([(x + dx - 3, ground), (x + dx, ground)], fill=WARM, width=2)

    leg(25, foot[1], 37, DARK)
    leg(43, foot[0], 37, DARK)
    outline = [(nose_x, body_y + 5), (nose_x + 3, body_y), (19, body_y - 5),
               (27, body_y - 7), (32, body_y - 12), (37, body_y - 10),
               (42, body_y - 11), (47, body_y - 7), (51, body_y),
               (47, body_y + 8), (36, body_y + 10), (23, body_y + 9), (16, body_y + 7)]
    draw.polygon(outline, fill=FUR, outline=EDGE, width=2)
    draw.polygon([(24, body_y - 4), (33, body_y - 10), (42, body_y - 9),
                  (47, body_y - 5), (34, body_y - 6), (28, body_y - 2)], fill=LIGHT)
    draw.line([(28, body_y + 4), (38, body_y + 6), (46, body_y + 4)], fill=DARK, width=3)
    draw.ellipse((20, body_y - 10, 29, body_y - 1), fill=DARK, outline=EDGE)
    draw.ellipse((22, body_y - 8, 26, body_y - 4), fill=WARM)
    draw.line([(15, body_y), (18, body_y - 1)], fill="#ffab69" if not fallen else DARK, width=2)
    draw.point((nose_x, body_y + 5), fill=WARM)
    draw.line([(12, body_y + 6), (7, body_y + 6)], fill=LIGHT)
    if not fallen:
        leg(25, foot[0], 42 if stride not in (1, 4) else 37, FUR)
        leg(43, foot[1], 41 if stride not in (1, 4) else 37, FUR)
    return image


def main():
    frames = [rat()] + [rat(stride) for stride in range(6)] + [rat(fallen=i) for i in range(1, 4)]
    sheet = Image.new("RGBA", (SIZE[0] * len(frames), SIZE[1]))
    for index, frame in enumerate(frames):
        sheet.paste(frame, (index * SIZE[0], 0))
    sheet.save(Path("Assets/_SacredDrum/02_Characters/Bosses/AshRat/Sprites/FieldRat.png"))


if __name__ == "__main__":
    main()
