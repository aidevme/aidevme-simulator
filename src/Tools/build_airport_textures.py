"""Paints the surface textures of the airport in Assets/Resources/Airport.

You only need this to change how pavement and buildings look; the pictures are already part of
the project. Every picture repeats without a seam. Alpha says how much the surface mirrors the sky.

    pip install numpy pillow
    python Tools/build_airport_textures.py
"""
import pathlib

import numpy as np
from PIL import Image

SIZE = 1024
OUT = pathlib.Path(__file__).resolve().parents[1] / "Assets" / "Resources" / "Airport"
random = np.random.default_rng(7)


def noise(scale, size=SIZE):
    """Seamless noise between 0 and 1 with features of about `scale` pixels."""
    spectrum = np.fft.fft2(random.standard_normal((size, size)))
    fx = np.fft.fftfreq(size)[None, :]
    fy = np.fft.fftfreq(size)[:, None]
    result = np.fft.ifft2(spectrum * np.exp(-(fx * fx + fy * fy) * (scale * 2.2) ** 2)).real
    result -= result.min()
    return result / result.max()


def cloudy(*scales):
    return sum(noise(s) for s in scales) / len(scales)


def save(name, colour, mirror=0.0):
    """colour: H x W x 3 floats 0..255; mirror: a number or H x W floats 0..1."""
    alpha = np.broadcast_to(np.asarray(mirror, np.float32) * 255, colour.shape[:2])
    data = np.dstack([colour, alpha])
    Image.fromarray(np.clip(np.round(data), 0, 255).astype(np.uint8), "RGBA").save(OUT / f"{name}.png")
    print(f"{name}.png")


def grid(period, width, axis, offset=0):
    """1 on lines `width` pixels wide every `period` pixels along an axis."""
    position = (np.arange(SIZE) - offset) % period
    line = ((position < width / 2) | (position > period - width / 2)).astype(np.float32)
    return np.broadcast_to(line[None, :] if axis == 0 else line[:, None], (SIZE, SIZE))


def asphalt():
    # 8 m across: fine aggregate, darker and lighter patches, faint streaks along the runway.
    grain = random.random((SIZE, SIZE))
    stones = (grain > 0.93) * 34 - (grain < 0.08) * 16
    streaks = np.broadcast_to(noise(18)[:1, :], (SIZE, SIZE)) * 0.6 + noise(60) * 0.4
    value = 58 + cloudy(3, 40, 220) * 26 + stones * (0.5 + noise(2)) + (streaks - 0.5) * 14
    save("Asphalt", np.dstack([value * 1.0, value * 1.0, value * 1.03]))


def concrete():
    # 15 m across: four slabs of 7.5 m with joints, stains and wear.
    value = 150 + cloudy(4, 60, 300) * 36 + (random.random((SIZE, SIZE)) - 0.5) * 14
    slab = SIZE // 2
    for axis in (0, 1):
        joint = grid(slab, 5, axis)
        soft = grid(slab, 26, axis)
        value = value - soft * 9 - joint * 62
    # Every slab has its own tone.
    tones = random.random((2, 2)) * 14 - 7
    value += np.kron(tones, np.ones((slab, slab)))
    stains = np.clip((noise(45) - 0.62) * 6, 0, 1)
    value -= stains * 13
    save("Concrete", np.dstack([value * 1.0, value * 0.985, value * 0.95]))


def glass():
    # 6 m wide and 8 m high: two floors of four panes each, in aluminium frames.
    pane_w, floor_h = SIZE // 4, SIZE // 2
    y = np.arange(SIZE)[:, None] % floor_h / floor_h   # 0 at the top of a floor
    sky = np.array([122, 160, 196], np.float32)
    deep = np.array([34, 62, 84], np.float32)
    shade = np.broadcast_to(0.25 + 0.75 * (1 - y) ** 1.4, (SIZE, SIZE))
    tones = np.kron(random.random((2, 4)) * 0.3 + 0.85, np.ones((floor_h, pane_w)))
    colour = (deep[None, None] + (sky - deep)[None, None] * shade[..., None]) * tones[..., None]
    colour += (cloudy(30, 120)[..., None] - 0.5) * 28           # what the glass mirrors
    mirror = np.full((SIZE, SIZE), 0.85, np.float32)

    # A band of dark panels hides each floor slab.
    band = (np.broadcast_to(y, (SIZE, SIZE)) > 0.84)
    colour[band] = colour[band] * 0.35 + np.array([30, 36, 42])
    mirror[band] = 0.45
    frame = np.maximum(grid(pane_w, 14, 0), grid(floor_h, 16, 1))
    thin = grid(floor_h, 8, 1, offset=int(floor_h * 0.84))
    frame = np.maximum(frame, thin)
    metal = 168 + noise(3) * 22
    colour = colour * (1 - frame[..., None]) + metal[..., None] * frame[..., None]
    save("Glass", colour, mirror * (1 - frame) + 0.15 * frame)


def panels():
    # 8 m wide and 8 m high: two floors of light cladding with a ribbon of windows.
    floor_h = SIZE // 2
    y = np.broadcast_to(np.arange(SIZE)[:, None] % floor_h / floor_h, (SIZE, SIZE))
    value = 196 + cloudy(4, 80) * 22
    colour = np.dstack([value, value * 0.99, value * 0.96])
    for axis, period in ((0, SIZE // 4), (1, floor_h)):
        colour -= grid(period, 4, axis)[..., None] * 46
    # Rain streaks below the windows.
    streaks = np.broadcast_to(noise(6)[:1, :], (SIZE, SIZE))
    colour -= (np.clip(streaks - 0.55, 0, 1) * 2 * (y > 0.6) * 26)[..., None]

    window = (y > 0.22) & (y < 0.6) & (grid(SIZE // 8, 10, 0) < 0.5)
    pane = np.array([44, 66, 86], np.float32)[None, None] * (0.7 + 0.6 * (0.6 - y)[..., None]) \
        + (cloudy(25, 90)[..., None] - 0.5) * 26
    colour = np.where(window[..., None], pane, colour)
    edge = (y > 0.205) & (y < 0.615) & ~window & (grid(SIZE // 8, 10, 0) > 0.5)
    colour[edge] = 96
    save("Panels", colour, np.where(window, 0.8, 0.04))


def metal():
    # 4 m across: upright profiled sheets, pale grey, with streaks and a seam every metre.
    x = np.arange(SIZE)[None, :]
    ribs = 0.5 + 0.5 * np.cos(x / 16 * 2 * np.pi)                # a rib every 6 cm
    profile = np.broadcast_to(0.78 + 0.22 * ribs ** 0.6, (SIZE, SIZE))
    streaks = np.broadcast_to(noise(4)[:1, :], (SIZE, SIZE))
    value = (206 + cloudy(60, 240) * 20 - np.clip(streaks - 0.5, 0, 1) * 34) * profile
    value -= grid(SIZE // 4, 3, 0) * 40 + grid(SIZE // 2, 3, 1) * 22
    save("Metal", np.dstack([value * 0.98, value * 1.0, value * 1.02]), 0.08)


def roof():
    # 10 m across: grey roofing in sheets, with patches and pale gravel dust.
    value = 96 + cloudy(5, 70, 260) * 34 + (random.random((SIZE, SIZE)) - 0.5) * 12
    value -= grid(SIZE // 5, 3, 0) * 26 + grid(SIZE // 2, 3, 1) * 16
    patches = np.clip((noise(50) - 0.66) * 8, 0, 1)
    value += patches * 22
    save("Roof", np.dstack([value * 1.0, value * 0.99, value * 0.97]))


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    asphalt()
    concrete()
    glass()
    panels()
    metal()
    roof()


if __name__ == "__main__":
    main()
