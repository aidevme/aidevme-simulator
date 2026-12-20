using System.Collections.Generic;
using UnityEngine;

/// <summary>Collects vertex-coloured geometry. The shaders draw both sides, so winding does not matter.</summary>
public class MeshData
{
    public readonly List<Vector3> Vertices = new List<Vector3>();
    public readonly List<Vector3> Normals = new List<Vector3>();
    public readonly List<Color32> Colors = new List<Color32>();
    public readonly List<Vector2> UVs = new List<Vector2>();
    public readonly List<int> Triangles = new List<int>();

    public int Vertex(Vector3 position, Vector3 normal, Color32 color, Vector2 uv = default)
    {
        Vertices.Add(position);
        Normals.Add(normal);
        Colors.Add(color);
        UVs.Add(uv);
        return Vertices.Count - 1;
    }

    public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, Color32 color)
    {
        Triangles.Add(Vertex(a, normal, color));
        Triangles.Add(Vertex(b, normal, color));
        Triangles.Add(Vertex(c, normal, color));
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color32 color)
    {
        int i = Vertex(a, normal, color);
        Vertex(b, normal, color);
        Vertex(c, normal, color);
        Vertex(d, normal, color);
        Join(i, i + 1, i + 2, i + 3);
    }

    /// <summary>Two triangles between four existing vertices, given in order around the quad.</summary>
    public void Join(int a, int b, int c, int d) => Triangles.AddRange(new[] { a, b, c, a, c, d });

    /// <summary>Connects a grid of vertices that was added row by row.</summary>
    public void JoinGrid(int first, int rows, int columns)
    {
        for (int r = 0; r + 1 < rows; r++)
            for (int c = 0; c + 1 < columns; c++)
                Join(first + r * columns + c, first + r * columns + c + 1,
                    first + (r + 1) * columns + c + 1, first + (r + 1) * columns + c);
    }

    /// <summary>A rectangle facing the pilot (-z) that shows a part of a texture.</summary>
    public void Picture(Vector3 centre, float width, float height, Vector2 uvMin, Vector2 uvMax, Color32 color)
    {
        Vector3 x = Vector3.right * (width / 2), y = Vector3.up * (height / 2);
        int i = Vertex(centre - x - y, Vector3.back, color, uvMin);
        Vertex(centre + x - y, Vector3.back, color, new Vector2(uvMax.x, uvMin.y));
        Vertex(centre + x + y, Vector3.back, color, uvMax);
        Vertex(centre - x + y, Vector3.back, color, new Vector2(uvMin.x, uvMax.y));
        Join(i, i + 1, i + 2, i + 3);
    }

    /// <summary>
    /// A box with bevelled edges. Every corner has one vertex per face with that face's normal,
    /// so the bevels are shaded as if they were round.
    /// </summary>
    public void RoundedBox(Vector3 centre, Vector3 size, float bevel, Color32 color)
    {
        int first = Vertices.Count;
        for (int corner = 0; corner < 8; corner++)
        {
            var sign = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner & 4) / 2 - 1);
            Vector3 At(float x, float y, float z) => centre + new Vector3(
                sign.x * (size.x / 2 - x), sign.y * (size.y / 2 - y), sign.z * (size.z / 2 - z));
            Vertex(At(0, bevel, bevel), new Vector3(sign.x, 0, 0), color);
            Vertex(At(bevel, 0, bevel), new Vector3(0, sign.y, 0), color);
            Vertex(At(bevel, bevel, 0), new Vector3(0, 0, sign.z), color);
            Triangles.AddRange(new[] { first + corner * 3, first + corner * 3 + 1, first + corner * 3 + 2 });
        }
        for (int axis = 0; axis < 3; axis++)
        {
            int along = 1 << axis, b = (axis + 1) % 3, c = (axis + 2) % 3, bitB = 1 << b, bitC = 1 << c;
            foreach (int side in new[] { 0, along })
                Join(first + side * 3 + axis, first + (side | bitB) * 3 + axis,
                    first + (side | bitB | bitC) * 3 + axis, first + (side | bitC) * 3 + axis);
            foreach (int edge in new[] { 0, bitB, bitC, bitB | bitC })
                Join(first + edge * 3 + b, first + (edge | along) * 3 + b,
                    first + (edge | along) * 3 + c, first + edge * 3 + c);
        }
    }

    /// <summary>A round tube along a path.</summary>
    public void Tube(IList<Vector3> path, float radius, Color32 color, int sides = 12)
    {
        int first = Vertices.Count;
        for (int i = 0; i < path.Count; i++)
        {
            var along = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            var side = Vector3.Cross(along, Mathf.Abs(along.z) < 0.9f ? Vector3.forward : Vector3.right).normalized;
            var other = Vector3.Cross(side, along);
            for (int k = 0; k <= sides; k++)
            {
                float a = k * 2 * Mathf.PI / sides;
                var normal = side * Mathf.Cos(a) + other * Mathf.Sin(a);
                Vertex(path[i] + normal * radius, normal, color);
            }
        }
        JoinGrid(first, path.Count, sides + 1);
    }

    /// <summary>
    /// A turned part such as a knob or bezel. The profile holds (radius, height) pairs;
    /// height points from the base along the axis.
    /// </summary>
    public void Lathe(Vector3 centre, Vector3 axis, Color32 color, int sides, params Vector2[] profile)
    {
        axis = axis.normalized;
        var right = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        var up = Vector3.Cross(right, axis);
        for (int p = 0; p + 1 < profile.Length; p++)
        {
            Vector2 a = profile[p], b = profile[p + 1];
            int first = Vertices.Count;
            foreach (var point in new[] { a, b })
            {
                for (int k = 0; k <= sides; k++)
                {
                    float angle = k * 2 * Mathf.PI / sides;
                    var radial = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    var normal = (radial * (b.y - a.y) + axis * (a.x - b.x)).normalized;
                    Vertex(centre + radial * point.x + axis * point.y, normal, color);
                }
            }
            JoinGrid(first, 2, sides + 1);
        }
    }

    /// <summary>A disc facing the pilot (-z). The texture area is centred on it.</summary>
    public void Disc(Vector3 centre, float radius, Color32 color, int segments = 32, Vector2 uvCentre = default, float uvRadius = 1)
    {
        int first = Vertex(centre, Vector3.back, color, uvCentre);
        for (int i = 0; i <= segments; i++)
        {
            float a = i * 2 * Mathf.PI / segments, x = Mathf.Sin(a), y = Mathf.Cos(a);
            Vertex(centre + new Vector3(x, y, 0) * radius, Vector3.back, color,
                new Vector2(uvCentre.x + x * uvRadius, uvCentre.y + y * uvRadius));
            if (i > 0) Triangles.AddRange(new[] { first, first + i, first + i + 1 });
        }
    }
}
