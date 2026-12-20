using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the airport of a map: runways with their markings, taxiways, aprons and buildings.
/// Pavement lies on the terrain in small triangles, so it follows the ground exactly.
/// </summary>
public class AirportGeometry
{
    /// <summary>Texture names in Resources/Airport; Marks has none and is only tinted.</summary>
    public const string Asphalt = "Asphalt", Concrete = "Concrete", Marks = "Marks";
    public const string Glass = "Glass", Panels = "Panels", Metal = "Metal", Roof = "Roof";

    const float MaxEdge = 14; // metres: about one cell of the terrain
    const float AsphaltTile = 8, ConcreteTile = 15, RoofTile = 10;
    const float ApronLift = 0.06f, TaxiwayLift = 0.10f, RunwayLift = 0.14f, MarkLift = 0.18f;

    static readonly Color32 Plain = new Color32(255, 255, 255, 255);
    static readonly Color32 White = new Color32(236, 236, 230, 255), Yellow = new Color32(232, 184, 44, 255);
    static readonly Color32 Steel = new Color32(150, 154, 158, 255), Red = new Color32(200, 60, 50, 255);

    // Which of the seven strokes make up a character: top, upper right, lower right, bottom,
    // lower left, upper left, middle.
    static readonly Dictionary<char, string> Strokes = new Dictionary<char, string>
    {
        ['0'] = "abcdef", ['1'] = "bc", ['2'] = "abged", ['3'] = "abgcd", ['4'] = "fgbc", ['5'] = "afgcd",
        ['6'] = "afgedc", ['7'] = "abc", ['8'] = "abcdefg", ['9'] = "abcdfg", ['L'] = "fed", ['C'] = "afed", ['R'] = "efabg",
    };

    public readonly Dictionary<string, MeshData> Meshes = new Dictionary<string, MeshData>();
    readonly MapData map;
    readonly Vector3 anchor;

    /// <summary>Geometry relative to the anchor, a map position near the airport.</summary>
    public AirportGeometry(MapData map, Vector3 anchor)
    {
        this.map = map;
        this.anchor = anchor;
        foreach (string name in new[] { Asphalt, Concrete, Marks, Glass, Panels, Metal, Roof }) Meshes[name] = new MeshData();
        var airport = map.Airport;

        foreach (var apron in airport.aprons)
        {
            var ring = map.FromGeo(apron.points);
            var triangles = Triangulate(ring);
            for (int i = 0; i < triangles.Count; i += 3)
                Drape(Concrete, ring[triangles[i]], ring[triangles[i + 1]], ring[triangles[i + 2]], ApronLift, ConcreteTile, Plain);
        }
        foreach (var taxiway in airport.taxiways) Taxiway(map.FromGeo(taxiway.points), taxiway.width);
        foreach (var runway in airport.runways) Runway(runway);
        foreach (var bridge in airport.bridges) Bridge(map.FromGeo(bridge.points));
        for (int i = 0; i < airport.buildings.Length; i++) Building(airport.buildings[i], i);
    }

    // ---------- pavement ----------

    Vector3 OnGround(Vector2 p, float lift) => new Vector3(p.x, map.Height(p.x, p.y) + lift, p.y) - anchor;

    /// <summary>A triangle on the terrain, cut up until no edge is longer than a terrain cell.</summary>
    void Drape(string material, Vector2 a, Vector2 b, Vector2 c, float lift, float tile, Color32 color)
    {
        float ab = (a - b).sqrMagnitude, bc = (b - c).sqrMagnitude, ca = (c - a).sqrMagnitude;
        float longest = Mathf.Max(ab, Mathf.Max(bc, ca));
        if (longest > MaxEdge * MaxEdge)
        {
            // Always halving the longest edge gives neighbours the same points on a shared edge.
            if (longest == ab) { Drape(material, a, (a + b) / 2, c, lift, tile, color); Drape(material, (a + b) / 2, b, c, lift, tile, color); }
            else if (longest == bc) { Drape(material, a, b, (b + c) / 2, lift, tile, color); Drape(material, a, (b + c) / 2, c, lift, tile, color); }
            else { Drape(material, a, b, (c + a) / 2, lift, tile, color); Drape(material, (c + a) / 2, b, c, lift, tile, color); }
            return;
        }
        var mesh = Meshes[material];
        foreach (var p in new[] { a, b, c })
            mesh.Triangles.Add(mesh.Vertex(OnGround(p, lift), Vector3.up, color, p / tile));
    }

    void DrapeQuad(string material, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float lift, float tile, Color32 color)
    {
        Drape(material, a, b, c, lift, tile, color);
        Drape(material, a, c, d, lift, tile, color);
    }

    /// <summary>A band of pavement from a to b.</summary>
    void Band(string material, Vector2 a, Vector2 b, float width, float lift, float tile, Color32 color)
    {
        if (a == b) return;
        var along = (b - a).normalized;
        var side = new Vector2(along.y, -along.x) * (width / 2);
        DrapeQuad(material, a - side, b - side, b + side, a + side, lift, tile, color);
    }

    void Taxiway(Vector2[] line, float width)
    {
        for (int i = 0; i + 1 < line.Length; i++)
        {
            Band(Asphalt, line[i], line[i + 1], width, TaxiwayLift, AsphaltTile, Plain);
            Band(Marks, line[i], line[i + 1], 0.3f, MarkLift, 1, Yellow);
            if (i == 0) continue;
            // A disc fills the wedge that two bands leave open on the outside of a bend.
            const int sides = 10;
            for (int k = 0; k < sides; k++)
            {
                float a0 = k * 2 * Mathf.PI / sides, a1 = (k + 1) * 2 * Mathf.PI / sides;
                Drape(Asphalt, line[i], line[i] + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * (width / 2),
                    line[i] + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * (width / 2), TaxiwayLift, AsphaltTile, Plain);
            }
        }
    }

    void Runway(AirportData.Runway runway)
    {
        var ends = map.FromGeo(runway.points);
        float length = (ends[1] - ends[0]).magnitude, half = runway.width / 2;
        Band(Asphalt, ends[0], ends[1], runway.width, RunwayLift, AsphaltTile, Plain);

        // The end whose number matches the direction towards the other end.
        float heading = Mathf.Atan2(ends[1].x - ends[0].x, ends[1].y - ends[0].y) * Mathf.Rad2Deg;
        float.TryParse(runway.low.TrimEnd('L', 'R', 'C'), out float number);
        bool lowFirst = Mathf.Abs(Mathf.DeltaAngle(heading, number * 10)) < 90;
        for (int end = 0; end < 2; end++)
        {
            Vector2 from = ends[end], along = (ends[1 - end] - from).normalized, right = new Vector2(along.y, -along.x);
            string name = (end == 0) == lowFirst ? runway.low : runway.high;
            // s = metres along the runway from this end, t = metres to the right of the centre line.
            void Mark(float s0, float s1, float t0, float t1) => DrapeQuad(Marks,
                from + along * s0 + right * t0, from + along * s1 + right * t0,
                from + along * s1 + right * t1, from + along * s0 + right * t1, MarkLift, 1, White);

            for (int k = 0; k < 6; k++)
            {
                // Threshold stripes.
                Mark(6, 36, 1.8f + k * 3.6f, 3.6f + k * 3.6f);
                Mark(6, 36, -3.6f - k * 3.6f, -1.8f - k * 3.6f);
            }
            // The letter is nearer the threshold than the number.
            string digits = name.TrimEnd('L', 'R', 'C');
            float s = 44;
            if (digits.Length < name.Length)
            {
                Character(name[name.Length - 1], from + along * s, along, right);
                s += 14;
            }
            for (int i = 0; i < digits.Length; i++)
                Character(digits[i], from + along * s + right * ((i - (digits.Length - 1) / 2f) * 6), along, right);

            foreach (int side in new[] { -1, 1 })
            {
                Mark(0, length / 2, side * (half - 1.5f) - 0.45f, side * (half - 1.5f) + 0.45f); // edge line
                Mark(300, 345, side * 9 + (side < 0 ? -6 : 0), side * 9 + (side < 0 ? 0 : 6));   // aiming point
                foreach (float zone in new[] { 150f, 450f, 600f })
                    for (int bar = 0; bar < (zone > 400 ? 2 : 3); bar++)
                    {
                        float t = side * (9 + bar * 3.3f);
                        Mark(zone, zone + 22.5f, Mathf.Min(t, t + side * 1.8f), Mathf.Max(t, t + side * 1.8f));
                    }
            }
            // Centre line in dashes, up to the middle; the other end does its own half.
            for (s = 90; s + 30 < length / 2; s += 50) Mark(s, s + 30, -0.45f, 0.45f);
        }
    }

    /// <summary>A character 9 m high and 4 m wide, read by a pilot rolling along the runway.</summary>
    void Character(char character, Vector2 foot, Vector2 up, Vector2 right)
    {
        if (!Strokes.TryGetValue(character, out string strokes)) return;
        const float w = 2, h = 4.5f, thick = 0.9f;
        void Stroke(float x0, float y0, float x1, float y1)
        {
            Vector2 a = foot + right * x0 + up * y0, b = foot + right * x1 + up * y1;
            var along = (b - a).normalized * (thick / 2);
            Band(Marks, a - along, b + along, thick, MarkLift, 1, White);
        }
        foreach (char stroke in strokes)
        {
            switch (stroke)
            {
                case 'a': Stroke(-w, 2 * h, w, 2 * h); break;
                case 'b': Stroke(w, h, w, 2 * h); break;
                case 'c': Stroke(w, 0, w, h); break;
                case 'd': Stroke(-w, 0, w, 0); break;
                case 'e': Stroke(-w, 0, -w, h); break;
                case 'f': Stroke(-w, h, -w, 2 * h); break;
                case 'g': Stroke(-w, h, w, h); break;
            }
        }
        if (character == 'R') Stroke(0, h, w, 0);      // the leg
        if (character == '1') Stroke(w - 1.6f, 2 * h - 1.8f, w, 2 * h); // the flag
    }

    // ---------- buildings ----------

    void Building(AirportData.Building building, int index)
    {
        var ring = new List<Vector2>(map.FromGeo(building.points));
        if (SignedArea(ring) < 0) ring.Reverse(); // counter-clockwise seen from above: outside is to the right
        float low = float.MaxValue, high = float.MinValue;
        foreach (var p in ring)
        {
            float ground = map.Height(p.x, p.y);
            low = Mathf.Min(low, ground);
            high = Mathf.Max(high, ground);
        }
        float foot = low - 1 - anchor.y, floor = high - anchor.y, top = floor + building.height;

        if (building.kind == AirportData.Tower)
        {
            // A slim shaft, and on it the glazed cab that leans outwards.
            float cab = top - 9;
            var shaft = Scaled(ring, 0.6f);
            Walls(Panels, shaft, shaft, foot, cab, floor, 8, 8);
            var wide = Scaled(ring, 1.25f);
            Walls(Panels, shaft, ring, cab, cab + 1.5f, floor, 8, 8);
            Walls(Glass, ring, wide, cab + 1.5f, top - 1.5f, cab + 1.5f, 6, 6);
            Walls(Metal, wide, wide, top - 1.5f, top, floor, 4, 4);
            Top(wide, top);
            var centre = Centre(ring) - new Vector2(anchor.x, anchor.z);
            Meshes[Marks].Tube(new[] { new Vector3(centre.x, top, centre.y), new Vector3(centre.x, top + 9, centre.y) }, 0.25f, Steel, 6);
            Meshes[Marks].RoundedBox(new Vector3(centre.x, top + 9, centre.y), Vector3.one * 0.9f, 0.2f, Red);
            return;
        }

        // Terminals are glass, hangars and low sheds are sheet metal, the rest is clad offices.
        string material = building.kind == AirportData.Terminal ? Glass
            : building.kind == AirportData.Hangar || building.height <= 5 || index % 3 == 0 ? Metal : Panels;
        float tileWidth = material == Glass ? 6 : material == Metal ? 4 : 8, tileHeight = material == Metal ? 4 : 8;
        Walls(material, ring, ring, foot, top, floor, tileWidth, tileHeight);
        // A rim around the roof.
        var inner = Scaled(ring, 1, -0.5f);
        Walls(Metal, ring, ring, top, top + 0.7f, top, 4, 4);
        Walls(Metal, inner, inner, top - 0.1f, top + 0.7f, top, 4, 4);
        Top(ring, top);
        if (building.kind == AirportData.Hangar) HangarDoor(ring, floor, building.height);
    }

    /// <summary>Walls between a lower and an upper outline with the same number of corners.</summary>
    void Walls(string material, List<Vector2> lower, List<Vector2> upper, float y0, float y1, float floor, float tileWidth, float tileHeight)
    {
        var mesh = Meshes[material];
        var shift = new Vector2(anchor.x, anchor.z);
        float run = 0;
        for (int i = 0; i < lower.Count; i++)
        {
            int j = (i + 1) % lower.Count;
            Vector2 a = lower[i] - shift, b = lower[j] - shift, c = upper[j] - shift, d = upper[i] - shift;
            float length = (b - a).magnitude;
            if (length < 0.01f) continue;
            var edge = (b - a) / length;
            var normal = new Vector3(edge.y, 0, -edge.x);
            float v0 = (y0 - floor) / tileHeight, v1 = (y1 - floor) / tileHeight;
            int first = mesh.Vertex(new Vector3(a.x, y0, a.y), normal, Plain, new Vector2(run / tileWidth, v0));
            mesh.Vertex(new Vector3(b.x, y0, b.y), normal, Plain, new Vector2((run + length) / tileWidth, v0));
            mesh.Vertex(new Vector3(c.x, y1, c.y), normal, Plain, new Vector2((run + length) / tileWidth, v1));
            mesh.Vertex(new Vector3(d.x, y1, d.y), normal, Plain, new Vector2(run / tileWidth, v1));
            mesh.Join(first, first + 1, first + 2, first + 3);
            run += length;
        }
    }

    void Top(List<Vector2> ring, float y)
    {
        var mesh = Meshes[Roof];
        var shift = new Vector2(anchor.x, anchor.z);
        int first = mesh.Vertices.Count;
        foreach (var p in ring) mesh.Vertex(new Vector3(p.x - shift.x, y, p.y - shift.y), Vector3.up, Plain, p / RoofTile);
        foreach (int i in Triangulate(ring)) mesh.Triangles.Add(first + i);
    }

    /// <summary>A dark door across most of the longest wall of a hangar.</summary>
    void HangarDoor(List<Vector2> ring, float floor, float height)
    {
        int longest = 0;
        for (int i = 1; i < ring.Count; i++)
            if ((ring[(i + 1) % ring.Count] - ring[i]).sqrMagnitude > (ring[(longest + 1) % ring.Count] - ring[longest]).sqrMagnitude) longest = i;
        Vector2 a = ring[longest], b = ring[(longest + 1) % ring.Count], shift = new Vector2(anchor.x, anchor.z);
        var edge = (b - a).normalized;
        var outward = new Vector2(edge.y, -edge.x) * 0.15f;
        Vector2 p = Vector2.Lerp(a, b, 0.12f) + outward - shift, q = Vector2.Lerp(a, b, 0.88f) + outward - shift;
        float top = floor + height * 0.78f;
        var normal = new Vector3(edge.y, 0, -edge.x);
        Meshes[Marks].Quad(new Vector3(p.x, floor, p.y), new Vector3(q.x, floor, q.y),
            new Vector3(q.x, top, q.y), new Vector3(p.x, top, p.y), normal, new Color32(92, 100, 110, 255));
    }

    /// <summary>A passenger bridge: a box on legs along a line.</summary>
    void Bridge(Vector2[] line)
    {
        var shift = new Vector2(anchor.x, anchor.z);
        for (int i = 0; i + 1 < line.Length; i++)
        {
            Vector2 a = line[i], b = line[i + 1];
            if ((b - a).sqrMagnitude < 0.01f) continue;
            var side = new Vector2((b - a).normalized.y, -(b - a).normalized.x) * 1.6f;
            float ground = map.Height(a.x, a.y) - anchor.y;
            var box = new List<Vector2> { a - side, b - side, b + side, a + side };
            if (SignedArea(box) < 0) box.Reverse();
            Walls(Metal, box, box, ground + 4, ground + 7, ground + 4, 4, 4);
            Top(box, ground + 7);
            var leg = b - shift;
            Meshes[Marks].Tube(new[] { new Vector3(leg.x, ground, leg.y), new Vector3(leg.x, ground + 4, leg.y) }, 0.3f, Steel, 6);
        }
    }

    // ---------- outlines ----------

    public static float SignedArea(List<Vector2> ring)
    {
        float area = 0;
        for (int i = 0; i < ring.Count; i++)
        {
            Vector2 a = ring[i], b = ring[(i + 1) % ring.Count];
            area += a.x * b.y - b.x * a.y;
        }
        return area / 2;
    }

    public static Vector2 Centre(List<Vector2> ring)
    {
        var sum = Vector2.zero;
        foreach (var p in ring) sum += p;
        return sum / ring.Count;
    }

    /// <summary>The outline scaled about its centre, then moved outwards from it by some metres.</summary>
    public static List<Vector2> Scaled(List<Vector2> ring, float scale, float outwards = 0)
    {
        var centre = Centre(ring);
        var result = new List<Vector2>(ring.Count);
        foreach (var p in ring)
        {
            var offset = (p - centre) * scale;
            result.Add(centre + offset + offset.normalized * outwards);
        }
        return result;
    }

    static List<int> Triangulate(Vector2[] ring) => Triangulate(new List<Vector2>(ring));

    /// <summary>Cuts an outline into triangles by clipping ears. Returns indices into the outline.</summary>
    public static List<int> Triangulate(List<Vector2> ring)
    {
        var result = new List<int>();
        var left = new List<int>(ring.Count);
        for (int i = 0; i < ring.Count; i++) left.Add(i);
        float sign = Mathf.Sign(SignedArea(ring));

        float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
        while (left.Count > 3)
        {
            bool clipped = false;
            for (int i = 0; i < left.Count && !clipped; i++)
            {
                int ia = left[(i + left.Count - 1) % left.Count], ib = left[i], ic = left[(i + 1) % left.Count];
                Vector2 a = ring[ia], b = ring[ib], c = ring[ic];
                if (Cross(a, b, c) * sign <= 0) continue; // a corner that points inwards
                bool empty = true;
                foreach (int other in left)
                {
                    if (other == ia || other == ib || other == ic) continue;
                    var p = ring[other];
                    if (Cross(a, b, p) * sign >= 0 && Cross(b, c, p) * sign >= 0 && Cross(c, a, p) * sign >= 0)
                    {
                        empty = false;
                        break;
                    }
                }
                if (!empty) continue;
                result.AddRange(new[] { ia, ib, ic });
                left.RemoveAt(i);
                clipped = true;
            }
            if (!clipped) left.RemoveAt(0); // a crossed or flat outline: drop a corner and carry on
        }
        if (left.Count == 3) result.AddRange(left);
        return result;
    }
}
