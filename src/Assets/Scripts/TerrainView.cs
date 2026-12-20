using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Draws the whole map as tiles whose detail depends on their distance to the aircraft.</summary>
public class TerrainView : MonoBehaviour
{
    class Tile
    {
        public int Column, Row, Level = -1;
        public Vector3 Centre;
        public Mesh Mesh;
    }

    const int CoarsestLevel = 4;
    const int RebuildsPerFrame = 3;
    static readonly float[] LevelDistance = { 5000, 11000, 22000, 45000 }; // for a 26 m grid

    readonly List<Tile> tiles = new List<Tile>();
    readonly int[][] indices = new int[CoarsestLevel + 1][];
    MapData map;

    public void Build(MapData data, Material material)
    {
        map = data;
        for (int level = 0; level <= CoarsestLevel; level++) indices[level] = ChunkGeometry.Indices(1 << level);

        for (int row = 0; row < map.Size; row += ChunkGeometry.Cells)
        {
            for (int column = 0; column < map.Size; column += ChunkGeometry.Cells)
            {
                var go = new GameObject("Tile " + column / ChunkGeometry.Cells + "," + row / ChunkGeometry.Cells);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3((column + 0.5f) * map.Cell, 0, (row + 0.5f) * map.Cell);
                float half = ChunkGeometry.Cells * map.Cell * 0.5f;
                var tile = new Tile
                {
                    Column = column,
                    Row = row,
                    Centre = go.transform.localPosition + new Vector3(half, 0, half),
                    Mesh = new Mesh(),
                };
                go.AddComponent<MeshFilter>().sharedMesh = tile.Mesh;
                var meshRenderer = go.AddComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = material;
                meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
                meshRenderer.receiveShadows = false;
                SetLevel(tile, CoarsestLevel);
                tiles.Add(tile);
            }
        }
    }

    /// <summary>Adjusts tile detail around a map position, a few tiles per frame and nearest first.</summary>
    public void Refresh(Vector3 position, int budget = RebuildsPerFrame)
    {
        for (; budget > 0; budget--)
        {
            Tile next = null;
            int nextLevel = 0;
            float nearest = float.MaxValue;
            foreach (var tile in tiles)
            {
                float dx = tile.Centre.x - position.x, dz = tile.Centre.z - position.z;
                float distance = Mathf.Sqrt(dx * dx + dz * dz);
                if (distance >= nearest) continue;
                int level = LevelFor(distance, tile.Level);
                if (level == tile.Level) continue;
                next = tile;
                nextLevel = level;
                nearest = distance;
            }
            if (next == null) return;
            SetLevel(next, nextLevel);
        }
    }

    int LevelFor(float distance, int current)
    {
        distance *= 26 / map.Cell; // maps with a finer grid have smaller tiles
        int level = 0;
        // A tile keeps its detail a little longer than needed so it does not flip back and forth.
        while (level < CoarsestLevel && distance > LevelDistance[level] * (level >= current ? 1.1f : 1f)) level++;
        return level;
    }

    void SetLevel(Tile tile, int level)
    {
        var vertices = ChunkGeometry.Vertices(map, tile.Column, tile.Row, 1 << level, out float min, out float max);
        tile.Mesh.Clear();
        tile.Mesh.SetVertices(vertices);
        tile.Mesh.SetIndices(indices[level], MeshTopology.Triangles, 0, false);
        float extent = ChunkGeometry.Cells * map.Cell;
        tile.Mesh.bounds = new Bounds(
            new Vector3(extent * 0.5f, (min + max) * 0.5f, extent * 0.5f), new Vector3(extent, max - min, extent));
        tile.Level = level;
    }

    void OnDestroy()
    {
        foreach (var tile in tiles) Destroy(tile.Mesh);
    }
}
