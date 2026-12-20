using System.Collections.Generic;
using UnityEngine;

/// <summary>Draws flight data, landmark markers and messages.</summary>
public class Hud : MonoBehaviour
{
    [System.NonSerialized] public string Title = "", Message = "", Warning = "", PlacesName = "";
    [System.NonSerialized] public bool ShowHelp = true, ShowFlight, Compact;
    /// <summary>The head-up display: horizon, pitch ladder, bank, altitude and throttle.</summary>
    [System.NonSerialized] public bool ShowAttitude = true;
    /// <summary>How white the whole screen is, 0 to 1: the flash of a jump through hyperspace.</summary>
    [System.NonSerialized] public float Flash;
    /// <summary>The screen for choosing a country: the one under the pointer and whether there is a map of it.</summary>
    [System.NonSerialized] public string Country = "";
    [System.NonSerialized] public bool ShowGlobe, CountryOffered, Aim;
    /// <summary>The map of a country, while it is on screen; it draws its own names and markers.</summary>
    [System.NonSerialized] public CountryMap Map;
    /// <summary>The hangar, while it is on screen.</summary>
    [System.NonSerialized] public Hangar Hangar;
    [System.NonSerialized] public float GroundClearance;
    [System.NonSerialized] public Camera View;
    [System.NonSerialized] public Vector3 MapOrigin;
    public FlightModel Flight;
    public List<Landmark> Landmarks;
    public Landmark Target;

    static readonly string[] Compass = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
    static readonly Color Found = new Color(0.55f, 0.95f, 0.6f), Accent = new Color(1, 0.78f, 0.35f);

    const string Help =
        "S / W  or  ↓ / ↑\tNose up / down\n" +
        "A / D  or  ← / →\tBank left / right\n" +
        "Q / E\tRudder\n" +
        "Shift / Ctrl\tThrottle up / down\n" +
        "Space\tBoost\n" +
        "Mouse\tLook around\n" +
        "V\tCockpit on / off\n" +
        "U\tHead-up display on / off\n" +
        "I\tCall Villám, the flying hero\n" +
        "1  2  3\tInterlaken, Aletsch, Zermatt\n" +
        "4\tBudakeszi, Hungary\n" +
        "5\tJános-hegy lookout tower\n" +
        "6\tÉvi háza, Budakeszi\n" +
        "7\tBudapest airport, on the runway\n" +
        "R\tRestart here\n" +
        "Esc\tPause and quit\n" +
        "Esc, then G\tBack to the globe\n" +
        "H\tHyperspace: to Mars and back (Star Fighter)\n" +
        "F1\tHide this help";

    GUIStyle style;
    float width;

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        style ??= new GUIStyle { richText = false, wordWrap = false };

        // Lay out for a height of 1080 whatever the window size.
        float scale = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        width = Screen.width / scale;

        if (ShowFlight)
        {
            if (ShowAttitude) DrawAttitude();
            DrawMarkers(scale);
            DrawFlight();
            if (ShowHelp) DrawHelp();
        }
        if (ShowGlobe) DrawGlobe();
        if (Map != null) Map.Draw(this, width, scale);
        if (Hangar != null) Hangar.Draw(this, width, scale);
        if (Title != "") Label(new Rect(0, 380, width, 80), Title, 60, Color.white, TextAnchor.MiddleCenter);
        if (Message != "") Label(new Rect(0, 465, width, 90), Message, 28, Color.white, TextAnchor.UpperCenter);
        if (Warning != "") Label(new Rect(0, 250, width, 50), Warning, 34, new Color(1, 0.45f, 0.35f), TextAnchor.MiddleCenter);
        if (Flash > 0) Fill(new Rect(0, 0, width, 1080), new Color(1, 1, 1, Flash));
    }

    void DrawFlight()
    {
        string speed = $"{Flight.Speed * 3.6f:0}", altitude = $"{Flight.Position.y:0}";
        // Faster than sound, the Mach number says more.
        if (Flight.Speed > Aircraft.Mach * 1.5f) speed = $"Mach {Flight.Speed / Aircraft.Mach:0.0}  ·  {speed}";
        string clearance = $"{Mathf.Max(GroundClearance, 0):0}", throttle = $"{Flight.Throttle * 100:0}";
        if (Compact)
        {
            // The instruments show most of this, so keep it out of their way.
            var line = new Rect(width / 2 - 290, 88, 580, 34);
            Panel(line);
            Label(line, $"{speed} km/h   ·   {altitude} m   ·   {clearance} m above ground   ·   {throttle} %", 20, Color.white, TextAnchor.MiddleCenter);
        }
        else
        {
            Panel(new Rect(30, 900, 580, 150));
            Value(50, "SPEED", speed, "km/h");
            Value(185, "ALTITUDE", altitude, "m");
            Value(320, "ABOVE GROUND", clearance, "m");
            Value(480, "THROTTLE", throttle, "%");
        }

        var top = new Rect(width / 2 - 90, 24, 180, 56);
        int degrees = Mathf.RoundToInt(Flight.Heading) % 360;
        Panel(top);
        Label(top, $"{degrees:000}°  {Compass[Mathf.RoundToInt(Flight.Heading / 45) % 8]}", 30, Color.white, TextAnchor.MiddleCenter);

        int visited = 0;
        foreach (var landmark in Landmarks) if (landmark.Visited) visited++;
        Panel(new Rect(width - 390, 24, 360, 100));
        Label(new Rect(width - 370, 32, 320, 40), $"{PlacesName}  {visited} / {Landmarks.Count}", 28, Color.white, TextAnchor.MiddleLeft);
        if (Target == null) return;
        var offset = Target.Position - (Flight.Position + MapOrigin);
        float bearing = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
        float turn = Mathf.DeltaAngle(Flight.Heading, bearing);
        string arrow = Mathf.Abs(turn) < 8 ? "↑" : turn > 0 ? "→" : "←";
        offset.y = 0;
        Label(new Rect(width - 370, 74, 330, 40), $"{arrow}  {Target.Name}  {offset.magnitude / 1000:0.0} km", 24, Accent, TextAnchor.MiddleLeft);
    }

    /// <summary>
    /// The horizon and the pitch ladder turn with the bank and slide with the pitch, around the fixed
    /// aircraft symbol in the middle. They show where the aircraft points, not where you look.
    /// </summary>
    void DrawAttitude()
    {
        var basis = GUI.matrix;
        var centre = new Vector2(width / 2, 540);
        // One degree of pitch covers as much of the screen as one degree of the view.
        float perDegree = 540 / Mathf.Tan(View.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Tan(Mathf.Deg2Rad);
        float pitch = Mathf.Asin(Mathf.Clamp(Flight.Forward.y, -1, 1)) * Mathf.Rad2Deg;
        float bank = Flight.Bank;
        void Turn(float degrees) => GUI.matrix = basis
            * Matrix4x4.TRS(centre, Quaternion.Euler(0, 0, degrees), Vector3.one) * Matrix4x4.Translate(-centre);

        // Banking to the right lifts the horizon on the right.
        Turn(-bank);
        Fill(new Rect(centre.x - 1500, centre.y + pitch * perDegree - 1, 3000, 2), Found);
        for (int angle = -90; angle <= 90; angle += 5)
        {
            if (angle == 0 || Mathf.Abs(angle - pitch) > 24) continue;
            float y = centre.y + (pitch - angle) * perDegree, length = angle % 10 == 0 ? 46 : 16;
            Fill(new Rect(centre.x - 80 - length, y - 1, length, 2), Found);
            Fill(new Rect(centre.x + 80, y - 1, length, 2), Found);
            Label(new Rect(centre.x - 190, y - 11, 56, 22), angle.ToString(), 15, Found, TextAnchor.MiddleRight);
            Label(new Rect(centre.x + 134, y - 11, 56, 22), angle.ToString(), 15, Found, TextAnchor.MiddleLeft);
        }

        // Bank scale: an arc with marks at 10, 20, 30, 45 and 60 degrees, and a pointer that stays upright.
        const float radius = 150;
        for (int mark = -60; mark <= 60; mark += 2)
        {
            Turn(mark);
            Fill(new Rect(centre.x - 2.8f, centre.y - radius - 1, 5.6f, 2), Found);
            int size = Mathf.Abs(mark);
            if (size % 10 == 0 && (size <= 30 || size == 60) || size == 44) Fill(new Rect(centre.x - 1, centre.y - radius - (mark == 0 ? 16 : 10), 2, mark == 0 ? 16 : 10), Found);
        }
        Turn(-Mathf.Clamp(bank, -60, 60));
        for (int row = 0; row < 7; row++) Fill(new Rect(centre.x - row, centre.y - radius + 3 + row * 2, row * 2 + 1, 2), Found);
        GUI.matrix = basis;

        // The aircraft: wings and a dot.
        Fill(new Rect(centre.x - 70, centre.y - 1.5f, 44, 3), Accent);
        Fill(new Rect(centre.x + 26, centre.y - 1.5f, 44, 3), Accent);
        Fill(new Rect(centre.x - 26, centre.y - 1.5f, 3, 10), Accent);
        Fill(new Rect(centre.x + 23, centre.y - 1.5f, 3, 10), Accent);
        Fill(new Rect(centre.x - 3, centre.y - 3, 6, 6), Accent);

        // Heading: a mark every 5 degrees along the top edge, longer at every 30, sliding under a pointer.
        const float perHeading = 8;
        for (int mark = 0; mark < 360; mark += 5)
        {
            float offset = Mathf.DeltaAngle(Flight.Heading, mark) * perHeading;
            if (Mathf.Abs(offset) > 300) continue;
            Fill(new Rect(centre.x + offset - 1, 0, 2, mark % 30 == 0 ? 14 : mark % 10 == 0 ? 9 : 5), Found);
        }
        for (int row = 0; row < 5; row++) Fill(new Rect(centre.x - 4 + row, 16 + row, 9 - row * 2, 1), Accent);

        // Altitude and throttle on the right, clear of the list of places.
        var faint = new Color(Found.r, Found.g, Found.b, 0.75f);
        float x = width - 200;
        Label(new Rect(x, 488, 96, 20), "ALT", 14, faint, TextAnchor.MiddleCenter);
        Frame(new Rect(x, 510, 96, 38), faint);
        Label(new Rect(x, 510, 72, 38), $"{Flight.Position.y / 1000:0.0}", 24, Found, TextAnchor.MiddleRight);
        Label(new Rect(x + 74, 522, 22, 22), "km", 12, faint, TextAnchor.MiddleLeft);
        Label(new Rect(x + 112, 410, 40, 20), "THR", 14, faint, TextAnchor.MiddleCenter);
        var bar = new Rect(x + 122, 434, 20, 190);
        Frame(bar, faint);
        float level = bar.height * Mathf.Clamp01(Flight.Throttle);
        Fill(new Rect(bar.x + 2, bar.yMax - level, bar.width - 4, level), Found);
        Label(new Rect(bar.xMax + 6, bar.yMax - level - 11, 60, 22), $"{Flight.Throttle * 100:0}%", 15, Found, TextAnchor.MiddleLeft);
    }

    static void Frame(Rect rect, Color color)
    {
        Fill(new Rect(rect.x, rect.y, rect.width, 2), color);
        Fill(new Rect(rect.x, rect.yMax - 2, rect.width, 2), color);
        Fill(new Rect(rect.x, rect.y, 2, rect.height), color);
        Fill(new Rect(rect.xMax - 2, rect.y, 2, rect.height), color);
    }

    void DrawGlobe()
    {
        var faint = new Color(1, 1, 1, 0.7f);
        Label(new Rect(0, 36, width, 60), "Choose a country", 46, Color.white, TextAnchor.MiddleCenter);
        Label(new Rect(0, 100, width, 30), "Drag to spin  ·  Scroll to zoom  ·  Click a highlighted country to fly there  ·  X to quit", 20, faint, TextAnchor.MiddleCenter);
        if (Aim)
        {
            Fill(new Rect(width / 2 - 12, 539, 24, 2), Color.white);
            Fill(new Rect(width / 2 - 1, 528, 2, 24), Color.white);
        }
        if (Country == "") return;
        Label(new Rect(0, 930, width, 56), Country, 40, CountryOffered ? Accent : Color.white, TextAnchor.MiddleCenter);
        string note = !CountryOffered ? "No flights here yet" : Aim ? "Enter to go there" : "Click to go there";
        Label(new Rect(0, 988, width, 30), note, 20, faint, TextAnchor.MiddleCenter);
    }

    void DrawMarkers(float scale)
    {
        foreach (var landmark in Landmarks)
        {
            if (!landmark.Visible) continue;
            var point = View.WorldToScreenPoint(landmark.Position - MapOrigin);
            if (point.z <= 0) continue;
            float x = point.x / scale, y = (Screen.height - point.y) / scale;
            float distance = point.z / 1000;
            var color = landmark.Visited ? Found : landmark == Target ? Accent : Color.white;
            color.a = Mathf.Lerp(1, 0.55f, distance / 60);
            Fill(new Rect(x - 1, y - 46, 2, 42), color);
            Label(new Rect(x - 150, y - 98, 300, 28), landmark.Name, 22, color, TextAnchor.MiddleCenter);
            Label(new Rect(x - 150, y - 72, 300, 24), $"{landmark.Height} m · {distance:0} km", 17, color, TextAnchor.MiddleCenter);
        }
    }

    void DrawHelp()
    {
        var lines = Help.Split('\n');
        Panel(new Rect(30, 24, 520, 24 + lines.Length * 30));
        for (int i = 0; i < lines.Length; i++)
        {
            var parts = lines[i].Split('\t');
            Label(new Rect(48, 36 + i * 30, 200, 30), parts[0], 20, Accent, TextAnchor.MiddleLeft);
            Label(new Rect(240, 36 + i * 30, 300, 30), parts[1], 20, Color.white, TextAnchor.MiddleLeft);
        }
    }

    void Value(float x, string name, string value, string unit)
    {
        var faint = new Color(1, 1, 1, 0.7f);
        Label(new Rect(x, 915, 130, 24), name, 15, faint, TextAnchor.MiddleLeft);
        Label(new Rect(x, 942, 130, 56), value, 42, Color.white, TextAnchor.MiddleLeft);
        Label(new Rect(x, 1000, 130, 28), unit, 18, faint, TextAnchor.MiddleLeft);
    }

    public void Label(Rect rect, string text, int size, Color color, TextAnchor anchor)
    {
        style.fontSize = size;
        style.alignment = anchor;
        style.normal.textColor = new Color(0, 0, 0, color.a * 0.6f);
        GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, style);
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
    }

    public static void Panel(Rect rect) => Fill(rect, new Color(0.04f, 0.07f, 0.12f, 0.5f));

    public static void Fill(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
