using UnityEngine;

/// <summary>
/// Shapes of Villám, the flying wingman: a blue and white flight suit with a glass bubble helmet,
/// two orange jets on the back and a scarf. Lies face down with the head towards +z. Metres.
/// </summary>
public static class WingmanGeometry
{
    public static readonly Vector3 Shoulder = new Vector3(0.27f, 0.02f, 0.58f);
    public static readonly Vector3 Neck = new Vector3(0, 0.10f, 0.74f);
    public static readonly Vector3 Nozzle = new Vector3(0.15f, 0.27f, 0.02f);

    static readonly Color32 Blue = new Color32(38, 82, 158, 255), Navy = new Color32(28, 40, 74, 255);
    static readonly Color32 White = new Color32(184, 188, 192, 255), Orange = new Color32(208, 104, 34, 255);
    static readonly Color32 Glass = new Color32(120, 176, 190, 255), Metal = new Color32(96, 102, 112, 255);
    static readonly Color32 Glow = new Color32(255, 214, 60, 0); // alpha 0 makes it shine

    public static MeshData Body()
    {
        var mesh = new MeshData();
        // Torso with a white chest band and an orange belt
        Turned(mesh, Vector3.zero, Blue, 0.10f, -0.12f, 0.17f, -0.06f, 0.175f, 0.04f);
        Turned(mesh, Vector3.zero, Orange, 0.18f, 0.04f, 0.185f, 0.05f, 0.185f, 0.10f, 0.175f, 0.11f);
        Turned(mesh, Vector3.zero, Blue, 0.17f, 0.11f, 0.20f, 0.32f);
        Turned(mesh, Vector3.zero, White, 0.20f, 0.32f, 0.23f, 0.42f, 0.235f, 0.56f, 0.20f, 0.67f, 0.11f, 0.74f);
        // Collar, round glass helmet and a small aerial
        Turned(mesh, Vector3.zero, Orange, 0.14f, 0.72f, 0.16f, 0.74f, 0.16f, 0.78f, 0.13f, 0.80f);
        Ball(mesh, new Vector3(0, 0, 0.94f), 0.19f, Glass);
        Ball(mesh, new Vector3(0, -0.005f, 0.955f), 0.115f, Navy);
        mesh.Tube(new[] { new Vector3(0.10f, 0.14f, 0.90f), new Vector3(0.14f, 0.30f, 0.84f) }, 0.01f, Metal, 5);
        Ball(mesh, new Vector3(0.14f, 0.31f, 0.838f), 0.025f, Orange);

        foreach (int s in new[] { -1, 1 })
        {
            // Legs with white knee bands and navy boots
            Vector3 hip = new Vector3(0.095f * s, 0, -0.06f), knee = new Vector3(0.13f * s, -0.04f, -0.50f), ankle = new Vector3(0.12f * s, 0.03f, -0.90f);
            Limb(mesh, hip, knee, 0.095f, 0.075f, Blue);
            Limb(mesh, knee, ankle, 0.075f, 0.055f, Blue);
            Ball(mesh, knee, 0.085f, White);
            Limb(mesh, Vector3.Lerp(knee, ankle, 0.55f), ankle, 0.08f, 0.07f, Navy);
            Limb(mesh, Vector3.Lerp(knee, ankle, 0.50f), Vector3.Lerp(knee, ankle, 0.57f), 0.084f, 0.084f, Glow);
            Limb(mesh, ankle, ankle + new Vector3(0, -0.05f, -0.22f), 0.07f, 0.04f, Navy);
            Ball(mesh, new Vector3(Shoulder.x * s * 0.9f, Shoulder.y, Shoulder.z), 0.085f, Blue);

            // Jets on a plate between the shoulders
            var jet = new Vector3(Nozzle.x * s, Nozzle.y, 0);
            Turned(mesh, jet, Orange, 0.085f, 0.10f, 0.115f, 0.20f, 0.115f, 0.45f, 0.095f, 0.54f);
            Turned(mesh, jet, White, 0.095f, 0.54f, 0.10f, 0.58f, 0.08f, 0.60f);
            Turned(mesh, jet, Navy, 0.08f, 0.60f, 0, 0.55f);
            Turned(mesh, jet, Metal, 0.07f, 0.02f, 0.085f, 0.10f);
        }
        mesh.RoundedBox(new Vector3(0, 0.20f, 0.34f), new Vector3(0.26f, 0.10f, 0.34f), 0.02f, Metal);
        return mesh;
    }

    /// <summary>An arm stretched towards +z, with its pivot at the shoulder.</summary>
    public static MeshData Arm()
    {
        var mesh = new MeshData();
        Vector3 elbow = new Vector3(0, 0, 0.29f), wrist = new Vector3(0, 0, 0.54f);
        Limb(mesh, Vector3.zero, elbow, 0.07f, 0.055f, Blue);
        Limb(mesh, elbow, wrist, 0.055f, 0.045f, White);
        Limb(mesh, elbow, elbow + new Vector3(0, 0, 0.03f), 0.063f, 0.063f, Glow);
        Limb(mesh, wrist - new Vector3(0, 0, 0.08f), wrist, 0.06f, 0.055f, Orange);
        mesh.RoundedBox(wrist + new Vector3(0, 0, 0.06f), new Vector3(0.09f, 0.04f, 0.11f), 0.015f, Navy);
        for (int i = 0; i < 4; i++)
            mesh.RoundedBox(wrist + new Vector3(-0.034f + 0.023f * i, 0, 0.15f), new Vector3(0.018f, 0.025f, 0.09f), 0.006f, Navy);
        mesh.RoundedBox(wrist + new Vector3(0.06f, 0, 0.07f), new Vector3(0.05f, 0.025f, 0.03f), 0.006f, Navy);
        return mesh;
    }

    /// <summary>A jet flame towards -z, one metre long; scale it for the thrust.</summary>
    public static MeshData Flame()
    {
        var mesh = new MeshData();
        Cone(mesh, 0.062f, 1, new Color32(120, 190, 255, 0), new Color32(60, 100, 230, 0));
        Cone(mesh, 0.066f, 0.35f, new Color32(255, 255, 255, 0), new Color32(170, 220, 255, 0));
        return mesh;
    }

    /// <summary>The scarf, streaming towards -z from the neck.</summary>
    public static MeshData Scarf()
    {
        const int steps = 14;
        var mesh = new MeshData();
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps, wave = Mathf.Sin(t * 9) * 0.06f * t, slope = Mathf.Cos(t * 9);
            float half = 0.05f + 0.05f * t;
            var normal = new Vector3(0, 1, slope * 0.5f).normalized;
            mesh.Vertex(new Vector3(-half, 0.12f * t + wave, -0.95f * t), normal, Orange);
            mesh.Vertex(new Vector3(half, 0.12f * t + wave + 0.02f, -0.95f * t), normal, Orange);
        }
        mesh.JoinGrid(0, steps + 1, 2);
        return mesh;
    }

    /// <summary>A part turned around the z axis; the profile holds radius, z pairs.</summary>
    static void Turned(MeshData mesh, Vector3 centre, Color32 color, params float[] profile)
    {
        var points = new Vector2[profile.Length / 2];
        for (int i = 0; i < points.Length; i++) points[i] = new Vector2(profile[i * 2], profile[i * 2 + 1]);
        mesh.Lathe(centre, Vector3.forward, color, 20, points);
    }

    static void Limb(MeshData mesh, Vector3 from, Vector3 to, float r0, float r1, Color32 color)
    {
        float length = Vector3.Distance(from, to);
        mesh.Lathe(from, to - from, color, 14, new Vector2(r0, 0), new Vector2(r1, length), new Vector2(0, length));
    }

    static void Ball(MeshData mesh, Vector3 centre, float radius, Color32 color)
    {
        const int rows = 12, columns = 20;
        int first = mesh.Vertices.Count;
        for (int r = 0; r <= rows; r++)
        {
            float v = Mathf.PI * r / rows - Mathf.PI / 2;
            for (int c = 0; c <= columns; c++)
            {
                float a = c * 2 * Mathf.PI / columns;
                var normal = new Vector3(Mathf.Cos(v) * Mathf.Sin(a), Mathf.Sin(v), Mathf.Cos(v) * Mathf.Cos(a));
                mesh.Vertex(centre + normal * radius, normal, color);
            }
        }
        mesh.JoinGrid(first, rows + 1, columns + 1);
    }

    static void Cone(MeshData mesh, float radius, float length, Color32 hot, Color32 cool)
    {
        const int sides = 12;
        int tip = mesh.Vertex(new Vector3(0, 0, -length), Vector3.up, cool);
        for (int i = 0; i <= sides; i++)
        {
            float a = i * 2 * Mathf.PI / sides;
            mesh.Vertex(new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0), Vector3.up, hot);
            if (i > 0) mesh.Triangles.AddRange(new[] { tip, tip + i, tip + i + 1 });
        }
    }
}
