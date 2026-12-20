using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The screen after the globe: the map of a country to move around and zoom, with its towns and
/// airports. An airport inside the terrain of a region starts a flight above it.
/// </summary>
public class CountryMap : MonoBehaviour
{
    const int Layer = 31; // as the globe: keeps the map and the world apart
    const float MinHalfHeight = 0.6f; // closest zoom: half the height of the view in map units
    const float ClickDistance = 6, PointDistance = 18; // pixels
    const float EdgeMargin = 9; // km: closer to the edge of a terrain the game turns you back at once
    const float StartHeight = 350, StartSpeed = 60; // above the airport, in metres and m/s

    static readonly string[] Kinds = { "small airport", "medium airport", "large airport" };
    static readonly Color Other = new Color(0.62f, 0.86f, 1), Faint = new Color(1, 1, 1, 0.7f);
    static readonly Color Offered = new Color(1, 0.78f, 0.35f), Dark = new Color(0.03f, 0.05f, 0.09f, 0.85f);

    class Place
    {
        public CountryData.Airport Airport;
        public Vector2 Position;
        public Region Region; // the terrain to fly over from here, if there is one
    }

    /// <summary>Where the flight starts, once you have chosen an airport.</summary>
    public StartPoint Chosen { get; private set; }
    /// <summary>True when you asked for the globe again.</summary>
    public bool Back { get; private set; }

    [System.NonSerialized] public Hud Hud;
    [System.NonSerialized] public string Folder, Code;

    readonly List<Object> owned = new List<Object>();
    readonly List<Place> places = new List<Place>();
    readonly List<(Region region, Rect area)> areas = new List<(Region, Rect)>();
    CountryData data;
    Camera view;
    Vector2 centre;
    float halfHeight, targetHalfHeight, dragged;
    Place pointed;
    int offered;
    bool dragging, aimAtCentre;

    float Aspect => (float)Screen.width / Screen.height;
    // Far enough out to see the whole picture, whatever the shape of the screen.
    float MaxHalfHeight => Mathf.Max(data.Height / 2f, data.Width / 2f / Aspect);

    IEnumerator Start()
    {
        CreateCamera();
        Hud.Message = "Loading the map…";
        string header = File.ReadAllText(Path.Combine(Folder, "map.json"));
        var terrains = new List<(Region, string)>();
        foreach (var region in Region.All)
            if (region.Country == Code)
                terrains.Add((region, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, region.Folder, "terrain.json"))));
        var loading = Task.Run(() => CountryData.Load(Folder, header));
        while (!loading.IsCompleted) yield return null;
        Hud.Message = "";
        if (loading.IsFaulted)
        {
            // Without the map the flight starts where it does for a country that has none.
            Debug.LogException(loading.Exception);
            Chosen = Region.StartPoints[Region.StartIn(Code)];
            yield break;
        }
        Build(loading.Result, terrains);
        Hud.Map = this;
    }

    void CreateCamera()
    {
        view = new GameObject("Map camera").AddComponent<Camera>();
        view.transform.SetParent(transform, false);
        view.cullingMask = 1 << Layer;
        view.orthographic = true;
        view.nearClipPlane = 0.1f;
        view.farClipPlane = 20;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(0.004f, 0.006f, 0.014f);
    }

    void Build(CountryData loaded, List<(Region region, string terrainJson)> terrains)
    {
        data = loaded;
        var relief = Own(new Texture2D(data.PixelsWide, data.PixelsHigh, TextureFormat.RGB24, true, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4,
        });
        relief.SetPixelData(data.Relief, 0);
        relief.Apply(true, true);
        data.Relief = null;
        var picture = Own(new Material(Resources.Load<Shader>("AlpsMap")));
        picture.SetTexture("_Relief", relief);
        float w = data.Width, h = data.Height;
        Show("Relief", new Mesh
        {
            vertices = new[] { new Vector3(0, 0), new Vector3(0, h), new Vector3(w, h), new Vector3(w, 0) },
            uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        }, picture);

        Show("Rivers", Lines(CountryData.River), LineMaterial(new Color(0.36f, 0.62f, 0.95f, 0.9f)));
        Show("Counties", Lines(CountryData.County), LineMaterial(new Color(1, 1, 1, 0.22f)));
        Show("Other borders", Lines(CountryData.OtherBorder), LineMaterial(new Color(1, 1, 1, 0.35f)));
        Show("Border", Lines(CountryData.Border), LineMaterial(new Color(1, 1, 1, 0.95f)));

        // The terrains of the country, and the airports far enough inside one to start there.
        var frames = new List<Vector2[]>();
        foreach (var (region, terrainJson) in terrains)
        {
            var area = data.Area(terrainJson);
            areas.Add((region, area));
            frames.Add(new[]
            {
                new Vector2(area.xMin, area.yMin), new Vector2(area.xMin, area.yMax),
                new Vector2(area.xMax, area.yMax), new Vector2(area.xMax, area.yMin), new Vector2(area.xMin, area.yMin),
            });
        }
        Show("Flying areas", Lines(frames), LineMaterial(new Color(1, 0.86f, 0.5f, 1)));
        float margin = EdgeMargin / data.Kilometres;
        foreach (var airport in data.Airports)
        {
            var place = new Place { Airport = airport, Position = data.Project(airport.latitude, airport.longitude) };
            foreach (var (region, area) in areas)
            {
                // The region that was built around this airport comes first.
                var inner = Rect.MinMaxRect(area.xMin + margin, area.yMin + margin, area.xMax - margin, area.yMax - margin);
                if (inner.Contains(place.Position) && (place.Region == null || region.Airport == airport.code)) place.Region = region;
            }
            if (place.Region != null) offered++;
            places.Add(place);
        }

        // Start with the whole country in view.
        centre = data.Bounds.center;
        float whole = Mathf.Max(data.Bounds.height / 2, data.Bounds.width / 2 / Aspect) * 1.12f;
        halfHeight = targetHalfHeight = Mathf.Min(whole, MaxHalfHeight);
        PlaceCamera();
    }

    void Update()
    {
        if (data == null || Chosen != null || Back) return;
        float dt = Time.unscaledDeltaTime;
        Move(dt);
        if (data == null || Chosen != null) return;
        PlaceCamera();
        Point();
        if (Controls.GlobeChoosePressed) Choose();
        if (Controls.BackPressed)
        {
            Back = true;
            Hud.Map = null;
        }
    }

    void Move(float dt)
    {
        var pointer = PointerOnScreen();
        float steps = Controls.GlobeZoomSteps + Controls.GlobeZoom() * 5 * dt;
        targetHalfHeight = Mathf.Clamp(targetHalfHeight * Mathf.Pow(0.85f, steps), MinHalfHeight, MaxHalfHeight);
        // The place under the pointer stays there while the map grows or shrinks.
        var before = OnMap(pointer);
        halfHeight = Mathf.Lerp(halfHeight, targetHalfHeight, 1 - Mathf.Exp(-10 * dt));
        centre += before - OnMap(pointer);

        float perPixel = 2 * halfHeight / Screen.height;
        if (Controls.PointerPressed)
        {
            dragging = true;
            dragged = 0;
        }
        if (dragging)
        {
            var delta = Controls.PointerDelta;
            dragged += delta.magnitude;
            centre -= delta * perPixel;
            if (Controls.PointerHeld) return;
            dragging = false;
            if (dragged < ClickDistance) Choose();
            return;
        }
        var keys = Controls.GlobeSpin();
        if (keys != Vector2.zero)
        {
            aimAtCentre = true;
            centre += keys * (halfHeight * 1.5f * dt);
        }
        else if (Controls.PointerDelta != Vector2.zero) aimAtCentre = false;
    }

    void PlaceCamera()
    {
        // The view stays on the picture, or around it when it shows more than the picture.
        float halfWidth = halfHeight * Aspect;
        centre.x = halfWidth * 2 >= data.Width ? data.Width / 2f : Mathf.Clamp(centre.x, halfWidth, data.Width - halfWidth);
        centre.y = halfHeight * 2 >= data.Height ? data.Height / 2f : Mathf.Clamp(centre.y, halfHeight, data.Height - halfHeight);
        view.orthographicSize = halfHeight;
        view.transform.localPosition = new Vector3(centre.x, centre.y, -10);
    }

    Vector2 PointerOnScreen() =>
        aimAtCentre ? new Vector2(Screen.width, Screen.height) / 2 : Controls.Pointer;

    Vector2 OnMap(Vector2 screen) =>
        centre + (screen - new Vector2(Screen.width, Screen.height) / 2) * (2 * halfHeight / Screen.height);

    Vector2 OnScreen(Vector2 map) =>
        (map - centre) / (2 * halfHeight / Screen.height) + new Vector2(Screen.width, Screen.height) / 2;

    /// <summary>Finds the airport nearest to the pointer.</summary>
    void Point()
    {
        var pointer = PointerOnScreen();
        pointed = null;
        float nearest = PointDistance * Screen.height / 1080f;
        foreach (var place in places)
        {
            float distance = Vector2.Distance(OnScreen(place.Position), pointer);
            if (distance >= nearest) continue;
            nearest = distance;
            pointed = place;
        }
    }

    void Choose()
    {
        if (pointed?.Region == null) return;
        var airport = pointed.Airport;
        Hud.Map = null;
        // On the runway where the airport itself is part of the terrain.
        Chosen = System.Array.Find(Region.StartPoints, s => s.OnRunway && s.Region == pointed.Region && s.Region.Airport == airport.code);
        if (Chosen != null) return;
        // In the air above the airport, facing the middle of the terrain. Directions on this map are true.
        var towards = areas.Find(a => a.region == pointed.Region).area.center - pointed.Position;
        Chosen = new StartPoint
        {
            Region = pointed.Region,
            Title = $"Above {airport.name}",
            Latitude = airport.latitude,
            Longitude = airport.longitude,
            Heading = Mathf.Atan2(towards.x, towards.y) * Mathf.Rad2Deg,
            Altitude = airport.elevation + StartHeight,
            Speed = StartSpeed,
        };
        Hud.Map = null;
    }

    /// <summary>Draws the names and markers. Called by the HUD, in its layout for a height of 1080.</summary>
    public void Draw(Hud hud, float width, float scale)
    {
        hud.Label(new Rect(0, 30, width, 60), data.Name, 46, Color.white, TextAnchor.MiddleCenter);
        hud.Label(new Rect(0, 92, width, 30),
            "Drag to move  ·  Scroll to zoom  ·  Click a highlighted airport to fly from there  ·  Esc for the globe",
            20, Faint, TextAnchor.MiddleCenter);
        hud.Label(new Rect(0, 122, width, 28), $"{places.Count} airports  ·  {offered} in a flying area", 18, Faint, TextAnchor.MiddleCenter);

        Vector2 At(Vector2 map)
        {
            var p = OnScreen(map);
            return new Vector2(p.x / scale, (Screen.height - p.y) / scale);
        }

        foreach (var (region, area) in areas)
        {
            var corner = At(new Vector2(area.xMin, area.yMax));
            hud.Label(new Rect(corner.x, corner.y - 26, 400, 24), $"{region.Title} flying area", 17, Offered, TextAnchor.MiddleLeft);
        }

        bool close = halfHeight < 2.2f, closer = halfHeight < 1.2f;
        foreach (var town in data.Towns)
        {
            if (!close && town.population < 100000) continue;
            var p = At(data.Project(town.latitude, town.longitude));
            Hud.Fill(new Rect(p.x - 3, p.y - 3, 6, 6), Dark);
            Hud.Fill(new Rect(p.x - 2, p.y - 2, 4, 4), Color.white);
            hud.Label(new Rect(p.x - 150, p.y + 4, 300, 24), town.name, town.population >= 100000 ? 20 : 17, Color.white, TextAnchor.MiddleCenter);
        }

        foreach (var place in places)
        {
            var p = At(place.Position);
            if (p.x < -50 || p.x > width + 50 || p.y < -50 || p.y > 1130) continue;
            bool mine = place == pointed;
            var colour = place.Region != null ? Offered : Other;
            float half = 3.5f + place.Airport.kind * 1.5f + (place.Region != null ? 1.5f : 0) + (mine ? 2 : 0);
            Hud.Fill(new Rect(p.x - half - 1.5f, p.y - half - 1.5f, half * 2 + 3, half * 2 + 3), mine ? Color.white : Dark);
            Hud.Fill(new Rect(p.x - half, p.y - half, half * 2, half * 2), colour);
            // Codes of the larger airports are always there, the others come as you zoom in.
            if (mine || place.Region != null || place.Airport.kind > 0 || closer)
                hud.Label(new Rect(p.x + half + 6, p.y - 12, 300, 24), place.Airport.code, 16, colour, TextAnchor.MiddleLeft);
        }

        if (aimAtCentre)
        {
            Hud.Fill(new Rect(width / 2 - 12, 539, 24, 2), Color.white);
            Hud.Fill(new Rect(width / 2 - 1, 528, 2, 24), Color.white);
        }
        if (pointed == null) return;
        var airport = pointed.Airport;
        Hud.Panel(new Rect(width / 2 - 520, 916, 1040, 136));
        hud.Label(new Rect(0, 924, width, 48), airport.name, 34, pointed.Region != null ? Offered : Color.white, TextAnchor.MiddleCenter);
        string where = string.IsNullOrEmpty(airport.town) ? "" : $"{airport.town}  ·  ";
        hud.Label(new Rect(0, 974, width, 30), $"{airport.code}  ·  {where}{Kinds[Mathf.Clamp(airport.kind, 0, 2)]}  ·  {airport.elevation} m", 20, Color.white, TextAnchor.MiddleCenter);
        string from = pointed.Region?.Airport == airport.code ? "take off from the runway" : "fly from here";
        string note = pointed.Region == null ? "No terrain to fly over here yet"
            : aimAtCentre ? $"Enter to {from}" : $"Click to {from}";
        hud.Label(new Rect(0, 1008, width, 30), note, 20, Faint, TextAnchor.MiddleCenter);
    }

    Mesh Lines(int kind)
    {
        var lines = new List<Vector2[]>();
        foreach (var line in data.Lines)
            if (line.Kind == kind) lines.Add(line.Points);
        return Lines(lines);
    }

    static Mesh Lines(List<Vector2[]> lines)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        foreach (var line in lines)
        {
            for (int i = 0; i < line.Length; i++)
            {
                vertices.Add(new Vector3(line[i].x, line[i].y, -1));
                if (i == 0) continue;
                indices.Add(vertices.Count - 2);
                indices.Add(vertices.Count - 1);
            }
        }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetIndices(indices, MeshTopology.Lines, 0);
        return mesh;
    }

    void Show(string name, Mesh mesh, Material material)
    {
        var part = new GameObject(name) { layer = Layer };
        part.transform.SetParent(transform, false);
        part.AddComponent<MeshFilter>().sharedMesh = Own(mesh);
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    Material LineMaterial(Color colour)
    {
        var material = Own(new Material(Resources.Load<Shader>("AlpsMapLine")));
        material.SetVector("_Tint", colour);
        return material;
    }

    T Own<T>(T item) where T : Object
    {
        owned.Add(item);
        return item;
    }

    void OnDestroy()
    {
        if (Hud != null && Hud.Map == this) Hud.Map = null;
        foreach (var item in owned) Destroy(item);
    }
}
