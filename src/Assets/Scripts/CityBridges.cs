using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The bridges of a city. The centre line and the width come from the map data; where the river is
/// comes from the land cover of the terrain, so the piers stand in the water that the game shows.
/// The number of spans and the shapes are those of the real bridges, the sizes of the parts are estimates.
/// </summary>
public partial class CityGeometry
{
    const float PierFoot = 5; // metres that a pier goes below the water

    static readonly Color32 PaleConcrete = new Color32(228, 224, 216, 255), Steel = new Color32(124, 134, 132, 255);

    /// <summary>A bridge being built: positions along its centre line (s) and across it (t), in metres.</summary>
    class Line
    {
        public Vector2 From, Along, Across;
        public float Length, Half, Water, RiverStart, RiverEnd;
        public Func<float, float> Deck;
        public Vector2 At(float s, float t = 0) => From + Along * s + Across * t;
    }

    void Bridge(CityData.Bridge bridge)
    {
        var ends = map.FromGeo(bridge.points);
        var line = new Line { From = ends[0], Length = (ends[1] - ends[0]).magnitude, Half = bridge.width / 2 };
        line.Along = (ends[1] - ends[0]) / line.Length;
        line.Across = new Vector2(-line.Along.y, line.Along.x);

        // The river is where the land cover says water; its level is the lowest ground on the way.
        line.Water = float.MaxValue;
        line.RiverStart = -1;
        for (float s = 0; s <= line.Length; s += 3)
        {
            var p = line.At(s);
            line.Water = Mathf.Min(line.Water, map.Height(p.x, p.y));
            int cell = Mathf.Clamp(Mathf.FloorToInt(p.y / map.Cell), 0, map.Size - 1) * map.Size + Mathf.Clamp(Mathf.FloorToInt(p.x / map.Cell), 0, map.Size - 1);
            if (map.Cover[cell * 4 + 2] < 100) continue;
            if (line.RiverStart < 0) line.RiverStart = s;
            line.RiverEnd = s;
        }
        if (line.RiverStart < 0)
        {
            line.RiverStart = line.Length * 0.15f;
            line.RiverEnd = line.Length * 0.85f;
        }

        // The deck runs from street to street and rises in between as far as the ships below need.
        // The terrain data rounds off the banks, so the ends are never lower than a quay would be.
        float clearance = bridge.style == "truss" ? 17 : bridge.style == "steelarch" ? 11 : bridge.style == "bowstring" ? 8 : 10;
        float quay = line.Water + Mathf.Min(clearance, 10) * 0.8f;
        float first = Mathf.Max(Ground(line, 0), quay), last = Mathf.Max(Ground(line, line.Length), quay);
        float middle = (line.RiverStart + line.RiverEnd) / 2 / line.Length;
        float rise = Mathf.Max(0, (line.Water + clearance - Mathf.Lerp(first, last, middle)) / (4 * middle * (1 - middle)));
        line.Deck = s => Mathf.Lerp(first, last, s / line.Length) + rise * 4 * (s / line.Length) * (1 - s / line.Length);

        switch (bridge.style)
        {
            case "stone": StoneArches(line); break;
            case "girder": Girder(line, false); break;
            case "rail": Girder(line, true); break;
            case "steelarch": SteelArches(line); break;
            case "truss": Truss(line); break;
            case "bowstring": Bowstring(line); break;
        }
    }

    float Ground(Line line, float s)
    {
        var p = line.At(s);
        return map.Height(p.x, p.y);
    }

    /// <summary>The Mittlere Brücke: six stone arches on piers with pointed noses, and the chapel on the middle pier.</summary>
    void StoneArches(Line line)
    {
        const int arches = 6;
        const float pier = 4.5f;
        float a0 = Mathf.Max(0, line.RiverStart - 4), a1 = Mathf.Min(line.Length, line.RiverEnd + 4);
        float pitch = (a1 - a0) / arches, opening = pitch - pier, spring = line.Water + 1.5f;
        float Soffit(float s)
        {
            if (s < a0 || s > a1) return Ground(line, s) - 3;
            float span = Mathf.Min(Mathf.Floor((s - a0) / pitch), arches - 1);
            float x = (s - a0 - (span + 0.5f) * pitch) / (opening / 2);
            if (Mathf.Abs(x) >= 1) return line.Water - PierFoot;
            float crown = Mathf.Min(spring + opening * 0.42f, line.Deck(a0 + (span + 0.5f) * pitch) - 1.3f);
            return spring + (crown - spring) * Mathf.Sqrt(1 - x * x);
        }
        Span(line, 0, line.Length, 1.2f, line.Deck, Soffit, Masonry, White, Road.Street, 1);
        for (int k = 0; k <= arches; k++) Pier(line, Masonry, White, a0 + k * pitch, pier, line.Half + 0.3f, spring + 3);

        // The Käppelijoch, where the bridge chapel has stood since the middle ages.
        float middle = a0 + arches / 2 * pitch, deck = line.Deck(middle);
        var chapel = new List<Vector2>
        {
            line.At(middle - 1.8f, line.Half), line.At(middle + 1.8f, line.Half),
            line.At(middle + 1.8f, line.Half + 3.6f), line.At(middle - 1.8f, line.Half + 3.6f),
        };
        Walls(Sandstone, chapel, chapel, spring + 3, deck + 4.5f, deck, 4, 4, White);
        Pyramid(Tiles, Inset(chapel, -0.3f), deck + 4.5f, line.At(middle, line.Half + 1.8f), deck + 8.5f, 3, White);
    }

    /// <summary>A beam bridge on piers, deeper over the piers: concrete for a road, a steel box for the railway.</summary>
    void Girder(Line line, bool rail)
    {
        float a0 = Mathf.Max(0, line.RiverStart - 6), a1 = Mathf.Min(line.Length, line.RiverEnd + 6);
        var supports = new List<float> { a0 };
        foreach (float part in rail ? new[] { 0.25f, 0.5f, 0.75f } : new[] { 0.27f, 0.73f }) supports.Add(Mathf.Lerp(a0, a1, part));
        supports.Add(a1);
        float Soffit(float s)
        {
            if (s < a0 || s > a1) return Ground(line, s) - 3;
            if (rail) return line.Deck(s) - 3.6f;
            float nearest = float.MaxValue;
            foreach (float support in supports) nearest = Mathf.Min(nearest, Mathf.Abs(s - support));
            float haunch = 1 - Mathf.Clamp01(nearest / ((a1 - a0) * 0.16f));
            return line.Deck(s) - 2.2f - 2.8f * haunch * haunch;
        }
        var paint = rail ? new Color32(120, 136, 130, 255) : PaleConcrete;
        Span(line, 0, line.Length, 3, line.Deck, Soffit, rail ? Metal : Concrete, paint, rail ? Road.Track : Road.Street, rail ? 0 : 1);
        for (int i = 1; i + 1 < supports.Count; i++)
            Pier(line, Concrete, PaleConcrete, supports[i], 3, line.Half * 0.8f, Soffit(supports[i]) + 0.1f);
    }

    /// <summary>The Wettsteinbrücke: a slim steel deck on steel arches, three spans between the old stone piers.</summary>
    void SteelArches(Line line)
    {
        const float depth = 1.4f;
        float a0 = Mathf.Max(0, line.RiverStart - 5), a1 = Mathf.Min(line.Length, line.RiverEnd + 5);
        float Under(float s) => line.Deck(s) - depth;
        Approaches(line, a0, a1, Masonry, White, Road.Street);
        Span(line, a0, a1, 3, line.Deck, Under, Metal, Steel, Road.Street, 1);
        float[] supports = { a0, Mathf.Lerp(a0, a1, 0.33f), Mathf.Lerp(a0, a1, 0.67f), a1 };
        for (int i = 1; i <= 2; i++) Pier(line, Masonry, White, supports[i], 5, line.Half + 0.3f, Under(supports[i]));

        float spring = line.Water + 2.5f;
        for (int span = 0; span < 3; span++)
        {
            float s0 = supports[span] + (span == 0 ? 0 : 2.5f), s1 = supports[span + 1] - (span == 2 ? 0 : 2.5f);
            float crown = Under((s0 + s1) / 2) - 0.4f;
            float Rib(float s)
            {
                float x = (s - (s0 + s1) / 2) / ((s1 - s0) / 2);
                return spring + (crown - spring) * (1 - x * x);
            }
            foreach (float t in new[] { -0.85f, -0.3f, 0.3f, 0.85f })
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 16; i++)
                {
                    float s = Mathf.Lerp(s0, s1, i / 16f);
                    path.Add(Point(line.At(s, t * line.Half), Rib(s)));
                }
                Mesh(Plain).Tube(path, 0.6f, Steel, 6);
                if (Mathf.Abs(t) < 0.5f) continue;
                // Posts carry the deck where the arch is well below it.
                for (int i = 1; i < 10; i++)
                {
                    float s = Mathf.Lerp(s0, s1, i / 10f);
                    if (Under(s) - Rib(s) > 1.5f) Post(line.At(s, t * line.Half), Rib(s), Under(s), 0.25f, Steel);
                }
            }
        }
    }

    /// <summary>The Dreirosenbrücke: two decks, the motorway below the street, with steel trusses between them.</summary>
    void Truss(Line line)
    {
        const float storey = 8.5f;
        var paint = new Color32(168, 174, 180, 255);
        float a0 = Mathf.Max(0, line.RiverStart - 8), a1 = Mathf.Min(line.Length, line.RiverEnd + 8);
        float Lower(float s) => line.Deck(s) - storey;
        Approaches(line, a0, a1, Concrete, PaleConcrete, Road.Street);
        Span(line, a0, a1, 3, line.Deck, s => line.Deck(s) - 1.6f, Metal, paint, Road.Street, 1);
        Span(line, a0, a1, 3, Lower, s => Lower(s) - 1.5f, Metal, paint, Road.Street, 0);
        foreach (float part in new[] { 0.3f, 0.7f })
        {
            float s = Mathf.Lerp(a0, a1, part);
            Pier(line, Concrete, PaleConcrete, s, 4, line.Half * 0.85f, Lower(s) - 1.4f);
        }
        int panels = Mathf.RoundToInt((a1 - a0) / 10);
        float panel = (a1 - a0) / panels;
        foreach (int side in new[] { -1, 1 })
        {
            for (int i = 0; i < panels; i++)
            {
                float s0 = a0 + i * panel, s1 = s0 + panel / 2, s2 = s0 + panel;
                Vector3 foot = Point(line.At(s0, side * line.Half), Lower(s0)), head = Point(line.At(s1, side * line.Half), line.Deck(s1) - 1.6f);
                Vector3 next = Point(line.At(s2, side * line.Half), Lower(s2));
                Mesh(Plain).Tube(new[] { foot, head }, 0.45f, paint, 6);
                Mesh(Plain).Tube(new[] { head, next }, 0.45f, paint, 6);
            }
        }
    }

    /// <summary>The Dreiländerbrücke for walkers and cyclists: one flat span hung from two steel arches, one upright, one leaning.</summary>
    void Bowstring(Line line)
    {
        var paint = new Color32(226, 228, 228, 255);
        float a0 = Mathf.Max(0, line.RiverStart - 8), a1 = Mathf.Min(line.Length, line.RiverEnd + 8);
        Approaches(line, a0, a1, Concrete, PaleConcrete, Road.Path);
        Span(line, a0, a1, 3, line.Deck, s => line.Deck(s) - 0.9f, Metal, paint, Road.Path, 1.1f);
        float rise = (a1 - a0) / 9;
        foreach (int side in new[] { -1, 1 })
        {
            // The southern arch leans in over the deck.
            float lean = side * line.Across.y < 0 ? 4.5f : 0;
            var path = new List<Vector3>();
            for (int i = 0; i <= 32; i++)
            {
                float s = Mathf.Lerp(a0, a1, i / 32f), up = 1 - Mathf.Pow(i / 16f - 1, 2);
                var top = Point(line.At(s, side * (line.Half + 0.6f - lean * up)), line.Deck(s) + rise * up);
                path.Add(top);
                if (i % 2 == 0 && i > 0 && i < 32) Mesh(Plain).Tube(new[] { Point(line.At(s, side * line.Half), line.Deck(s)), top }, 0.12f, paint, 4);
            }
            Mesh(Plain).Tube(path, 0.7f, paint, 8);
        }
    }

    // ---------- parts ----------

    enum Road { Street, Track, Path }

    /// <summary>The solid ramps on the banks, from the ends of the bridge to where its spans begin.</summary>
    void Approaches(Line line, float a0, float a1, string material, Color32 tint, Road road)
    {
        if (a0 > 0.5f) Span(line, 0, a0, 3, line.Deck, s => Ground(line, s) - 3, material, tint, road, 1);
        if (a1 < line.Length - 0.5f) Span(line, a1, line.Length, 3, line.Deck, s => Ground(line, s) - 3, material, tint, road, 1);
    }

    /// <summary>
    /// A stretch of deck between its top and its underside, which may change along the way: the two faces,
    /// the surface on top, the underside and a parapet on each side.
    /// </summary>
    void Span(Line line, float s0, float s1, float step, Func<float, float> top, Func<float, float> soffit,
        string material, Color32 tint, Road road, float parapet)
    {
        int count = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / step));
        var shade = new Color32((byte)(tint.r * 0.7f), (byte)(tint.g * 0.7f), (byte)(tint.b * 0.7f), 255);
        var ballast = new Color32(150, 132, 118, 255);
        float walk = road == Road.Street ? Mathf.Min(3.5f, line.Half * 0.3f) : 0;
        for (int i = 0; i < count; i++)
        {
            float sa = Mathf.Lerp(s0, s1, i / (float)count), sb = Mathf.Lerp(s0, s1, (i + 1f) / count);
            float ta = top(sa), tb = top(sb), ua = Mathf.Min(soffit(sa), ta - 0.5f), ub = Mathf.Min(soffit(sb), tb - 0.5f);
            foreach (int side in new[] { -1, 1 })
            {
                Vector2 a = line.At(sa, side * line.Half), b = line.At(sb, side * line.Half);
                // The texture follows the height, so that courses of stone stay level under an arch.
                Patch(material, tint, Point(a, ua), new Vector2(sa, ua) / 4, Point(b, ub), new Vector2(sb, ub) / 4,
                    Point(b, tb + parapet), new Vector2(sb, tb + parapet) / 4, Point(a, ta + parapet), new Vector2(sa, ta + parapet) / 4);
                if (walk > 0)
                {
                    Vector2 c = line.At(sb, side * (line.Half - walk)), d = line.At(sa, side * (line.Half - walk));
                    Patch(Concrete, White, Point(a, ta + 0.15f), a / 15, Point(b, tb + 0.15f), b / 15, Point(c, tb + 0.15f), c / 15, Point(d, ta + 0.15f), d / 15);
                }
            }
            Vector2 left = line.At(sa, -line.Half), right = line.At(sa, line.Half), farRight = line.At(sb, line.Half), farLeft = line.At(sb, -line.Half);
            string surface = road == Road.Street ? Asphalt : Concrete;
            var paint = road == Road.Track ? ballast : White;
            float tile = road == Road.Street ? 8 : 15;
            Patch(surface, paint, Point(left, ta), left / tile, Point(right, ta), right / tile, Point(farRight, tb), farRight / tile, Point(farLeft, tb), farLeft / tile);
            Patch(material, shade, Point(left, ua), left / 4, Point(right, ua), right / 4, Point(farRight, ub), farRight / 4, Point(farLeft, ub), farLeft / 4);
        }
    }

    /// <summary>A quad with its own texture position at every corner.</summary>
    void Patch(string material, Color32 tint, Vector3 a, Vector2 ua, Vector3 b, Vector2 ub, Vector3 c, Vector2 uc, Vector3 d, Vector2 ud)
    {
        var mesh = Mesh(material);
        var normal = Vector3.Cross(b - a, d - a);
        if (normal.sqrMagnitude < 1e-8f) normal = Vector3.Cross(c - b, a - b);
        normal.Normalize();
        int first = mesh.Vertex(a, normal, tint, ua);
        mesh.Vertex(b, normal, tint, ub);
        mesh.Vertex(c, normal, tint, uc);
        mesh.Vertex(d, normal, tint, ud);
        mesh.Join(first, first + 1, first + 2, first + 3);
    }

    /// <summary>A pier across the bridge with a pointed nose up and down the river, from below the water to a height.</summary>
    void Pier(Line line, string material, Color32 tint, float s, float thickness, float half, float top)
    {
        float t = thickness / 2;
        var ring = new List<Vector2>
        {
            line.At(s - t, -half), line.At(s, -half - thickness * 0.9f), line.At(s + t, -half),
            line.At(s + t, half), line.At(s, half + thickness * 0.9f), line.At(s - t, half),
        };
        Walls(material, ring, ring, line.Water - PierFoot, top, line.Water, 4, 4, tint);
        Top(material, ring, top, 4, tint);
    }

    void Post(Vector2 place, float y0, float y1, float radius, Color32 color) =>
        Mesh(Plain).Tube(new[] { Point(place, y0), Point(place, y1) }, radius, color, 5);
}
