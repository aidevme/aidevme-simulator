"""Builds the landmarks of a city in Assets/StreamingAssets/<region>/city.json from OpenStreetMap.

You only need this to add a landmark or to pick up changes in OpenStreetMap; the generated file is
already part of the project.

    python Tools/build_city.py --cache <folder for downloads>

Every outline in the file is a flat list of latitude, longitude, latitude, longitude, ...
A building is one block from `low` to `height` metres above the ground; a landmark made of several
blocks has several entries with the same name. `style` chooses the material or the hand-made model
in Assets/Scripts/CityGeometry.cs. A bridge has the two ends of its centre line and its width.
"""
import argparse
import json
import math
import pathlib
import re
import time
import urllib.request

API = "https://api.openstreetmap.org/api/0.6/map.json?bbox={},{},{},{}"
LEVEL = 3.8  # metres per floor where only the number of floors is known

# Small pieces of the map (west, south, east, north), one download each.
BOXES = {
    "roche": (7.603, 47.556, 7.611, 47.5605), "minster": (7.590, 47.5555, 7.5945, 47.5575),
    "messe": (7.597, 47.562, 7.604, 47.566), "sbb": (7.585, 47.546, 7.594, 47.5495),
    "joggeli": (7.617, 47.540, 7.624, 47.5435), "rathaus": (7.586, 47.5575, 7.5895, 47.559),
    "spalentor": (7.580, 47.5575, 7.583, 47.5588), "chrischona": (7.685, 47.5705, 7.689, 47.573),
    "novartis": (7.574, 47.570, 7.584, 47.578), "b_schwarzwald": (7.612, 47.555, 7.620, 47.561),
    "b_wettstein": (7.595, 47.5545, 7.601, 47.559), "b_mittlere": (7.587, 47.559, 7.592, 47.5615),
    "b_johanniter": (7.582, 47.563, 7.588, 47.567), "b_dreirosen": (7.580, 47.569, 7.588, 47.573),
    "b_dreilaender": (7.585, 47.590, 7.593, 47.593), "dreilaendereck": (7.586, 47.5885, 7.591, 47.5905),
}

# name, style, box, element ("way 123", "relation 123" or "node 123"), height and low if the map has none.
BUILDINGS = [
    ("Roche Tower 2", "roche2", "roche", "way 317511699", 205, 0),
    ("Basel Minster", "minster", "minster", "way 137472252", 20, 0),
    ("Basel Minster", "minstertower", "minster", "way 407464919", 64, 0),   # Georgsturm
    ("Basel Minster", "minstertower", "minster", "way 407464920", 63, 0),   # Martinsturm
    ("Minster cloister", "sandstone", "minster", "relation 7744965", 9, 0),
    ("Messeturm", "tower", "messe", "way 315916699", 106, 0),
    ("Messe Basel", "messe", "messe", "way 315916510", 36.2, 9.7),
    ("Messe Basel", "messe", "messe", "relation 18445990", 31.6, 9.7),
    ("Messe Basel", "metal", "messe", "way 1344381609", 31.6, 0),
    ("Messe Halle 1", "stone", "messe", "way 315916587", 22, 0),
    ("Messe Halle 2", "stone", "messe", "relation 4250814", 20, 0),
    ("Congress Center", "glass", "messe", "way 315877850", 28, 0),
    ("Claraturm", "dark", "messe", "way 1066854142", 96, 0),
    ("Basel SBB", "station", "sbb", "way 100712891", 15, 0),
    ("BIS", "panels", "sbb", "way 100780159", 9, 0),
    ("BIS", "bis", "sbb", "way 100780162", 69, 0),
    ("Baloise Park", "tower", "sbb", "way 900453681", 89, 0),
    ("Baloise Park", "glass", "sbb", "way 900453682", 42, 0),
    ("Baloise Park", "glass", "sbb", "way 900453683", 34, 0),
    ("Baloise Park", "glass", "sbb", "way 100780929", 28, 0),
    ("Meret Oppenheim Hochhaus", "dark", "sbb", "way 1306154156", 81, 0),
    ("Meret Oppenheim Hochhaus", "dark", "sbb", "way 1306154154", 52, 0),
    ("Markthalle", "dome", "sbb", "way 117484097", 28, 0),
    ("Peter Merian Haus", "glass", "sbb", "way 102270802", 24, 0),
    ("Elsässertor", "glass", "sbb", "relation 19913445", 22, 0),
    ("St. Jakob-Park", "stadium", "joggeli", "way 24887273", 26, 0),
    ("St. Jakob-Turm", "tower", "joggeli", "way 97330670", 71, 0),
    ("St. Jakobshalle", "panels", "joggeli", "way 38859151", 16, 0),
    ("Rathaus", "red", "rathaus", "relation 7634307", 17, 0),
    ("Rathaus", "rathaustower", "rathaus", "way 531737103", 40, 0),
    ("Spalentor", "spalentor", "spalentor", "relation 3531078", 40, 0),
    ("St. Chrischona tower", "tvtower", "chrischona", "way 138228792", 250, 0),
    ("Dreiländereck", "pylon", "dreilaendereck", "node 252822593", 18, 0),
]
# Whole sites: every building in a box whose name matches, with the style for towers and for the rest.
SITES = [
    ("Roche", "roche", r"^Bau \d+$", "roche", "panels", 40, 20),
    ("Novartis Campus", "novartis", r"WSJ-\d+$|^Forum \d|^Square \d|^Fabrikstrasse \d", "glass", "campus", 40, 22),
]
# The stepped tower of Roche is drawn in the map floor by floor: all parts inside this outline.
PARTS = [("Roche Tower 1", "roche", "roche", "way 680531949")]

# name, style, box, outline of the whole bridge, and the width of the deck where the outline is wider
# than the deck (slip roads, the noses of the piers).
BRIDGES = [
    ("Schwarzwaldbrücke", "girder", "b_schwarzwald", "way 413303455", 36),
    ("Railway bridge", "rail", "b_schwarzwald", "way 413301019", 0),
    ("Railway bridge", "rail", "b_schwarzwald", "way 413301020", 0),
    ("Wettsteinbrücke", "steelarch", "b_wettstein", "way 712199705", 0),
    ("Mittlere Brücke", "stone", "b_mittlere", "way 653605685", 19),
    ("Johanniterbrücke", "girder", "b_johanniter", "way 645606133", 0),
    ("Dreirosenbrücke", "truss", "b_dreirosen", "way 645597461", 0),
    ("Dreiländerbrücke", "bowstring", "b_dreilaender", "way 669208053", 0),
]


class Extract:
    """One downloaded piece of the map."""

    def __init__(self, name, cache):
        path = cache / f"osm_{name}.json"
        if not path.exists():
            request = urllib.request.Request(API.format(*BOXES[name]), headers={"User-Agent": "city-map-builder"})
            with urllib.request.urlopen(request, timeout=180) as response:
                path.write_bytes(response.read())
            time.sleep(1)  # be gentle with the public server
        elements = json.loads(path.read_text(encoding="utf-8"))["elements"]
        self.elements = elements
        self.by_id = {(e["type"], e["id"]): e for e in elements}

    def line(self, way):
        nodes = [self.by_id.get(("node", n)) for n in way["nodes"]]
        return [(n["lat"], n["lon"]) for n in nodes if n]

    def ring(self, element):
        """The outer outline of a way or a multipolygon, without a repeated last point."""
        if element["type"] == "node":
            return [(element["lat"], element["lon"])]
        if element["type"] == "way":
            ring = self.line(element)
        else:
            outer = [self.by_id.get(("way", m["ref"])) for m in element["members"]
                     if m["type"] == "way" and m["role"] != "inner"]
            ring = max((self.line(w) for w in outer if w), key=len)
        return ring[:-1] if ring[0] == ring[-1] else ring

    def find(self, reference):
        kind, number = reference.split()
        return self.by_id[(kind, int(number))]


def number(text):
    try:
        return float(str(text).split()[0].split(";")[0].replace(",", "."))
    except (ValueError, IndexError):
        return 0.0


def inside(point, ring):
    y, x = point
    result = False
    for (y1, x1), (y2, x2) in zip(ring, ring[1:] + ring[:1]):
        if (y1 > y) != (y2 > y) and x < x1 + (x2 - x1) * (y - y1) / (y2 - y1):
            result = not result
    return result


def centre(ring):
    return sum(p[0] for p in ring) / len(ring), sum(p[1] for p in ring) / len(ring)


def metres(ring, origin):
    """East and north of a point, in metres."""
    k = math.cos(math.radians(origin[0])) * 111320
    return [((lon - origin[1]) * k, (lat - origin[0]) * 110540) for lat, lon in ring]


def axis(ring):
    """The centre line and the width of a long outline: its narrowest surrounding rectangle."""
    origin = centre(ring)
    points = metres(ring, origin)
    best = None
    for (x1, y1), (x2, y2) in zip(points, points[1:] + points[:1]):
        length = math.hypot(x2 - x1, y2 - y1)
        if length < 1:
            continue
        ux, uy = (x2 - x1) / length, (y2 - y1) / length
        along = [x * ux + y * uy for x, y in points]
        across = [-x * uy + y * ux for x, y in points]
        size = (max(along) - min(along), max(across) - min(across))
        if size[0] >= size[1] and (best is None or size[1] < best[0]):
            middle = (max(across) + min(across)) / 2
            best = (size[1], [(a * ux - middle * uy, a * uy + middle * ux) for a in (min(along), max(along))])
    k = math.cos(math.radians(origin[0])) * 111320
    return best[0], [(origin[0] + y / 110540, origin[1] + x / k) for x, y in best[1]]


def flat(ring):
    return [round(value, 7) for point in ring for value in point]


def heights(tags, height, low):
    top = number(tags.get("height")) or number(tags.get("building:levels")) * LEVEL or height
    bottom = number(tags.get("min_height")) or low
    return top, bottom


def build(cache):
    extracts = {name: Extract(name, cache) for name in BOXES}
    buildings, used = [], set()

    def add(name, style, element, ring, height, low):
        buildings.append(dict(name=name, style=style, height=round(height, 1), low=round(low, 1), points=flat(ring)))
        used.add((element["type"], element["id"]))

    for name, style, box, reference, height, low in BUILDINGS:
        element = extracts[box].find(reference)
        top, bottom = heights(element.get("tags", {}), height, low)
        add(name, style, element, extracts[box].ring(element), top, bottom)

    for name, style, box, reference in PARTS:
        extract = extracts[box]
        outline = extract.ring(extract.find(reference))
        used.add(tuple([reference.split()[0], int(reference.split()[1])]))
        for element in extract.elements:
            tags = element.get("tags", {})
            if element["type"] != "way" or "building:part" not in tags:
                continue
            ring = extract.ring(element)
            if not inside(centre(ring), outline):
                continue
            levels, first = number(tags.get("building:levels")), number(tags.get("building:min_level"))
            top = number(tags.get("height")) or levels * 4
            bottom = number(tags.get("min_height")) or (first * 4 if first else 0)
            add(name, style, element, ring, top, min(bottom, top - 4))

    for name, box, pattern, tall, other, limit, default in SITES:
        extract = extracts[box]
        for element in extract.elements:
            tags = element.get("tags", {})
            key = (element["type"], element["id"])
            if element["type"] == "node" or "building" not in tags or key in used:
                continue
            if not re.search(pattern, tags.get("name", "")) or number(tags.get("layer")) < 0:
                continue
            if tags["building"] in ("shed", "gatehouse", "roof"):
                continue
            top, bottom = heights(tags, default, 0)
            add(f"{name} {tags['name']}", tall if top >= limit else other, element, extract.ring(element), top, bottom)

    bridges = []
    for name, style, box, reference, deck in BRIDGES:
        extract = extracts[box]
        width, ends = axis(extract.ring(extract.find(reference)))
        length = math.hypot(*[a - b for a, b in zip(*metres(ends, ends[0]))])
        print(f"{name}: {length:.0f} m long, {width:.1f} m wide")
        bridges.append(dict(name=name, style=style, width=deck or round(width, 1), points=flat(ends)))

    out = pathlib.Path(__file__).resolve().parents[1] / "Assets" / "StreamingAssets" / "Basel" / "city.json"
    out.write_text(json.dumps(dict(buildings=buildings, bridges=bridges), ensure_ascii=False,
                              separators=(",", ":")), encoding="utf-8")
    print(f"{out}: {len(buildings)} blocks of {len({b['name'] for b in buildings})} landmarks, "
          f"{len(bridges)} bridges, {out.stat().st_size / 1024:.0f} KB")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--cache", type=pathlib.Path, required=True)
    arguments = parser.parse_args()
    arguments.cache.mkdir(parents=True, exist_ok=True)
    build(arguments.cache)


if __name__ == "__main__":
    main()
