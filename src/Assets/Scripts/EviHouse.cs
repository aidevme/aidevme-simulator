using System;
using UnityEngine;

/// <summary>
/// Évi háza, modelled after a photo of its garden side. The sides that the photo does not show,
/// and all sizes, are guesses. The front faces west because the ground falls that way.
/// </summary>
public static class EviHouse
{
    public const double Latitude = 47.5003372, Longitude = 18.9309709;
    /// <summary>Nothing from the land-cover data stands closer than this; trees stay low out to the second radius.</summary>
    public const float Clearing = 27, LowTrees = 130;

    const float Facing = 275 * Mathf.Deg2Rad; // compass direction of the front
    const float Width = 13, Depth = 10, Wall = 2.8f, Veranda = 3.2f;

    static readonly Color32 White = new Color32(176, 174, 168, 255), Wood = new Color32(58, 43, 37, 255);
    static readonly Color32 Tiles = new Color32(48, 44, 44, 255), TilesLight = new Color32(58, 54, 53, 255);
    static readonly Color32 Glass = new Color32(52, 66, 74, 255), Frame = new Color32(188, 188, 184, 255);
    static readonly Color32 Paving = new Color32(156, 138, 112, 255), Edging = new Color32(104, 68, 58, 255);
    static readonly Color32 Leaves = new Color32(72, 98, 44, 255), Grass = new Color32(74, 98, 44, 255);

    static readonly Vector3 Into = new Vector3(-Mathf.Sin(Facing), 0, -Mathf.Cos(Facing));
    static readonly Vector3 Right = new Vector3(Into.z, 0, -Into.x);

    /// <summary>Position of the middle of the house at floor level.</summary>
    public static Vector3 Foot(MapData map) => map.FromGeo(Latitude, Longitude) + new Vector3(0, 0.6f, 0);

    /// <summary>House coordinates as seen from the garden: x = right, y = up, z = into the house.</summary>
    static Vector3 At(float x, float y, float z) => Right * x + Into * z + new Vector3(0, y, 0);

    /// <summary>Geometry relative to the foot.</summary>
    public static MeshData Build(MapData map, Vector3 foot)
    {
        var mesh = new MeshData();
        float Ground(float x, float z)
        {
            var p = foot + At(x, 0, z);
            return map.Height(p.x, p.z) - foot.y;
        }

        Lawn(mesh, Ground);
        const float left = -Width / 2, right = Width / 2, front = -Depth / 2, back = Depth / 2;
        Box(mesh, left, right, -3, Wall, front, back, White);
        Roof(mesh, left - 0.8f, right + 0.8f, front - 0.9f, back + 0.8f, Wall - 0.1f, 2.5f);

        // Front wall: sliding glass door, window and the sofa below it
        Box(mesh, -2.6f, 0.2f, 0, 2.35f, front - 0.06f, front, Frame);
        Box(mesh, -2.45f, -1.25f, 0.1f, 2.25f, front - 0.10f, front, Glass);
        Box(mesh, -1.1f, 0.05f, 0.1f, 2.25f, front - 0.10f, front, Glass);
        Box(mesh, 1.2f, 3.4f, 0.85f, 2.3f, front - 0.06f, front, Frame);
        Box(mesh, 1.32f, 3.28f, 0.97f, 2.2f, front - 0.10f, front, Glass);
        Box(mesh, 0.9f, 3.8f, 0, 0.45f, front - 1.3f, front - 0.4f, new Color32(46, 42, 44, 255));
        Box(mesh, 0.9f, 3.8f, 0.45f, 0.85f, front - 0.6f, front - 0.4f, new Color32(58, 54, 58, 255));
        // Windows on the other sides
        foreach (float z in new[] { -2f, 2f })
        {
            Box(mesh, left - 0.06f, left, 0.9f, 2.2f, z - 0.7f, z + 0.7f, Glass);
            Box(mesh, right, right + 0.06f, 0.9f, 2.2f, z - 0.7f, z + 0.7f, Glass);
        }
        foreach (float x in new[] { -3.5f, 0f, 3.5f }) Box(mesh, x - 0.7f, x + 0.7f, 0.9f, 2.2f, back, back + 0.06f, Glass);

        // Dark wooden veranda with open rafters; the slatted screen closes its left end
        const float edge = front - Veranda, verandaRight = 4.6f;
        Box(mesh, left, right, -3, 0, edge - 0.3f, front, Paving);
        foreach (float x in new[] { left + 0.1f, -4.1f, -2.9f, verandaRight }) Box(mesh, x - 0.12f, x + 0.12f, 0, 2.6f, edge, edge + 0.24f, Wood);
        Box(mesh, left - 0.2f, verandaRight + 0.2f, 2.55f, 2.85f, edge - 0.05f, edge + 0.25f, Wood);
        for (float x = left; x <= verandaRight + 0.1f; x += 1.11f) Box(mesh, x - 0.06f, x + 0.06f, 2.6f, 2.8f, edge, front, Wood);
        for (float y = 0.25f; y < 2.5f; y += 0.2f) Box(mesh, -4.1f, -2.9f, y, y + 0.13f, edge + 0.08f, edge + 0.14f, new Color32(128, 122, 116, 255));

        Steps(mesh, Ground, 5.6f, edge - 0.3f);
        Garden(mesh, Ground, edge);
        return mesh;
    }

    static void Box(MeshData mesh, float x0, float x1, float y0, float y1, float z0, float z1, Color32 color)
    {
        mesh.Quad(At(x0, y0, z0), At(x1, y0, z0), At(x1, y1, z0), At(x0, y1, z0), -Into, color);
        mesh.Quad(At(x0, y0, z1), At(x1, y0, z1), At(x1, y1, z1), At(x0, y1, z1), Into, color);
        mesh.Quad(At(x0, y0, z0), At(x0, y0, z1), At(x0, y1, z1), At(x0, y1, z0), -Right, color);
        mesh.Quad(At(x1, y0, z0), At(x1, y0, z1), At(x1, y1, z1), At(x1, y1, z0), Right, color);
        mesh.Quad(At(x0, y1, z0), At(x1, y1, z0), At(x1, y1, z1), At(x0, y1, z1), Vector3.up, color);
    }

    /// <summary>A hipped roof with rows of tiles in two shades.</summary>
    static void Roof(MeshData mesh, float x0, float x1, float z0, float z1, float y, float rise)
    {
        const int rows = 14;
        float run = (z1 - z0) / 2;
        for (int i = 0; i < rows; i++)
        {
            float a = run * i / rows, b = run * (i + 1) / rows, ya = y + rise * i / rows, yb = y + rise * (i + 1) / rows;
            var color = i % 2 == 0 ? Tiles : TilesLight;
            void Side(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 outward) =>
                mesh.Quad(p, q, r, s, (outward * rise + Vector3.up * run).normalized, color);
            Side(At(x0 + a, ya, z0 + a), At(x1 - a, ya, z0 + a), At(x1 - b, yb, z0 + b), At(x0 + b, yb, z0 + b), -Into);
            Side(At(x0 + a, ya, z1 - a), At(x1 - a, ya, z1 - a), At(x1 - b, yb, z1 - b), At(x0 + b, yb, z1 - b), Into);
            Side(At(x0 + a, ya, z0 + a), At(x0 + a, ya, z1 - a), At(x0 + b, yb, z1 - b), At(x0 + b, yb, z0 + b), -Right);
            Side(At(x1 - a, ya, z0 + a), At(x1 - a, ya, z1 - a), At(x1 - b, yb, z1 - b), At(x1 - b, yb, z0 + b), Right);
        }
        // Wooden fascia and the underside of the eaves
        Box(mesh, x0, x1, y - 0.2f, y, z0, z0 + 0.06f, Wood);
        Box(mesh, x0, x1, y - 0.2f, y, z1 - 0.06f, z1, Wood);
        Box(mesh, x0, x0 + 0.06f, y - 0.2f, y, z0, z1, Wood);
        Box(mesh, x1 - 0.06f, x1, y - 0.2f, y, z0, z1, Wood);
        mesh.Quad(At(x0, y, z0), At(x1, y, z0), At(x1, y, z1), At(x0, y, z1), Vector3.down, Wood);
    }

    /// <summary>Paved steps with red-brown edges, from the veranda down through the garden.</summary>
    static void Steps(MeshData mesh, Func<float, float, float> ground, float x, float from)
    {
        const int steps = 10;
        const float tread = 1.5f;
        float end = ground(x, from - steps * tread) + 0.3f;
        for (int i = 0; i < steps; i++)
        {
            float z1 = from - i * tread, z0 = z1 - tread, y = Mathf.Lerp(0, end, (i + 1f) / steps);
            Box(mesh, x - 1.0f, x + 1.0f, y - 1.5f, y, z0, z1, Paving);
            Box(mesh, x - 1.0f, x + 1.0f, y - 1.5f, y + 0.02f, z0 - 0.02f, z0 + 0.14f, Edging);
            foreach (int s in new[] { -1, 1 })
                Box(mesh, x + s * 1.08f - 0.08f, x + s * 1.08f + 0.08f, y - 1.5f, y + 0.12f, z0, z1, Edging);
        }
    }

    static void Lawn(MeshData mesh, Func<float, float, float> ground)
    {
        const int cells = 24;
        const float size = 22;
        int first = mesh.Vertices.Count;
        for (int r = 0; r <= cells; r++)
        {
            for (int c = 0; c <= cells; c++)
            {
                float x = Mathf.Lerp(-size, size, c / (float)cells), z = Mathf.Lerp(-size - 4, size - 4, r / (float)cells);
                bool edge = r == 0 || c == 0 || r == cells || c == cells;
                float shade = 0.9f + 0.2f * Mathf.Abs(Mathf.Sin(c * 12.9f + r * 78.2f));
                var color = new Color32((byte)(Grass.r * shade), (byte)(Grass.g * shade), (byte)(Grass.b * shade), 255);
                mesh.Vertex(At(x, ground(x, z) + (edge ? -1 : 0.25f), z), Vector3.up, color);
            }
        }
        mesh.JoinGrid(first, cells + 1, cells + 1);
    }

    static void Garden(MeshData mesh, Func<float, float, float> ground, float edge)
    {
        var random = new System.Random(114);
        void Tree(float x, float z, float height, float radius, Color32 color)
        {
            var foot = At(x, ground(x, z), z);
            mesh.Tube(new[] { foot, foot + Vector3.up * (height * 0.6f) }, 0.04f + height * 0.012f, new Color32(84, 72, 60, 255), 6);
            for (int i = 0; i < 4; i++)
            {
                var offset = new Vector3((float)random.NextDouble() - 0.5f, 0, (float)random.NextDouble() - 0.5f) * radius;
                Bush(mesh, foot + offset + Vector3.up * (height * (0.5f + 0.12f * i)), radius * (1 - 0.15f * i), height * 0.2f, color, random);
            }
        }
        void Shrub(float x, float z, float size, Color32 color) =>
            Bush(mesh, At(x, ground(x, z) + size * 0.6f, z), size, size * 0.85f, color, random);

        // In front: the young tree on the lawn, shrubs beside the veranda and along the steps
        Tree(1.6f, edge - 4, 4.2f, 0.9f, new Color32(112, 132, 50, 255));
        Shrub(-5.6f, edge - 1.2f, 1.3f, Leaves);
        Shrub(-3.6f, edge - 1.2f, 0.9f, new Color32(92, 46, 40, 255));
        Shrub(-7.6f, edge - 0.6f, 1.5f, Leaves);
        Shrub(8.0f, edge + 0.6f, 1.1f, new Color32(128, 112, 56, 255));
        Shrub(9.6f, edge - 0.8f, 1.3f, Leaves);
        Shrub(8.6f, edge - 4.5f, 0.8f, new Color32(150, 158, 124, 255));
        Shrub(-9, edge - 9, 1.0f, new Color32(96, 120, 56, 255));
        // Behind and beside the house
        Tree(-12, 3, 9, 3.4f, Leaves);
        Tree(-8, 11, 10, 3.6f, new Color32(64, 90, 42, 255));
        Tree(1, 13, 8, 3.0f, Leaves);
        Tree(13, -3, 8, 2.8f, new Color32(84, 108, 50, 255));
        Tree(12, 8, 10, 3.2f, new Color32(60, 84, 42, 255));
        var spruce = At(9.5f, ground(9.5f, 12) , 12);
        for (int i = 0; i < 4; i++)
            mesh.Lathe(spruce + Vector3.up * (1 + 2.6f * i), Vector3.up, new Color32(38, 58, 40, 255), 9,
                new Vector2(2.6f - 0.5f * i, 0), new Vector2(0.1f, 4));
    }

    /// <summary>A rounded, slightly uneven clump of leaves.</summary>
    static void Bush(MeshData mesh, Vector3 centre, float radius, float height, Color32 color, System.Random random)
    {
        const int rows = 6, columns = 10;
        int first = mesh.Vertices.Count;
        for (int r = 0; r <= rows; r++)
        {
            float v = Mathf.PI * r / rows - Mathf.PI / 2;
            for (int c = 0; c <= columns; c++)
            {
                float a = c % columns * 2 * Mathf.PI / columns;
                var normal = new Vector3(Mathf.Cos(v) * Mathf.Sin(a), Mathf.Sin(v), Mathf.Cos(v) * Mathf.Cos(a));
                float bump = 1 + 0.18f * Mathf.Sin(a * 3 + r * 2.1f + radius * 7), shade = 0.8f + 0.35f * (float)random.NextDouble();
                var leaf = new Color32((byte)Mathf.Clamp(color.r * shade, 0, 255), (byte)Mathf.Clamp(color.g * shade, 0, 255), (byte)Mathf.Clamp(color.b * shade, 0, 255), 255);
                mesh.Vertex(centre + new Vector3(normal.x * radius, normal.y * height, normal.z * radius) * bump, normal, leaf);
            }
        }
        mesh.JoinGrid(first, rows + 1, columns + 1);
    }
}
