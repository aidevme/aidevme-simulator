using System;
using UnityEngine;

/// <summary>
/// The Erzsébet-kilátó on János-hegy. The highest balcony (23.5 m) and the widest diameter (17.4 m)
/// are published figures; the other sizes are estimated from photos.
/// </summary>
public static class LookoutTower
{
    public const double Latitude = 47.51820, Longitude = 18.95918;
    public const float Height = 23.5f, Radius = 8.7f;
    /// <summary>No trees or houses stand closer than this.</summary>
    public const float Clearing = 36;

    const float PlazaRadius = 14, Foundation = -8;
    const int Bays = 8;
    const float Front = 225 * Mathf.Deg2Rad; // the bay with the steps faces the sun

    static readonly Color32 Pale = new Color32(172, 164, 148, 255), Trim = new Color32(184, 177, 162, 255);
    static readonly Color32 Opening = new Color32(44, 42, 42, 255), Floor = new Color32(146, 139, 126, 255);
    static readonly Color32 Metal = new Color32(60, 66, 74, 255);

    /// <summary>Position of the tower's foot, level with the highest ground under it.</summary>
    public static Vector3 Foot(MapData map)
    {
        var foot = map.FromGeo(Latitude, Longitude);
        for (int i = 0; i < 16; i++)
        {
            var edge = foot + Around(i * Mathf.PI / 8, PlazaRadius, 0);
            foot.y = Mathf.Max(foot.y, map.Height(edge.x, edge.z));
        }
        foot.y += 0.15f;
        return foot;
    }

    /// <summary>True if a map position is inside the building.</summary>
    public static bool Contains(Vector3 foot, Vector3 p)
    {
        float height = p.y - foot.y, x = p.x - foot.x, z = p.z - foot.z;
        float radius = OuterRadius(height) + 1.5f; // a little extra for the aircraft
        return height < Height + 1 && x * x + z * z < radius * radius;
    }

    /// <summary>Geometry relative to the foot.</summary>
    public static MeshData Build(Vector3 sun)
    {
        var mesh = new MeshData();
        var random = new System.Random(1910);
        Plaza(mesh, random, sun);

        // Wide lower storey of rough stone
        Masonry(mesh, random, 8.0f, 7.75f, 0, 8.7f, 0.62f, 72, 1);
        for (int bay = 0; bay < Bays; bay++)
        {
            float a = Front + bay * 2 * Mathf.PI / Bays;
            if (bay == 1) Portal(mesh, a);
            else
            {
                for (int i = -1; i <= 1; i++)
                {
                    Arch(mesh, 7.86f, a, i * 0.95f, 4.6f, 0.98f, 2.45f, Trim);
                    Arch(mesh, 7.91f, a, i * 0.95f, 4.75f, 0.70f, 2.15f, Opening);
                    Window(mesh, 8.0f, a, i * 1.05f, 1.15f, 0.95f, 1.65f, Trim);
                    Window(mesh, 8.05f, a, i * 1.05f, 1.28f, 0.70f, 1.4f, Opening);
                }
            }
            Buttress(mesh, random, a + Mathf.PI / Bays);
        }
        Ring(mesh, Trim, 72, 7.75f, 8.6f, 8.25f, 8.95f, 8.25f, 9.25f, 8.05f, 9.35f);
        Parapet(mesh, 8.05f, 9.35f, 1.3f, 40, 0.30f);
        ShadedDisc(mesh, 7.85f, 9.5f, Floor, sun, 10);

        // Shaft with the arched gallery
        Masonry(mesh, random, 3.75f, 3.65f, 9.5f, 15.9f, 0.5f, 40, 0.25f);
        for (int i = 0; i < Bays; i++)
        {
            float a = Front + i * 2 * Mathf.PI / Bays;
            Block(mesh, a + Mathf.PI / Bays, 3.5f, 4.1f, 4.1f, 0.75f, 9.5f, 14.3f, Pale);
            Window(mesh, 3.79f, a, 0, 11.6f, 0.4f, 1.1f, Opening);
        }
        Gallery(mesh, 3.7f, 4.65f, 13.0f, 16.0f, 24);
        Ring(mesh, Trim, 56, 4.65f, 15.95f, 4.85f, 16.1f, 4.85f, 16.3f, 4.75f, 16.4f);
        Parapet(mesh, 4.75f, 16.4f, 1.15f, 28, 0.24f);
        ShadedDisc(mesh, 4.6f, 16.45f, Floor, sun, 5);

        // Upper storey
        Masonry(mesh, random, 3.2f, 3.15f, 16.4f, 20.0f, 0.45f, 36, 0.2f);
        for (int i = 0; i < 12; i++)
        {
            float a = Front + i * 2 * Mathf.PI / 12;
            Arch(mesh, 3.24f, a, 0, 17.1f, 1.2f, 1.75f, Trim);
            Arch(mesh, 3.28f, a, 0, 17.1f, 0.95f, 1.6f, Opening);
            Hole(mesh, 3.24f, a + Mathf.PI / 12, 19.3f, 0.26f, Opening);
        }
        Ring(mesh, Trim, 48, 3.15f, 19.95f, 3.4f, 20.15f, 3.4f, 20.35f, 3.3f, 20.45f);
        Parapet(mesh, 3.3f, 20.45f, 1.0f, 20, 0.2f);
        ShadedDisc(mesh, 3.15f, 20.5f, Floor, sun, 4);

        // Turret with the highest balcony
        Masonry(mesh, random, 1.5f, 1.45f, 20.4f, 22.4f, 0.4f, 24, 0.2f);
        for (int i = 0; i < 6; i++) Arch(mesh, 1.54f, Front + i * Mathf.PI / 3, 0, 20.9f, 0.5f, 1.1f, Opening);
        Ring(mesh, Trim, 32, 1.45f, 22.35f, 1.65f, 22.45f, 1.65f, 22.6f, 0, 22.6f);
        for (int i = 0; i < 10; i++)
        {
            float a = i * 2 * Mathf.PI / 10;
            mesh.Tube(new[] { Around(a, 1.55f, 22.6f), Around(a, 1.55f, Height) }, 0.03f, Metal, 5);
        }
        var rail = new Vector3[25];
        for (int i = 0; i < rail.Length; i++) rail[i] = Around(i * Mathf.PI / 12, 1.55f, Height);
        mesh.Tube(rail, 0.04f, Metal, 5);

        Flag(mesh, Around(Front + 1.2f, 4.75f, 16.4f), 10.5f);
        return mesh;
    }

    static Vector3 Around(float angle, float radius, float y) =>
        new Vector3(Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius);

    static float OuterRadius(float height) =>
        height < 10.6f ? Radius : height < 17.5f ? 4.8f : height < 21.4f ? 3.35f : 1.6f;

    static Color32 Tint(Color32 c, float f)
    {
        byte Scale(byte v) => (byte)Mathf.Clamp(v * f, 0, 255);
        return new Color32(Scale(c.r), Scale(c.g), Scale(c.b), 255);
    }

    /// <summary>A round wall made of separate stones. Roughness goes from 0 (dressed) to 1 (rustic).</summary>
    static void Masonry(MeshData mesh, System.Random random, float r0, float r1, float y0, float y1,
        float course, int stones, float roughness)
    {
        float Next() => (float)random.NextDouble();
        int courses = Mathf.RoundToInt((y1 - y0) / course);
        for (int row = 0; row < courses; row++)
        {
            float t0 = row / (float)courses, t1 = (row + 1f) / courses;
            for (int i = 0; i < stones; i++)
            {
                float a0 = (i + row % 2 * 0.5f) * 2 * Mathf.PI / stones, a1 = a0 + 2 * Mathf.PI / stones;
                // Grey limestone with some ochre blocks, as on the real walls
                var stone = Color32.Lerp(Pale, new Color32(118, 113, 106, 255), roughness * (0.25f + 0.6f * Next()));
                if (Next() < 0.22f * roughness) stone = new Color32(156, 130, 92, 255);
                stone = Tint(stone, 1 - 0.14f * Next());
                Vector3 n0 = Around(a0, 1, 0), n1 = Around(a1, 1, 0);
                var lean = new Vector3(Next() - 0.5f, Next() - 0.5f, Next() - 0.5f) * (0.35f * roughness);
                int first = mesh.Vertex(Around(a0, Mathf.Lerp(r0, r1, t0), Mathf.Lerp(y0, y1, t0)), (n0 + lean).normalized, stone);
                mesh.Vertex(Around(a1, Mathf.Lerp(r0, r1, t0), Mathf.Lerp(y0, y1, t0)), (n1 + lean).normalized, stone);
                mesh.Vertex(Around(a1, Mathf.Lerp(r0, r1, t1), Mathf.Lerp(y0, y1, t1)), (n1 + lean).normalized, stone);
                mesh.Vertex(Around(a0, Mathf.Lerp(r0, r1, t1), Mathf.Lerp(y0, y1, t1)), (n0 + lean).normalized, stone);
                mesh.Join(first, first + 1, first + 2, first + 3);
            }
        }
    }

    /// <summary>A moulding around the tower. The profile holds radius, height pairs.</summary>
    static void Ring(MeshData mesh, Color32 color, int sides, params float[] profile)
    {
        var points = new Vector2[profile.Length / 2];
        for (int i = 0; i < points.Length; i++) points[i] = new Vector2(profile[i * 2], profile[i * 2 + 1]);
        mesh.Lathe(Vector3.zero, Vector3.up, color, sides, points);
    }

    /// <summary>A wall around a balcony with a row of round openings.</summary>
    static void Parapet(MeshData mesh, float radius, float y, float height, int holes, float holeRadius)
    {
        const float thickness = 0.28f;
        float inner = radius - thickness, top = y + height;
        Ring(mesh, Pale, 72, radius, y, radius, top - 0.15f);
        Ring(mesh, Trim, 72, radius, top - 0.15f, radius + 0.07f, top - 0.12f, radius + 0.07f, top, inner, top);
        Ring(mesh, Pale, 72, inner, top, inner, y);
        for (int i = 0; i < holes; i++)
        {
            float a = Front + (i + 0.5f) * 2 * Mathf.PI / holes, middle = y + height * 0.48f;
            Hole(mesh, radius + 0.03f, a, middle, holeRadius * 1.3f, Trim);
            Hole(mesh, radius + 0.06f, a, middle, holeRadius, new Color32(92, 88, 82, 255));
            Hole(mesh, inner - 0.03f, a, middle, holeRadius, new Color32(120, 116, 108, 255));
        }
    }

    /// <summary>Arches on corbels that carry the balcony above the shaft.</summary>
    static void Gallery(MeshData mesh, float wall, float face, float bottom, float top, int arches)
    {
        const int steps = 8;
        float pitch = 2 * Mathf.PI / arches, half = pitch * 0.38f, rise = half * face, spring = top - 0.45f - rise;
        for (int i = 0; i < arches; i++)
        {
            float centre = Front + i * pitch;
            float Edge(float offset) => Mathf.Abs(offset) >= half ? spring
                : spring + rise * Mathf.Sqrt(1 - offset * offset / (half * half));
            void Face(float from, float to)
            {
                float a0 = centre + from, a1 = centre + to;
                mesh.Quad(Around(a0, face, Edge(from)), Around(a1, face, Edge(to)), Around(a1, face, top),
                    Around(a0, face, top), Around((a0 + a1) / 2, 1, 0), Pale);
                var under = new Vector3(0, -1, 0);
                mesh.Quad(Around(a0, face, Edge(from)), Around(a1, face, Edge(to)), Around(a1, wall, Edge(to)),
                    Around(a0, wall, Edge(from)), under, Tint(Pale, 0.55f));
            }
            Face(-pitch / 2, -half);
            for (int s = 0; s < steps; s++)
                Face(Mathf.Lerp(-half, half, s / (float)steps), Mathf.Lerp(-half, half, (s + 1f) / steps));
            Face(half, pitch / 2);

            // Stepped corbel under each pier
            float pier = centre + pitch / 2, third = (spring - bottom) / 3, width = (pitch - 2 * half) * face;
            for (int s = 0; s < 3; s++)
            {
                float reach = Mathf.Lerp(wall, face, (s + 1) / 3f);
                Block(mesh, pier, wall - 0.1f, reach, reach, width, bottom + s * third, bottom + (s + 1) * third, Trim);
            }
        }
    }

    /// <summary>A block standing out of a round wall; its outer face may lean.</summary>
    static void Block(MeshData mesh, float angle, float inner, float outerBottom, float outerTop, float width,
        float y0, float y1, Color32 color)
    {
        Vector3 outward = Around(angle, 1, 0), side = new Vector3(outward.z, 0, -outward.x) * (width / 2);
        Vector3 At(float r, float s, float y) => outward * r + side * s + new Vector3(0, y, 0);
        mesh.Quad(At(outerBottom, -1, y0), At(outerBottom, 1, y0), At(outerTop, 1, y1), At(outerTop, -1, y1), outward, color);
        foreach (int s in new[] { -1, 1 })
            mesh.Quad(At(inner, s, y0), At(outerBottom, s, y0), At(outerTop, s, y1), At(inner, s, y1), side.normalized * s, color);
        mesh.Quad(At(inner, -1, y1), At(outerTop, -1, y1), At(outerTop, 1, y1), At(inner, 1, y1), Vector3.up, color);
        mesh.Quad(At(inner, -1, y0), At(outerBottom, -1, y0), At(outerBottom, 1, y0), At(inner, 1, y0), Vector3.down, color);
    }

    static void Buttress(MeshData mesh, System.Random random, float angle)
    {
        const int courses = 12;
        for (int i = 0; i < courses; i++)
        {
            float t0 = i / (float)courses, t1 = (i + 1f) / courses;
            var stone = Tint(i % 3 == 1 ? new Color32(156, 137, 106, 255) : new Color32(150, 144, 132, 255),
                0.88f + 0.14f * (float)random.NextDouble());
            Block(mesh, angle, 7.6f, Mathf.Lerp(Radius, 8.3f, t0), Mathf.Lerp(Radius, 8.3f, t1),
                i % 2 == 0 ? 1.5f : 1.4f, 7.9f * t0, 7.9f * t1, stone);
        }
        Block(mesh, angle, 7.6f, 8.4f, 7.9f, 1.55f, 7.9f, 8.6f, Trim);

        // Pier and pinnacle on the balcony wall, and a water spout below it
        Block(mesh, angle, 7.65f, 8.3f, 8.3f, 0.75f, 8.6f, 10.9f, Trim);
        Block(mesh, angle, 7.6f, 8.36f, 8.36f, 0.88f, 10.9f, 11.05f, Trim);
        mesh.Lathe(Around(angle, 7.98f, 11.05f), Vector3.up, Trim, 8, new Vector2(0.3f, 0), new Vector2(0.24f, 0.5f),
            new Vector2(0.32f, 0.55f), new Vector2(0.07f, 1.35f), new Vector2(0.15f, 1.45f), new Vector2(0, 1.65f));
        Block(mesh, angle, 8.2f, 9.5f, 9.6f, 0.3f, 8.75f, 9.0f, Trim);
    }

    /// <summary>The entrance on the upper ground floor with its curved outside staircase.</summary>
    static void Portal(MeshData mesh, float angle)
    {
        const float landing = 3.3f;
        Arch(mesh, 7.92f, angle, 0, landing, 3.2f, 4.6f, Trim);
        Arch(mesh, 7.97f, angle, 0, landing, 2.4f, 4.1f, Tint(Pale, 0.8f));
        Arch(mesh, 8.02f, angle, 0, landing, 1.5f, 3.3f, Opening);

        // The stairs run along the wall from the landing down to the front steps.
        const int steps = 18;
        float start = angle + 0.22f, end = angle - 0.62f, wallColour = 0.95f;
        for (int i = 0; i < steps; i++)
        {
            float a0 = Mathf.Lerp(start, end, i / (float)steps), a1 = Mathf.Lerp(start, end, (i + 1f) / steps);
            float y = i < 8 ? landing : landing * (1 - (i - 7f) / (steps - 7f));
            var outward = Around((a0 + a1) / 2, 1, 0);
            var stone = Tint(i % 2 == 0 ? Pale : new Color32(160, 148, 125, 255), wallColour);
            mesh.Quad(Around(a0, 7.8f, y), Around(a1, 7.8f, y), Around(a1, 10.2f, y), Around(a0, 10.2f, y), Vector3.up, Floor);
            mesh.Quad(Around(a0, 10.4f, 0), Around(a1, 10.4f, 0), Around(a1, 10.4f, y + 1), Around(a0, 10.4f, y + 1), outward, stone);
            mesh.Quad(Around(a0, 10.1f, y), Around(a1, 10.1f, y), Around(a1, 10.1f, y + 1), Around(a0, 10.1f, y + 1), outward * -1f, stone);
            mesh.Quad(Around(a0, 10.1f, y + 1), Around(a1, 10.1f, y + 1), Around(a1, 10.4f, y + 1), Around(a0, 10.4f, y + 1), Vector3.up, Trim);
        }
        var along = Vector3.Cross(Vector3.up, Around(start, 1, 0));
        mesh.Quad(Around(start, 7.8f, 0), Around(start, 10.4f, 0), Around(start, 10.4f, landing + 1), Around(start, 7.8f, landing + 1), along, Pale);
    }

    /// <summary>Adds a flat shape on a round wall. Points are metres along the wall and height.</summary>
    static void Shape(MeshData mesh, float radius, float angle, Color32 color, params Vector2[] points)
    {
        var normal = Around(angle, 1, 0);
        int first = mesh.Vertices.Count;
        foreach (var p in points) mesh.Vertex(Around(angle + p.x / radius, radius, p.y), normal, color);
        for (int i = 2; i < points.Length; i++) mesh.Triangles.AddRange(new[] { first, first + i - 1, first + i });
    }

    static void Window(MeshData mesh, float radius, float angle, float x, float y, float width, float height, Color32 color) =>
        Shape(mesh, radius, angle, color, new Vector2(x - width / 2, y), new Vector2(x + width / 2, y),
            new Vector2(x + width / 2, y + height), new Vector2(x - width / 2, y + height));

    static void Arch(MeshData mesh, float radius, float angle, float x, float y, float width, float height, Color32 color)
    {
        const int steps = 10;
        var points = new Vector2[steps + 3];
        points[0] = new Vector2(x - width / 2, y);
        points[1] = new Vector2(x + width / 2, y);
        for (int i = 0; i <= steps; i++)
        {
            float t = i * Mathf.PI / steps;
            points[i + 2] = new Vector2(x + Mathf.Cos(t) * width / 2, y + height - width / 2 + Mathf.Sin(t) * width / 2);
        }
        // Wide arches follow the curve of the wall in vertical strips.
        if (width < 1.5f)
        {
            Shape(mesh, radius, angle, color, points);
            return;
        }
        for (int i = 2; i + 1 < points.Length; i++)
            Shape(mesh, radius, angle, color, new Vector2(points[i].x, y), points[i], points[i + 1], new Vector2(points[i + 1].x, y));
    }

    static void Hole(MeshData mesh, float radius, float angle, float y, float size, Color32 color)
    {
        var points = new Vector2[12];
        for (int i = 0; i < points.Length; i++)
            points[i] = new Vector2(Mathf.Cos(i * Mathf.PI / 6) * size, y + Mathf.Sin(i * Mathf.PI / 6) * size);
        Shape(mesh, radius, angle, color, points);
    }

    static void Plaza(MeshData mesh, System.Random random, Vector3 sun)
    {
        ShadedDisc(mesh, PlazaRadius, 0, new Color32(132, 124, 112, 255), sun, 30);
        Masonry(mesh, random, PlazaRadius, PlazaRadius, Foundation, 0, 0.8f, 90, 1);
        for (int i = 0; i < 4; i++)
            mesh.Lathe(Around(Front, 7.9f, 0), Vector3.up, i % 2 == 0 ? Trim : Pale, 40,
                new Vector2(4.4f - 0.4f * i, 0.17f * i), new Vector2(4.4f - 0.4f * i, 0.17f * (i + 1)), new Vector2(0, 0.17f * (i + 1)));
    }

    /// <summary>A floor with the shadow of the storeys above painted into its colours.</summary>
    static void ShadedDisc(MeshData mesh, float radius, float y, Color32 color, Vector3 sun, int rings)
    {
        const int sides = 120;
        int first = mesh.Vertices.Count;
        for (int r = 0; r <= rings; r++)
        {
            for (int i = 0; i <= sides; i++)
            {
                var p = Around(i * 2 * Mathf.PI / sides, radius * r / rings, y);
                mesh.Vertex(p, Vector3.up, InShadow(p, sun) ? Tint(color, 0.6f) : color);
            }
        }
        mesh.JoinGrid(first, rings + 1, sides + 1);
    }

    static bool InShadow(Vector3 p, Vector3 sun)
    {
        float floor = p.y;
        for (float t = 1.5f; p.y + sun.y * t < Height; t += 0.4f)
        {
            var q = p + sun * t;
            // Above the balcony wall only the next storey can block the sun.
            float radius = OuterRadius(Math.Max(q.y, floor + 1.3f));
            if (q.x * q.x + q.z * q.z < radius * radius) return true;
        }
        return false;
    }

    static void Flag(MeshData mesh, Vector3 foot, float height)
    {
        mesh.Tube(new[] { foot, foot + Vector3.up * height }, 0.06f, Metal, 6);
        var stripes = new[] { new Color32(67, 111, 77, 255), new Color32(240, 240, 240, 255), new Color32(205, 42, 62, 255) };
        const int folds = 10;
        for (int s = 0; s < 3; s++)
        {
            for (int i = 0; i < folds; i++)
            {
                Vector3 At(int k, float y) => foot + new Vector3(k * 0.24f, y, Mathf.Sin(k * 0.9f) * 0.14f * k / folds);
                float low = height - 1.6f + s * 0.5f;
                var slope = new Vector3(-Mathf.Cos(i * 0.9f) * 0.5f, 0, -1).normalized;
                mesh.Quad(At(i, low), At(i + 1, low), At(i + 1, low + 0.5f), At(i, low + 0.5f), slope, stripes[s]);
            }
        }
    }
}
