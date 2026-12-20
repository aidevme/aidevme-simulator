"""Paints the surface textures of the city landmarks in Assets/Resources/City.

You only need this to change how the landmarks look; the pictures are already part of the project.
Every picture repeats without a seam. Alpha says how much the surface mirrors the sky. The glass,
metal, concrete and flat roofs of the landmarks are the pictures of the airport
(Tools/build_airport_textures.py).

    pip install numpy pillow
    python Tools/build_city_textures.py
"""
import pathlib

import numpy as np
from PIL import Image

OUT = pathlib.Path(__file__).resolve().parents[1] / "Assets" / "Resources" / "City"
random = np.random.default_rng(11)


def noise(scale, size):
    """Seamless noise between 0 and 1 with features of about `scale` pixels."""
    spectrum = np.fft.fft2(random.standard_normal((size, size)))
    fx = np.fft.fftfreq(size)[None, :]
    fy = np.fft.fftfreq(size)[:, None]
    result = np.fft.ifft2(spectrum * np.exp(-(fx * fx + fy * fy) * (scale * 2.2) ** 2)).real
    result -= result.min()
    return result / result.max()


def save(name, colour, mirror=0.0):
    """colour: H x W x 3 floats 0..255; mirror: a number or H x W floats 0..1."""
    alpha = np.broadcast_to(np.asarray(mirror, np.float32) * 255, colour.shape[:2])
    data = np.dstack([colour, alpha])
    Image.fromarray(np.clip(np.round(data), 0, 255).astype(np.uint8), "RGBA").save(OUT / f"{name}.png")
    print(f"{name}.png")


def axes(size):
    """Position in the picture from 0 to 1: x to the right, y from the top down."""
    x = np.broadcast_to((np.arange(size)[None, :] + 0.5) / size, (size, size))
    y = np.broadcast_to((np.arange(size)[:, None] + 0.5) / size, (size, size))
    return x, y


def blocks(size, courses, per_course, joint):
    """Stones laid in courses, every second course shifted by half a stone.
    Returns a random tone per stone (0..1) and 1 on the joints."""
    x, y = axes(size)
    row = np.floor(y * courses).astype(int)
    shifted = x * per_course + (row % 2) * 0.5
    column = np.floor(shifted).astype(int) % per_course
    tone = random.random((courses, per_course))[row, column]
    fy, fx = y * courses - row, shifted - np.floor(shifted)
    line = (fy < joint) | (fx < joint * courses / per_course)
    return tone, line.astype(np.float32)


def stone(size, base, courses, per_course, spread=0.22):
    tone, line = blocks(size, courses, per_course, 0.07)
    value = 1 - spread / 2 + tone * spread + (noise(3, size) - 0.5) * 0.12 + (noise(60, size) - 0.5) * 0.14
    value -= line * 0.2
    return np.asarray(base, np.float32)[None, None] * value[..., None]


def bands():
    # 8 m wide and 8 m high: two floors of the Roche towers, a white band and a ribbon of windows each.
    size = 1024
    x, y = axes(size)
    floor = (y * 2) % 1                                     # 0 at the top of a floor
    white = 232 + (noise(40, size) - 0.5) * 14
    colour = np.dstack([white, white, white * 0.99])
    colour -= ((floor > 0.40) & (floor < 0.425))[..., None] * 60   # the shadow under the band
    window = floor > 0.42
    pane = np.array([52, 74, 92], np.float32)[None, None] * (0.75 + 0.5 * (1 - floor)[..., None]) \
        + (noise(30, size)[..., None] - 0.5) * 22
    colour = np.where(window[..., None], pane, colour)
    mullion = window & ((x * 6) % 1 < 0.035)                # a post every 1.33 m
    colour[mullion] = 150
    blind = window & (np.floor(x * 6).astype(int) % 6 == np.floor(y * 2).astype(int) * 3 + 1) & (floor < 0.7)
    colour[blind] = 205                                     # a blind that is down
    save("Bands", colour, np.where(window & ~mullion & ~blind, 0.8, 0.05))


def sandstone():
    # 4 m across: red sandstone from the Wiesental in courses of half a metre.
    save("Sandstone", stone(512, (164, 90, 78), 8, 4))


def masonry():
    # 4 m across: pale limestone of the old bridge and the station.
    save("Masonry", stone(512, (176, 168, 150), 8, 4, 0.16))


def gothic():
    # 8 m wide and 16 m high: a bay of the minster with a pointed window between two buttresses.
    size = 1024
    x, y = axes(size)
    colour = stone(size, (164, 90, 78), 32, 8)
    cx, half = np.abs(x - 0.5) * 8, 1.25                    # metres from the middle of the bay
    height = (1 - y) * 16                                   # metres above the foot
    arch = 11.2 + (1 - np.clip(cx / half, 0, 1) ** 1.6) * 3.2    # a pointed arch
    opening = (cx < half) & (height > 4.2) & (height < arch)
    frame = (cx < half + 0.3) & (height > 3.9) & (height < arch + 0.3) & ~opening
    glass = np.array([34, 40, 52], np.float32)[None, None] + (noise(14, size)[..., None]) * \
        np.array([40, 30, 46], np.float32)[None, None]
    tracery = (cx < 0.09) | (np.abs(cx - half / 2 - 0.3) < 0.05) & (height > 10.4) | (np.abs(height - 10.4) < 0.08)
    colour = np.where(opening[..., None], glass, colour)
    colour[opening & tracery] = (150, 84, 66)
    colour[frame] = colour[frame] * 0.8 + 30
    buttress = cx > 3.4
    colour[buttress] = colour[buttress] * 1.1
    colour[(cx > 3.3) & (cx <= 3.4)] *= 0.6
    save("Gothic", colour, np.where(opening & ~tracery, 0.45, 0.0))


def tiles():
    # 4 m across: the glazed tiles of the minster roof, diamonds inside diamonds.
    size = 512
    x, y = axes(size)
    u, v = (x + y) * 2 % 1, (x - y) * 2 % 1
    ring = np.maximum(np.abs(u - 0.5), np.abs(v - 0.5)) * 2
    palette = np.array([(214, 176, 60), (38, 96, 62), (226, 220, 196), (38, 96, 62), (150, 58, 40)], np.float32)
    colour = palette[np.clip((ring * 5).astype(int), 0, 4)]
    course = (y * 32) % 1
    colour = colour * (0.82 + 0.18 * course)[..., None] * (0.9 + 0.2 * noise(2, size))[..., None]
    save("Tiles", colour, 0.12)


def roof_tiles():
    # 4 m across: plain red-brown tiles in rows, some darker with age.
    size = 512
    tone, line = blocks(size, 16, 20, 0.1)
    x, y = axes(size)
    course = (y * 16) % 1
    value = (0.8 + tone * 0.3) * (0.78 + 0.22 * course) - line * 0.12 + (noise(40, size) - 0.5) * 0.25
    save("RoofTiles", np.array([150, 82, 60], np.float32)[None, None] * value[..., None])


def facade():
    # 8 m wide and 8 m high: two floors of a plastered town house, four windows each in stone frames.
    size = 1024
    x, y = axes(size)
    floor, bay = (y * 2) % 1, (x * 4) % 1
    plaster = 222 + (noise(4, size) - 0.5) * 10 + (noise(80, size) - 0.5) * 22
    colour = np.dstack([plaster, plaster * 0.985, plaster * 0.95])
    wx, wy = np.abs(bay - 0.5), floor
    window = (wx < 0.27) & (wy > 0.22) & (wy < 0.74)
    frame = (wx < 0.33) & (wy > 0.18) & (wy < 0.79) & ~window
    bars = window & ((wx < 0.015) | (np.abs(wy - 0.4) < 0.012))
    pane = np.array([46, 58, 72], np.float32)[None, None] * (0.7 + 0.6 * (0.74 - wy)[..., None]) \
        + (noise(22, size)[..., None] - 0.5) * 20
    colour = np.where(window[..., None], pane, colour)
    colour[frame] = (168, 156, 140)
    colour[bars] = (214, 210, 200)
    cornice = floor < 0.035
    colour[cornice] = colour[cornice] * 0.82
    save("Facade", colour, np.where(window & ~bars, 0.55, 0.0))


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    bands()
    sandstone()
    masonry()
    gothic()
    tiles()
    roof_tiles()
    facade()


if __name__ == "__main__":
    main()
