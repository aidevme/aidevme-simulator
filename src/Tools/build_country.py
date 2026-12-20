"""Builds the detailed map of a country in Assets/StreamingAssets/Countries/<code> from open geodata.

You only need this to add a country or change how its map looks; the generated files are already
part of the project.

    pip install numpy pillow
    python Tools/build_country.py --cache <folder for downloads> [code ...]

The map is in the Web Mercator projection, cut along the tiles of ZOOM. Outputs:
    map.json   placement of the map, towns and airports
    relief.gz  gzip of RGB8 pixels, row 0 = south: elevation colours with hill shading, lakes, and
               everything outside the country darkened
    lines.bin  uint32 number of lines, then for each line: uint8 kind (0 border of the country,
               1 other borders, 2 borders of counties, 3 rivers), uint32 number of points, and
               float32 longitude, float32 latitude for each point (little endian)
"""
import argparse
import concurrent.futures
import csv
import gzip
import io
import json
import math
import pathlib
import struct
import time
import urllib.request

import numpy as np
from PIL import Image, ImageDraw

COUNTRIES = {
    # code as in Natural Earth (ADM0_A3) and in Region.cs; iso is the code in the airport list.
    # zoom sets the detail: a tile is 256 pixels and about 27 km at zoom 10 in the middle of Europe.
    # box (west, south, east, north) leaves out the parts of a country that lie overseas.
    # extra lists airports of a neighbour that serve this country.
    "HUN": dict(iso="HU", zoom=10),
    "NLD": dict(iso="NL", zoom=10, box=(3.2, 50.7, 7.3, 53.7)),
    "FRA": dict(iso="FR", zoom=8, box=(-5.5, 41.2, 9.8, 51.3)),
    "CHE": dict(iso="CH", zoom=10, extra=["LFSB"]),
}
MARGIN = 0.3  # degrees of surroundings around the country
NATURAL_EARTH = "https://raw.githubusercontent.com/nvkelso/natural-earth-vector/v5.1.2/geojson/{}.geojson"
AIRPORTS_URL = "https://davidmegginson.github.io/ourairports-data/airports.csv"
DEM_URL = "https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{z}/{x}/{y}.png"
AIRPORT_KINDS = {"small_airport": 0, "medium_airport": 1, "large_airport": 2}  # no heliports, none that closed

# Colour of the land by altitude in metres.
TINTS = [(0, (118, 152, 108)), (120, 134, 164, 112), (250, 172, 184, 124), (450, 196, 184, 128),
         (800, 178, 150, 108), (1500, 150, 122, 98), (2500, 196, 192, 186), (4000, 250, 250, 250)]
TINTS = [(t[0], t[1]) if len(t) == 2 else (t[0], t[1:]) for t in TINTS]
WATER = (62, 104, 150)
SUN_AZIMUTH, SUN_ELEVATION, EXAGGERATION = 315.0, 45.0, 7.0


def download(url, path):
    if path.exists():
        return path
    for attempt in range(4):
        try:
            with urllib.request.urlopen(url, timeout=180) as response:
                data = response.read()
            path.write_bytes(data)
            return path
        except OSError:
            if attempt == 3:
                raise
            time.sleep(1 + attempt)


def natural_earth(cache, name):
    path = download(NATURAL_EARTH.format(name), cache / f"{name}.geojson")
    return json.loads(path.read_text(encoding="utf-8"))["features"]


def rings(geometry):
    """Outlines and holes of a polygon geometry, each as a list of (longitude, latitude)."""
    polygons = geometry["coordinates"] if geometry["type"] == "MultiPolygon" else [geometry["coordinates"]]
    return [[(p[0], p[1]) for p in ring] for polygon in polygons for ring in polygon]


def paths(geometry):
    lines = geometry["coordinates"] if geometry["type"] == "MultiLineString" else [geometry["coordinates"]]
    return [[(p[0], p[1]) for p in line] for line in lines]


def clip(line, box):
    """The parts of a line inside a box (west, south, east, north), keeping one point outside at each end."""
    west, south, east, north = box
    inside = [west <= x <= east and south <= y <= north for x, y in line]
    parts, part = [], []
    for i, point in enumerate(line):
        near = inside[i] or (i > 0 and inside[i - 1]) or (i + 1 < len(line) and inside[i + 1])
        if near:
            part.append(point)
        elif part:
            parts.append(part)
            part = []
    if part:
        parts.append(part)
    return [p for p in parts if len(p) >= 2]


def build(code, cache):
    iso, zoom = COUNTRIES[code]["iso"], COUNTRIES[code]["zoom"]
    limits, extra = COUNTRIES[code].get("box", (-180, -90, 180, 90)), COUNTRIES[code].get("extra", [])

    def within(longitude, latitude):
        return limits[0] <= longitude <= limits[2] and limits[1] <= latitude <= limits[3]
    out = pathlib.Path(__file__).resolve().parents[1] / "Assets" / "StreamingAssets" / "Countries" / code
    out.mkdir(parents=True, exist_ok=True)
    n = 2**zoom

    def tile_x(longitude):
        return (longitude + 180) / 360 * n

    def tile_y(latitude):
        return (1 - math.asinh(math.tan(math.radians(latitude))) / math.pi) / 2 * n

    countries = natural_earth(cache, "ne_10m_admin_0_countries")
    country = next(f for f in countries if f["properties"]["ADM0_A3"] == code)
    polygons = (country["geometry"]["coordinates"] if country["geometry"]["type"] == "MultiPolygon"
                else [country["geometry"]["coordinates"]])
    polygons = [polygon for polygon in polygons if all(within(p[0], p[1]) for p in polygon[0])]
    outline = [[(p[0], p[1]) for p in ring] for polygon in polygons for ring in polygon]
    west = min(x for ring in outline for x, _ in ring)
    east = max(x for ring in outline for x, _ in ring)
    south = min(y for ring in outline for _, y in ring)
    north = max(y for ring in outline for _, y in ring)
    x0, x1 = math.floor(tile_x(west - MARGIN)), math.ceil(tile_x(east + MARGIN))
    y0, y1 = math.floor(tile_y(north + MARGIN)), math.ceil(tile_y(south - MARGIN))
    tiles_x, tiles_y = x1 - x0, y1 - y0
    width, height = tiles_x * 256, tiles_y * 256
    box = (x0 / n * 360 - 180, math.degrees(math.atan(math.sinh(math.pi * (1 - 2 * y1 / n)))),
           x1 / n * 360 - 180, math.degrees(math.atan(math.sinh(math.pi * (1 - 2 * y0 / n)))))
    print(f"{code}: {tiles_x} x {tiles_y} tiles, {width} x {height} px")

    def pixels(line):
        return [((tile_x(x) - x0) * 256, (tile_y(y) - y0) * 256) for x, y in line]

    # Lines.
    lines = [(0, ring + ring[:1]) for ring in outline]
    for feature in countries:
        if feature is not country:
            for ring in rings(feature["geometry"]):
                lines += [(1, part) for part in clip(ring + ring[:1], box)]
    for feature in natural_earth(cache, "ne_10m_admin_1_states_provinces"):
        if feature["properties"]["adm0_a3"] == code:
            lines += [(2, ring + ring[:1]) for ring in rings(feature["geometry"]) if within(*ring[0])]
    for name in ("ne_10m_rivers_lake_centerlines", "ne_10m_rivers_europe"):
        for feature in natural_earth(cache, name):
            if feature["geometry"]:
                for path in paths(feature["geometry"]):
                    lines += [(3, part) for part in clip(path, box)]
    data = bytearray(struct.pack("<I", len(lines)))
    for kind, line in lines:
        data += struct.pack("<BI", kind, len(line))
        data += struct.pack(f"<{len(line) * 2}f", *[value for point in line for value in point])
    (out / "lines.bin").write_bytes(data)
    print(f"lines.bin: {len(lines)} lines, {len(data) / 1024:.0f} KB")

    # Relief.
    def fetch(job):
        x, y = job
        path = download(DEM_URL.format(z=zoom, x=x0 + x, y=y0 + y), cache / f"dem_{zoom}_{x0 + x}_{y0 + y}.png")
        rgb = np.asarray(Image.open(io.BytesIO(path.read_bytes())).convert("RGB"), np.float32)
        return job, rgb[..., 0] * 256 + rgb[..., 1] + rgb[..., 2] / 256 - 32768

    h = np.zeros((height, width), np.float32)
    with concurrent.futures.ThreadPoolExecutor(12) as pool:
        for (x, y), block in pool.map(fetch, [(x, y) for y in range(tiles_y) for x in range(tiles_x)]):
            h[y * 256:(y + 1) * 256, x * 256:(x + 1) * 256] = block

    levels = np.array([level for level, _ in TINTS], np.float32)
    colour = np.dstack([np.interp(h, levels, [tint[c] for _, tint in TINTS]) for c in range(3)])

    cell = 40075016.686 / n / 256 * math.cos(math.radians((south + north) / 2))  # metres per pixel
    dy, dx = np.gradient(h * EXAGGERATION, cell)  # dy is positive towards the south
    azimuth, elevation = math.radians(SUN_AZIMUTH), math.radians(SUN_ELEVATION)
    sun = (math.sin(azimuth) * math.cos(elevation), math.cos(azimuth) * math.cos(elevation), math.sin(elevation))
    shade = (-dx * sun[0] + dy * sun[1] + sun[2]) / np.sqrt(dx * dx + dy * dy + 1) / sun[2]
    colour *= np.clip(0.25 + 0.75 * shade, 0.35, 1.35)[..., None]

    water = Image.new("L", (width, height), 0)
    draw = ImageDraw.Draw(water)
    for name in ("ne_10m_lakes", "ne_10m_lakes_europe"):
        for feature in natural_earth(cache, name):
            for ring in rings(feature["geometry"]):
                if any(box[0] <= x <= box[2] and box[1] <= y <= box[3] for x, y in ring):
                    draw.polygon(pixels(ring), fill=255)
    colour[np.asarray(water) > 0] = WATER

    inside = Image.new("L", (width, height), 0)
    draw = ImageDraw.Draw(inside)
    for polygon in polygons:
        draw.polygon(pixels(polygon[0]), fill=255)
        for hole in polygon[1:]:
            draw.polygon(pixels(hole), fill=0)
    # Outside the country: darker and mostly grey.
    grey = colour.mean(axis=2, keepdims=True)
    colour = np.where(np.asarray(inside)[..., None] > 0, colour, (grey * 0.75 + colour * 0.25) * 0.42)
    # The sea, which the elevation data gives as depths. Land below sea level inside the country stays land.
    colour[(h <= 0) & (np.asarray(inside) == 0)] = np.array(WATER) * 0.45

    image = np.clip(np.round(colour), 0, 255).astype(np.uint8)[::-1]
    with gzip.GzipFile(out / "relief.gz", "wb", compresslevel=9, mtime=0) as stream:
        stream.write(image.tobytes())
    print(f"relief.gz: {(out / 'relief.gz').stat().st_size / 1e6:.1f} MB, heights {h.min():.0f}..{h.max():.0f} m")

    # Towns and airports.
    towns = []
    for feature in natural_earth(cache, "ne_10m_populated_places_simple"):
        p = feature["properties"]
        if p["adm0_a3"] == code and within(p["longitude"], p["latitude"]):
            towns.append(dict(name=p["name"], latitude=p["latitude"], longitude=p["longitude"],
                              population=int(p["pop_max"] or 0)))
    towns.sort(key=lambda town: -town["population"])

    airports = []
    path = download(AIRPORTS_URL, cache / "airports.csv")
    with open(path, encoding="utf-8", newline="") as stream:
        for row in csv.DictReader(stream):
            here = row["iso_country"] == iso and within(float(row["longitude_deg"]), float(row["latitude_deg"]))
            if (here or row["ident"] in extra) and row["type"] in AIRPORT_KINDS:
                airports.append(dict(
                    code=row["icao_code"] or row["gps_code"] or row["ident"], name=row["name"],
                    town=row["municipality"], kind=AIRPORT_KINDS[row["type"]],
                    latitude=float(row["latitude_deg"]), longitude=float(row["longitude_deg"]),
                    elevation=round(float(row["elevation_ft"] or 0) * 0.3048)))
    airports.sort(key=lambda airport: (-airport["kind"], airport["name"]))

    (out / "map.json").write_text(json.dumps(dict(
        code=code, name=country["properties"]["NAME_LONG"], zoom=zoom, tileX=x0, tileY=y0,
        tilesX=tiles_x, tilesY=tiles_y, west=west, south=south, east=east, north=north,
        towns=towns, airports=airports), indent=1, ensure_ascii=False), encoding="utf-8")
    print(f"map.json: {len(towns)} towns, {len(airports)} airports")
    return image


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--cache", type=pathlib.Path, required=True)
    parser.add_argument("--preview", type=pathlib.Path, help="also save the relief as a PNG here")
    parser.add_argument("countries", nargs="*", default=list(COUNTRIES))
    arguments = parser.parse_args()
    arguments.cache.mkdir(parents=True, exist_ok=True)
    for code in arguments.countries:
        image = build(code, arguments.cache)
        if arguments.preview:
            Image.fromarray(image[::-1]).save(arguments.preview)


if __name__ == "__main__":
    main()
