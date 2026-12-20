using System.Collections.Generic;
using UnityEngine;

/// <summary>Keeps trees and houses loaded around the aircraft, and shows the lookout tower, Évi háza, the airport and the city landmarks.</summary>
public class SceneryView : MonoBehaviour
{
    const int Radius = 6; // patches

    readonly Dictionary<Vector2Int, GameObject> patches = new Dictionary<Vector2Int, GameObject>();
    readonly List<Vector2Int> expired = new List<Vector2Int>();
    readonly List<Vector2Int> offsets = new List<Vector2Int>();
    MapData map;
    Material material;
    GameObject tower, house;
    // The parts of the airport and of the city, and their materials.
    readonly List<GameObject> airport = new List<GameObject>();
    readonly List<Material> airportMaterials = new List<Material>();

    public void Build(MapData data, Material objectMaterial)
    {
        map = data;
        material = objectMaterial;
        for (int z = -Radius; z <= Radius; z++)
            for (int x = -Radius; x <= Radius; x++)
                if (x * x + z * z <= Radius * Radius) offsets.Add(new Vector2Int(x, z));
        offsets.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
        if (map.Tower is Vector3 foot)
        {
            tower = LookoutTower.Build(map.SunDirection).ToObject("Lookout tower", transform, material);
            tower.transform.localPosition = foot;
        }
        if (map.Home is Vector3 home)
        {
            house = EviHouse.Build(map, home).ToObject("Évi háza", transform, material);
            house.transform.localPosition = home;
        }
        if (map.Airport != null) BuildAirport();
        if (map.City != null) BuildCity();
    }

    void BuildAirport()
    {
        // The parts are built around a point at the airport, which keeps their coordinates small.
        var start = map.RunwayStart().position;
        var shader = Resources.Load<Shader>("AlpsSurface");
        foreach (var part in new AirportGeometry(map, start).Meshes)
        {
            if (part.Value.Vertices.Count == 0) continue;
            var surface = new Material(shader);
            if (part.Key != AirportGeometry.Marks) surface.mainTexture = Resources.Load<Texture2D>("Airport/" + part.Key);
            // Layers on the ground win over the terrain and over the layers below them.
            bool pavement = part.Key == AirportGeometry.Asphalt || part.Key == AirportGeometry.Concrete;
            surface.SetFloat("_Bias", pavement ? -1 : part.Key == AirportGeometry.Marks ? -2 : 0);
            airportMaterials.Add(surface);
            var go = part.Value.ToObject("Airport " + part.Key, transform, surface);
            go.transform.localPosition = start;
            airport.Add(go);
        }
    }

    /// <summary>The landmarks of the city, one mesh for each texture. They are lit like the airport buildings.</summary>
    void BuildCity()
    {
        // Built around the first landmark, which keeps the coordinates small.
        var first = map.City.buildings[0].points;
        var anchor = map.FromGeo(first[0], first[1]);
        var shader = Resources.Load<Shader>("AlpsSurface");
        foreach (var part in new CityGeometry(map, anchor).Meshes)
        {
            if (part.Value.Vertices.Count == 0) continue;
            var surface = new Material(shader);
            if (part.Key != CityGeometry.Plain) surface.mainTexture = Resources.Load<Texture2D>(part.Key);
            airportMaterials.Add(surface);
            var go = part.Value.ToObject("City " + part.Key, transform, surface);
            go.transform.localPosition = anchor;
            airport.Add(go);
        }
    }

    /// <summary>Adds the nearest missing patches and drops distant ones.</summary>
    public void Refresh(Vector3 position, int budget = 2)
    {
        var centre = new Vector2Int(
            Mathf.FloorToInt(position.x / SceneryGeometry.PatchSize),
            Mathf.FloorToInt(position.z / SceneryGeometry.PatchSize));

        expired.Clear();
        foreach (var key in patches.Keys)
            if ((key - centre).sqrMagnitude > (Radius + 1) * (Radius + 1)) expired.Add(key);
        foreach (var key in expired)
        {
            Remove(patches[key]);
            patches.Remove(key);
        }

        foreach (var offset in offsets)
        {
            if (budget == 0) return;
            var key = centre + offset;
            if (patches.ContainsKey(key)) continue;
            patches[key] = Create(key);
            budget--;
        }
    }

    GameObject Create(Vector2Int key)
    {
        var data = SceneryGeometry.Patch(map, key.x, key.y);
        if (data.Vertices.Count == 0) return null;
        var go = data.ToObject("Scenery " + key.x + "," + key.y, transform, material);
        go.transform.localPosition = new Vector3(key.x, 0, key.y) * SceneryGeometry.PatchSize;
        return go;
    }

    void OnDestroy()
    {
        foreach (var patch in patches.Values) Remove(patch);
        Remove(tower);
        Remove(house);
        foreach (var part in airport) Remove(part);
        foreach (var surface in airportMaterials) Destroy(surface);
    }

    static void Remove(GameObject patch)
    {
        if (patch == null) return;
        Destroy(patch.GetComponent<MeshFilter>().sharedMesh);
        Destroy(patch);
    }
}
