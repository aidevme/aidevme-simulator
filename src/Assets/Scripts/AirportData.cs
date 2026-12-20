using System;
using System.IO;
using UnityEngine;

/// <summary>
/// The layout of an airport, from Tools/build_airport.py. Every list of points holds
/// latitude, longitude, latitude, longitude, ... in degrees.
/// </summary>
[Serializable]
public class AirportData
{
    public const int Terminal = 0, Hangar = 1, Tower = 2, Other = 3;

    [Serializable]
    public class Runway
    {
        public string name, low, high; // such as 13R/31L, 13R and 31L
        public float width;
        public double[] points; // the two ends, in no particular order
    }

    [Serializable]
    public class Taxiway
    {
        public float width;
        public double[] points;
    }

    [Serializable]
    public class Outline
    {
        public double[] points;
    }

    [Serializable]
    public class Building
    {
        public int kind;
        public float height;
        public string name;
        public double[] points;
    }

    public string code, name;
    /// <summary>The runway end where a flight from this airport starts, such as 31L.</summary>
    public string start;
    public double[] boundary;
    public Runway[] runways;
    public Taxiway[] taxiways;
    public Outline[] aprons, bridges;
    public Building[] buildings;

    /// <summary>Reads the airport of a region, or returns null if it has none. Safe on a background thread.</summary>
    public static AirportData Load(string folder)
    {
        string path = Path.Combine(folder, "airport.json");
        return File.Exists(path) ? JsonUtility.FromJson<AirportData>(File.ReadAllText(path)) : null;
    }
}
