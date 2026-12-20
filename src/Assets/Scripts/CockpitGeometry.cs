using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cockpit meshes. The pilot's eyes are at the origin, looking along +z. The alpha value of
/// each vertex colour selects a material in AlpsCockpit.shader.
/// </summary>
public static partial class CockpitGeometry
{
    // Keep in step with the MAT_ constants in AlpsCockpit.shader.
    const byte Powder = 0, Leather = 1, Gloss = 2, Metal = 3, Plastic = 4, Printed = 5, Horizon = 6, Map = 7, Lit = 8, Matte = 9, Fabric = 10,
        Pfd = 11, Eicas = 12, Mcp = 13, Glow = 14;
    // ... and in AlpsGlass.shader.
    const byte Glass = 0, PropellerBlur = 1;

    const float PanelZ = 0.68f, SillY = -0.335f;
    // Half the width of the panel and the middle of the cabin: set for the cockpit that is being built.
    static float HalfWidth = 0.54f, cx;
    public const float DialRadius = 0.043f, SmallDialRadius = 0.034f;

    public static readonly Vector3 PropellerHub = new Vector3(0, -0.55f, 2.22f);
    public static readonly Vector3 StickPivot = new Vector3(0, -0.88f, 0.36f);
    public static readonly Vector3 ThrottlePivot = new Vector3(-0.49f, -0.47f, 0.34f);

    public static readonly Vector3 Airspeed = Dial(-0.106f, 0), Attitude = Dial(0, 0), Altimeter = Dial(0.106f, 0);
    public static readonly Vector3 TurnRate = Dial(-0.106f, 1), Heading = Dial(0, 1), Climb = Dial(0.106f, 1);
    public static readonly Vector3 Rpm = Dial(-0.212f, 0);
    static readonly Vector3 Oil = Dial(-0.212f, 1), Fuel = Dial(-0.300f, 1);

    static readonly Color32 PanelGrey = new Color32(92, 95, 98, Powder), WallGrey = new Color32(112, 114, 112, Powder);
    static readonly Color32 BlackLeather = new Color32(44, 43, 43, Leather), Thread = new Color32(170, 60, 48, Matte);
    static readonly Color32 Red = new Color32(172, 22, 20, Gloss), White = new Color32(226, 225, 220, Gloss);
    static readonly Color32 Black = new Color32(30, 30, 32, Plastic), Steel = new Color32(196, 196, 198, Metal);
    static readonly Color32 DarkSteel = new Color32(104, 104, 108, Metal), Frame = new Color32(60, 62, 65, Powder);
    static readonly Color32 AntiGlare = new Color32(38, 39, 40, Matte), Carpet = new Color32(42, 42, 46, Fabric);
    static readonly Color32 Ink = new Color32(240, 240, 234, Matte), Print = new Color32(255, 255, 255, Printed);

    static Vector3 Dial(float x, int row) => new Vector3(x, -0.393f - row * 0.106f, PanelZ);

    /// <summary>Axes of the sun's view of the cockpit, scaled so that the visible volume spans -1 to 1 (depth: 0 to 1).</summary>
    public static void ShadowAxes(Vector3 toSunInCockpit, Vector3 centre, float extent, out Vector4 right, out Vector4 up, out Vector4 toSun)
    {
        var z = toSunInCockpit.normalized;
        var x = Vector3.Cross(Mathf.Abs(z.y) < 0.9f ? Vector3.up : Vector3.forward, z).normalized;
        var y = Vector3.Cross(z, x);
        Vector4 Axis(Vector3 a, float scale, float offset)
        {
            a = a * scale;
            return new Vector4(a.x, a.y, a.z, offset - Vector3.Dot(a, centre));
        }
        right = Axis(x, 1 / extent, 0);
        up = Axis(y, 1 / extent, 0);
        toSun = Axis(z, 0.5f / extent, 0.5f);
    }

    /// <summary>Height of the curved glare shield above the panel.</summary>
    static float ShieldY(float x) => -0.287f - 0.05f * (x / HalfWidth) * (x / HalfWidth);

    static void Panel(MeshData m)
    {
        const int columns = 25;
        int first = m.Vertices.Count;
        foreach (float bottom in new[] { 0f, 1f })
            for (int c = 0; c < columns; c++)
            {
                float x = Mathf.Lerp(-HalfWidth - 0.03f, HalfWidth + 0.03f, c / (columns - 1f));
                m.Vertex(new Vector3(x + cx, bottom > 0 ? -0.80f : ShieldY(x) - 0.012f, PanelZ), Vector3.back, PanelGrey);
            }
        m.JoinGrid(first, 2, columns);
        m.RoundedBox(new Vector3(cx, -0.80f, PanelZ), new Vector3(2 * HalfWidth + 0.06f, 0.02f, 0.03f), 0.006f, PanelGrey);
        foreach (float x in new[] { -0.50f, -0.262f, 0.160f, 0.50f })
            foreach (float y in new[] { -0.372f, -0.555f, -0.76f })
                Screw(m, new Vector3(x * HalfWidth / 0.54f + cx, y, PanelZ));
    }

    static void GlareShield(MeshData m)
    {
        // Cross-section from under the lip, around its front edge and forward to the windscreen: (z, y offset)
        var section = new[]
        {
            new Vector2(0.640f, -0.020f), new Vector2(0.585f, -0.022f), new Vector2(0.573f, -0.017f), new Vector2(0.568f, -0.009f),
            new Vector2(0.573f, -0.002f), new Vector2(0.586f, 0.002f), new Vector2(0.62f, 0.003f), new Vector2(0.75f, 0), new Vector2(1.02f, -0.012f),
        };
        const int columns = 33;
        int first = m.Vertices.Count;
        for (int s = 0; s < section.Length; s++)
        {
            Vector2 before = section[Mathf.Max(s - 1, 0)], after = section[Mathf.Min(s + 1, section.Length - 1)];
            for (int c = 0; c < columns; c++)
            {
                float x = Mathf.Lerp(-HalfWidth - 0.01f, HalfWidth + 0.01f, c / (columns - 1f));
                float lean = 0.1f * x / (HalfWidth * HalfWidth);
                var normal = new Vector3(0, after.x - before.x, before.y - after.y).normalized;
                normal.x = lean * normal.y;
                m.Vertex(new Vector3(x + cx, ShieldY(x) + section[s].y, section[s].x), normal.normalized, BlackLeather);
            }
        }
        m.JoinGrid(first, section.Length, columns);

        // Stitching along the lip
        for (float x = 0.02f - HalfWidth; x < HalfWidth - 0.02f; x += 0.0115f)
        {
            var a = new Vector3(x + cx, ShieldY(x) + 0.0042f, 0.600f);
            var b = new Vector3(x + cx + 0.007f, ShieldY(x + 0.007f) + 0.0042f, 0.600f);
            m.Tube(new[] { a, b }, 0.0011f, Thread, 5);
        }
    }

    static void Instruments(MeshData m)
    {
        foreach (var dial in new[] { (Airspeed, 0), (Altimeter, 1), (Climb, 2), (TurnRate, 5) }) Gauge(m, dial.Item1, DialRadius, dial.Item2);
        foreach (var dial in new[] { (Rpm, 3), (Oil, 6), (Fuel, 7) }) Gauge(m, dial.Item1, SmallDialRadius, dial.Item2);
        Gauge(m, Attitude, DialRadius, -1);
        Gauge(m, Heading, DialRadius, -2);
    }

    /// <summary>A dial in a bezel. Cell -1 is the artificial horizon, -2 leaves room for the turning heading card.</summary>
    static void Gauge(MeshData m, Vector3 centre, float radius, int cell)
    {
        m.Lathe(centre, Vector3.back, Black, 48,
            new Vector2(radius * 1.17f, 0), new Vector2(radius * 1.17f, 0.005f), new Vector2(radius * 1.13f, 0.0075f),
            new Vector2(radius * 1.04f, 0.0075f), new Vector2(radius * 0.99f, 0.0055f), new Vector2(radius * 0.965f, 0.0005f));
        var face = centre - new Vector3(0, 0, 0.0008f);
        if (cell == -1) m.Disc(face, radius, new Color32(255, 255, 255, Horizon), 48);
        else if (cell >= 0) m.Disc(face, radius, Print, 48, CellCentre(cell), 0.125f);

        float corner = radius * 0.93f;
        foreach (int x in new[] { -1, 1 })
            foreach (int y in new[] { -1, 1 })
                Screw(m, centre + new Vector3(x * corner, y * corner, 0));
    }

    static Vector2 CellCentre(int cell) => new Vector2(cell % 4 * 0.25f + 0.125f, 0.875f - cell / 4 * 0.25f);

    static void Label(MeshData m, Vector3 centre, float width, float height, int cell, Color32 color)
    {
        // Wide labels use the middle band of their cell.
        var half = new Vector2(0.122f, 0.122f * Mathf.Min(1, height / width));
        var uv = CellCentre(cell);
        m.Picture(centre, width, height, new Vector2(uv.x - half.x, uv.y - half.y), new Vector2(uv.x + half.x, uv.y + half.y), color);
    }

    static void Screw(MeshData m, Vector3 centre)
    {
        m.Lathe(centre, Vector3.back, DarkSteel, 12,
            new Vector2(0.0042f, 0), new Vector2(0.0038f, 0.0014f), new Vector2(0.002f, 0.002f), new Vector2(0, 0.0021f));
        float a = centre.x * 170 + centre.y * 90;
        var along = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
        var across = new Vector3(-along.y, along.x, 0) * 0.0005f;
        var top = centre - new Vector3(0, 0, 0.0024f);
        m.Quad(top - along * 0.0032f - across, top - along * 0.0032f + across, top + along * 0.0032f + across,
            top + along * 0.0032f - across, Vector3.back, new Color32(12, 12, 12, Matte));
    }

    static void Knob(MeshData m, Vector3 centre, float radius)
    {
        m.Lathe(centre, Vector3.back, Black, 24,
            new Vector2(radius * 1.15f, 0), new Vector2(radius * 1.1f, 0.004f), new Vector2(radius, 0.005f), new Vector2(radius * 0.93f, 0.016f),
            new Vector2(radius * 0.8f, 0.018f), new Vector2(0, 0.018f));
        m.RoundedBox(centre + new Vector3(0, radius * 0.55f, -0.0182f), new Vector3(0.0014f, radius * 0.7f, 0.0008f), 0.0002f, Ink);
    }

    static void Radios(MeshData m)
    {
        // GPS with a moving map
        var gps = new Vector3(0.262f, -0.432f, PanelZ - 0.008f);
        m.RoundedBox(gps, new Vector3(0.178f, 0.150f, 0.024f), 0.006f, Black);
        m.RoundedBox(gps + new Vector3(0, 0.010f, -0.0115f), new Vector3(0.158f, 0.112f, 0.004f), 0.0015f, new Color32(14, 14, 15, Plastic));
        m.Picture(gps + new Vector3(0, 0.010f, -0.0137f), 0.150f, 0.104f, new Vector2(0, 0), new Vector2(1, 1), new Color32(255, 255, 255, Map));
        for (int i = 0; i < 5; i++)
            m.RoundedBox(gps + new Vector3(-0.048f + i * 0.024f, -0.060f, -0.0135f), new Vector3(0.017f, 0.009f, 0.005f), 0.002f, new Color32(58, 58, 61, Plastic));

        // Communication and navigation radios
        for (int i = 0; i < 2; i++)
        {
            var c = new Vector3(0.432f, -0.412f - i * 0.082f, PanelZ - 0.006f);
            m.RoundedBox(c, new Vector3(0.140f, 0.076f, 0.018f), 0.004f, Black);
            Label(m, c + new Vector3(-0.016f, 0, -0.0093f), 0.092f, 0.066f, 8 + i, new Color32(255, 255, 255, Lit));
            Knob(m, c + new Vector3(0.052f, -0.012f, -0.009f), 0.0095f);
        }
        // Aircraft registration and limits
        Label(m, new Vector3(0.262f, -0.532f, PanelZ - 0.001f), 0.088f, 0.024f, 14, Print);
        Label(m, new Vector3(0.432f, -0.60f, PanelZ - 0.001f), 0.07f, 0.07f, 15, Print);
    }

    static void Switches(MeshData m)
    {
        for (int i = 0; i < 4; i++)
        {
            var c = new Vector3(-0.478f + i * 0.042f, -0.408f, PanelZ);
            m.Lathe(c, Vector3.back, Steel, 6, new Vector2(0.0085f, 0), new Vector2(0.0085f, 0.003f), new Vector2(0.006f, 0.004f), new Vector2(0.005f, 0.004f));
            m.Lathe(c, Vector3.back, Steel, 14, new Vector2(0.0052f, 0.003f), new Vector2(0.0048f, 0.009f), new Vector2(0, 0.0095f));
            var lever = new Vector3(0, i == 3 ? -0.45f : 0.45f, -1).normalized;
            m.Lathe(c - new Vector3(0, 0, 0.006f), lever, Steel, 12, new Vector2(0.0018f, 0), new Vector2(0.0028f, 0.017f), new Vector2(0.0020f, 0.0195f), new Vector2(0, 0.020f));
            Label(m, c + new Vector3(0, -0.024f, -0.001f), 0.032f, 0.0085f, 10 + i, Print);
        }
        // Warning lights
        var colors = new[] { new Color32(54, 150, 70, Plastic), new Color32(196, 140, 36, Plastic), new Color32(150, 28, 24, Plastic) };
        for (int i = 0; i < 3; i++)
        {
            var c = new Vector3(-0.457f + i * 0.042f, -0.470f, PanelZ);
            m.Lathe(c, Vector3.back, Steel, 20, new Vector2(0.009f, 0), new Vector2(0.0085f, 0.004f), new Vector2(0.0068f, 0.0045f));
            m.Lathe(c, Vector3.back, colors[i], 20, new Vector2(0.0068f, 0.0035f), new Vector2(0.0055f, 0.0075f), new Vector2(0.003f, 0.0092f), new Vector2(0, 0.0098f));
        }
        Knob(m, new Vector3(-0.457f, -0.530f, PanelZ), 0.012f);
        Knob(m, new Vector3(-0.395f, -0.530f, PanelZ), 0.012f);
    }

    static void Cabin(MeshData m, Color32 wall, bool quadrant)
    {
        m.RoundedBox(new Vector3(0, -0.94f, 0), new Vector3(1.19f, 0.04f, 2.0f), 0.01f, Carpet);
        foreach (int side in new[] { -1, 1 })
        {
            m.RoundedBox(new Vector3(side * 0.575f, -0.65f, -0.14f), new Vector3(0.03f, 0.62f, 1.70f), 0.008f, wall);
            m.RoundedBox(new Vector3(side * 0.556f, SillY - 0.008f, -0.12f), new Vector3(0.062f, 0.034f, 1.70f), 0.013f, BlackLeather);
            m.RoundedBox(new Vector3(side * 0.553f, -0.52f, -0.05f), new Vector3(0.024f, 0.06f, 0.46f), 0.012f, BlackLeather); // arm rest
            for (float z = -0.5f; z < 0.62f; z += 0.14f)
                m.Lathe(new Vector3(side * 0.56f, -0.41f, z), new Vector3(-side, 0, 0), DarkSteel, 10,
                    new Vector2(0.005f, 0), new Vector2(0.004f, 0.0018f), new Vector2(0, 0.0024f));
        }
        // Throttle quadrant
        if (quadrant) m.RoundedBox(ThrottlePivot + new Vector3(-0.03f, 0.005f, 0), new Vector3(0.055f, 0.055f, 0.20f), 0.010f, Black);
    }

    static Vector3 CanopyPoint(float z, float angle)
    {
        // The canopy is an ellipsoid that rises from the sills.
        float k = (z - 0.05f) / 1.02f, scale = Mathf.Sqrt(Mathf.Max(1 - k * k, 0));
        return new Vector3(Mathf.Cos(angle) * 0.585f * scale, SillY + Mathf.Sin(angle) * 0.82f * scale, z);
    }

    static void CanopyFrame(MeshData m)
    {
        const int steps = 40;
        foreach (float z in new[] { 0.46f, -0.75f })
        {
            var bow = new List<Vector3>();
            for (int i = 0; i <= steps; i++) bow.Add(CanopyPoint(z, i * Mathf.PI / steps));
            m.Tube(bow, 0.0125f, Frame, 14);
            // Rubber seal next to the tube
            for (int i = 0; i <= steps; i++) bow[i] = CanopyPoint(z + 0.017f, i * Mathf.PI / steps);
            m.Tube(bow, 0.0055f, new Color32(20, 20, 21, Matte), 8);
        }
        foreach (int side in new[] { -1, 1 })
        {
            var rail = new List<Vector3>();
            for (float z = -0.8f; z <= 0.56f; z += 0.05f)
            {
                var p = CanopyPoint(z, 0);
                rail.Add(new Vector3(side * p.x, p.y + 0.012f, z));
            }
            m.Tube(rail, 0.009f, Frame, 10);
        }
    }

    public static MeshData Canopy(float back = -0.75f)
    {
        var m = new MeshData();
        const int columns = 41, rows = 33;
        var color = new Color32(255, 255, 255, Glass);
        for (int r = 0; r < rows; r++)
        {
            float z = Mathf.Lerp(back, 1.05f, r / (rows - 1f));
            for (int c = 0; c < columns; c++)
            {
                float a = c * Mathf.PI / (columns - 1);
                var p = CanopyPoint(z, a);
                var normal = new Vector3(p.x / (0.585f * 0.585f), (p.y - SillY) / (0.82f * 0.82f), (z - 0.05f) / (1.02f * 1.02f)).normalized;
                m.Vertex(p, normal, color, new Vector2(a, z));
            }
        }
        m.JoinGrid(0, rows, columns);
        return m;
    }

    static void Cowling(MeshData m, Color32 paint)
    {
        Color32 Red = Out(paint), White = Out(CockpitGeometry.White), AntiGlare = Out(CockpitGeometry.AntiGlare);
        const int rows = 22, columns = 41;
        Vector3 Skin(float t, float a)
        {
            // Full at the firewall, rounding off towards the spinner
            float z = Mathf.Lerp(0.86f, 2.12f, t), k = 1 - 0.30f * t - 0.28f * Mathf.Pow(t, 6);
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.8f), y = Mathf.Pow(Mathf.Abs(s), 0.8f);
            return new Vector3(x * 0.56f * k, -0.80f + 0.10f * t + y * (0.475f - 0.12f * t) * (1 - 0.35f * Mathf.Pow(t, 8)), z);
        }
        // Left side, anti-glare strip and right side are separate, so that their materials do not blend.
        foreach (var part in new[] { (0, 16, Red), (16, 24, AntiGlare), (24, columns - 1, Red) })
        {
            int first = m.Vertices.Count;
            for (int r = 0; r < rows; r++)
            {
                float t = r / (rows - 1f);
                for (int c = part.Item1; c <= part.Item2; c++)
                {
                    float a = Mathf.PI * (0.02f + 0.96f * c / (columns - 1f));
                    Vector3 dt = Skin(Mathf.Min(t + 0.01f, 1), a) - Skin(Mathf.Max(t - 0.01f, 0), a), da = Skin(t, a + 0.01f) - Skin(t, a - 0.01f);
                    var p = Skin(t, a);
                    m.Vertex(p, Vector3.Cross(dt, da).normalized * -1f, part.Item3);
                }
            }
            m.JoinGrid(first, rows, part.Item2 - part.Item1 + 1);
            for (int i = first; i < m.Normals.Count; i++) if (m.Normals[i].y < 0) m.Normals[i] = m.Normals[i] * -1f;
        }

        // Spinner, and an air scoop on the right-hand side
        m.Lathe(new Vector3(0, -0.55f, 2.10f), Vector3.forward, White, 32, new Vector2(0.17f, 0), new Vector2(0.165f, 0.06f),
            new Vector2(0.145f, 0.13f), new Vector2(0.11f, 0.19f), new Vector2(0.06f, 0.235f), new Vector2(0, 0.25f));
        m.RoundedBox(new Vector3(0.27f, -0.395f, 1.45f), new Vector3(0.09f, 0.05f, 0.22f), 0.02f, Red);
    }

    /// <summary>A wing from the root to the tip, with the nose of its root at the given height and distance ahead.</summary>
    static void Wing(MeshData m, int side, float height, float root, float nose, Color32 paint, Color32 tip)
    {
        Color32 Red = Out(paint), White = Out(tip);
        const int spans = 24, around = 28;
        int first = m.Vertices.Count;
        for (int s = 0; s <= spans; s++)
        {
            float t = s / (float)spans, span = Mathf.Lerp(root, 5.1f, t);
            float chord = Mathf.Lerp(1.45f, 0.92f, t), lead = nose - 0.26f * t, thickness = Mathf.Lerp(0.20f, 0.10f, t);
            if (s == spans) thickness *= 0.25f;
            for (int k = 0; k <= around; k++)
            {
                // Airfoil from the trailing edge over the top to the nose and back underneath
                float a = k * 2 * Mathf.PI / around, u = 0.5f * (1 - Mathf.Cos(a + Mathf.PI));
                float shape = 2.6f * (0.2969f * Mathf.Sqrt(u) - 0.126f * u - 0.3516f * u * u + 0.2843f * u * u * u - 0.1036f * u * u * u * u);
                float y = (a < Mathf.PI ? 1 : -0.7f) * shape * thickness;
                var normal = new Vector3(0, a < Mathf.PI ? 1 : -1, Mathf.Clamp((0.3f - u) * 0.7f + 0.9f * Mathf.Exp(-30 * u), -0.2f, 1.5f)).normalized;
                m.Vertex(new Vector3(side * span, height + 0.05f * t + y, lead - u * chord), normal, t > 0.84f ? White : Red);
            }
        }
        m.JoinGrid(first, spans + 1, around + 1);
    }

    /// <summary>A needle that points up at zero rotation; clockwise is negative rotation about z.</summary>
    public static MeshData Needle(float length, float width)
    {
        var m = new MeshData();
        int i = m.Vertex(new Vector3(-width * 0.5f, 0, 0), new Vector3(-0.5f, 0, -1).normalized, Ink);
        m.Vertex(new Vector3(-width * 0.5f, length * 0.82f, 0), new Vector3(-0.5f, 0, -1).normalized, Ink);
        m.Vertex(new Vector3(0, length, 0), Vector3.back, Ink);
        m.Vertex(new Vector3(width * 0.5f, length * 0.82f, 0), new Vector3(0.5f, 0, -1).normalized, Ink);
        m.Vertex(new Vector3(width * 0.5f, 0, 0), new Vector3(0.5f, 0, -1).normalized, Ink);
        m.Triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 4, i + 2, i + 3, i + 4 });
        m.RoundedBox(new Vector3(0, -length * 0.14f, 0), new Vector3(width, length * 0.28f, 0.0005f), 0.0002f, Black);
        m.Lathe(Vector3.zero, Vector3.back, Black, 20, new Vector2(width * 1.5f, 0), new Vector2(width * 1.3f, 0.0012f), new Vector2(0, 0.0014f));
        return m;
    }

    /// <summary>The compass card, turned against the heading, under a fixed orange marker.</summary>
    public static MeshData HeadingCard()
    {
        var m = new MeshData();
        m.Disc(Vector3.zero, DialRadius, Print, 48, CellCentre(4), 0.125f);
        return m;
    }

    /// <summary>The aircraft seen from behind, used in the turn coordinator.</summary>
    public static MeshData TurnSymbol()
    {
        var m = new MeshData();
        m.RoundedBox(Vector3.zero, new Vector3(0.056f, 0.0022f, 0.0006f), 0.0002f, Ink);
        m.RoundedBox(new Vector3(0, 0.0045f, 0), new Vector3(0.0016f, 0.009f, 0.0006f), 0.0002f, Ink);
        m.Lathe(Vector3.zero, Vector3.back, Ink, 20, new Vector2(0.0048f, 0), new Vector2(0.0042f, 0.001f), new Vector2(0, 0.0012f));
        return m;
    }

    public static MeshData HeadingMarker()
    {
        var m = new MeshData();
        var orange = new Color32(255, 140, 40, Matte);
        m.Triangle(new Vector3(-0.004f, DialRadius * 0.99f, 0), new Vector3(0.004f, DialRadius * 0.99f, 0), new Vector3(0, DialRadius * 0.82f, 0), Vector3.back, orange);
        m.RoundedBox(Vector3.zero, new Vector3(0.0016f, 0.024f, 0.0004f), 0.0001f, orange);
        m.RoundedBox(new Vector3(0, 0.003f, 0), new Vector3(0.020f, 0.0016f, 0.0004f), 0.0001f, orange);
        return m;
    }

    /// <summary>Control stick, relative to its pivot on the floor.</summary>
    public static MeshData Stick()
    {
        var m = new MeshData();
        m.Lathe(Vector3.zero, Vector3.up, BlackLeather, 24, new Vector2(0.075f, -0.03f), new Vector2(0.055f, 0.02f), new Vector2(0.045f, 0.03f), new Vector2(0.02f, 0.07f));
        m.Tube(new[] { Vector3.zero, new Vector3(0, 0.18f, 0.012f), new Vector3(0, 0.29f, 0) }, 0.011f, Steel, 16);
        m.Lathe(new Vector3(0, 0.27f, 0), new Vector3(0, 1, -0.12f), Black, 24, new Vector2(0.013f, 0), new Vector2(0.019f, 0.010f), new Vector2(0.016f, 0.035f),
            new Vector2(0.019f, 0.065f), new Vector2(0.017f, 0.095f), new Vector2(0.021f, 0.112f), new Vector2(0.019f, 0.126f), new Vector2(0, 0.132f));
        m.Lathe(new Vector3(0.006f, 0.397f, -0.020f), new Vector3(0.2f, 1, -0.5f), new Color32(176, 26, 22, Plastic), 16,
            new Vector2(0.006f, 0), new Vector2(0.0055f, 0.005f), new Vector2(0, 0.0065f));
        return m;
    }

    /// <summary>Throttle lever, relative to its pivot.</summary>
    public static MeshData Throttle()
    {
        var m = new MeshData();
        m.Tube(new[] { Vector3.zero, new Vector3(0.004f, 0.095f, 0) }, 0.0045f, Steel, 12);
        m.Lathe(new Vector3(0.004f, 0.085f, 0), Vector3.up, Black, 20, new Vector2(0.008f, 0), new Vector2(0.016f, 0.008f),
            new Vector2(0.0175f, 0.018f), new Vector2(0.014f, 0.029f), new Vector2(0, 0.033f));
        return m;
    }

    public static MeshData Propeller()
    {
        var m = new MeshData();
        m.Disc(Vector3.zero, 0.98f, new Color32(255, 255, 255, PropellerBlur), 64);
        return m;
    }
}
