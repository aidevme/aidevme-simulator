using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class Country
{
    public string Code, Name;
    /// <summary>Outlines and holes, not closed. x = longitude, y = latitude, in degrees.</summary>
    public Vector2[][] Rings;
}

/// <summary>The countries of the world and a grid that tells which one is where. The data comes from Tools/build_globe.py.</summary>
public class Countries
{
    public const int Width = 8192, Height = 4096;

    public Country[] All;
    /// <summary>Country number + 1 for each cell, 0 = sea. Row 0 is the south pole, column 0 is 180° west.</summary>
    public byte[] Ids;
    /// <summary>255 for land, 0 for sea; released once it is on the GPU.</summary>
    public byte[] Land;

    /// <summary>The point of the unit globe at a latitude and longitude in degrees.</summary>
    public static Vector3 Direction(float latitude, float longitude)
    {
        float a = latitude * Mathf.Deg2Rad, b = longitude * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(a), Mathf.Cos(a) * Mathf.Sin(b));
    }

    /// <summary>Number of the country at a point of the unit globe, or -1 for the sea.</summary>
    public int At(Vector3 point)
    {
        float u = Mathf.Atan2(point.z, point.x) / (2 * Mathf.PI) + 0.5f;
        float v = Mathf.Asin(Mathf.Clamp(point.y, -1, 1)) / Mathf.PI + 0.5f;
        int column = Mathf.Clamp((int)(u * Width), 0, Width - 1), row = Mathf.Clamp((int)(v * Height), 0, Height - 1);
        return Ids[row * Width + column] - 1;
    }

    /// <summary>Reads the file and fills the grid. Safe to call from a background thread.</summary>
    public static Countries Load(string path)
    {
        Country[] all;
        using (var reader = new BinaryReader(File.OpenRead(path)))
        {
            all = new Country[reader.ReadUInt16()];
            for (int i = 0; i < all.Length; i++)
            {
                var country = all[i] = new Country { Code = reader.ReadString(), Name = reader.ReadString() };
                country.Rings = new Vector2[reader.ReadUInt16()][];
                for (int r = 0; r < country.Rings.Length; r++)
                {
                    var ring = country.Rings[r] = new Vector2[reader.ReadUInt32()];
                    for (int p = 0; p < ring.Length; p++)
                    {
                        float longitude = reader.ReadInt16() * (180f / 32767);
                        ring[p] = new Vector2(longitude, reader.ReadInt16() * (90f / 32767));
                    }
                }
            }
        }

        var ids = new byte[Width * Height];
        var crossings = new List<long>();
        for (int i = 0; i < all.Length; i++) Fill(ids, (byte)(i + 1), all[i], crossings);
        var land = new byte[ids.Length];
        for (int i = 0; i < ids.Length; i++) land[i] = ids[i] == 0 ? (byte)0 : (byte)255;
        return new Countries { All = all, Ids = ids, Land = land };
    }

    /// <summary>Marks the cells whose centre is inside a country.</summary>
    static void Fill(byte[] ids, byte id, Country country, List<long> crossings)
    {
        // Where the outlines cross the middle of each row, as row and first column to the east.
        crossings.Clear();
        foreach (var ring in country.Rings)
        {
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Length];
                if (a.y > b.y) (a, b) = (b, a);
                double ya = (a.y + 90.0) / 180 * Height - 0.5, yb = (b.y + 90.0) / 180 * Height - 0.5;
                int first = Math.Max((int)Math.Ceiling(ya), 0), last = Math.Min((int)Math.Ceiling(yb) - 1, Height - 1);
                for (int row = first; row <= last; row++)
                {
                    double x = (a.x + (b.x - a.x) * (row - ya) / (yb - ya) + 180.0) / 360 * Width;
                    int column = Math.Min(Math.Max((int)Math.Ceiling(x - 0.5), 0), Width);
                    crossings.Add(((long)row << 32) | (uint)column);
                }
            }
        }

        // Going east along a row, every crossing changes between outside and inside.
        crossings.Sort();
        for (int i = 0; i + 1 < crossings.Count; i += 2)
        {
            int row = (int)(crossings[i] >> 32), from = (int)(crossings[i] & 0xffffffff), to = (int)(crossings[i + 1] & 0xffffffff);
            int start = row * Width;
            for (int column = from; column < to; column++) ids[start + column] = id;
        }
    }
}
