using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Models of the aircraft in the hangar. The nose points to +z, up is +y, sizes are in metres.
/// The alpha of a colour is its material: see AlpsModel.shader.
/// </summary>
public static class AircraftGeometry
{
    const byte Paint = 255, Glazing = 192, Bare = 128, Flat = 64;

    static readonly Color32 White = new Color32(238, 239, 240, Paint), Red = new Color32(186, 34, 30, Paint);
    static readonly Color32 Blue = new Color32(20, 56, 130, Paint), Navy = new Color32(16, 26, 54, Paint);
    static readonly Color32 Gold = new Color32(200, 156, 62, Paint), Grey = new Color32(176, 181, 188, Paint);
    static readonly Color32 Gun = new Color32(72, 80, 94, Paint), Dark = new Color32(34, 38, 46, Paint);
    static readonly Color32 Glass = new Color32(20, 28, 38, Glazing), Visor = new Color32(255, 186, 72, Bare);
    static readonly Color32 Chrome = new Color32(222, 225, 230, Bare), Steel = new Color32(132, 138, 146, Bare);
    static readonly Color32 Rubber = new Color32(26, 26, 28, Flat), Fan = new Color32(58, 62, 70, Flat);
    static readonly Color32 Glow = new Color32(90, 230, 255, 0);

    public static MeshData Hero()
    {
        var mesh = WingmanGeometry.Body();
        foreach (int side in new[] { -1, 1 })
        {
            // Arms stretched forward, as in flight.
            var shoulder = new Vector3(WingmanGeometry.Shoulder.x * side, WingmanGeometry.Shoulder.y, WingmanGeometry.Shoulder.z);
            mesh.Tube(new[] { shoulder, shoulder + new Vector3(0.02f * side, 0, 0.29f), shoulder + new Vector3(0, 0, 0.56f) }, 0.055f, Blue, 8);
        }
        // A cloth suit and a glass helmet.
        for (int i = 0; i < mesh.Colors.Count; i++)
        {
            var color = mesh.Colors[i];
            if (color.a != 255) continue;
            color.a = color.r == 120 && color.g == 176 ? Glazing : Flat;
            mesh.Colors[i] = color;
        }
        return mesh;
    }

    public static MeshData Cessna()
    {
        var mesh = new MeshData();
        var body = new Hull(Vector3.zero,
            -5.2f, 0.04f, 0.10f, 0.25f, -4.2f, 0.10f, 0.20f, 0.20f, -3.0f, 0.22f, 0.32f, 0.10f, -1.6f, 0.45f, 0.52f, 0,
            -0.6f, 0.56f, 0.66f, 0.02f, 0.4f, 0.58f, 0.70f, 0.04f, 1.3f, 0.56f, 0.62f, -0.02f, 2.2f, 0.50f, 0.46f, -0.10f,
            2.8f, 0.40f, 0.38f, -0.10f, 2.95f, 0.30f, 0.29f, -0.10f);
        body.Build(mesh, 48, 0.1f, (p, up) => up > -0.32f && up < -0.08f && p.z < 2.4f ? Red : White);
        var nose = new Vector3(0, -0.1f, 0);
        Revolve(mesh, nose, White, 0.295f, 2.95f, 0.24f, 3.02f, 0.11f, 3.04f);
        Revolve(mesh, nose, Red, 0.115f, 3.02f, 0.11f, 3.1f, 0.085f, 3.2f, 0.05f, 3.28f, 0.01f, 3.32f); // spinner
        foreach (int s in new[] { -1, 1 })
        {
            mesh.RoundedBox(nose + new Vector3(0.15f * s, 0.06f, 3.02f), new Vector3(0.13f, 0.07f, 0.05f), 0.02f, Rubber); // air inlets
            // A propeller blade: the same shape as a wing, with its chord across the nose.
            Wing(mesh, nose + new Vector3(-0.07f * s, 0.05f * s, 3.13f), nose + new Vector3(-0.04f * s, 0.94f * s, 3.1f),
                0.15f, 0.08f, 0.02f, Steel, new Vector3(s, 0, -0.5f));

            body.Pane(mesh, Glass, 0.006f, 1.02f, 3 * s, 0.98f, 66 * s, 1.72f, 70 * s, 1.60f, 3 * s);          // windscreen
            body.Pane(mesh, Glass, 0.006f, -0.05f, 24 * s, -0.05f, 66 * s, 0.9f, 68 * s, 0.9f, 24 * s);       // door
            body.Pane(mesh, Glass, 0.006f, -0.2f, 26 * s, -0.2f, 66 * s, -1.0f, 62 * s, -0.85f, 32 * s);      // rear seats

            Wing(mesh, new Vector3(0, 0.78f, 1.35f), new Vector3(5.5f * s, 0.92f, 1.25f), 1.65f, 1.15f, 0.1f, White);
            Wing(mesh, new Vector3(4.6f * s, 0.897f, 1.28f), new Vector3(5.5f * s, 0.92f, 1.265f), 1.26f, 1.18f, 0.08f, Red);
            mesh.Tube(new[] { new Vector3(0.5f * s, -0.45f, 0.9f), new Vector3(2.3f * s, 0.74f, 0.75f) }, 0.035f, White, 8);
            Wing(mesh, new Vector3(0, 0.2f, -4.0f), new Vector3(1.75f * s, 0.2f, -4.3f), 1.1f, 0.7f, 0.05f, White);
            mesh.Tube(new[] { new Vector3(0.3f * s, -0.4f, 0.3f), new Vector3(1.15f * s, -1.12f, 0.2f) }, 0.04f, White, 8);
            Wheel(mesh, new Vector3(1.2f * s, -1.2f, 0.2f), 0.24f);
        }
        Wing(mesh, new Vector3(0, 0.25f, -3.5f), new Vector3(0, 1.8f, -4.65f), 1.55f, 0.72f, 0.05f, Red);
        mesh.Tube(new[] { new Vector3(0, -0.45f, 2.3f), new Vector3(0, -1.12f, 2.4f) }, 0.035f, Steel, 8);
        Wheel(mesh, new Vector3(0, -1.2f, 2.4f), 0.2f);
        return mesh;
    }

    public static MeshData PrivateJet()
    {
        var mesh = new MeshData();
        var body = new Hull(Vector3.zero,
            -7.5f, 0.05f, 0.08f, 0.45f, -6.5f, 0.30f, 0.35f, 0.35f, -5.0f, 0.62f, 0.68f, 0.20f, -3.0f, 0.86f, 0.90f, 0.05f,
            0, 0.90f, 0.92f, 0, 3.0f, 0.90f, 0.92f, 0, 4.6f, 0.82f, 0.84f, -0.03f, 5.8f, 0.60f, 0.60f, -0.12f,
            6.8f, 0.30f, 0.30f, -0.22f, 7.3f, 0.12f, 0.12f, -0.27f, 7.5f, 0.02f, 0.02f, -0.28f);
        body.Build(mesh, 64, 0.15f, (p, up) => up < -0.56f ? Navy : up < -0.46f ? Gold : White);
        foreach (int s in new[] { -1, 1 })
        {
            body.Pane(mesh, Glass, 0.008f, 5.0f, 3 * s, 5.12f, 38 * s, 5.95f, 40 * s, 5.9f, 3 * s);   // windscreen
            body.Pane(mesh, Glass, 0.008f, 5.1f, 43 * s, 4.95f, 72 * s, 5.7f, 74 * s, 5.95f, 44 * s); // and its side
            for (int i = 0; i < 6; i++) body.Window(mesh, Glass, 0.008f, 3.2f - i * 1.05f, 72 * s, 0.18f, 0.2f);

            Wing(mesh, new Vector3(0, -0.45f, 1.4f), new Vector3(6.8f * s, -0.1f, -1.9f), 3.2f, 1.0f, 0.18f, White);
            Wing(mesh, new Vector3(6.8f * s, -0.1f, -1.9f), new Vector3(7.1f * s, 1.0f, -2.5f), 1.0f, 0.45f, 0.05f, Navy); // winglet
            Engine(mesh, new Vector3(1.45f * s, 0.55f, -5.4f), 0.48f, 2.7f, Navy);
            Wing(mesh, new Vector3(0.6f * s, 0.5f, -3.4f), new Vector3(1.2f * s, 0.55f, -3.6f), 1.2f, 1.0f, 0.1f, White); // pylon
            Wing(mesh, new Vector3(0, 3.3f, -6.1f), new Vector3(2.6f * s, 3.35f, -7.4f), 1.6f, 0.7f, 0.07f, White);
        }
        Wing(mesh, new Vector3(0, 0.6f, -4.3f), new Vector3(0, 3.3f, -6.3f), 2.9f, 1.7f, 0.12f, Navy);
        return mesh;
    }

    public static MeshData Jumbo()
    {
        var mesh = new MeshData();
        var body = new Hull(Vector3.zero,
            -35, 0.15f, 0.3f, 1.9f, -33, 0.7f, 1.0f, 1.6f, -29, 1.8f, 2.1f, 1.0f, -24, 2.6f, 2.8f, 0.5f, -18, 3.15f, 3.25f, 0.1f,
            -12, 3.25f, 3.4f, 0, 20, 3.25f, 3.4f, 0, 26, 3.1f, 3.3f, -0.1f, 30, 2.6f, 2.75f, -0.45f, 32.8f, 1.8f, 1.9f, -0.9f,
            34.3f, 0.9f, 0.95f, -1.3f, 35, 0.12f, 0.12f, -1.5f);
        body.Build(mesh, 96, 0.5f, (p, up) => up < -0.44f ? Blue : up < -0.36f ? Gold : White);
        // The upper deck: a second, smaller body on top of the front half.
        var deck = new Hull(Vector3.zero,
            2, 0.3f, 0.3f, 2.8f, 8, 1.7f, 1.2f, 2.6f, 14, 2.4f, 1.9f, 2.6f, 24, 2.5f, 2.0f, 2.6f, 28.5f, 2.5f, 2.0f, 2.1f,
            31.5f, 2.1f, 1.9f, 0.9f, 33.5f, 1.25f, 1.3f, -0.3f, 34.3f, 0.85f, 0.9f, -0.95f, 35, 0.1f, 0.12f, -1.5f);
        deck.Build(mesh, 64, 0.5f, (p, up) => White);
        foreach (int s in new[] { -1, 1 })
        {
            deck.Pane(mesh, Glass, 0.03f, 30.2f, 3 * s, 30.2f, 22 * s, 31.5f, 22 * s, 31.5f, 3 * s);   // flight deck
            deck.Pane(mesh, Glass, 0.03f, 30.1f, 25 * s, 29.9f, 44 * s, 31.3f, 44 * s, 31.5f, 25 * s);
            deck.Pane(mesh, Glass, 0.03f, 29.8f, 47 * s, 29.5f, 64 * s, 30.7f, 64 * s, 31.2f, 47 * s);
            for (int i = 0; i < 52; i++)
                if (i % 11 != 4) body.Window(mesh, Glass, 0.03f, 27 - i * 1.0f, 75 * s, 0.15f, 0.22f); // the gaps are the doors
            for (int i = 0; i < 16; i++) deck.Window(mesh, Glass, 0.03f, 26.5f - i * 1.0f, 60 * s, 0.15f, 0.22f);

            Vector3 root = new Vector3(0, -1.6f, 9), tip = new Vector3(32 * s, 0.9f, -15);
            Wing(mesh, root, tip, 15, 4, 0.8f, Grey);
            Wing(mesh, tip, tip + new Vector3(0.4f * s, 2.2f, -1.6f), 3.6f, 1.4f, 0.14f, Blue); // winglet
            foreach (float along in new[] { 0.36f, 0.66f })
            {
                // Engines hang ahead of and below the wing.
                var mount = Vector3.Lerp(root, tip, along) + new Vector3(0, -2.3f, -1.5f);
                Engine(mesh, mount, 1.38f, 5.4f, White);
                Wing(mesh, mount + new Vector3(0, 1.2f, 4.2f), mount + new Vector3(0, 2.6f, 3.4f), 4.4f, 5.4f, 0.25f, White);
            }
            foreach (float along in new[] { 0.2f, 0.5f, 0.8f })
            {
                // Fairings of the flap tracks under the trailing edge.
                var track = Vector3.Lerp(root, tip, along) + new Vector3(0, -0.5f, -Mathf.Lerp(15, 4, along) * 0.75f);
                Revolve(mesh, track, Grey, 0.04f, -3.2f, 0.34f, -1.6f, 0.42f, 0.2f, 0.3f, 1.8f, 0.05f, 2.8f);
            }
            Wing(mesh, new Vector3(0, 1.4f, -25.5f), new Vector3(11.5f * s, 2.4f, -33.5f), 8, 2.6f, 0.4f, Grey);
        }
        Wing(mesh, new Vector3(0, 2.6f, -22.5f), new Vector3(0, 13.5f, -33.5f), 11.5f, 4.2f, 0.5f, Blue);
        return mesh;
    }

    /// <summary>A flat arrowhead with a long nose, two pods of engines above the wing and fins that lean outwards.</summary>
    public static MeshData StarFighter()
    {
        var mesh = new MeshData();
        var body = new Hull(Vector3.zero,
            -4.8f, 0.34f, 0.22f, 0, -4.6f, 0.62f, 0.36f, 0, -3.2f, 1.0f, 0.56f, 0, 0, 1.05f, 0.6f, 0, 2.4f, 0.76f, 0.46f, 0,
            5.0f, 0.4f, 0.26f, 0, 7.6f, 0.14f, 0.1f, 0, 8.4f, 0.02f, 0.02f, 0);
        body.Build(mesh, 48, 0.15f, (p, up) => p.z > 6.9f ? Dark : Gun);
        var canopy = new Hull(new Vector3(0, 0.38f, 0.2f),
            0, 0.05f, 0.05f, 0, 0.7f, 0.42f, 0.42f, 0, 1.6f, 0.46f, 0.5f, 0, 2.6f, 0.34f, 0.36f, -0.03f, 3.4f, 0.05f, 0.05f, -0.1f);
        canopy.Build(mesh, 32, 0.1f, (p, up) => Visor);
        foreach (int s in new[] { -1, 1 })
        {
            Wing(mesh, new Vector3(0, -0.1f, 3.0f), new Vector3(5.2f * s, -0.45f, -3.6f), 7.6f, 1.2f, 0.2f, Gun);
            Wing(mesh, new Vector3(1.5f * s, -0.19f, 0.6f), new Vector3(4.6f * s, -0.4f, -3.0f), 1.0f, 0.5f, 0.22f, Red); // stripe
            Wing(mesh, new Vector3(1.9f * s, 0.3f, -2.4f), new Vector3(3.0f * s, 2.3f, -4.2f), 2.4f, 1.0f, 0.08f, Dark);
            var pod = new Vector3(1.9f * s, 0.45f, -4.9f);
            Revolve(mesh, pod, Dark, 0.4f, 0, 0.5f, 0.3f, 0.52f, 1.2f, 0.52f, 3.0f, 0.3f, 4.2f, 0.05f, 4.7f);
            Revolve(mesh, pod, Steel, 0.4f, 0, 0.36f, -0.12f, 0.33f, 0.1f);
            Revolve(mesh, pod, Glow, 0.33f, 0.1f, 0.02f, 0.4f);
            mesh.Tube(new[] { new Vector3(5.2f * s, -0.45f, -3.2f), new Vector3(5.2f * s, -0.45f, -0.4f) }, 0.07f, Steel, 8);
        }
        Revolve(mesh, new Vector3(0, 0, -4.8f), Glow, 0.26f, 0.05f, 0.02f, 0.5f);
        return mesh;
    }

    /// <summary>A jet engine that blows towards -z. It starts at its exhaust and is that long.</summary>
    static void Engine(MeshData mesh, Vector3 rear, float r, float l, Color32 cowl)
    {
        Revolve(mesh, rear, cowl, 0.72f * r, 0.12f * l, 0.93f * r, 0.3f * l, r, 0.6f * l, 0.98f * r, 0.85f * l, 0.9f * r, 0.97f * l);
        Revolve(mesh, rear, Chrome, 0.9f * r, 0.97f * l, 0.86f * r, l, 0.8f * r, l, 0.76f * r, 0.97f * l, 0.74f * r, 0.86f * l); // intake lip
        Revolve(mesh, rear, Fan, 0.74f * r, 0.86f * l, 0.74f * r, 0.8f * l);
        Revolve(mesh, rear, Fan, 0.74f * r, 0.8f * l, 0.22f * r, 0.8f * l);
        Revolve(mesh, rear, Chrome, 0.22f * r, 0.8f * l, 0.16f * r, 0.87f * l, 0.02f * r, 0.94f * l);
        Revolve(mesh, rear, Steel, 0.72f * r, 0.12f * l, 0.62f * r, 0, 0.56f * r, 0.03f * l);
        Revolve(mesh, rear, Rubber, 0.56f * r, 0.03f * l, 0.3f * r, 0.08f * l);
        Revolve(mesh, rear, Steel, 0.3f * r, 0.08f * l, 0.2f * r, -0.05f * l, 0.03f * r, -0.2f * l);
    }

    /// <summary>A wheel under a streamlined cover.</summary>
    static void Wheel(MeshData mesh, Vector3 centre, float radius)
    {
        mesh.Lathe(centre - new Vector3(0.05f, 0.05f, 0), Vector3.right, Rubber, 16,
            new Vector2(0.02f, 0), new Vector2(radius, 0.02f), new Vector2(radius, 0.08f), new Vector2(0.02f, 0.1f));
        float r = radius / 0.24f;
        new Hull(centre, -0.5f * r, 0.02f, 0.03f, 0.05f, -0.2f * r, 0.075f, 0.15f * r, 0, 0.15f * r, 0.085f, 0.17f * r, 0,
            0.4f * r, 0.055f, 0.1f * r, -0.02f, 0.5f * r, 0.02f, 0.02f, -0.03f).Build(mesh, 16, 0.08f, (p, up) => White);
    }

    /// <summary>A part turned around the z axis and shaded round. The values are pairs: radius, then position along z.</summary>
    static void Revolve(MeshData mesh, Vector3 centre, Color32 color, params float[] profile)
    {
        const int sides = 32;
        int count = profile.Length / 2;
        var slopes = new Vector2[count]; // how far the surface faces outwards, and how far along z
        for (int i = 0; i + 1 < count; i++)
        {
            var slope = new Vector2(profile[i * 2 + 3] - profile[i * 2 + 1], profile[i * 2] - profile[i * 2 + 2]).normalized;
            slopes[i] += slope;
            slopes[i + 1] += slope;
        }
        int first = mesh.Vertices.Count;
        for (int i = 0; i < count; i++)
        {
            var slope = slopes[i].normalized;
            for (int k = 0; k <= sides; k++)
            {
                float angle = k * 2 * Mathf.PI / sides;
                var radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                mesh.Vertex(centre + radial * profile[i * 2] + Vector3.forward * profile[i * 2 + 1], radial * slope.x + Vector3.forward * slope.y, color);
            }
        }
        mesh.JoinGrid(first, count, sides + 1);
    }

    /// <summary>
    /// A wing, a fin or a blade with the section of an aerofoil and a rounded tip. Root and tip are the front
    /// corners; the chords run back along -z, or along the direction given. The thickness is half of it, at the root.
    /// </summary>
    static void Wing(MeshData mesh, Vector3 root, Vector3 tip, float rootChord, float tipChord, float thickness, Color32 color, Vector3 chord = default)
    {
        const int points = 12;
        var back = chord == default ? Vector3.back : chord.normalized;
        var span = (tip - root).normalized;
        var normal = Vector3.Cross(span, back).normalized;
        float thin = thickness * tipChord / rootChord;
        var sections = new[]
        {
            (front: root, chord: rootChord, half: thickness),
            (front: tip, chord: tipChord, half: thin),
            (front: tip + span * (thin * 0.8f) + back * (tipChord * 0.03f), chord: tipChord * 0.94f, half: thin * 0.7f),
            (front: tip + span * (thin * 1.3f) + back * (tipChord * 0.12f), chord: tipChord * 0.76f, half: thin * 0.08f),
        };
        var grid = new Vector3[sections.Length][];
        for (int s = 0; s < sections.Length; s++)
        {
            // Around the section: from the trailing edge over the top to the front, and back underneath.
            grid[s] = new Vector3[points * 2 + 1];
            for (int i = 0; i <= points * 2; i++)
            {
                float x = 0.5f * (1 + Mathf.Cos(Mathf.PI * i / points));
                float height = (0.2969f * Mathf.Sqrt(x) - 0.126f * x - 0.3516f * x * x + 0.2843f * x * x * x - 0.1036f * x * x * x * x) / 0.1f;
                grid[s][i] = sections[s].front + back * (sections[s].chord * x) + normal * (sections[s].half * height * (i < points ? 1 : -1));
            }
        }
        // The normals come from the neighbours, so the surface is shaded smooth.
        int rows = grid.Length, columns = points * 2 + 1, first = mesh.Vertices.Count;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                var around = grid[r][c == columns - 1 ? 1 : c + 1] - grid[r][c == 0 ? columns - 2 : c - 1];
                var along = grid[Mathf.Min(r + 1, rows - 1)][c] - grid[Mathf.Max(r - 1, 0)][c];
                var facing = Vector3.Cross(around, along);
                mesh.Vertex(grid[r][c], facing.sqrMagnitude > 1e-12f ? facing.normalized : normal, color);
            }
        mesh.JoinGrid(first, rows, columns);
    }

    /// <summary>
    /// A smooth body along z with an oval section. It is given as stations of four values: the position along z,
    /// half the width, half the height and the height of the centre. Windows can be laid onto its surface.
    /// </summary>
    sealed class Hull
    {
        readonly Vector3 centre;
        readonly float[] z, w, h, y, slopeW, slopeH, slopeY;

        public Hull(Vector3 centre, params float[] stations)
        {
            this.centre = centre;
            int count = stations.Length / 4;
            z = new float[count];
            w = new float[count];
            h = new float[count];
            y = new float[count];
            for (int i = 0; i < count; i++)
            {
                z[i] = stations[i * 4];
                w[i] = stations[i * 4 + 1];
                h[i] = stations[i * 4 + 2];
                y[i] = stations[i * 4 + 3];
            }
            slopeW = Slopes(w);
            slopeH = Slopes(h);
            slopeY = Slopes(y);
        }

        /// <summary>The slope at every station of a curve that neither overshoots nor wobbles between them.</summary>
        float[] Slopes(float[] values)
        {
            int last = values.Length - 1;
            var slopes = new float[values.Length];
            for (int i = 0; i <= last; i++)
            {
                float before = i > 0 ? (values[i] - values[i - 1]) / (z[i] - z[i - 1]) : 0;
                float after = i < last ? (values[i + 1] - values[i]) / (z[i + 1] - z[i]) : 0;
                slopes[i] = i == 0 ? after : i == last ? before : before * after <= 0 ? 0 : 2 * before * after / (before + after);
            }
            return slopes;
        }

        float At(float[] values, float[] slopes, float at)
        {
            int i = 0;
            while (i + 2 < z.Length && at > z[i + 1]) i++;
            float span = z[i + 1] - z[i], t = Mathf.Clamp01((at - z[i]) / span), t2 = t * t, t3 = t2 * t;
            return (2 * t3 - 3 * t2 + 1) * values[i] + (t3 - 2 * t2 + t) * span * slopes[i]
                 + (3 * t2 - 2 * t3) * values[i + 1] + (t3 - t2) * span * slopes[i + 1];
        }

        float Change(float[] values, float[] slopes, float at)
        {
            float reach = (z[z.Length - 1] - z[0]) * 0.002f;
            float from = Mathf.Max(at - reach, z[0]), to = Mathf.Min(at + reach, z[z.Length - 1]);
            return (At(values, slopes, to) - At(values, slopes, from)) / (to - from);
        }

        /// <summary>A point of the surface. The angle is in radians, from the top towards +x.</summary>
        Vector3 Point(float at, float angle, out Vector3 normal)
        {
            float width = At(w, slopeW, at), height = At(h, slopeH, at);
            float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
            float taper = sin * sin * Change(w, slopeW, at) / width + cos * cos * Change(h, slopeH, at) / height
                        + cos * Change(y, slopeY, at) / height;
            normal = new Vector3(sin / width, cos / height, -taper).normalized;
            return centre + new Vector3(width * sin, At(y, slopeY, at) + height * cos, at);
        }

        /// <summary>
        /// Adds the body. The paint gets a position, measured from the centre of the hull, and how far up
        /// the side that is: -1 at the keel, 1 on top.
        /// </summary>
        public void Build(MeshData mesh, int sides, float step, Func<Vector3, float, Color32> paint)
        {
            var rows = new List<float>();
            for (int i = 0; i + 1 < z.Length; i++)
            {
                int parts = Mathf.Max(1, Mathf.CeilToInt((z[i + 1] - z[i]) / step));
                for (int k = 0; k < parts; k++) rows.Add(Mathf.Lerp(z[i], z[i + 1], k / (float)parts));
            }
            rows.Add(z[z.Length - 1]);
            int first = mesh.Vertices.Count;
            foreach (float at in rows)
                for (int k = 0; k <= sides; k++)
                {
                    float angle = k * 2 * Mathf.PI / sides;
                    var point = Point(at, angle, out var normal);
                    mesh.Vertex(point, normal, paint(point - centre, Mathf.Cos(angle)));
                }
            mesh.JoinGrid(first, rows.Count, sides + 1);
        }

        /// <summary>
        /// A pane with four corners that lies on the surface. Every corner is a position along z and
        /// the degrees from the top towards +x; they go around the pane.
        /// </summary>
        public void Pane(MeshData mesh, Color32 color, float lift, params float[] corners)
        {
            const int cells = 6;
            int first = mesh.Vertices.Count;
            for (int r = 0; r <= cells; r++)
                for (int c = 0; c <= cells; c++)
                {
                    float u = c / (float)cells, v = r / (float)cells;
                    float at = Mathf.Lerp(Mathf.Lerp(corners[0], corners[2], u), Mathf.Lerp(corners[6], corners[4], u), v);
                    float degrees = Mathf.Lerp(Mathf.Lerp(corners[1], corners[3], u), Mathf.Lerp(corners[7], corners[5], u), v);
                    var point = Point(at, degrees * Mathf.Deg2Rad, out var normal);
                    mesh.Vertex(point + normal * lift, normal, color);
                }
            mesh.JoinGrid(first, cells + 1, cells + 1);
        }

        /// <summary>A cabin window with round corners on the surface, at a position along z and degrees from the top.</summary>
        public void Window(MeshData mesh, Color32 color, float lift, float at, float degrees, float halfLength, float halfHeight)
        {
            const int points = 16;
            float angle = degrees * Mathf.Deg2Rad;
            // How far one radian reaches along the surface here.
            float reach = new Vector2(At(w, slopeW, at) * Mathf.Cos(angle), At(h, slopeH, at) * Mathf.Sin(angle)).magnitude;
            var middle = Point(at, angle, out var normal);
            int first = mesh.Vertex(middle + normal * lift, normal, color);
            for (int i = 0; i <= points; i++)
            {
                float turn = i * 2 * Mathf.PI / points;
                var point = Point(at + Corner(Mathf.Cos(turn)) * halfLength, angle + Corner(Mathf.Sin(turn)) * halfHeight / reach, out normal);
                mesh.Vertex(point + normal * lift, normal, color);
                if (i > 0) mesh.Triangles.AddRange(new[] { first, first + i, first + i + 1 });
            }
        }

        static float Corner(float value) => Mathf.Sign(value) * Mathf.Pow(Mathf.Abs(value), 0.6f);
    }
}
