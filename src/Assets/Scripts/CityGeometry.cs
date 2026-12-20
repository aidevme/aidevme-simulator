using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the landmarks of a city: buildings on their outlines from the map data, and bridges.
/// This file holds the walls, roofs and plain blocks; the hand-made models are in CityLandmarks.cs
/// and the bridges in CityBridges.cs. Heights are metres above sea level until a point is stored.
/// </summary>
public partial class CityGeometry
{
    /// <summary>Textures in Resources, one mesh each; Plain has none and is only tinted.</summary>
    public const string Plain = "";
    const string Glass = "Airport/Glass", Panels = "Airport/Panels", Metal = "Airport/Metal", Roof = "Airport/Roof";
    const string Concrete = "Airport/Concrete", Asphalt = "Airport/Asphalt";
    const string Bands = "City/Bands", Sandstone = "City/Sandstone", Masonry = "City/Masonry", Gothic = "City/Gothic";
    const string Tiles = "City/Tiles", RoofTiles = "City/RoofTiles", Facade = "City/Facade";

    static readonly Color32 White = new Color32(255, 255, 255, 255);
    static readonly Color32 Slate = new Color32(150, 152, 165, 255), Copper = new Color32(140, 190, 170, 255);
    static readonly Color32 PaleStone = new Color32(240, 228, 204, 255);

    public readonly Dictionary<string, MeshData> Meshes = new Dictionary<string, MeshData>();
    readonly MapData map;
    readonly Vector3 anchor;

    /// <summary>A rectangle around an outline: U runs along its length, V across.</summary>
    struct Frame
    {
        public Vector2 Centre, U, V;
        public float HalfLength, HalfWidth;
        public Vector2 At(float a, float b) => Centre + U * a + V * b;
        public List<Vector2> Box(float a0, float a1, float b0, float b1) =>
            new List<Vector2> { At(a0, b0), At(a1, b0), At(a1, b1), At(a0, b1) };
        /// <summary>The same place, with the length and the width swapped.</summary>
        public Frame Turned => new Frame { Centre = Centre, U = V, V = -U, HalfLength = HalfWidth, HalfWidth = HalfLength };
    }

    /// <summary>Thin, round or hand-shaped things throw no shadow from their outline.</summary>
    public static bool CastsShadow(string style) => style != "tvtower" && style != "pylon" && style != "stadium";

    /// <summary>Geometry relative to the anchor, a map position in the city.</summary>
    public CityGeometry(MapData map, Vector3 anchor)
    {
        this.map = map;
        this.anchor = anchor;
        var city = map.City;

        // The blocks of one landmark stand on the same floor: the highest ground under any of them.
        var floors = new Dictionary<string, float>();
        var rings = new List<Vector2>[city.buildings.Length];
        for (int i = 0; i < rings.Length; i++)
        {
            rings[i] = new List<Vector2>(map.FromGeo(city.buildings[i].points));
            if (AirportGeometry.SignedArea(rings[i]) < 0) rings[i].Reverse();
            floors.TryGetValue(city.buildings[i].name, out float floor);
            foreach (var p in rings[i]) floor = Mathf.Max(floor, map.Height(p.x, p.y));
            floors[city.buildings[i].name] = floor;
        }
        for (int i = 0; i < rings.Length; i++)
        {
            var building = city.buildings[i];
            float floor = floors[building.name];
            if (building.style == "minstertower") continue; // built with the minster
            if (building.style == "minster")
            {
                var towers = new List<(List<Vector2> ring, float height)>();
                for (int k = 0; k < rings.Length; k++)
                    if (city.buildings[k].style == "minstertower") towers.Add((rings[k], city.buildings[k].height));
                Minster(rings[i], floor, towers);
            }
            else Building(building, rings[i], floor, i);
        }
        foreach (var bridge in city.bridges) Bridge(bridge);
    }

    void Building(CityData.Building building, List<Vector2> ring, float floor, int index)
    {
        float top = floor + building.height, low = floor + building.low;
        switch (building.style)
        {
            case "roche": Block(ring, floor, low, top, Bands, 8, 8, White); break;
            case "roche2": SteppedTower(ring, floor, top); break;
            case "glass": Block(ring, floor, low, top, Glass, 6, 8, White); break;
            case "tower": Block(ring, floor, low, top, Glass, 6, 8, new Color32(120, 150, 150, 255)); break;
            case "dark": Block(ring, floor, low, top, Panels, 8, 8, new Color32(150, 140, 132, 255)); break;
            case "panels": Block(ring, floor, low, top, Panels, 8, 8, White); break;
            case "metal": Block(ring, floor, low, top, Metal, 4, 4, White); break;
            case "campus":
                // The campus is a street grid of blocks by different architects: glass, cladding and stone in turn.
                if (index % 3 == 0) Block(ring, floor, low, top, Glass, 6, 8, White);
                else if (index % 3 == 1) Block(ring, floor, low, top, Panels, 8, 8, White);
                else Block(ring, floor, low, top, Facade, 8, 8, PaleStone);
                break;
            case "stone": Block(ring, floor, low, top, Facade, 8, 7, PaleStone); break;
            case "messe":
                // The hall hangs over the square: aluminium bands above, a glazed foyer set back below.
                Block(ring, floor, low, top, Metal, 4, 4, new Color32(225, 228, 232, 255));
                Top(Metal, ring, low, 4, new Color32(150, 152, 156, 255));
                var foyer = Inset(ring, 6);
                Walls(Glass, foyer, foyer, floor - 3, low, floor, 6, low - floor, White);
                break;
            case "sandstone":
                Walls(Sandstone, ring, ring, floor - 3, top, floor, 4, 4, White);
                Top(RoofTiles, ring, top, 4, White);
                break;
            case "red":
                Walls(Facade, ring, ring, floor - 3, top - 4, floor, 8, 7, new Color32(214, 88, 70, 255));
                Hipped(ring, top - 4, 4, 3, RoofTiles, White);
                break;
            case "rathaustower": RathausTower(ring, floor, top); break;
            case "station": Station(ring, floor, top); break;
            case "bis": BisTower(ring, floor, top); break;
            case "dome": Dome(ring, floor, top); break;
            case "stadium": Stadium(ring, floor, top); break;
            case "spalentor": Spalentor(ring, floor, top); break;
            case "tvtower": TvTower(AirportGeometry.Centre(ring), floor); break;
            case "pylon": Pylon(ring[0], floor, top); break;
        }
    }

    /// <summary>A block with a flat roof and a rim around it.</summary>
    void Block(List<Vector2> ring, float floor, float low, float top, string material, float tileWidth, float tileHeight, Color32 tint)
    {
        Walls(material, ring, ring, low > floor ? low : floor - 3, top, floor, tileWidth, tileHeight, tint);
        Walls(Metal, ring, ring, top, top + 0.8f, top, 4, 4, tint);
        Top(Roof, ring, top, 10, White);
    }

    // ---------- surfaces ----------

    MeshData Mesh(string material)
    {
        if (!Meshes.TryGetValue(material, out var mesh)) Meshes[material] = mesh = new MeshData();
        return mesh;
    }

    Vector3 Point(Vector2 p, float y) => new Vector3(p.x - anchor.x, y - anchor.y, p.y - anchor.z);

    /// <summary>A textured quad; the texture runs along a-b and up a-d from (u, v), in tiles.</summary>
    void Quad(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 tint, float tileWidth, float tileHeight, float u = 0, float v = 0)
    {
        var mesh = Mesh(material);
        var normal = Vector3.Cross(b - a, d - a).normalized;
        float width = (b - a).magnitude / tileWidth, height = (d - a).magnitude / tileHeight;
        int first = mesh.Vertex(a, normal, tint, new Vector2(u, v));
        mesh.Vertex(b, normal, tint, new Vector2(u + width, v));
        mesh.Vertex(c, normal, tint, new Vector2(u + width, v + height));
        mesh.Vertex(d, normal, tint, new Vector2(u, v + height));
        mesh.Join(first, first + 1, first + 2, first + 3);
    }

    /// <summary>
    /// Walls between a lower and an upper outline with the same number of corners. The texture starts
    /// at the floor, so that windows keep their height; on a roof it starts at the eaves.
    /// </summary>
    void Walls(string material, IList<Vector2> lower, IList<Vector2> upper, float y0, float y1, float floor,
        float tileWidth, float tileHeight, Color32 tint, bool roof = false)
    {
        float run = 0;
        for (int i = 0; i < lower.Count; i++)
        {
            int j = (i + 1) % lower.Count;
            Vector3 a = Point(lower[i], y0), b = Point(lower[j], y0), c = Point(upper[j], y1), d = Point(upper[i], y1);
            float length = (b - a).magnitude;
            if (length < 0.01f) continue;
            Quad(material, a, b, c, d, tint, tileWidth, roof ? tileHeight : (d - a).magnitude * tileHeight / (y1 - y0),
                run / tileWidth, roof ? 0 : (y0 - floor) / tileHeight);
            run += length;
        }
    }

    void Top(string material, List<Vector2> ring, float y, float tile, Color32 tint)
    {
        var mesh = Mesh(material);
        int first = mesh.Vertices.Count;
        foreach (var p in ring) mesh.Vertex(Point(p, y), Vector3.up, tint, p / tile);
        foreach (int i in AirportGeometry.Triangulate(ring)) mesh.Triangles.Add(first + i);
    }

    /// <summary>A roof that rises from every side of an outline to a flat middle.</summary>
    void Hipped(List<Vector2> ring, float eaves, float rise, float inset, string material, Color32 tint)
    {
        var upper = Inset(ring, inset);
        Walls(material, ring, upper, eaves, eaves + rise, eaves, 4, 4, tint, true);
        Top(material, upper, eaves + rise, 4, tint);
    }

    /// <summary>A pointed roof from an outline to one point.</summary>
    void Pyramid(string material, List<Vector2> ring, float y0, Vector2 apex, float y1, float tile, Color32 tint)
    {
        var mesh = Mesh(material);
        var top = Point(apex, y1);
        for (int i = 0; i < ring.Count; i++)
        {
            Vector3 a = Point(ring[i], y0), b = Point(ring[(i + 1) % ring.Count], y0);
            var normal = Vector3.Cross(b - a, top - a).normalized;
            float width = (b - a).magnitude / tile, height = (top - (a + b) / 2).magnitude / tile;
            mesh.Triangles.Add(mesh.Vertex(a, normal, tint, new Vector2(0, 0)));
            mesh.Triangles.Add(mesh.Vertex(b, normal, tint, new Vector2(width, 0)));
            mesh.Triangles.Add(mesh.Vertex(top, normal, tint, new Vector2(width / 2, height)));
        }
    }

    /// <summary>A roof with its ridge along the frame, over the walls of a box, with the two gable ends.</summary>
    void Gable(Frame frame, float a0, float a1, float halfWidth, float eaves, float ridge,
        string material, float tile, Color32 tint, string wall, Color32 wallTint)
    {
        const float over = 0.6f; // the roof stands out over the walls
        foreach (int side in new[] { -1, 1 })
            Quad(material, Point(frame.At(a0 - over, side * (halfWidth + over)), eaves - 0.4f), Point(frame.At(a1 + over, side * (halfWidth + over)), eaves - 0.4f),
                Point(frame.At(a1 + over, 0), ridge), Point(frame.At(a0 - over, 0), ridge), tint, tile, tile);
        var mesh = Mesh(wall);
        foreach (float a in new[] { a0, a1 })
        {
            var normal = Point(frame.U, 0) - Point(Vector2.zero, 0);
            mesh.Triangles.Add(mesh.Vertex(Point(frame.At(a, -halfWidth), eaves), normal, wallTint, new Vector2(0, 0)));
            mesh.Triangles.Add(mesh.Vertex(Point(frame.At(a, halfWidth), eaves), normal, wallTint, new Vector2(halfWidth / 2, 0)));
            mesh.Triangles.Add(mesh.Vertex(Point(frame.At(a, 0), ridge), normal, wallTint, new Vector2(halfWidth / 4, (ridge - eaves) / 4)));
        }
    }

    /// <summary>A turned shape without a texture, standing at a map position.</summary>
    void Turned(Vector2 centre, float foot, Color32 color, int sides, params float[] profile)
    {
        var points = new Vector2[profile.Length / 2];
        for (int i = 0; i < points.Length; i++) points[i] = new Vector2(profile[i * 2], profile[i * 2 + 1]);
        Mesh(Plain).Lathe(Point(centre, foot), Vector3.up, color, sides, points);
    }

    // ---------- outlines ----------

    /// <summary>The narrowest rectangle around an outline.</summary>
    static Frame Around(List<Vector2> ring)
    {
        var best = new Frame();
        float least = float.MaxValue;
        for (int i = 0; i < ring.Count; i++)
        {
            var edge = ring[(i + 1) % ring.Count] - ring[i];
            if (edge.sqrMagnitude < 0.01f) continue;
            Vector2 u = edge.normalized, v = new Vector2(-u.y, u.x);
            float minA = float.MaxValue, maxA = float.MinValue, minB = float.MaxValue, maxB = float.MinValue;
            foreach (var p in ring)
            {
                float a = Vector2.Dot(p, u), b = Vector2.Dot(p, v);
                minA = Mathf.Min(minA, a);
                maxA = Mathf.Max(maxA, a);
                minB = Mathf.Min(minB, b);
                maxB = Mathf.Max(maxB, b);
            }
            if ((maxA - minA) * (maxB - minB) >= least) continue;
            least = (maxA - minA) * (maxB - minB);
            best = new Frame
            {
                Centre = u * ((minA + maxA) / 2) + v * ((minB + maxB) / 2), U = u, V = v,
                HalfLength = (maxA - minA) / 2, HalfWidth = (maxB - minB) / 2,
            };
        }
        return best.HalfLength >= best.HalfWidth ? best : best.Turned;
    }

    static List<Vector2> Circle(Vector2 centre, float radius, int sides, float turn = 0)
    {
        var ring = new List<Vector2>(sides);
        for (int i = 0; i < sides; i++)
        {
            float a = (i + turn) * 2 * Mathf.PI / sides;
            ring.Add(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
        }
        return ring;
    }

    /// <summary>The outline moved inwards by some metres; it runs counter-clockwise, so inside is to the left.</summary>
    static List<Vector2> Inset(List<Vector2> ring, float distance)
    {
        var result = new List<Vector2>(ring.Count);
        var centre = AirportGeometry.Centre(ring);
        for (int i = 0; i < ring.Count; i++)
        {
            Vector2 before = ring[(i + ring.Count - 1) % ring.Count], here = ring[i], after = ring[(i + 1) % ring.Count];
            Vector2 e0 = (here - before).normalized, e1 = (after - here).normalized;
            Vector2 n0 = new Vector2(-e0.y, e0.x), n1 = new Vector2(-e1.y, e1.x);
            // In a sharp corner the two walls meet further in; a limit keeps a spike from flying off.
            var move = (n0 + n1) / Mathf.Max(1 + Vector2.Dot(n0, n1), 0.5f) * distance;
            // Never past the middle of a narrow outline.
            result.Add(here + Vector2.ClampMagnitude(move, (centre - here).magnitude * 0.8f));
        }
        return result;
    }

    /// <summary>The part of an outline where the distance along a direction is at least a limit.</summary>
    static List<Vector2> Cut(List<Vector2> ring, Vector2 direction, float limit)
    {
        var result = new List<Vector2>();
        for (int i = 0; i < ring.Count; i++)
        {
            Vector2 a = ring[i], b = ring[(i + 1) % ring.Count];
            float da = Vector2.Dot(a, direction) - limit, db = Vector2.Dot(b, direction) - limit;
            if (da >= 0) result.Add(a);
            if (da >= 0 != db >= 0) result.Add(Vector2.Lerp(a, b, da / (da - db)));
        }
        return result;
    }
}
