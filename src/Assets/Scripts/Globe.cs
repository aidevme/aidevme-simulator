using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>The first screen: a globe to spin and zoom, on which you choose the country to fly over.</summary>
public class Globe : MonoBehaviour
{
    const int Layer = 31; // keeps the globe out of the flight view and the world out of this one
    const float FieldOfView = 40;
    const float MinAltitude = 0.3f, MaxAltitude = 3.5f; // of the camera, in globe radii
    const float ClickDistance = 6; // a press that moves less than this many pixels is a click, not a drag

    static readonly Color32 Land = new Color32(58, 74, 66, 255), LandUnderPointer = new Color32(112, 134, 122, 255);
    static readonly Color32 Offered = new Color32(214, 160, 62, 255), OfferedUnderPointer = new Color32(255, 214, 120, 255);

    /// <summary>The country you chose, or null while you are still choosing.</summary>
    public Country Chosen { get; private set; }
    /// <summary>True if there is no globe to choose on, because its data could not be loaded.</summary>
    public bool Failed { get; private set; }

    [System.NonSerialized] public Hud Hud;

    readonly List<Object> owned = new List<Object>();
    readonly Color32[] colours = new Color32[256];
    Countries countries;
    int[] starts; // start point of each country, or -1
    Camera view;
    Texture2D palette;
    MeshFilter outline;
    Vector2 velocity; // degrees per second: x = east, y = north
    // The view is the same when you come back to the globe.
    static float latitude = 47, longitude = 13, targetAltitude = 0.9f;
    float altitude = 2.2f, dragged;
    int pointed = -1;
    bool dragging, aimAtCentre;

    IEnumerator Start()
    {
        view = new GameObject("Globe camera").AddComponent<Camera>();
        view.transform.SetParent(transform, false);
        view.cullingMask = 1 << Layer;
        view.fieldOfView = FieldOfView;
        view.nearClipPlane = 0.05f;
        view.farClipPlane = 20;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(0.004f, 0.006f, 0.014f);
        PlaceCamera();

        Hud.Message = "Loading the globe…";
        string path = Path.Combine(Application.streamingAssetsPath, "Globe", "countries.bin");
        var loading = Task.Run(() => Countries.Load(path));
        while (!loading.IsCompleted) yield return null;
        Hud.Message = "";
        if (loading.IsFaulted)
        {
            Debug.LogException(loading.Exception);
            Failed = true;
            yield break;
        }
        Build(loading.Result);
        Hud.ShowGlobe = true;
    }

    void Build(Countries loaded)
    {
        var ids = Own(new Texture2D(Countries.Width, Countries.Height, TextureFormat.R8, false, true)
        {
            wrapModeU = TextureWrapMode.Repeat,
            wrapModeV = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
        });
        ids.SetPixelData(loaded.Ids, 0);
        ids.Apply(false, true);
        var land = Own(new Texture2D(Countries.Width, Countries.Height, TextureFormat.R8, true, true)
        {
            wrapModeU = TextureWrapMode.Repeat,
            wrapModeV = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 8,
        });
        land.SetPixelData(loaded.Land, 0);
        land.Apply(true, true);
        loaded.Land = null;
        palette = Own(new Texture2D(256, 1, TextureFormat.RGBA32, false, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
        });

        var offered = new List<Country>();
        starts = new int[loaded.All.Length];
        for (int i = 0; i < starts.Length; i++)
        {
            starts[i] = Region.StartIn(loaded.All[i].Code);
            if (starts[i] >= 0) offered.Add(loaded.All[i]);
        }

        var surface = Own(new Material(Resources.Load<Shader>("AlpsGlobe")));
        surface.SetTexture("_Ids", ids);
        surface.SetTexture("_Land", land);
        surface.SetTexture("_Palette", palette);
        Show("Surface", Sphere(192, 96), surface);
        Show("Borders", Lines(loaded.All, 1.0015f), LineMaterial(new Color(0.72f, 0.80f, 0.86f, 0.55f)));
        Show("Offered", Lines(offered, 1.002f), LineMaterial(new Color(1, 0.86f, 0.5f, 1)));
        outline = Show("Outline", null, LineMaterial(Color.white));

        countries = loaded;
        Paint();
    }

    void Update()
    {
        if (countries == null || Chosen != null) return;
        float dt = Time.unscaledDeltaTime;
        Spin(dt);
        float steps = Controls.GlobeZoomSteps + Controls.GlobeZoom() * 5 * dt;
        targetAltitude = Mathf.Clamp(targetAltitude * Mathf.Pow(0.85f, steps), MinAltitude, MaxAltitude);
        altitude = Mathf.Lerp(altitude, targetAltitude, 1 - Mathf.Exp(-8 * dt));
        PlaceCamera();
        Point();

        var country = pointed >= 0 ? countries.All[pointed] : null;
        Hud.Country = country?.Name ?? "";
        Hud.CountryOffered = pointed >= 0 && starts[pointed] >= 0;
        Hud.Aim = aimAtCentre;
        if (Controls.GlobeChoosePressed) Choose();
        if (Controls.QuitPressed) Application.Quit();
    }

    void Spin(float dt)
    {
        // Degrees that one pixel covers on the surface below the camera, so the globe follows the pointer.
        float perPixel = 2 * altitude * Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height * Mathf.Rad2Deg;
        if (Controls.PointerPressed)
        {
            dragging = true;
            dragged = 0;
        }
        if (dragging)
        {
            var delta = Controls.PointerDelta;
            dragged += delta.magnitude;
            var move = -delta * perPixel;
            Turn(move);
            if (dt > 0) velocity = Vector2.Lerp(velocity, move / dt, 0.4f);
            if (Controls.PointerHeld) return;
            dragging = false;
            if (dragged >= ClickDistance) return;
            velocity = Vector2.zero;
            Choose();
            return;
        }

        var keys = Controls.GlobeSpin();
        if (keys != Vector2.zero)
        {
            aimAtCentre = true;
            velocity = keys * (perPixel * 700);
        }
        else if (Controls.PointerDelta != Vector2.zero) aimAtCentre = false;
        // After a drag or a key the globe keeps turning for a moment.
        Turn(velocity * dt);
        velocity *= Mathf.Exp(-5 * dt);
    }

    void Turn(Vector2 degrees)
    {
        latitude = Mathf.Clamp(latitude + degrees.y, -85, 85);
        float east = degrees.x / Mathf.Max(Mathf.Cos(latitude * Mathf.Deg2Rad), 0.2f);
        longitude = Mathf.Repeat(longitude + east + 180, 360) - 180;
    }

    void PlaceCamera()
    {
        var direction = Countries.Direction(latitude, longitude);
        view.transform.SetPositionAndRotation(direction * (1 + altitude), Quaternion.LookRotation(-direction, Vector3.up));
    }

    /// <summary>Finds the country under the pointer, or under the centre of the screen when you use keys or a gamepad.</summary>
    void Point()
    {
        var ray = view.ScreenPointToRay(aimAtCentre ? new Vector2(Screen.width, Screen.height) / 2 : Controls.Pointer);
        // The nearer of the two points where the ray meets the unit sphere.
        float b = Vector3.Dot(ray.origin, ray.direction), d = b * b - ray.origin.sqrMagnitude + 1;
        int now = d < 0 ? -1 : countries.At(ray.origin + ray.direction * (-b - Mathf.Sqrt(d)));
        if (now == pointed) return;
        pointed = now;
        Paint();
    }

    void Choose()
    {
        if (pointed < 0 || starts[pointed] < 0) return;
        Chosen = countries.All[pointed];
        Hud.ShowGlobe = false;
    }

    /// <summary>Colours the countries: the ones you can fly over stand out, as does the one under the pointer.</summary>
    void Paint()
    {
        colours[0] = Land; // cells on the coast that the grid counts as sea
        for (int i = 0; i < starts.Length; i++)
        {
            if (starts[i] >= 0) colours[i + 1] = i == pointed ? OfferedUnderPointer : Offered;
            else if (i == pointed) colours[i + 1] = LandUnderPointer;
            else
            {
                // Neighbours differ a little in brightness.
                float shade = 0.88f + 0.24f * Mathf.Repeat(i * 0.618034f, 1);
                colours[i + 1] = new Color32((byte)(Land.r * shade), (byte)(Land.g * shade), (byte)(Land.b * shade), 255);
            }
        }
        palette.SetPixels32(colours);
        palette.Apply(false);

        if (outline.sharedMesh != null) Destroy(outline.sharedMesh);
        outline.sharedMesh = pointed >= 0 ? Lines(new[] { countries.All[pointed] }, 1.0025f) : null;
    }

    MeshFilter Show(string name, Mesh mesh, Material material)
    {
        var part = new GameObject(name) { layer = Layer };
        part.transform.SetParent(transform, false);
        var filter = part.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return filter;
    }

    Material LineMaterial(Color colour)
    {
        var material = Own(new Material(Resources.Load<Shader>("AlpsGlobeLine")));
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
        if (Hud != null) Hud.ShowGlobe = false;
        foreach (var filter in GetComponentsInChildren<MeshFilter>()) Destroy(filter.sharedMesh);
        foreach (var item in owned) Destroy(item);
    }

    static Mesh Sphere(int columns, int rows)
    {
        var vertices = new Vector3[(columns + 1) * (rows + 1)];
        for (int r = 0; r <= rows; r++)
            for (int c = 0; c <= columns; c++)
                vertices[r * (columns + 1) + c] = Countries.Direction(-90 + 180f * r / rows, -180 + 360f * c / columns);
        var triangles = new int[columns * rows * 6];
        for (int r = 0, t = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                int south = r * (columns + 1) + c, north = south + columns + 1;
                triangles[t++] = south;
                triangles[t++] = north;
                triangles[t++] = north + 1;
                triangles[t++] = south;
                triangles[t++] = north + 1;
                triangles[t++] = south + 1;
            }
        }
        var mesh = new Mesh { vertices = vertices, triangles = triangles };
        // The shader draws a larger shell for the glow.
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2.4f);
        return mesh;
    }

    /// <summary>The outlines of countries as lines just above the surface.</summary>
    static Mesh Lines(IEnumerable<Country> countries, float radius)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        foreach (var country in countries)
        {
            foreach (var ring in country.Rings)
            {
                for (int i = 0; i < ring.Length; i++)
                {
                    Vector2 a = ring[i], b = ring[(i + 1) % ring.Length];
                    // The data cuts countries at the date line and closes Antarctica along the pole. Those are not borders.
                    if (Mathf.Abs(a.x) > 179.99f && Mathf.Abs(b.x) > 179.99f) continue;
                    if (a.y < -89.9f && b.y < -89.9f) continue;
                    // Pieces of a degree at most keep a long straight border on the surface.
                    int pieces = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y))));
                    for (int k = 0; k <= pieces; k++)
                    {
                        var point = Vector2.Lerp(a, b, (float)k / pieces);
                        vertices.Add(Countries.Direction(point.y, point.x) * radius);
                        if (k == 0) continue;
                        indices.Add(vertices.Count - 2);
                        indices.Add(vertices.Count - 1);
                    }
                }
            }
        }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetIndices(indices, MeshTopology.Lines, 0);
        return mesh;
    }
}
