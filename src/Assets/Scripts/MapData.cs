using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

/// <summary>
/// The terrain data set. Map coordinates are metres from the south-west corner:
/// x = east, y = altitude, z = north.
/// </summary>
public class MapData
{
    [Serializable]
    class Header
    {
        public int size;
        public double cellSize;
        public int zoom, tileX, tileY, tiles;
        public float sunAzimuth, sunElevation;
        public float datum;
    }

    public int Size { get; private set; }
    public float Cell { get; private set; }
    public float Extent => Size * Cell;
    public Vector3 SunDirection { get; private set; }
    /// <summary>Altitude of the lowest height the data can hold: 0 on Earth, below the deepest crater floor on Mars.</summary>
    public float Datum => header.datum;

    /// <summary>Raw RGBA pixels for the surface texture; released once it is on the GPU.</summary>
    public byte[] Surface;
    /// <summary>RGBA per cell: forest, snow, water, built-up.</summary>
    public byte[] Cover;

    /// <summary>Foot of the lookout tower, if this map has one.</summary>
    public Vector3? Tower;
    /// <summary>Foot of Évi háza, if this map has it.</summary>
    public Vector3? Home;

    /// <summary>The airport of this map, if it has one, and its boundary in map coordinates (x, z).</summary>
    public AirportData Airport { get; private set; }
    public Vector2[] AirportBoundary { get; private set; }

    /// <summary>The landmarks of the city on this map, if it has any.</summary>
    public CityData City { get; private set; }
    /// <summary>Cells under a landmark, with the height of what stands there.</summary>
    Dictionary<int, float> roofs;

    Header header;
    ushort[] heights;

    /// <summary>Where a terrain lies, from its terrain.json: the Web Mercator tiles it covers.</summary>
    public static (int zoom, int tileX, int tileY, int tiles) Placement(string headerJson)
    {
        var header = JsonUtility.FromJson<Header>(headerJson);
        return (header.zoom, header.tileX, header.tileY, header.tiles);
    }

    /// <summary>Reads the files. Safe to call from a background thread.</summary>
    public static MapData Load(string folder, string headerJson)
    {
        var header = JsonUtility.FromJson<Header>(headerJson);
        int count = header.size * header.size;
        var raw = ReadGzip(Path.Combine(folder, "heights.gz"), count * 2);
        var heights = new ushort[count];
        Buffer.BlockCopy(raw, 0, heights, 0, raw.Length);

        float azimuth = header.sunAzimuth * Mathf.Deg2Rad, elevation = header.sunElevation * Mathf.Deg2Rad;
        var map = new MapData
        {
            header = header,
            heights = heights,
            Size = header.size,
            Cell = (float)header.cellSize,
            Surface = ReadGzip(Path.Combine(folder, "surface.gz"), count * 4),
            Cover = ReadGzip(Path.Combine(folder, "cover.gz"), count * 4),
            SunDirection = new Vector3(
                Mathf.Sin(azimuth) * Mathf.Cos(elevation), Mathf.Sin(elevation), Mathf.Cos(azimuth) * Mathf.Cos(elevation)),
        };
        var airport = AirportData.Load(folder);
        if (airport != null) map.AddAirport(airport);
        var city = CityData.Load(folder);
        if (city != null) map.AddCity(city);
        return map;
    }

    /// <summary>Map coordinates (x, z) of a list of latitude, longitude pairs.</summary>
    public Vector2[] FromGeo(double[] points)
    {
        var result = new Vector2[points.Length / 2];
        for (int i = 0; i < result.Length; i++)
        {
            var p = FromGeo(points[i * 2], points[i * 2 + 1]);
            result[i] = new Vector2(p.x, p.z);
        }
        return result;
    }

    /// <summary>True on the grounds of the airport.</summary>
    public bool OnAirport(float x, float z) => AirportBoundary != null && Inside(AirportBoundary, x, z);

    static bool Inside(Vector2[] ring, float x, float z)
    {
        bool inside = false;
        for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
        {
            Vector2 a = ring[i], b = ring[j];
            if (a.y > z != b.y > z && x < a.x + (b.x - a.x) * (z - a.y) / (b.y - a.y)) inside = !inside;
        }
        return inside;
    }

    /// <summary>Where a flight from the airport starts: on the runway, at the end named in the data.</summary>
    public (Vector3 position, float heading, string name) RunwayStart()
    {
        foreach (var runway in Airport.runways)
        {
            if (runway.low != Airport.start && runway.high != Airport.start) continue;
            var ends = FromGeo(runway.points);
            float heading = Mathf.Atan2(ends[1].x - ends[0].x, ends[1].y - ends[0].y) * Mathf.Rad2Deg;
            // The number of a runway end is the compass direction you face there, in tens of degrees.
            float.TryParse(Airport.start.TrimEnd('L', 'R', 'C'), out float number);
            Vector2 from = ends[0], to = ends[1];
            if (Mathf.Abs(Mathf.DeltaAngle(heading, number * 10)) > 90)
            {
                (from, to) = (to, from);
                heading += 180;
            }
            var p = from + (to - from).normalized * 75; // just past the stripes of the threshold
            return (new Vector3(p.x, Height(p.x, p.y), p.y), Mathf.Repeat(heading, 360), Airport.start);
        }
        throw new InvalidDataException($"The airport has no runway end {Airport.start}");
    }

    /// <summary>
    /// Makes room for the airport: the ground inside its boundary becomes smooth, as graded ground is,
    /// and loses the forest and houses of the land-cover data.
    /// </summary>
    void AddAirport(AirportData airport)
    {
        Airport = airport;
        AirportBoundary = FromGeo(airport.boundary);
        const int margin = 48, soften = 8, smooth = 14;
        float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
        foreach (var p in AirportBoundary)
        {
            minX = Mathf.Min(minX, p.x);
            maxX = Mathf.Max(maxX, p.x);
            minZ = Mathf.Min(minZ, p.y);
            maxZ = Mathf.Max(maxZ, p.y);
        }
        int c0 = Mathf.Clamp(Mathf.FloorToInt(minX / Cell) - margin, 0, Size - 1);
        int c1 = Mathf.Clamp(Mathf.CeilToInt(maxX / Cell) + margin, 0, Size - 1);
        int r0 = Mathf.Clamp(Mathf.FloorToInt(minZ / Cell) - margin, 0, Size - 1);
        int r1 = Mathf.Clamp(Mathf.CeilToInt(maxZ / Cell) + margin, 0, Size - 1);
        int w = c1 - c0 + 1, h = r1 - r0 + 1;

        var inside = new float[w * h];
        var level = new float[w * h];
        for (int r = 0; r < h; r++)
        {
            for (int c = 0; c < w; c++)
            {
                int cell = (r0 + r) * Size + c0 + c;
                level[r * w + c] = heights[cell];
                if (!Inside(AirportBoundary, (c0 + c + 0.5f) * Cell, (r0 + r + 0.5f) * Cell)) continue;
                inside[r * w + c] = 1;
            }
        }
        for (int pass = 0; pass < 2; pass++) Blur(inside, w, h, soften);
        for (int pass = 0; pass < 3; pass++) Blur(level, w, h, smooth);
        for (int r = 0; r < h; r++)
        {
            for (int c = 0; c < w; c++)
            {
                int cell = (r0 + r) * Size + c0 + c;
                // The full effect is reached a little inside the boundary, where the pavement begins.
                float weight = Mathf.SmoothStep(0, 1, inside[r * w + c] * 1.6f);
                // No forest and no houses from the land-cover data, also a little way outside the fence.
                if (inside[r * w + c] > 0.02f) Cover[cell * 4] = Cover[cell * 4 + 3] = 0;
                heights[cell] = (ushort)Mathf.RoundToInt(Mathf.Lerp(heights[cell], level[r * w + c], weight));
                // The lighting was worked out for the ground as it was: level it too.
                Surface[cell * 4] = (byte)Mathf.Lerp(Surface[cell * 4], 128, weight);
                Surface[cell * 4 + 1] = (byte)Mathf.Lerp(Surface[cell * 4 + 1], 128, weight);
                Surface[cell * 4 + 2] = (byte)Mathf.Lerp(Surface[cell * 4 + 2], 255, weight);
            }
        }
    }

    /// <summary>True where a landmark stands: no trees or houses of the land-cover data belong there.</summary>
    public bool Built(float x, float z) => roofs != null && roofs.ContainsKey(CellAt(x, z));

    int CellAt(float x, float z) =>
        Mathf.Clamp(Mathf.FloorToInt(z / Cell), 0, Size - 1) * Size + Mathf.Clamp(Mathf.FloorToInt(x / Cell), 0, Size - 1);

    /// <summary>
    /// Notes where the landmarks stand, and lets the tall ones throw a shadow: the sun visibility of the
    /// surface map turns dark behind them, so the ground and whatever stands there are shaded alike.
    /// </summary>
    void AddCity(CityData city)
    {
        City = city;
        roofs = new Dictionary<int, float>();
        var casters = new List<(Vector2[] ring, float height)>();
        foreach (var building in city.buildings)
        {
            var ring = FromGeo(building.points);
            if (ring.Length < 3)
            {
                roofs[CellAt(ring[0].x, ring[0].y)] = 0;
                continue;
            }
            Cells(ring, Vector2.zero, (cell, x, z) =>
            {
                // A cell counts when its middle or a point near one of its corners is inside the outline.
                bool inside = Inside(ring, x, z);
                for (int corner = 0; corner < 4 && !inside; corner++)
                    inside = Inside(ring, x + (corner % 2 - 0.5f) * 1.4f * Cell, z + (corner / 2 - 0.5f) * 1.4f * Cell);
                if (!inside) return;
                roofs.TryGetValue(cell, out float roof);
                roofs[cell] = Mathf.Max(roof, building.height);
            });
            if (CityGeometry.CastsShadow(building.style)) casters.Add((ring, building.height));
        }
        foreach (var bridge in city.bridges)
        {
            var ends = FromGeo(bridge.points);
            var across = new Vector2(ends[0].y - ends[1].y, ends[1].x - ends[0].x).normalized;
            float length = (ends[1] - ends[0]).magnitude;
            // A little more than the bridge itself: a house is wider than a cell.
            for (float s = -12; s <= length + 12; s += 6)
                for (float t = -bridge.width / 2 - 12; t <= bridge.width / 2 + 12; t += 6)
                {
                    var p = Vector2.Lerp(ends[0], ends[1], s / length) + across * t;
                    int cell = CellAt(p.x, p.y);
                    if (!roofs.ContainsKey(cell)) roofs[cell] = 0;
                }
        }

        var sun = new Vector2(SunDirection.x, SunDirection.z);
        float slope = SunDirection.y / sun.magnitude;
        sun.Normalize();
        foreach (var (ring, height) in casters)
        {
            float reach = height / slope;
            Cells(ring, -sun * reach, (cell, x, z) =>
            {
                // What is nearly as tall as the block itself stays in the sun: its top would be.
                if (roofs.TryGetValue(cell, out float roof) && roof >= height * 0.6f) return;
                for (float s = Cell * 0.5f; s <= reach; s += Cell * 0.5f)
                {
                    if (!Inside(ring, x + sun.x * s, z + sun.y * s)) continue;
                    Surface[cell * 4 + 2] = 0;
                    return;
                }
            });
        }
    }

    /// <summary>Calls back for every cell around an outline, stretched by a vector: the cell and its middle.</summary>
    void Cells(Vector2[] ring, Vector2 stretch, Action<int, float, float> visit)
    {
        float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
        foreach (var p in ring)
        {
            minX = Mathf.Min(minX, Mathf.Min(p.x, p.x + stretch.x));
            maxX = Mathf.Max(maxX, Mathf.Max(p.x, p.x + stretch.x));
            minZ = Mathf.Min(minZ, Mathf.Min(p.y, p.y + stretch.y));
            maxZ = Mathf.Max(maxZ, Mathf.Max(p.y, p.y + stretch.y));
        }
        int c0 = Mathf.Clamp(Mathf.FloorToInt(minX / Cell) - 1, 0, Size - 1), c1 = Mathf.Clamp(Mathf.FloorToInt(maxX / Cell) + 1, 0, Size - 1);
        int r0 = Mathf.Clamp(Mathf.FloorToInt(minZ / Cell) - 1, 0, Size - 1), r1 = Mathf.Clamp(Mathf.FloorToInt(maxZ / Cell) + 1, 0, Size - 1);
        for (int r = r0; r <= r1; r++)
            for (int c = c0; c <= c1; c++)
                visit(r * Size + c, (c + 0.5f) * Cell, (r + 0.5f) * Cell);
    }

    /// <summary>Replaces every value with the mean of a square around it.</summary>
    static void Blur(float[] data, int width, int height, int radius)
    {
        var line = new float[Mathf.Max(width, height)];
        for (int axis = 0; axis < 2; axis++)
        {
            int count = axis == 0 ? width : height, lines = axis == 0 ? height : width;
            int step = axis == 0 ? 1 : width, next = axis == 0 ? width : 1;
            for (int l = 0; l < lines; l++)
            {
                int start = l * next;
                for (int i = 0; i < count; i++) line[i] = data[start + i * step];
                float sum = 0;
                for (int i = -radius; i <= radius; i++) sum += line[Mathf.Clamp(i, 0, count - 1)];
                for (int i = 0; i < count; i++)
                {
                    data[start + i * step] = sum / (radius * 2 + 1);
                    sum += line[Mathf.Min(i + radius + 1, count - 1)] - line[Mathf.Max(i - radius, 0)];
                }
            }
        }
    }

    static byte[] ReadGzip(string path, int length)
    {
        var data = new byte[length];
        using var stream = new GZipStream(File.OpenRead(path), CompressionMode.Decompress);
        int read = 0;
        while (read < length)
        {
            int n = stream.Read(data, read, length - read);
            if (n == 0) throw new InvalidDataException($"{path} is truncated");
            read += n;
        }
        return data;
    }

    /// <summary>Altitude of a grid sample. Sample (c, r) sits at ((c + 0.5) * Cell, (r + 0.5) * Cell).</summary>
    public float Sample(int column, int row)
    {
        column = Mathf.Clamp(column, 0, Size - 1);
        row = Mathf.Clamp(row, 0, Size - 1);
        return heights[row * Size + column] / 8f + header.datum;
    }

    public float Height(float x, float z)
    {
        float c = x / Cell - 0.5f, r = z / Cell - 0.5f;
        int c0 = Mathf.FloorToInt(c), r0 = Mathf.FloorToInt(r);
        float fc = c - c0, fr = r - r0;
        float south = Mathf.Lerp(Sample(c0, r0), Sample(c0 + 1, r0), fc);
        float north = Mathf.Lerp(Sample(c0, r0 + 1), Sample(c0 + 1, r0 + 1), fc);
        return Mathf.Lerp(south, north, fr);
    }

    /// <summary>Converts WGS84 degrees to map coordinates on the ground.</summary>
    public Vector3 FromGeo(double latitude, double longitude)
    {
        double n = Math.Pow(2, header.zoom);
        double t = Math.Tan(latitude * Math.PI / 180);
        double tileX = (longitude + 180) / 360 * n - header.tileX;
        double tileY = (1 - Math.Log(t + Math.Sqrt(t * t + 1)) / Math.PI) / 2 * n - header.tileY;
        float x = (float)(tileX / header.tiles * Extent);
        float z = (float)((1 - tileY / header.tiles) * Extent);
        return new Vector3(x, Height(x, z), z);
    }

    /// <summary>Highest grid sample within a radius, used to put markers on the actual summit.</summary>
    public Vector3 HighestNear(Vector3 p, float radius)
    {
        int reach = Mathf.CeilToInt(radius / Cell);
        int c0 = Mathf.FloorToInt(p.x / Cell), r0 = Mathf.FloorToInt(p.z / Cell);
        var best = p;
        for (int r = r0 - reach; r <= r0 + reach; r++)
            for (int c = c0 - reach; c <= c0 + reach; c++)
                if (Sample(c, r) > best.y)
                    best = new Vector3((c + 0.5f) * Cell, Sample(c, r), (r + 0.5f) * Cell);
        return best;
    }

    /// <summary>How far the ground rises or falls within a radius around a point, in metres.</summary>
    public float Relief(float x, float z, float radius)
    {
        float low = float.MaxValue, high = float.MinValue;
        for (float dz = -radius; dz <= radius; dz += Cell)
            for (float dx = -radius; dx <= radius; dx += Cell)
            {
                if (dx * dx + dz * dz > radius * radius) continue;
                float height = Height(x + dx, z + dz);
                low = Mathf.Min(low, height);
                high = Mathf.Max(high, height);
            }
        return high - low;
    }

    /// <summary>True if no terrain blocks the line between two map positions.</summary>
    public bool CanSee(Vector3 from, Vector3 to)
    {
        const int steps = 96;
        for (int i = 1; i < steps; i++)
        {
            var p = Vector3.Lerp(from, to, i / (float)steps);
            if (Height(p.x, p.z) > p.y) return false;
        }
        return true;
    }
}
