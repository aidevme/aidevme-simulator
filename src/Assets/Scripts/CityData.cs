using System;
using System.IO;
using UnityEngine;

/// <summary>
/// The landmarks of a city, from Tools/build_city.py. Every list of points holds
/// latitude, longitude, latitude, longitude, ... in degrees.
/// </summary>
[Serializable]
public class CityData
{
    /// <summary>One block of a landmark; blocks with the same name belong together.</summary>
    [Serializable]
    public class Building
    {
        public string name, style; // the style chooses the material or the model in CityGeometry.cs
        public float height, low;  // top and bottom in metres above the ground
        public double[] points;    // the outline, or one point for a model that needs no outline
    }

    [Serializable]
    public class Bridge
    {
        public string name, style;
        public float width;
        public double[] points; // the two ends of the centre line
    }

    public Building[] buildings;
    public Bridge[] bridges;

    /// <summary>Reads the landmarks of a region, or returns null if it has none. Safe on a background thread.</summary>
    public static CityData Load(string folder)
    {
        string path = Path.Combine(folder, "city.json");
        return File.Exists(path) ? JsonUtility.FromJson<CityData>(File.ReadAllText(path)) : null;
    }
}
