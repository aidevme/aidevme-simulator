"""Builds the terrain data in Assets/StreamingAssets/<region> from open geodata.

You only need this to change a region or the sun direction; the generated
files are already part of the project.

    pip install numpy scipy pillow rasterio
    python Tools/build_terrain.py --cache <folder for downloads> [region ...]

Outputs (gzip, row 0 = south, column 0 = west, SIZE x SIZE samples):
    heights.gz  uint16 little endian, metres * 8
    surface.gz  RGBA8: normal.x, normal.z, sun visibility, bare rock
    cover.gz    RGBA8: forest, snow/ice, water, built-up
    terrain.json  geographic placement and sun direction
"""
import argparse
import concurrent.futures
import gzip
import io
import json
import math
import pathlib
import time
import urllib.request

import numpy as np
import rasterio
from PIL import Image
from rasterio.enums import Resampling
from rasterio.transform import from_origin
from rasterio.warp import reproject

REGIONS = {
    # zoom sets the grid (12: about 26 m, 13: about 13 m) and, with 16 x 16 tiles, the map size.
    # tile_x0 is the western edge; cover is the 3 x 3 degree land-cover file that contains the map.
    "Alps": dict(zoom=12, tile_x0=2130, north=46.77, cover="N45E006"),
    "Budakeszi": dict(zoom=13, tile_x0=4519, north=47.80, cover="N45E018"),
    # Budapest Liszt Ferenc airport in the middle.
    "Ferihegy": dict(zoom=13, tile_x0=4526, north=47.68, cover="N45E018"),
    # EuroAirport Basel-Mulhouse, with Basel, Mulhouse and the Jura.
    "Basel": dict(zoom=13, tile_x0=4259, north=47.83, cover="N45E006"),
    # Amsterdam Schiphol, with Amsterdam, Haarlem and the coast.
    "Schiphol": dict(zoom=13, tile_x0=4196, north=52.53, cover="N51E003"),
    # Paris Charles de Gaulle, with the north of Paris.
    "Paris": dict(zoom=13, tile_x0=4142, north=49.24, cover="N48E000"),
}
TILES = 16                        # 16 x 16 tiles of 256 px
SIZE = TILES * 256
ZOOM = TILE_X0 = NORTH_LATITUDE = COVER = None  # set by main() for each region
SUN_AZIMUTH = 225.0               # degrees clockwise from north
SUN_ELEVATION = 36.0
MERCATOR_HALF = 20037508.342789244

DEM_URL = "https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{z}/{x}/{y}.png"
COVER_URL = (
    "https://esa-worldcover.s3.eu-central-1.amazonaws.com/v200/2021/map/"
    "ESA_WorldCover_10m_2021_v200_{}_Map.tif"
)


def tile_y(latitude):
    r = math.radians(latitude)
    return int((1 - math.asinh(math.tan(r)) / math.pi) / 2 * 2**ZOOM)


def tile_latitude(y):
    return math.degrees(math.atan(math.sinh(math.pi * (1 - 2 * y / 2**ZOOM))))


def download(url, path):
    if path.exists():
        return
    for attempt in range(4):
        try:
            with urllib.request.urlopen(url, timeout=120) as response:
                data = response.read()
            path.write_bytes(data)
            return
        except OSError:
            if attempt == 3:
                raise
            time.sleep(1 + attempt)


def load_heights(cache, y0):
    jobs = [(x, y) for y in range(TILES) for x in range(TILES)]

    def fetch(job):
        x, y = TILE_X0 + job[0], y0 + job[1]
        path = cache / f"dem_{ZOOM}_{x}_{y}.png"
        download(DEM_URL.format(z=ZOOM, x=x, y=y), path)
        rgb = np.asarray(Image.open(io.BytesIO(path.read_bytes())).convert("RGB"), np.float32)
        return job, rgb[..., 0] * 256 + rgb[..., 1] + rgb[..., 2] / 256 - 32768

    heights = np.zeros((SIZE, SIZE), np.float32)
    with concurrent.futures.ThreadPoolExecutor(12) as pool:
        for (x, y), block in pool.map(fetch, jobs):
            heights[y * 256:(y + 1) * 256, x * 256:(x + 1) * 256] = block
    return heights


def load_cover(cache, y0):
    """Fraction of every terrain cell covered by each land-cover class."""
    path = cache / f"worldcover_{COVER}.tif"
    download(COVER_URL.format(COVER), path)
    pixel = 2 * MERCATOR_HALF / 2**ZOOM / 256
    transform = from_origin(
        TILE_X0 * 256 * pixel - MERCATOR_HALF, MERCATOR_HALF - y0 * 256 * pixel, pixel, pixel)
    classes = {"forest": (10, 20), "snow": (70,), "water": (80,), "built": (50,), "bare": (60, 100)}
    result = {}
    with rasterio.open(path) as source:
        west = TILE_X0 / 2**ZOOM * 360 - 180
        east = (TILE_X0 + TILES) / 2**ZOOM * 360 - 180
        window = source.window(west - .01, tile_latitude(y0 + TILES) - .01,
                               east + .01, tile_latitude(y0) + .01).round_offsets().round_lengths()
        codes = source.read(1, window=window)
        for name, values in classes.items():
            out = np.zeros((SIZE, SIZE), np.float32)
            reproject(np.isin(codes, values).astype(np.float32), out,
                      src_transform=source.window_transform(window), src_crs=source.crs,
                      dst_transform=transform, dst_crs="EPSG:3857", resampling=Resampling.average)
            result[name] = out
    return result


def sun_visibility(h, cell):
    """1 where the sun is visible, 0 in terrain shadow (row 0 = south)."""
    azimuth, slope = math.radians(SUN_AZIMUTH), math.tan(math.radians(SUN_ELEVATION))
    east, north = math.sin(azimuth), math.cos(azimuth)
    rows, cols = np.arange(SIZE), np.arange(SIZE)
    steepest = np.full_like(h, -10)
    reach = int((h.max() - h.min()) / slope / cell) + 1
    for step in range(2, reach):
        r = np.clip(np.round(rows + north * step).astype(int), 0, SIZE - 1)
        c = np.clip(np.round(cols + east * step).astype(int), 0, SIZE - 1)
        np.maximum(steepest, (h[np.ix_(r, c)] - h) / (step * cell), out=steepest)
    t = np.clip((slope + .04 - steepest) / .08, 0, 1)
    return t * t * (3 - 2 * t)


def save(path, array):
    with gzip.GzipFile(path, "wb", compresslevel=9, mtime=0) as stream:
        stream.write(array.tobytes())
    print(f"{path.name}: {path.stat().st_size / 1e6:.1f} MB")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--cache", type=pathlib.Path, required=True)
    parser.add_argument("regions", nargs="*", default=list(REGIONS))
    arguments = parser.parse_args()
    arguments.cache.mkdir(parents=True, exist_ok=True)
    for name in arguments.regions:
        print(name)
        build(name, arguments.cache)


def build(name, cache):
    global ZOOM, TILE_X0, NORTH_LATITUDE, COVER
    ZOOM, TILE_X0, NORTH_LATITUDE, COVER = (REGIONS[name][k] for k in ("zoom", "tile_x0", "north", "cover"))
    out = pathlib.Path(__file__).resolve().parents[1] / "Assets" / "StreamingAssets" / name
    out.mkdir(parents=True, exist_ok=True)

    y0 = tile_y(NORTH_LATITUDE)
    north, south = tile_latitude(y0), tile_latitude(y0 + TILES)
    west = TILE_X0 / 2**ZOOM * 360 - 180
    east = (TILE_X0 + TILES) / 2**ZOOM * 360 - 180
    cell = (2 * MERCATOR_HALF / 2**ZOOM / 256) * math.cos(math.radians((north + south) / 2))

    h = load_heights(cache, y0)[::-1].copy()
    cover = {k: v[::-1] for k, v in load_cover(cache, y0).items()}
    # Melt ponds and shadows on high glaciers are classified as water.
    glacier_pond = np.where(h > 2600, cover["water"], 0)
    cover["water"] = cover["water"] - glacier_pond
    cover["snow"] = cover["snow"] + glacier_pond
    print(f"heights {h.min():.0f}..{h.max():.0f} m, cell {cell:.2f} m, "
          f"lat {south:.3f}..{north:.3f}, lon {west:.3f}..{east:.3f}")
    print({k: round(float(v.mean()), 3) for k, v in cover.items()})

    dz, dx = np.gradient(h, cell)
    length = np.sqrt(dx * dx + dz * dz + 1)

    def unit(a):
        return np.clip(np.round(a * 255), 0, 255).astype(np.uint8)

    save(out / "heights.gz", np.clip(np.round(h * 8), 0, 65535).astype("<u2"))
    save(out / "surface.gz", np.dstack([
        unit(-dx / length * .5 + .5), unit(-dz / length * .5 + .5),
        unit(sun_visibility(h, cell)), unit(cover["bare"])]))
    save(out / "cover.gz", np.dstack([unit(cover[k]) for k in ("forest", "snow", "water", "built")]))

    (out / "terrain.json").write_text(json.dumps({
        "size": SIZE, "cellSize": cell, "zoom": ZOOM, "tileX": TILE_X0, "tileY": y0, "tiles": TILES,
        "sunAzimuth": SUN_AZIMUTH, "sunElevation": SUN_ELEVATION}, indent=2))


if __name__ == "__main__":
    main()
