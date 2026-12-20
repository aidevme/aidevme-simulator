using UnityEngine;
using UnityEngine.Rendering;

public static class MeshDataExtensions
{
    public static GameObject ToObject(this MeshData data, string name, Transform parent, Material material)
    {
        var mesh = new Mesh { name = name };
        if (data.Vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(data.Vertices);
        mesh.SetNormals(data.Normals);
        mesh.SetColors(data.Colors);
        mesh.SetUVs(0, data.UVs);
        mesh.SetTriangles(data.Triangles, 0);

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var meshRenderer = go.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        return go;
    }
}
