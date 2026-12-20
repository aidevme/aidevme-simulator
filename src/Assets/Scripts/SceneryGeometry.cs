using UnityEngine;

/// <summary>Places trees and houses in one square patch, following the land-cover data.</summary>
public static class SceneryGeometry
{
    public const float PatchSize = 512;
    const float TreeSpacing = 13, HouseSpacing = 32, TreeLine = 2250;

    /// <summary>Returns geometry relative to the patch's south-west corner at altitude 0.</summary>
    public static MeshData Patch(MapData map, int patchX, int patchZ)
    {
        var mesh = new MeshData();
        var random = new System.Random(patchX * 73856093 ^ patchZ * 19349663);
        float Next() => (float)random.NextDouble();
        float left = patchX * PatchSize, bottom = patchZ * PatchSize;

        for (float z = 0; z < PatchSize; z += TreeSpacing)
        {
            for (float x = 0; x < PatchSize; x += TreeSpacing)
            {
                float px = x + Next() * TreeSpacing, pz = z + Next() * TreeSpacing;
                float chance = Next(), size = Next(), tint = Next();
                if (Cleared(map, left + px, bottom + pz)) continue;
                if (Cover(map, left + px, bottom + pz, 0) < 0.2f + 0.6f * chance) continue;
                float ground = map.Height(left + px, bottom + pz);
                float height = 13 + 13 * size;
                if (Near(map.Home, left + px, bottom + pz, EviHouse.LowTrees)) height *= 0.45f; // garden trees
                if (ground < TreeLine) Tree(mesh, new Vector3(px, ground - 1.5f, pz), height, tint);
            }
        }

        for (float z = 0; z < PatchSize; z += HouseSpacing)
        {
            for (float x = 0; x < PatchSize; x += HouseSpacing)
            {
                float px = x + Next() * 14, pz = z + Next() * 14;
                float chance = Next(), turn = Next(), tint = Next();
                if (Cleared(map, left + px, bottom + pz)) continue;
                if (Cover(map, left + px, bottom + pz, 3) < 0.15f + 0.7f * chance) continue;
                House(mesh, new Vector3(px, map.Height(left + px, bottom + pz), pz), turn, tint);
            }
        }
        return mesh;
    }

    static bool Cleared(MapData map, float x, float z)
    {
        return Near(map.Tower, x, z, LookoutTower.Clearing) || Near(map.Home, x, z, EviHouse.Clearing) || map.Built(x, z);
    }

    static bool Near(Vector3? place, float x, float z, float radius) =>
        place is Vector3 p && (x - p.x) * (x - p.x) + (z - p.z) * (z - p.z) < radius * radius;

    static float Cover(MapData map, float x, float z, int channel)
    {
        int c = Mathf.Clamp(Mathf.FloorToInt(x / map.Cell), 0, map.Size - 1);
        int r = Mathf.Clamp(Mathf.FloorToInt(z / map.Cell), 0, map.Size - 1);
        return map.Cover[(r * map.Size + c) * 4 + channel] / 255f;
    }

    static void Tree(MeshData mesh, Vector3 foot, float height, float tint)
    {
        const int sides = 5;
        var dark = new Color32((byte)(30 + 12 * tint), (byte)(48 + 12 * tint), 32, 255);
        var tip = new Color32((byte)(46 + 18 * tint), (byte)(70 + 16 * tint), 42, 255);
        int apex = mesh.Vertex(foot + new Vector3(0, height, 0), Vector3.up, tip);
        for (int i = 0; i < sides; i++)
        {
            float a = (i + tint) * 2 * Mathf.PI / sides;
            var outward = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            mesh.Vertex(foot + outward * (height * 0.25f), (outward + new Vector3(0, 0.35f, 0)).normalized, dark);
            mesh.Triangles.Add(apex);
            mesh.Triangles.Add(apex + 1 + i);
            mesh.Triangles.Add(apex + 1 + (i + 1) % sides);
        }
    }

    static void House(MeshData mesh, Vector3 foot, float turn, float tint)
    {
        float a = turn * Mathf.PI;
        var right = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        var ahead = new Vector3(-right.z, 0, right.x);
        float width = 4.5f + 2 * tint, length = 6 + 4 * turn, wall = 5 + 3 * tint, ridge = wall + 3.5f;
        var walls = tint > 0.5f ? new Color32(222, 214, 198, 255) : new Color32(140, 104, 74, 255);
        var roof = turn > 0.4f ? new Color32(132, 82, 64, 255) : new Color32(98, 90, 86, 255);

        Vector3 At(float x, float y, float z) =>
            foot + right * (x * width) + ahead * (z * length) + new Vector3(0, y, 0);

        const float basement = -6; // keeps houses rooted on slopes
        mesh.Quad(At(-1, basement, -1), At(-1, wall, -1), At(-1, wall, 1), At(-1, basement, 1), right * -1f, walls);
        mesh.Quad(At(1, basement, -1), At(1, wall, -1), At(1, wall, 1), At(1, basement, 1), right, walls);
        mesh.Quad(At(-1, basement, -1), At(-1, wall, -1), At(1, wall, -1), At(1, basement, -1), ahead * -1f, walls);
        mesh.Quad(At(-1, basement, 1), At(-1, wall, 1), At(1, wall, 1), At(1, basement, 1), ahead, walls);
        mesh.Triangle(At(-1, wall, -1), At(0, ridge, -1), At(1, wall, -1), ahead * -1f, walls);
        mesh.Triangle(At(-1, wall, 1), At(0, ridge, 1), At(1, wall, 1), ahead, walls);

        var up = new Vector3(0, 1.4f, 0);
        foreach (int s in new[] { -1, 1 })
            mesh.Quad(At(s * 1.2f, wall - 0.7f, -1.15f), At(0, ridge, -1.15f), At(0, ridge, 1.15f),
                At(s * 1.2f, wall - 0.7f, 1.15f), (up + right * s).normalized, roof);
    }
}
