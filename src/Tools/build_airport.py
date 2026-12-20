"""Builds the layout of an airport in Assets/StreamingAssets/<region>/airport.json from OpenStreetMap.

You only need this to add an airport or to pick up changes in OpenStreetMap; the generated file is
already part of the project.

    python Tools/build_airport.py --cache <folder for downloads> [region ...]

Every outline in the file is a flat list of latitude, longitude, latitude, longitude, ...
Buildings: kind 0 = terminal, 1 = hangar, 2 = control tower, 3 = other.
"""
import argparse
import json
import pathlib
import time
import urllib.parse
import urllib.request

AIRPORTS = {
    # region folder: code, a box (south, west, north, east) around the airport, and the runway end to start from
    "Ferihegy": dict(code="LHBP", box=(47.395, 19.185, 47.475, 19.325), start="31L"),
    "Basel": dict(code="LFSB", box=(47.560, 7.490, 47.625, 7.560), start="15"),
    "Schiphol": dict(code="EHAM", box=(52.270, 4.690, 52.370, 4.810), start="24"),
    "Paris": dict(code="LFPG", box=(48.975, 2.480, 49.040, 2.640), start="26R"),
}
OVERPASS = ["https://overpass-api.de/api/interpreter", "https://overpass.kumi.systems/api/interpreter",
            "https://overpass.private.coffee/api/interpreter"]
QUERY = """[out:json][timeout:120];
(way["aeroway"]({box});relation["aeroway"]({box});way["building"]({box});relation["building"]({box});
 way["man_made"="tower"]({box}););
out geom;"""
TAXIWAY_WIDTH = {"taxiway": 23, "taxilane": 16, "stopway": 45}
DEFAULT_HEIGHT = {0: 16, 1: 18, 2: 40, 3: 7}
LEVEL_HEIGHT = 4.0


def download(box, path):
    if not path.exists():
        query = QUERY.format(box=",".join(str(v) for v in box))
        for attempt in range(9):
            # The public servers are often busy: go round them a few times.
            request = urllib.request.Request(OVERPASS[attempt % len(OVERPASS)],
                                             urllib.parse.urlencode({"data": query}).encode(),
                                             headers={"User-Agent": "airport-map-builder"})
            try:
                with urllib.request.urlopen(request, timeout=240) as response:
                    data = response.read()
                json.loads(data)
                path.write_bytes(data)
                break
            except (OSError, ValueError):
                if attempt == 8:
                    raise
                time.sleep(5 + attempt * 5)
    return json.loads(path.read_text(encoding="utf-8"))["elements"]


def points(geometry):
    return [(p["lat"], p["lon"]) for p in geometry]


def stitch(ways):
    """Joins ways that share end points into closed rings."""
    ways = [list(way) for way in ways if len(way) >= 2]
    rings = []
    while ways:
        ring = ways.pop()
        while ring[0] != ring[-1]:
            for i, way in enumerate(ways):
                if way[0] == ring[-1]:
                    ring += way[1:]
                elif way[-1] == ring[-1]:
                    ring += way[-2::-1]
                else:
                    continue
                del ways[i]
                break
            else:
                break  # an open outline: close it with a straight edge
        if ring[0] == ring[-1]:
            ring.pop()
        if len(ring) >= 3:
            rings.append(ring)
    return rings


def outlines(element):
    """The outer rings of a way or a multipolygon relation, each without a repeated last point."""
    if element["type"] == "way":
        return stitch([points(element["geometry"])])
    return stitch([points(m["geometry"]) for m in element["members"]
                   if m["type"] == "way" and m.get("role") != "inner" and "geometry" in m])


def inside(point, ring):
    y, x = point
    result = False
    for (y1, x1), (y2, x2) in zip(ring, ring[1:] + ring[:1]):
        if (y1 > y) != (y2 > y) and x < x1 + (x2 - x1) * (y - y1) / (y2 - y1):
            result = not result
    return result


def flat(ring):
    return [round(value, 7) for point in ring for value in point]


def number(text, default):
    try:
        return float(str(text).split()[0].replace(",", "."))
    except (ValueError, IndexError):
        return default


def build(region, cache):
    settings = AIRPORTS[region]
    elements = download(settings["box"], cache / f"osm_{settings['code']}.json")
    tagged = [e for e in elements if "tags" in e]
    # There may be other airfields in the box: take the one with the right code, or else the largest.
    aerodromes = [e for e in tagged if e["tags"].get("aeroway") == "aerodrome" and outlines(e)]
    named = [e for e in aerodromes if e["tags"].get("icao") == settings["code"]]
    aerodrome = max(named or aerodromes, key=lambda e: len(max(outlines(e), key=len)))
    boundary = max(outlines(aerodrome), key=len)

    def here(line):
        return inside((sum(p[0] for p in line) / len(line), sum(p[1] for p in line) / len(line)), boundary)

    runways, taxiways, aprons, bridges, buildings = {}, [], [], [], []
    for element in tagged:
        tags = element["tags"]
        kind = tags.get("aeroway")
        if element["type"] == "way" and kind == "runway":
            line = points(element["geometry"])
            if "/" not in tags.get("ref", "") or not here(line):
                continue
            low, high = tags["ref"].split("/")[:2]
            runway = runways.setdefault(tags["ref"], dict(name=tags["ref"], low=low, high=high, width=45, ends=[]))
            runway["width"] = max(runway["width"], number(tags.get("width"), 45))
            runway["ends"] += line  # a runway drawn in pieces: its ends are the two points furthest apart
        elif element["type"] == "way" and kind in TAXIWAY_WIDTH:
            if here(points(element["geometry"])):
                taxiways.append(dict(width=number(tags.get("width"), TAXIWAY_WIDTH[kind]),
                                     points=flat(points(element["geometry"]))))
        elif kind == "apron":
            aprons += [dict(points=flat(ring)) for ring in outlines(element) if here(ring)]
        elif element["type"] == "way" and kind == "jet_bridge":
            bridges.append(dict(points=flat(points(element["geometry"]))))

        if "building" in tags or kind in ("terminal", "hangar") or tags.get("man_made") == "tower":
            if tags.get("building") == "roof" or kind in ("jet_bridge", "apron"):
                continue
            tower = tags.get("tower:type") == "aircraft_control" or kind == "control_tower"
            what = 2 if tower else 0 if kind == "terminal" else 1 if kind == "hangar" or tags.get("building") == "hangar" else 3
            height = number(tags.get("height"), 0) or number(tags.get("building:levels"), 0) * LEVEL_HEIGHT
            for ring in outlines(element):
                centre = (sum(p[0] for p in ring) / len(ring), sum(p[1] for p in ring) / len(ring))
                if inside(centre, boundary):
                    buildings.append(dict(kind=what, height=height or DEFAULT_HEIGHT[what],
                                          name=tags.get("name", ""), points=flat(ring)))

    for runway in runways.values():
        ends = runway.pop("ends")
        a = max(ends, key=lambda p: (p[0] - ends[0][0]) ** 2 + (p[1] - ends[0][1]) ** 2)
        b = max(ends, key=lambda p: (p[0] - a[0]) ** 2 + (p[1] - a[1]) ** 2)
        runway["points"] = flat([a, b])
    runways = list(runways.values())
    print("runways:", ", ".join(r["name"] for r in runways))
    start = next(r for r in runways if settings["start"] in (r["low"], r["high"]))
    out = pathlib.Path(__file__).resolve().parents[1] / "Assets" / "StreamingAssets" / region / "airport.json"
    out.write_text(json.dumps(dict(
        code=settings["code"], name=aerodrome["tags"].get("name:en") or aerodrome["tags"].get("name", ""),
        start=settings["start"], boundary=flat(boundary), runways=runways, taxiways=taxiways, aprons=aprons,
        bridges=bridges, buildings=buildings), ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"{out}: {len(runways)} runways, {len(taxiways)} taxiways, {len(aprons)} aprons, "
          f"{len(bridges)} jet bridges, {len(buildings)} buildings, boundary of {len(boundary)} points, "
          f"start on {start['name']}, {out.stat().st_size / 1024:.0f} KB")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--cache", type=pathlib.Path, required=True)
    parser.add_argument("regions", nargs="*", default=list(AIRPORTS))
    arguments = parser.parse_args()
    arguments.cache.mkdir(parents=True, exist_ok=True)
    for region in arguments.regions:
        build(region, arguments.cache)


if __name__ == "__main__":
    main()
