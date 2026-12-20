using UnityEngine;

/// <summary>Vertex and index layout of one square terrain tile at a given level of detail.</summary>
public static class ChunkGeometry
{
    /// <summary>Grid cells along one edge of a tile.</summary>
    public const int Cells = 128;

    /// <summary>
    /// Vertices relative to the tile's first sample: the grid first, then a ring that hangs
    /// down from the border and hides gaps between tiles of different detail.
    /// </summary>
    public static Vector3[] Vertices(MapData map, int column, int row, int stride, out float min, out float max)
    {
        int side = Cells / stride + 1;
        var vertices = new Vector3[side * side + 4 * side];
        min = float.MaxValue;
        max = float.MinValue;
        for (int r = 0, i = 0; r < side; r++)
        {
            for (int c = 0; c < side; c++, i++)
            {
                float h = map.Sample(column + c * stride, row + r * stride);
                vertices[i] = new Vector3(c * stride * map.Cell, h, r * stride * map.Cell);
                if (h < min) min = h;
                if (h > max) max = h;
            }
        }

        float drop = 20 + 20 * stride;
        for (int edge = 0, i = side * side; edge < 4; edge++)
        {
            for (int k = 0; k < side; k++, i++)
            {
                var v = vertices[BorderIndex(edge, k, side)];
                vertices[i] = new Vector3(v.x, v.y - drop, v.z);
            }
        }
        min -= drop;
        return vertices;
    }

    public static int[] Indices(int stride)
    {
        int side = Cells / stride + 1, quads = side - 1;
        var indices = new int[(quads * quads + 4 * quads) * 6];
        int n = 0;
        void Quad(int a, int b, int c, int d)
        {
            indices[n++] = a; indices[n++] = b; indices[n++] = c;
            indices[n++] = b; indices[n++] = d; indices[n++] = c;
        }

        for (int r = 0; r < quads; r++)
            for (int c = 0; c < quads; c++)
                Quad(r * side + c, (r + 1) * side + c, r * side + c + 1, (r + 1) * side + c + 1);
        for (int edge = 0; edge < 4; edge++)
        {
            int ring = side * side + edge * side;
            for (int k = 0; k < quads; k++)
                Quad(BorderIndex(edge, k, side), BorderIndex(edge, k + 1, side), ring + k, ring + k + 1);
        }
        return indices;
    }

    static int BorderIndex(int edge, int k, int side)
    {
        switch (edge)
        {
            case 0: return k;
            case 1: return (side - 1) * side + k;
            case 2: return k * side;
            default: return k * side + side - 1;
        }
    }
}
