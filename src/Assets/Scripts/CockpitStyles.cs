using System.Collections.Generic;
using UnityEngine;

/// <summary>Which cabin surrounds the pilot.</summary>
public enum CockpitStyle { None, Propeller, Jet, Airliner, Fighter }

/// <summary>How the pilot steers: a stick on the floor, a yoke on a shaft out of the panel, or a yoke on a column.</summary>
public enum ControlKind { Stick, PanelYoke, ColumnYoke }

/// <summary>Everything Cockpit.cs needs to put one cockpit together.</summary>
public class CockpitParts
{
    public MeshData Body = new MeshData(), Glass = new MeshData();
    /// <summary>Round instruments with needles; without them the displays show everything.</summary>
    public bool Dials, Propeller, Holographic;
    public ControlKind Control;
    public MeshData Stick, Wheel;
    public Vector3 StickPivot, WheelHub;
    public MeshData Throttle;
    public readonly List<Vector3> ThrottlePivots = new List<Vector3>();
    /// <summary>The throttle is a knob that slides out of the panel, not a lever.</summary>
    public bool Plunger;
    /// <summary>For the shader: middle of the cabin, top of the glare shield, its curvature, how much sky light comes in.</summary>
    public Vector4 Shield;
    public Vector3 ShadowCentre = new Vector3(0, -0.25f, 0.15f);
    public float ShadowExtent = 1.35f;
}

/// <summary>The cockpits of the aircraft. Each is built around the pilot's eyes; in the two jets the pilot sits on the left.</summary>
public static partial class CockpitGeometry
{
    static readonly Color32 Cream = new Color32(196, 184, 160, Leather), Tan = new Color32(150, 126, 96, Leather);
    static readonly Color32 Headliner = new Color32(176, 174, 166, Fabric), DarkPanel = new Color32(52, 54, 58, Powder);
    static readonly Color32 BoeingBrown = new Color32(118, 108, 96, Powder), Sheepskin = new Color32(202, 196, 178, Fabric);
    static readonly Color32 Carbon = new Color32(34, 36, 40, Powder), Gunmetal = new Color32(92, 98, 108, Gloss);
    static readonly Color32 Cyan = new Color32(60, 220, 255, Glow), Amber = new Color32(255, 170, 50, Glow), GreenLight = new Color32(80, 255, 120, Glow);
    static readonly Color32 KnobGrey = new Color32(188, 188, 182, Plastic);

    /// <summary>The same colour for a part outside the cabin, which the sun always reaches.</summary>
    static Color32 Out(Color32 c) => new Color32(c.r, c.g, c.b, (byte)(c.a | 32));

    public static CockpitParts Build(CockpitStyle style)
    {
        switch (style)
        {
            case CockpitStyle.Jet: return JetCockpit();
            case CockpitStyle.Airliner: return AirlinerCockpit();
            case CockpitStyle.Fighter: return FighterCockpit();
            default: return PropellerCockpit();
        }
    }

    static CockpitParts Begin(float centre, float halfWidth, float open)
    {
        cx = centre;
        HalfWidth = halfWidth;
        return new CockpitParts { Shield = new Vector4(centre, -0.300f, 0.05f / (halfWidth * halfWidth), open) };
    }

    // ---------------------------------------------------------------- shared parts

    static void Sheet(MeshData m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color) =>
        m.Quad(a, b, c, d, Vector3.Cross(b - a, d - a).normalized, color);

    static void Box(MeshData m, Vector3 centre, Vector3 size, Color32 color) =>
        m.RoundedBox(centre, size, Mathf.Min(0.012f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.3f), color);

    static void Post(MeshData m, Vector3 a, Vector3 b, float radius, Color32 color) => m.Tube(new[] { a, b }, radius, color, 12);

    /// <summary>A window between four corners, given around the pane.</summary>
    static void Pane(MeshData glass, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        const int n = 7;
        var normal = Vector3.Cross(b - a, d - a).normalized;
        var color = new Color32(255, 255, 255, Glass);
        int first = glass.Vertices.Count;
        float width = (b - a).magnitude, height = (d - a).magnitude;
        for (int r = 0; r < n; r++)
            for (int k = 0; k < n; k++)
            {
                float u = k / (n - 1f), v = r / (n - 1f);
                glass.Vertex(Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, c, u), v), normal, color, new Vector2(u * width + a.x, v * height + a.z));
            }
        glass.JoinGrid(first, n, n);
    }

    /// <summary>A screen in its bezel on the panel.</summary>
    static void Display(MeshData m, Vector3 centre, float width, float height, byte material, Vector2 uvMin, Vector2 uvMax)
    {
        m.RoundedBox(centre - new Vector3(0, 0, 0.004f), new Vector3(width + 0.026f, height + 0.026f, 0.02f), 0.005f, Black);
        m.Picture(centre - new Vector3(0, 0, 0.0145f), width, height, uvMin, uvMax, new Color32(255, 255, 255, material));
        for (int i = 0; i < 5; i++)
            m.RoundedBox(centre + new Vector3((i - 2) * width * 0.2f, -height / 2 - 0.006f, -0.0145f), new Vector3(0.014f, 0.006f, 0.004f), 0.0015f, new Color32(58, 58, 61, Plastic));
    }

    static void FlightDisplay(MeshData m, Vector3 centre, float height) =>
        Display(m, centre, height * 1.3f, height, Pfd, new Vector2(-1.3f, -1), new Vector2(1.3f, 1));

    static void MapDisplay(MeshData m, Vector3 centre, float width, float height) =>
        Display(m, centre, width, height, Map, Vector2.zero, Vector2.one);

    static void EngineDisplay(MeshData m, Vector3 centre, float width, float height, int engines) =>
        Display(m, centre, width, height, Eicas, Vector2.zero, new Vector2(engines, engines * height / width));

    /// <summary>A seat: cushion, back with its shell, and head rest. The back stands at the given z and faces forward.</summary>
    static void Seat(MeshData m, float x, float z, Color32 cover, float width = 0.46f, bool headRest = true)
    {
        Box(m, new Vector3(x, -0.80f, z + 0.20f), new Vector3(width, 0.13f, 0.46f), cover);
        Box(m, new Vector3(x, -0.86f, z + 0.18f), new Vector3(width * 0.7f, 0.12f, 0.36f), Black);
        Box(m, new Vector3(x, -0.47f, z - 0.05f), new Vector3(width * 0.96f, 0.62f, 0.10f), cover);
        Box(m, new Vector3(x, -0.47f, z - 0.105f), new Vector3(width * 0.90f, 0.56f, 0.02f), Black);
        // Your own seat has no head rest: your head is there, and it would hide the cabin behind you.
        if (!headRest) return;
        foreach (int side in new[] { -1, 1 })
            Post(m, new Vector3(x + side * 0.05f, -0.18f, z - 0.05f), new Vector3(x + side * 0.05f, -0.10f, z - 0.05f), 0.006f, Steel);
        Box(m, new Vector3(x, -0.04f, z - 0.05f), new Vector3(Mathf.Min(0.25f, width), 0.17f, 0.09f), cover);
    }

    static void Append(MeshData m, MeshData part, Vector3 offset)
    {
        int first = m.Vertices.Count;
        for (int i = 0; i < part.Vertices.Count; i++) m.Vertex(part.Vertices[i] + offset, part.Normals[i], part.Colors[i], part.UVs[i]);
        foreach (int t in part.Triangles) m.Triangles.Add(first + t);
    }

    /// <summary>A field of small switches and lights, as on an overhead panel, spanned by two steps.</summary>
    static void SwitchField(MeshData m, Vector3 corner, Vector3 stepA, Vector3 stepB, int countA, int countB, Vector3 outward)
    {
        var kinds = new[] { Black, Steel, Black, KnobGrey, Steel, Amber, Black, Steel, Black, GreenLight, Steel, Black, KnobGrey, Steel, new Color32(235, 235, 225, Glow), Black, Steel };
        for (int a = 0; a < countA; a++)
            for (int b = 0; b < countB; b++)
            {
                var at = corner + stepA * a + stepB * b;
                var kind = kinds[(a * 7 + b * 13 + a * b) % kinds.Length];
                if (kind.a == Metal) m.Lathe(at, outward, Steel, 8, new Vector2(0.004f, 0), new Vector2(0.0028f, 0.016f), new Vector2(0, 0.017f));
                else m.RoundedBox(at + outward * 0.003f, new Vector3(0.011f, 0.011f, 0.011f), 0.002f, kind);
            }
    }

    /// <summary>The yoke on its shaft out of the panel of a light aircraft.</summary>
    static MeshData PanelYoke()
    {
        var m = new MeshData();
        m.Tube(new[] { new Vector3(0, 0, 0.06f), new Vector3(0, 0, -0.25f) }, 0.011f, Steel, 14);
        m.RoundedBox(new Vector3(0, 0, -0.255f), new Vector3(0.08f, 0.05f, 0.03f), 0.008f, Black);
        foreach (int side in new[] { -1, 1 })
            m.Tube(new[] { new Vector3(side * 0.03f, 0, -0.255f), new Vector3(side * 0.13f, -0.012f, -0.255f), new Vector3(side * 0.155f, 0.02f, -0.258f),
                new Vector3(side * 0.155f, 0.105f, -0.265f) }, 0.014f, Black, 12);
        return m;
    }

    static MeshData Column()
    {
        var m = new MeshData();
        m.Lathe(Vector3.zero, Vector3.up, BlackLeather, 20, new Vector2(0.07f, -0.03f), new Vector2(0.05f, 0.02f), new Vector2(0.03f, 0.05f));
        m.Tube(new[] { Vector3.zero, new Vector3(0, 0.20f, -0.01f), new Vector3(0, 0.36f, -0.05f) }, 0.022f, Black, 14);
        return m;
    }

    /// <summary>The wheel of a yoke, around its hub.</summary>
    static MeshData YokeWheel(float size)
    {
        var m = new MeshData();
        m.RoundedBox(Vector3.zero, new Vector3(0.09f, 0.06f, 0.04f) * size, 0.01f, Black);
        m.RoundedBox(new Vector3(0, 0, -0.021f * size), new Vector3(0.05f, 0.03f, 0.004f) * size, 0.001f, Steel);
        foreach (int side in new[] { -1, 1 })
            m.Tube(new[] { new Vector3(side * 0.03f, 0, 0) * size, new Vector3(side * 0.11f, -0.015f, 0) * size, new Vector3(side * 0.15f, 0.02f, 0) * size,
                new Vector3(side * 0.155f, 0.11f, -0.01f) * size }, 0.015f * size, Black, 12);
        return m;
    }

    static MeshData ThrustLever()
    {
        var m = new MeshData();
        m.Tube(new[] { Vector3.zero, new Vector3(0, 0.105f, 0) }, 0.005f, Steel, 10);
        m.RoundedBox(new Vector3(0, 0.115f, 0), new Vector3(0.028f, 0.034f, 0.05f), 0.008f, KnobGrey);
        return m;
    }

    static MeshData PushKnob(Color32 color)
    {
        var m = new MeshData();
        m.Tube(new[] { new Vector3(0, 0, 0.06f), new Vector3(0, 0, -0.05f) }, 0.004f, Steel, 10);
        m.Lathe(new Vector3(0, 0, -0.05f), Vector3.back, color, 20, new Vector2(0.008f, 0), new Vector2(0.017f, 0.006f), new Vector2(0.018f, 0.018f),
            new Vector2(0.012f, 0.026f), new Vector2(0, 0.028f));
        return m;
    }

    /// <summary>Floor, walls up to the window sills, roof and the wall behind, for a cabin with two pilots.</summary>
    static void Room(MeshData m, float left, float right, float sill, float roof, float roofFront, float back, Color32 wall, Color32 ceiling)
    {
        float middle = (left + right) / 2, width = right - left;
        Box(m, new Vector3(middle, -0.94f, (1.0f + back) / 2), new Vector3(width + 0.06f, 0.04f, 1.0f - back), Carpet);
        foreach (float x in new[] { left, right })
        {
            float inward = x < middle ? 1 : -1;
            Box(m, new Vector3(x - inward * 0.015f, (sill - 0.92f) / 2, (0.72f + back) / 2), new Vector3(0.03f, sill + 0.92f, 0.72f - back), wall);
            Box(m, new Vector3(x + inward * 0.02f, sill - 0.008f, (0.72f + back) / 2), new Vector3(0.07f, 0.034f, 0.72f - back), BlackLeather);
            Box(m, new Vector3(x + inward * 0.035f, -0.52f, -0.02f), new Vector3(0.05f, 0.05f, 0.42f), BlackLeather); // arm rest
        }
        Sheet(m, new Vector3(left, roof, roofFront), new Vector3(right, roof, roofFront), new Vector3(right, roof, back), new Vector3(left, roof, back), ceiling);
        Sheet(m, new Vector3(left, -0.92f, back), new Vector3(right, -0.92f, back), new Vector3(right, roof, back), new Vector3(left, roof, back), wall);
    }

    /// <summary>Windscreen in two panes around a middle post, side windows between the given posts, and wall from the last post to the back.</summary>
    static void Windows(CockpitParts parts, float left, float right, float sill, float roof, float topZ, float back, float[] posts, Color32 frame)
    {
        MeshData m = parts.Body, glass = parts.Glass;
        float middle = (left + right) / 2;
        const float lean = 0.05f, radius = 0.022f;
        Vector3 Low(float x, float z) => new Vector3(x, sill, z);
        Vector3 High(float x, float z) => new Vector3(x + (x < middle - 0.01f ? lean : x > middle + 0.01f ? -lean : 0), roof, z);

        Post(m, Low(middle, 1.0f), High(middle, topZ), radius, frame);
        m.Tube(new[] { High(left, topZ), High(middle, topZ), High(right, topZ) }, radius, frame, 12);
        foreach (float x in new[] { left, right })
        {
            Post(m, Low(x, 0.88f), High(x, topZ), radius, frame);
            Pane(glass, Low(x, 0.88f), Low(middle, 1.0f), High(middle, topZ), High(x, topZ));
            float before = 0.88f, beforeTop = topZ;
            foreach (float z in posts)
            {
                Post(m, Low(x, z), High(x, z), radius, frame);
                Pane(glass, Low(x, before), Low(x, z), High(x, z), High(x, beforeTop));
                before = beforeTop = z;
            }
            m.Tube(new[] { High(x, topZ), High(x, before) }, radius, frame, 12);
            Sheet(m, Low(x, before), Low(x, back), High(x, back), High(x, before), frame);
        }
    }

    // ---------------------------------------------------------------- the light aircraft

    static CockpitParts PropellerCockpit()
    {
        var parts = Begin(0, 0.54f, 0.8f);
        var m = parts.Body;
        parts.Dials = parts.Propeller = true;
        Panel(m);
        GlareShield(m);
        Instruments(m);
        Radios(m);
        Switches(m);
        Cabin(m, WallGrey, false);

        // High wing: a roof with the wing on it, posts beside the windscreen and behind the doors, struts down to the fuselage.
        const float roof = 0.42f, front = 0.52f;
        Sheet(m, new Vector3(-0.56f, roof, front), new Vector3(0.56f, roof, front), new Vector3(0.56f, roof, -1.0f), new Vector3(-0.56f, roof, -1.0f), Headliner);
        m.Tube(new[] { new Vector3(-0.53f, roof, front), new Vector3(0.53f, roof, front) }, 0.024f, Frame, 12);
        foreach (int side in new[] { -1, 1 })
        {
            Post(m, new Vector3(side * 0.575f, SillY, 0.80f), new Vector3(side * 0.53f, roof, front), 0.018f, Frame);
            Post(m, new Vector3(side * 0.58f, SillY, -0.40f), new Vector3(side * 0.56f, roof, -0.40f), 0.024f, Frame);
            m.Tube(new[] { new Vector3(side * 0.53f, roof, front), new Vector3(side * 0.56f, roof, -1.0f) }, 0.022f, Frame, 12);
            Pane(parts.Glass, new Vector3(side * 0.58f, SillY, 0.80f), new Vector3(side * 0.58f, SillY, -0.40f), new Vector3(side * 0.56f, roof, -0.40f), new Vector3(side * 0.53f, roof, front));
            Pane(parts.Glass, new Vector3(side * 0.58f, SillY, -0.40f), new Vector3(side * 0.58f, SillY, -1.0f), new Vector3(side * 0.56f, roof, -1.0f), new Vector3(side * 0.56f, roof, -0.40f));
            Post(m, new Vector3(side * 0.58f, SillY, -1.0f), new Vector3(side * 0.56f, roof, -1.0f), 0.03f, Frame);
            Wing(m, side, 0.50f, 0.56f, 0.55f, White, Red);
            Post(m, new Vector3(side * 0.60f, -0.86f, 0.10f), new Vector3(side * 2.35f, 0.46f, 0.02f), 0.035f, Out(White));
        }
        Pane(parts.Glass, new Vector3(-0.575f, -0.30f, 1.0f), new Vector3(0.575f, -0.30f, 1.0f), new Vector3(0.53f, roof, front), new Vector3(-0.53f, roof, front));
        Cowling(m, White);

        // Behind you: your seat, the rear bench and the baggage wall with its window.
        Seat(m, 0, -0.20f, Tan, 0.44f, false);
        Box(m, new Vector3(0, -0.80f, -0.74f), new Vector3(1.06f, 0.14f, 0.40f), Tan);
        Box(m, new Vector3(0, -0.50f, -0.93f), new Vector3(1.06f, 0.56f, 0.10f), Tan);
        Sheet(m, new Vector3(-0.58f, -0.92f, -1.0f), new Vector3(0.58f, -0.92f, -1.0f), new Vector3(0.58f, -0.16f, -1.0f), new Vector3(-0.58f, -0.16f, -1.0f), WallGrey);
        Pane(parts.Glass, new Vector3(-0.58f, -0.16f, -1.0f), new Vector3(0.58f, -0.16f, -1.0f), new Vector3(0.56f, roof, -1.0f), new Vector3(-0.56f, roof, -1.0f));

        parts.Control = ControlKind.PanelYoke;
        parts.Stick = PanelYoke();
        parts.StickPivot = new Vector3(0, -0.635f, PanelZ);
        parts.Plunger = true;
        parts.Throttle = PushKnob(Black);
        parts.ThrottlePivots.Add(new Vector3(0.205f, -0.70f, PanelZ));
        Append(m, PushKnob(new Color32(176, 26, 22, Plastic)), new Vector3(0.265f, -0.70f, PanelZ)); // mixture
        return parts;
    }

    // ---------------------------------------------------------------- the private jet

    static CockpitParts JetCockpit()
    {
        const float middle = 0.42f, left = -0.40f, right = 1.24f, sill = -0.30f, roof = 0.38f, front = 0.64f, back = -1.05f;
        var parts = Begin(middle, 0.80f, 0.55f);
        parts.ShadowCentre = new Vector3(middle, -0.25f, 0.05f);
        parts.ShadowExtent = 1.7f;
        var m = parts.Body;
        Panel(m);
        GlareShield(m);
        // Three large screens: a flight display for each pilot and the map between them; the engines below.
        FlightDisplay(m, new Vector3(0, -0.475f, PanelZ), 0.205f);
        MapDisplay(m, new Vector3(middle, -0.475f, PanelZ), 0.27f, 0.205f);
        FlightDisplay(m, new Vector3(2 * middle, -0.475f, PanelZ), 0.205f);
        EngineDisplay(m, new Vector3(middle, -0.68f, PanelZ), 0.20f, 0.10f, 2);
        Gauge(m, new Vector3(0.215f, -0.67f, PanelZ), SmallDialRadius, -1); // standby horizon
        Label(m, new Vector3(0.215f, -0.74f, PanelZ - 0.001f), 0.088f, 0.024f, 14, Print);
        for (int i = 0; i < 2; i++)
        {
            var c = new Vector3(i == 0 ? -0.20f : 1.04f, -0.67f, PanelZ - 0.006f);
            m.RoundedBox(c, new Vector3(0.140f, 0.076f, 0.018f), 0.004f, Black);
            Label(m, c + new Vector3(-0.016f, 0, -0.0093f), 0.092f, 0.066f, 8 + i, new Color32(255, 255, 255, Lit));
            Knob(m, c + new Vector3(0.052f, -0.012f, -0.009f), 0.0095f);
        }

        Room(m, left, right, sill, roof, front, back, Cream, Headliner);
        Windows(parts, left, right, sill, roof, front, back, new[] { 0.30f, -0.40f }, DarkPanel);
        // Pedestal with the two thrust levers
        Box(m, new Vector3(middle, -0.80f, 0.29f), new Vector3(0.24f, 0.28f, 0.46f), DarkPanel);
        Box(m, new Vector3(middle, -0.657f, 0.38f), new Vector3(0.20f, 0.012f, 0.22f), Black);
        SwitchField(m, new Vector3(middle - 0.08f, -0.657f, 0.10f), new Vector3(0.032f, 0, 0), new Vector3(0, 0, 0.03f), 6, 4, Vector3.up);
        parts.Throttle = ThrustLever();
        foreach (int side in new[] { -1, 1 }) parts.ThrottlePivots.Add(new Vector3(middle + side * 0.022f, -0.66f, 0.40f));
        // Overhead panel
        Box(m, new Vector3(middle, roof - 0.02f, 0.30f), new Vector3(0.34f, 0.03f, 0.40f), DarkPanel);
        SwitchField(m, new Vector3(middle - 0.13f, roof - 0.035f, 0.14f), new Vector3(0.037f, 0, 0), new Vector3(0, 0, 0.045f), 8, 8, Vector3.down);

        // Seats, and behind them the wall to the cabin with its open door: the first armchairs are in view.
        Seat(m, 0, -0.20f, Cream, 0.46f, false);
        Seat(m, 2 * middle, -0.20f, Cream);
        Box(m, new Vector3(middle, -0.30f, back + 0.02f), new Vector3(0.56f, 1.24f, 0.03f), new Color32(40, 34, 30, Matte));
        Seat(m, middle - 0.14f, back + 0.18f, Cream, 0.24f);
        Seat(m, middle + 0.14f, back + 0.18f, Cream, 0.24f);
        Box(m, new Vector3(middle, 0.02f, back + 0.05f), new Vector3(0.62f, 0.04f, 0.04f), new Color32(120, 78, 44, Gloss)); // wood trim

        // The nose, seen over the glare shield when you lean forward
        m.Lathe(new Vector3(middle, -0.96f, 1.0f), Vector3.forward, Out(White), 40, new Vector2(0.64f, 0), new Vector2(0.60f, 0.45f),
            new Vector2(0.48f, 0.95f), new Vector2(0.30f, 1.40f), new Vector2(0.12f, 1.70f), new Vector2(0, 1.78f));

        parts.Control = ControlKind.ColumnYoke;
        parts.Stick = Column();
        parts.Wheel = YokeWheel(1);
        parts.StickPivot = new Vector3(0, -0.92f, 0.52f);
        parts.WheelHub = new Vector3(0, 0.36f, -0.06f);
        Append(m, Column(), new Vector3(2 * middle, -0.92f, 0.52f));
        Append(m, YokeWheel(1), new Vector3(2 * middle, -0.56f, 0.46f));
        return parts;
    }

    // ---------------------------------------------------------------- the airliner

    static CockpitParts AirlinerCockpit()
    {
        const float middle = 0.53f, left = -0.50f, right = 1.56f, sill = -0.30f, roof = 0.42f, front = 0.68f, back = -1.5f;
        var parts = Begin(middle, 1.02f, 0.5f);
        parts.ShadowCentre = new Vector3(middle, -0.25f, -0.1f);
        parts.ShadowExtent = 2.1f;
        var m = parts.Body;
        Panel(m);
        GlareShield(m);
        // For each pilot a flight display outside and a navigation display inside; the engines in the middle.
        foreach (int seat in new[] { -1, 1 })
        {
            float x = middle + seat * middle;
            FlightDisplay(m, new Vector3(x + seat * 0.135f, -0.50f, PanelZ), 0.185f);
            MapDisplay(m, new Vector3(x - seat * 0.125f, -0.50f, PanelZ), 0.215f, 0.185f);
            m.RoundedBox(new Vector3(x - seat * 0.02f, -0.68f, PanelZ - 0.006f), new Vector3(0.140f, 0.076f, 0.018f), 0.004f, Black);
            Label(m, new Vector3(x - seat * 0.02f - 0.016f, -0.68f, PanelZ - 0.0153f), 0.092f, 0.066f, seat < 0 ? 8 : 9, new Color32(255, 255, 255, Lit));
        }
        EngineDisplay(m, new Vector3(middle, -0.50f, PanelZ), 0.235f, 0.185f, 4);
        EngineDisplay(m, new Vector3(middle, -0.70f, PanelZ), 0.235f, 0.12f, 4);
        Gauge(m, new Vector3(middle - 0.19f, -0.67f, PanelZ), SmallDialRadius, -1); // standby horizon
        // Landing gear lever
        m.RoundedBox(new Vector3(middle + 0.20f, -0.68f, PanelZ - 0.004f), new Vector3(0.05f, 0.16f, 0.012f), 0.004f, Black);
        Post(m, new Vector3(middle + 0.20f, -0.65f, PanelZ - 0.01f), new Vector3(middle + 0.20f, -0.69f, PanelZ - 0.08f), 0.006f, Steel);
        m.Lathe(new Vector3(middle + 0.20f, -0.69f, PanelZ - 0.075f), Vector3.right, KnobGrey, 18, new Vector2(0.02f, -0.012f), new Vector2(0.024f, 0), new Vector2(0.02f, 0.012f));
        // Autopilot panel in the face of the glare shield
        m.RoundedBox(new Vector3(middle, -0.305f, 0.572f), new Vector3(0.66f, 0.044f, 0.03f), 0.006f, Black);
        m.Picture(new Vector3(middle, -0.300f, 0.5565f), 0.62f, 0.026f, Vector2.zero, Vector2.one, new Color32(255, 255, 255, Mcp));
        for (int i = 0; i < 6; i++) Knob(m, new Vector3(middle - 0.275f + i * 0.11f, -0.320f, 0.557f), 0.006f);

        Room(m, left, right, sill, roof, front, back, BoeingBrown, BoeingBrown);
        Windows(parts, left, right, sill, roof, front, back, new[] { 0.36f, -0.12f, -0.62f }, BoeingBrown);
        // Pedestal with four thrust levers, speed brake and flaps
        Box(m, new Vector3(middle, -0.80f, 0.22f), new Vector3(0.40f, 0.28f, 0.62f), BoeingBrown);
        Box(m, new Vector3(middle, -0.657f, 0.36f), new Vector3(0.34f, 0.012f, 0.26f), Black);
        parts.Throttle = ThrustLever();
        for (int i = 0; i < 4; i++) parts.ThrottlePivots.Add(new Vector3(middle + (i - 1.5f) * 0.036f, -0.66f, 0.40f));
        Append(m, ThrustLever(), new Vector3(middle - 0.13f, -0.66f, 0.34f));
        Append(m, ThrustLever(), new Vector3(middle + 0.13f, -0.66f, 0.38f));
        SwitchField(m, new Vector3(middle - 0.15f, -0.657f, -0.05f), new Vector3(0.033f, 0, 0), new Vector3(0, 0, 0.032f), 10, 8, Vector3.up);
        // The overhead panel, full of switches and lights
        Box(m, new Vector3(middle, roof - 0.02f, 0.22f), new Vector3(0.74f, 0.03f, 0.82f), new Color32(70, 66, 60, Powder));
        SwitchField(m, new Vector3(middle - 0.34f, roof - 0.035f, -0.16f), new Vector3(0.04f, 0, 0), new Vector3(0, 0, 0.042f), 18, 19, Vector3.down);

        // Both pilots' seats with sheepskin covers, two observer seats and the door behind.
        Seat(m, 0, -0.20f, Sheepskin, 0.50f, false);
        Seat(m, 2 * middle, -0.20f, Sheepskin, 0.50f);
        Seat(m, middle, -0.95f, new Color32(70, 76, 96, Fabric));
        Seat(m, right - 0.36f, -1.15f, new Color32(70, 76, 96, Fabric));
        Box(m, new Vector3(middle, -0.26f, back + 0.02f), new Vector3(0.62f, 1.30f, 0.03f), new Color32(96, 90, 82, Powder));
        m.Lathe(new Vector3(middle + 0.24f, -0.30f, back + 0.04f), Vector3.forward, Steel, 14, new Vector2(0.02f, 0), new Vector2(0.02f, 0.03f), new Vector2(0, 0.035f));
        // Circuit breakers on the wall behind the first officer
        SwitchField(m, new Vector3(right - 0.03f, -0.20f, -1.40f), new Vector3(0, 0, 0.035f), new Vector3(0, 0.035f, 0), 14, 12, Vector3.left);

        parts.Control = ControlKind.ColumnYoke;
        parts.Stick = Column();
        parts.Wheel = YokeWheel(1.15f);
        parts.StickPivot = new Vector3(0, -0.92f, 0.50f);
        parts.WheelHub = new Vector3(0, 0.36f, -0.06f);
        Append(m, Column(), new Vector3(2 * middle, -0.92f, 0.50f));
        Append(m, YokeWheel(1.15f), new Vector3(2 * middle, -0.56f, 0.44f));
        return parts;
    }

    // ---------------------------------------------------------------- the star fighter

    static CockpitParts FighterCockpit()
    {
        var parts = Begin(0, 0.54f, 1);
        var m = parts.Body;
        parts.Holographic = true;
        Panel(m);
        GlareShield(m);
        FlightDisplay(m, new Vector3(0, -0.50f, PanelZ), 0.24f);
        MapDisplay(m, new Vector3(-0.345f, -0.49f, PanelZ), 0.21f, 0.19f);
        EngineDisplay(m, new Vector3(0.345f, -0.49f, PanelZ), 0.21f, 0.19f, 2);
        SwitchField(m, new Vector3(-0.42f, -0.68f, PanelZ), new Vector3(0.04f, 0, 0), new Vector3(0, -0.04f, 0), 22, 3, Vector3.back);
        Cabin(m, Carbon, true);
        CanopyFrame(m);
        parts.Glass = Canopy(-0.97f);

        // Light strips along the sills and under the shield; consoles at both sides
        foreach (int side in new[] { -1, 1 })
        {
            m.RoundedBox(new Vector3(side * 0.523f, SillY - 0.03f, -0.05f), new Vector3(0.004f, 0.008f, 1.30f), 0.001f, Cyan);
            Box(m, new Vector3(side * 0.47f, -0.62f, 0.05f), new Vector3(0.17f, 0.24f, 1.10f), Carbon);
            SwitchField(m, new Vector3(side * 0.47f - 0.05f, -0.50f, -0.30f), new Vector3(0.033f, 0, 0), new Vector3(0, 0, 0.04f), 4, side < 0 ? 6 : 16, Vector3.up);
        }
        m.RoundedBox(new Vector3(0, -0.345f, 0.642f), new Vector3(0.96f, 0.004f, 0.004f), 0.001f, Cyan);

        // Behind you: the ejection seat with its tall head box, the deck under the canopy and the hump of the engines.
        Seat(m, 0, -0.20f, new Color32(48, 50, 54, Fabric), 0.42f, false);
        Box(m, new Vector3(0, 0.16f, -0.40f), new Vector3(0.30f, 0.22f, 0.12f), Carbon);
        foreach (int side in new[] { -1, 1 })
            Post(m, new Vector3(side * 0.06f, 0.27f, -0.39f), new Vector3(side * 0.06f, 0.33f, -0.39f), 0.012f, new Color32(230, 190, 30, Plastic));
        Box(m, new Vector3(0, SillY - 0.02f, -0.72f), new Vector3(1.10f, 0.05f, 0.70f), Carbon);
        m.Lathe(new Vector3(0, SillY - 0.05f, -0.42f), Vector3.back, Carbon, 24, new Vector2(0.30f, 0), new Vector2(0.27f, 0.30f), new Vector2(0.16f, 0.52f), new Vector2(0, 0.56f));
        m.RoundedBox(new Vector3(0, SillY + 0.01f, -0.50f), new Vector3(0.50f, 0.004f, 0.006f), 0.001f, Cyan);

        // Outside: a long pointed nose and the wings with their red tips
        m.Lathe(new Vector3(0, -0.83f, 0.86f), Vector3.forward, Out(Gunmetal), 40, new Vector2(0.52f, 0), new Vector2(0.47f, 0.6f),
            new Vector2(0.36f, 1.4f), new Vector2(0.22f, 2.2f), new Vector2(0.08f, 3.0f), new Vector2(0, 3.3f));
        foreach (int side in new[] { -1, 1 }) Wing(m, side, -0.80f, 0.60f, 0.30f, Gunmetal, Red);

        parts.Control = ControlKind.Stick;
        parts.Stick = Stick();
        parts.StickPivot = StickPivot;
        parts.Throttle = Throttle();
        parts.ThrottlePivots.Add(ThrottlePivot);
        return parts;
    }
}
