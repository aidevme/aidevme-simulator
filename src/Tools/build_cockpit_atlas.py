"""Draws the cockpit's printed surfaces into Assets/Resources/CockpitAtlas.png.

    pip install pillow
    python Tools/build_cockpit_atlas.py

The atlas has 4 x 4 cells, numbered from the top left. Dial scales run clockwise from
-150 to +150 degrees, matching the needle angles in Cockpit.cs.
"""
import math
import pathlib

from PIL import Image, ImageDraw, ImageFilter, ImageFont

CELL, SCALE = 512, 2
S = CELL * SCALE
INK, DIM, AMBER = (232, 232, 224), (150, 150, 146), (255, 168, 60)
GREEN, YELLOW, RED = (60, 170, 80), (225, 190, 50), (205, 50, 40)
FACE = (17, 17, 19)


def font(size):
    return ImageFont.load_default(size * SCALE)


def cell():
    image = Image.new("RGB", (S, S), FACE)
    return image, ImageDraw.Draw(image)


def polar(angle, radius):
    a = math.radians(angle)
    return S / 2 + math.sin(a) * radius * S / 2, S / 2 - math.cos(a) * radius * S / 2


def tick(draw, angle, inner, outer, width, color=INK):
    draw.line([polar(angle, inner), polar(angle, outer)], fill=color, width=int(width * SCALE))


def text(draw, xy, string, size, color=INK):
    draw.text(xy, string, font=font(size), fill=color, anchor="mm")


def arc(draw, start, end, radius, width, color):
    r = radius * S / 2
    draw.arc([S / 2 - r, S / 2 - r, S / 2 + r, S / 2 + r], start - 90, end - 90, fill=color, width=int(width * SCALE))


def dial(title, unit, labels, minor, bands=(), start=-150, end=150, size=44):
    image, draw = cell()
    for a, b, color in bands:
        arc(draw, start + (end - start) * a, start + (end - start) * b, .93, 11, color)
    steps = (len(labels) - 1) * minor
    for i in range(steps + 1):
        angle = start + (end - start) * i / steps
        major = i % minor == 0
        tick(draw, angle, .76 if major else .83, .93, 6 if major else 2.5)
        if major:
            text(draw, polar(angle, .61), labels[i // minor], size)
    text(draw, (S / 2, S * .37), title, 24, DIM)
    text(draw, (S / 2, S * .66), unit, 22, DIM)
    return image


def heading_card():
    image, draw = cell()
    names = {0: "N", 90: "E", 180: "S", 270: "W"}
    for degrees in range(0, 360, 5):
        tick(draw, degrees, .80 if degrees % 10 == 0 else .86, .94, 5 if degrees % 30 == 0 else 2.5)
    for degrees in range(0, 360, 30):
        label = Image.new("L", (S, S), 0)
        ImageDraw.Draw(label).text((S / 2, S * .16), names.get(degrees, str(degrees // 10)),
                                   font=font(58 if degrees in names else 42), fill=255, anchor="mm")
        image.paste(AMBER if degrees == 0 else INK, mask=label.rotate(-degrees, Image.BICUBIC))
    return image


def turn_coordinator():
    image, draw = cell()
    for side in (-1, 1):
        tick(draw, side * 90, .76, .93, 8)
        tick(draw, side * 112, .76, .93, 8)
    text(draw, (S * .17, S * .70), "L", 40)
    text(draw, (S * .83, S * .70), "R", 40)
    text(draw, (S / 2, S * .24), "TURN COORDINATOR", 22, DIM)
    # Slip tube with its ball
    draw.rounded_rectangle([S * .30, S * .69, S * .70, S * .79], S * .05, fill=(196, 200, 178))
    draw.ellipse([S * .457, S * .697, S * .543, S * .783], fill=(16, 16, 16))
    for x in (.445, .555):
        draw.line([S * x, S * .69, S * x, S * .79], fill=(16, 16, 16), width=3 * SCALE)
    text(draw, (S / 2, S * .86), "2 MIN", 22, DIM)
    return image


def pair(title, left, right, left_value, right_value):
    """An engine instrument with two fixed pointers."""
    image, draw = cell()
    text(draw, (S / 2, S * .20), title, 34, DIM)
    for side, name, value in ((-1, left, left_value), (1, right, right_value)):
        arc(draw, *((-145, -35) if side < 0 else (35, 145)), .90, 12, GREEN)
        for i in range(6):
            tick(draw, side * (35 + 22 * i), .74, .90, 5 if i % 5 == 0 else 3)
        text(draw, (S * (.5 + side * .20), S * .80), name, 32)
        tick(draw, side * (145 - 110 * value), .16, .80, 9)
    draw.ellipse([S * .42, S * .42, S * .58, S * .58], fill=(38, 38, 40))
    return image


def radio(name, active, standby):
    image = Image.new("RGB", (S, S), (24, 24, 26))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle([S * .05, S * .10, S * .95, S * .62], 14 * SCALE, fill=(8, 6, 5))
    text(draw, (S / 2, S * .27), active, 92, AMBER)
    text(draw, (S / 2, S * .49), standby, 62, (176, 108, 34))
    text(draw, (S / 2, S * .74), name, 46)
    text(draw, (S / 2, S * .89), "PUSH TO SWAP", 26, DIM)
    return image


def placard(lines, size, background=(17, 17, 19), ink=INK):
    image = Image.new("RGB", (S, S), background)
    draw = ImageDraw.Draw(image)
    for i, line in enumerate(lines):
        text(draw, (S / 2, S * (i + .5) / len(lines)), line, size, ink)
    return image


def main():
    cells = [
        dial("AIRSPEED", "km/h", [str(v) for v in range(0, 1000, 100)], 5,
             [(.137 / .9, .42, GREEN), (.42, .90, YELLOW), (.985, 1, RED)]),
        dial("ALT", "1000 m", [str(v) for v in range(10)], 5, start=0, end=324, size=52),
        dial("CLIMB", "m/s", ["-50", "-40", "-30", "-20", "-10", "0", "10", "20", "30", "40", "50"], 2, size=34),
        dial("RPM", "x 100", [str(v) for v in range(0, 40, 5)], 5, [(.55, .80, GREEN), (.80, .857, YELLOW), (.985, 1, RED)]),
        heading_card(),
        turn_coordinator(),
        pair("OIL", "PSI", "°C", .62, .55),
        pair("FUEL", "L", "R", .78, .74),
        radio("COM 1", "118.500", "121.500"),
        radio("NAV 1", "113.90", "110.30"),
        placard(["MASTER"], 100),
        placard(["PUMP"], 120),
        placard(["LIGHTS"], 110),
        placard(["PITOT"], 120),
        placard(["HB-ALP"], 130, (205, 203, 196), (20, 20, 22)),
        placard(["AEROBATICS APPROVED", "Vne  880 km/h", "Vs  137 km/h", "NO SMOKING"], 42, (190, 188, 180), (20, 20, 22)),
    ]
    atlas = Image.new("RGB", (4 * CELL, 4 * CELL))
    for i, image in enumerate(cells):
        small = image.resize((CELL, CELL), Image.LANCZOS).filter(ImageFilter.UnsharpMask(1, 40))
        atlas.paste(small, (i % 4 * CELL, i // 4 * CELL))
    path = pathlib.Path(__file__).resolve().parents[1] / "Assets" / "Resources" / "CockpitAtlas.png"
    atlas.save(path, optimize=True)
    print(path, atlas.size)


if __name__ == "__main__":
    main()
