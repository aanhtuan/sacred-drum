"""Pack the supplied transparent boss GIFs for Unity without changing frame pixels."""
import argparse
from io import BytesIO
from pathlib import Path
from zipfile import ZipFile

from PIL import Image


SHEETS = {
    "01_Idle.gif": "Idle",
    "02_Lunge_Bite.gif": "Pounce",
    "03_Tail_Swipe.gif": "Tail",
    "04_Ground_Slam.gif": "Slam",
    "05_Poison_Spit.gif": "Spit",
    "06_Enrage_Roar.gif": "Pulse",
    "07_Burrow_Ambush.gif": "Burrow",
    "08_Double_Claw.gif": "Claws",
    "09_Summon_Minions.gif": "Call",
    "10_Hit_Reaction.gif": "HitReaction",
    "11_Death.gif": "Defeat",
}


def pack(animation):
    width, height = animation.size
    sheet = Image.new("RGBA", (4 * width, (animation.n_frames + 3) // 4 * height))
    for index in range(animation.n_frames):
        animation.seek(index)
        frame = animation.convert("RGBA")
        if frame.getchannel("A").getextrema() != (0, 255):
            raise ValueError(f"Expected a transparent sprite at frame {index}")
        sheet.paste(frame, (index % 4 * width, index // 4 * height))
    return sheet


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("source_zip", type=Path)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    args.destination.mkdir(parents=True, exist_ok=True)
    with ZipFile(args.source_zip) as source:
        for gif, name in SHEETS.items():
            with Image.open(BytesIO(source.read(gif))) as animation:
                pack(animation).save(args.destination / f"{name}.png", optimize=True)


if __name__ == "__main__":
    main()
