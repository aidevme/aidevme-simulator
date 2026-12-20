"""Builds the country borders for the globe in Assets/StreamingAssets/Globe from Natural Earth.

You only need this to change the level of detail; the generated file is already part of the project.

    python Tools/build_globe.py

Output countries.bin (little endian):
    uint16 number of countries, then for each country
        string code (ISO 3166-1 alpha-3 where there is one), string name; each is one length byte + UTF-8
        uint16 number of rings, then for each ring (outlines and holes alike, not closed)
            uint32 number of points, then int16 longitude, int16 latitude for each point,
            where 32767 stands for 180 degrees of longitude and 90 degrees of latitude
"""
import json
import pathlib
import struct
import urllib.request

URL = "https://raw.githubusercontent.com/nvkelso/natural-earth-vector/v5.1.2/geojson/ne_50m_admin_0_countries.geojson"
OUTPUT = pathlib.Path(__file__).resolve().parent.parent / "Assets" / "StreamingAssets" / "Globe" / "countries.bin"


def text(value):
    data = value.encode("utf-8")
    return struct.pack("<B", len(data)) + data


def quantise(ring):
    points = []
    for longitude, latitude in ring:
        point = (round(longitude / 180 * 32767), round(latitude / 90 * 32767))
        if not points or points[-1] != point:
            points.append(point)
    if len(points) > 1 and points[0] == points[-1]:
        points.pop()
    return points


def main():
    with urllib.request.urlopen(URL) as response:
        features = json.load(response)["features"]
    countries = []
    for feature in features:
        properties, geometry = feature["properties"], feature["geometry"]
        polygons = geometry["coordinates"] if geometry["type"] == "MultiPolygon" else [geometry["coordinates"]]
        rings = [quantise(ring) for polygon in polygons for ring in polygon]
        rings = [ring for ring in rings if len(ring) >= 3]
        if rings:
            countries.append((properties["ADM0_A3"], properties["NAME_LONG"], rings))
    countries.sort(key=lambda country: country[1])
    # The game keeps the country number of every point of the globe in one byte; 0 is the sea.
    assert len(countries) <= 255, len(countries)

    data = bytearray(struct.pack("<H", len(countries)))
    for code, name, rings in countries:
        data += text(code) + text(name) + struct.pack("<H", len(rings))
        for ring in rings:
            data += struct.pack("<I", len(ring))
            data += struct.pack(f"<{len(ring) * 2}h", *[value for point in ring for value in point])
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_bytes(data)
    points = sum(len(ring) for _, _, rings in countries for ring in rings)
    print(f"{OUTPUT}: {len(countries)} countries, {points} points, {len(data) / 1024:.0f} KB")


if __name__ == "__main__":
    main()
