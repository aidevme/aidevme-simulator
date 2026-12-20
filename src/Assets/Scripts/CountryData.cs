using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

/// <summary>
/// The detailed map of one country, from Tools/build_country.py. Map coordinates are Web Mercator
/// tiles from the south-west corner of the picture: x = east, y = north.
/// </summary>
public class CountryData
{
    public const int Border = 0, OtherBorder = 1, County = 2, River = 3;

    [Serializable]
    public class Town
    {
        public string name;
        public double latitude, longitude;
        public int population;
    }

    [Serializable]
    public class Airport
    {
        public string code, name, town;
        public int kind; // 0 small, 1 medium, 2 large
        public double latitude, longitude;
        public int elevation; // metres
    }

    public class Line
    {
        public int Kind;
        public Vector2[] Points;
    }

    [Serializable]
    class Header
    {
        public string code, name;
        public int zoom, tileX, tileY, tilesX, tilesY;
        public double west, south, east, north;
        public Town[] towns;
        public Airport[] airports;
    }

    public string Name => header.name;
    public Town[] Towns => header.towns;
    public Airport[] Airports => header.airports;
    public int Width => header.tilesX;
    public int Height => header.tilesY;
    public int PixelsWide => header.tilesX * 256;
    public int PixelsHigh => header.tilesY * 256;
    public Line[] Lines { get; private set; }
    /// <summary>The smallest rectangle around the country.</summary>
    public Rect Bounds { get; private set; }
    /// <summary>Kilometres on the ground for one unit of the map, in the middle of the country.</summary>
    public float Kilometres { get; private set; }

    /// <summary>RGB pixels of the picture, row 0 = south; released once it is on the GPU.</summary>
    public byte[] Relief;

    Header header;

    /// <summary>Reads the files. Safe to call from a background thread.</summary>
    public static CountryData Load(string folder, string headerJson)
    {
        var data = new CountryData { header = JsonUtility.FromJson<Header>(headerJson) };
        var h = data.header;
        Vector2 southWest = data.Project(h.south, h.west), northEast = data.Project(h.north, h.east);
        data.Bounds = Rect.MinMaxRect(southWest.x, southWest.y, northEast.x, northEast.y);
        double middle = (h.south + h.north) / 2 * Math.PI / 180;
        data.Kilometres = (float)(40075.017 * Math.Cos(middle) / Math.Pow(2, h.zoom));

        using (var reader = new BinaryReader(File.OpenRead(Path.Combine(folder, "lines.bin"))))
        {
            data.Lines = new Line[reader.ReadUInt32()];
            for (int i = 0; i < data.Lines.Length; i++)
            {
                var line = data.Lines[i] = new Line { Kind = reader.ReadByte() };
                line.Points = new Vector2[reader.ReadUInt32()];
                for (int p = 0; p < line.Points.Length; p++)
                {
                    float longitude = reader.ReadSingle();
                    line.Points[p] = data.Project(reader.ReadSingle(), longitude);
                }
            }
        }

        data.Relief = new byte[data.PixelsWide * data.PixelsHigh * 3];
        using (var stream = new GZipStream(File.OpenRead(Path.Combine(folder, "relief.gz")), CompressionMode.Decompress))
        {
            int read = 0;
            while (read < data.Relief.Length)
            {
                int n = stream.Read(data.Relief, read, data.Relief.Length - read);
                if (n == 0) throw new InvalidDataException("relief.gz is truncated");
                read += n;
            }
        }
        return data;
    }

    /// <summary>Converts WGS84 degrees to map coordinates.</summary>
    public Vector2 Project(double latitude, double longitude)
    {
        double n = Math.Pow(2, header.zoom);
        double t = Math.Tan(latitude * Math.PI / 180);
        double x = (longitude + 180) / 360 * n - header.tileX;
        double y = (1 - Math.Log(t + Math.Sqrt(t * t + 1)) / Math.PI) / 2 * n - header.tileY;
        return new Vector2((float)x, (float)(header.tilesY - y));
    }

    /// <summary>The part of this map that a terrain covers, given the terrain.json of its region.</summary>
    public Rect Area(string terrainJson)
    {
        var (zoom, tileX, tileY, tiles) = MapData.Placement(terrainJson);
        double scale = Math.Pow(2, header.zoom - zoom);
        float west = (float)(tileX * scale - header.tileX), east = (float)((tileX + tiles) * scale - header.tileX);
        float north = (float)(header.tilesY - (tileY * scale - header.tileY));
        float south = (float)(header.tilesY - ((tileY + tiles) * scale - header.tileY));
        return Rect.MinMaxRect(west, south, east, north);
    }
}
