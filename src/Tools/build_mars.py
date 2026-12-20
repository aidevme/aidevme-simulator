"""Builds the terrain data of Mars in Assets/StreamingAssets/Mars: Jezero crater, from open data.

You only need this to change the area or the sun direction; the generated
files are already part of the project.

    pip install numpy pillow rasterio
    python Tools/build_mars.py --cache <folder for downloads>

The elevation and the image are the mosaics that the Mars 2020 mission made from stereo pairs of
the Context Camera (CTX) on Mars Reconnaissance Orbiter, 20 m and 5 m per pixel, published by the
USGS Astrogeology Science Center. The files are the same as those of build_terrain.py, with two
differences: heights are metres above the lowest point of the map, which terrain.json gives as
"datum" (metres above the Martian datum, the areoid), and the fourth channel of surface.gz is the
brightness of the ground in the image from orbit. There is no land cover: cover.gz is empty.

The map is laid out like a Web Mercator map of Mars, so that the game finds a latitude and longitude
(planetocentric, east positive) on it the same way as on Earth.
"""
import argparse
import json
import math
import pathlib

import numpy as np
import rasterio
from rasterio.enums import Resampling
from rasterio.transform import from_origin
from rasterio.warp import reproject

import build_terrain
from build_terrain import download, save, sun_visibility

RADIUS = 3396190.0                # the sphere the data is mapped on, metres
MERCATOR = f"+proj=merc +R={RADIUS} +units=m +no_defs"
MERCATOR_HALF = math.pi * RADIUS
ZOOM, TILES, SIZE = 13, 26, 4096  # 26 tiles of zoom 13 across: 64 km, one sample every 16 m
TILE_X0 = 5850                    # western edge, 77.08 E
NORTH_LATITUDE = 18.95
SUN_AZIMUTH = 240.0               # degrees clockwise from north: a low sun in the afternoon
SUN_ELEVATION = 30.0

SOURCE = "https://planetarymaps.usgs.gov/mosaic/mars2020_trn/CTX/ScienceInvestigationMaps_JPL/"
DEM = "M20_JezeroCrater_CTXDEM_20m.tif"
IMAGE = "M20_JezeroCrater_CTXortho_mosaic_5m.tif"


def warp(path, transform, resampling):
    """The part of a file that the map covers, on the grid of the map (row 0 = north)."""
    out = np.zeros((SIZE, SIZE), np.float32)
    with rasterio.open(path) as source:
        reproject(rasterio.band(source, 1), out, dst_transform=transform, dst_crs=MERCATOR,
                  dst_nodata=np.nan, resampling=resampling)
    if np.isnan(out).any():
        raise SystemExit(f"{path.name} does not cover the whole map")
    return out


def blur(a, radius):
    """Mean of a square around every sample."""
    for axis in (0, 1):
        padded = np.pad(a, [(radius + 1, radius) if k == axis else (0, 0) for k in (0, 1)], mode="edge")
        total = np.cumsum(padded, axis=axis, dtype=np.float64)
        count = a.shape[axis]
        upper = np.take(total, np.arange(count) + 2 * radius + 1, axis=axis)
        a = ((upper - np.take(total, np.arange(count), axis=axis)) / (2 * radius + 1)).astype(np.float32)
    return a


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--cache", type=pathlib.Path, required=True)
    cache = parser.parse_args().cache
    cache.mkdir(parents=True, exist_ok=True)
    for name in (DEM, IMAGE):
        download(SOURCE + name, cache / name)

    # The functions of build_terrain.py work on the grid that its globals describe.
    build_terrain.ZOOM, build_terrain.SIZE = ZOOM, SIZE
    build_terrain.SUN_AZIMUTH, build_terrain.SUN_ELEVATION = SUN_AZIMUTH, SUN_ELEVATION
    y0 = build_terrain.tile_y(NORTH_LATITUDE)
    north, south = build_terrain.tile_latitude(y0), build_terrain.tile_latitude(y0 + TILES)
    west = TILE_X0 / 2**ZOOM * 360 - 180
    east = (TILE_X0 + TILES) / 2**ZOOM * 360 - 180
    tile = 2 * MERCATOR_HALF / 2**ZOOM
    pixel = tile * TILES / SIZE
    transform = from_origin(TILE_X0 * tile - MERCATOR_HALF, MERCATOR_HALF - y0 * tile, pixel, pixel)
    cell = pixel * math.cos(math.radians((north + south) / 2))

    h = warp(cache / DEM, transform, Resampling.cubic)[::-1].copy()
    datum = math.floor(h.min() / 100) * 100
    print(f"heights {h.min():.0f}..{h.max():.0f} m, datum {datum} m, cell {cell:.2f} m, "
          f"lat {south:.3f}..{north:.3f}, lon {west:.3f}..{east:.3f}")
    h -= datum

    # The image shows dark sand and bright dust, and also the light and shade of its own afternoon sun,
    # which stood in the west as the sun of the game does.
    image = warp(cache / IMAGE, transform, Resampling.average)[::-1].copy()
    low, high = np.percentile(image, (1, 99))
    brightness = np.clip((image - low) / (high - low), 0, 1)

    # Stereo matching leaves a ripple of a metre or two in the heights; the slopes are taken a little wider.
    dz, dx = np.gradient(blur(h, 1), cell)
    length = np.sqrt(dx * dx + dz * dz + 1)

    def unit(a):
        return np.clip(np.round(a * 255), 0, 255).astype(np.uint8)

    out = pathlib.Path(__file__).resolve().parents[1] / "Assets" / "StreamingAssets" / "Mars"
    out.mkdir(parents=True, exist_ok=True)
    save(out / "heights.gz", np.clip(np.round(h * 8), 0, 65535).astype("<u2"))
    save(out / "surface.gz", np.dstack([
        unit(-dx / length * .5 + .5), unit(-dz / length * .5 + .5),
        unit(sun_visibility(h, cell)), unit(brightness)]))
    save(out / "cover.gz", np.zeros((SIZE, SIZE, 4), np.uint8))
    (out / "terrain.json").write_text(json.dumps({
        "size": SIZE, "cellSize": cell, "zoom": ZOOM, "tileX": TILE_X0, "tileY": y0, "tiles": TILES,
        "sunAzimuth": SUN_AZIMUTH, "sunElevation": SUN_ELEVATION, "datum": datum}, indent=2))


if __name__ == "__main__":
    main()
