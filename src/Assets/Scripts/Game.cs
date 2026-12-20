using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>Builds the world, then runs the flight.</summary>
public class Game : MonoBehaviour
{
    const float BorderWarning = 9000, BorderTurn = 7000; // metres from the map edge
    const float CrashHeight = 2.5f;
    const float MaxSinkRate = 5; // m/s: a landing harder than this is a crash
    const float SpaceHeight = 100000; // metres: where space begins
    const float FlatRadius = 25, FlatRelief = 6; // metres: ground that a spacecraft can stand on rises no more than this around it
    const float TunnelOpens = 1.6f, TunnelCloses = 6.5f, JumpEnds = 7.2f; // seconds into a jump

    [Range(40, 100)] public float fieldOfView = 65;
    [Range(0, 1)] public float volume = 0.6f;

    readonly FlightModel flight = new FlightModel();
    Region region;
    MapData map;
    Texture2D surfaceTexture, coverTexture;
    Material terrainMaterial, sceneryMaterial;
    TerrainView terrain;
    SceneryView scenery;
    Cockpit cockpit;
    Wingman wingman;
    Radio radio;
    Hud hud;
    EngineSound sound;
    Transform aircraft, head;
    Camera view;
    List<Landmark> landmarks;
    // Map position of the scene origin, in steps of 1024 m. It follows the aircraft, also upwards: far from
    // the origin the numbers get too coarse, and 400 km up the cockpit would tremble around the pilot.
    Vector3 origin;
    Vector2 look;
    float lookIdle, messageUntil, crashedUntil, nextSightCheck;
    StartPoint startPoint;
    StartPoint home;        // where the flight was on Earth before it jumped to Mars
    StartPoint destination; // where the jump that is under way leads
    Task<MapData> arrival;  // the world at the end of that jump, loading while the tunnel shows
    Autolander landing;     // the autopilot, while it flies
    bool handsOff;          // the controls have been let go since the autopilot began
    bool ready, paused, crashed, inSpace;
    float jump = -1; // seconds into a jump through hyperspace, or negative
    MenuMusic music;

    /// <summary>The flight model keeps the true altitude and the scene's x and z.</summary>
    Vector3 MapPosition => new Vector3(flight.Position.x + origin.x, flight.Position.y, flight.Position.z + origin.z);
    Vector3 Local(Vector3 mapPosition) => new Vector3(mapPosition.x - origin.x, mapPosition.y, mapPosition.z - origin.z);

    /// <summary>Makes the game start from any scene, not only from Main.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureGame()
    {
        if (FindAnyObjectByType<Game>() == null) new GameObject("Game").AddComponent<Game>();
    }

    IEnumerator Start()
    {
        QualitySettings.vSyncCount = 1;
        QualitySettings.antiAliasing = 4;
        foreach (var other in Camera.allCameras) other.gameObject.SetActive(false);

        aircraft = new GameObject("Aircraft").transform;
        head = new GameObject("Head").transform;
        head.SetParent(aircraft, false);
        view = head.gameObject.AddComponent<Camera>();
        view.nearClipPlane = 0.08f;
        view.farClipPlane = 120000;
        view.fieldOfView = fieldOfView;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(0.10f, 0.16f, 0.25f);
        head.gameObject.AddComponent<AudioListener>();
        sound = head.gameObject.AddComponent<EngineSound>();

        // Music from the first moment: through the hangar, the globe, the map and the loading of the world.
        music = gameObject.AddComponent<MenuMusic>();
        music.Playing = true;

        hud = gameObject.AddComponent<Hud>();
        hud.View = view;
        hud.Flight = flight;
        terrainMaterial = new Material(Resources.Load<Shader>("AlpsTerrain"));
        sceneryMaterial = new Material(Resources.Load<Shader>("AlpsObject"));
        RenderSettings.skybox = new Material(Resources.Load<Shader>("AlpsSky"));
        cockpit = new GameObject("Cockpit").AddComponent<Cockpit>();
        cockpit.transform.SetParent(aircraft, false);
        cockpit.Build(flight.Aircraft);
        cockpit.gameObject.SetActive(false);
        wingman = new GameObject("Wingman").AddComponent<Wingman>();
        wingman.Build(sceneryMaterial);
        radio = new GameObject("Radio").AddComponent<Radio>();

        yield return ChooseCountry();
    }

    /// <summary>Shows the globe until you choose a country, then starts the flight there.</summary>
    IEnumerator ChooseCountry()
    {
        ready = false;
        EndJump();
        landing = null;
        music.Playing = true;
        SetPaused(true);
        hud.Title = hud.Message = hud.Warning = "";
        hud.ShowFlight = false;
        view.enabled = false;

        // First the hangar.
        var hangar = new GameObject("Hangar").AddComponent<Hangar>();
        hangar.Hud = hud;
        while (hangar.Chosen == null) yield return null;
        flight.Aircraft = hangar.Chosen;
        cockpit.Build(flight.Aircraft);
        sound.Kind = (int)flight.Aircraft.Engine;
        Destroy(hangar.gameObject);

        // The globe, then the map of the country if there is one, and back to the globe from there.
        StartPoint start = null;
        GameObject screen = null;
        while (start == null)
        {
            var globe = new GameObject("Globe").AddComponent<Globe>();
            globe.Hud = hud;
            screen = globe.gameObject;
            while (globe.Chosen == null && !globe.Failed) yield return null;
            if (globe.Failed)
            {
                // Without the globe the game starts where it always did.
                start = Region.StartPoints[0];
                break;
            }
            string code = globe.Chosen.Code;
            string folder = Path.Combine(Application.streamingAssetsPath, "Countries", code);
            if (!File.Exists(Path.Combine(folder, "map.json")))
            {
                start = Region.StartPoints[Region.StartIn(code)];
                break;
            }
            Destroy(screen);
            var map = new GameObject("Country map").AddComponent<CountryMap>();
            map.Hud = hud;
            map.Folder = folder;
            map.Code = code;
            screen = map.gameObject;
            while (map.Chosen == null && !map.Back) yield return null;
            start = map.Chosen;
            if (start == null) Destroy(screen);
        }

        // The globe or the map stays on screen while the terrain loads.
        if (start.Region != region) yield return LoadRegion(start);
        else
        {
            hud.ShowFlight = ready = true;
            Begin(start);
            if (start.Title != null) Say(start.Title);
        }
        Destroy(screen);
        music.Playing = false;
        view.enabled = true;
        // A flyer without a cabin starts with a free view; V still switches.
        if (ready) cockpit.gameObject.SetActive(flight.Aircraft.Cockpit);
    }

    /// <summary>Replaces the world with the region of a start point and begins there.</summary>
    IEnumerator LoadRegion(StartPoint start)
    {
        ready = false;
        var next = start.Region;
        sound.Volume = 0;
        hud.ShowFlight = false;
        hud.Warning = "";
        hud.Title = next.Title;
        hud.Message = "Loading terrain…";
        yield return null;

        string folder = Path.Combine(Application.streamingAssetsPath, next.Folder);
        string header = File.ReadAllText(Path.Combine(folder, "terrain.json"));
        var loading = Task.Run(() => MapData.Load(folder, header));
        while (!loading.IsCompleted) yield return null;
        if (loading.IsFaulted)
        {
            Debug.LogException(loading.Exception);
            hud.Message = "The terrain data could not be loaded. See the log for details.";
            yield break;
        }

        Enter(next, loading.Result);
        hud.ShowFlight = true;
        if (view.clearFlags != CameraClearFlags.Skybox)
        {
            // The first world is ready: the view changes from the loading screen to the flight.
            view.clearFlags = CameraClearFlags.Skybox;
            cockpit.gameObject.SetActive(true);
        }
        ready = true;
        Begin(start);
        if (!start.OnRunway && landing == null) Say(start.Title ?? region.Goal);
    }

    /// <summary>
    /// Puts a loaded world in place of the present one. Everything that belongs to a world is set here:
    /// its ground, its sky and its pull. The caller places the aircraft.
    /// </summary>
    void Enter(Region next, MapData loaded)
    {
        if (terrain != null)
        {
            Destroy(terrain.gameObject);
            Destroy(scenery.gameObject);
            Destroy(surfaceTexture);
            Destroy(coverTexture);
        }
        region = next;
        map = loaded;
        if (region.HasTower) map.Tower = LookoutTower.Foot(map);
        if (region.HasEviHouse) map.Home = EviHouse.Foot(map);
        origin = Vector3.zero;
        surfaceTexture = Upload(map.Surface);
        coverTexture = Upload(map.Cover);
        map.Surface = null;
        Shader.SetGlobalTexture("_Surface", surfaceTexture);
        Shader.SetGlobalTexture("_Cover", coverTexture);
        Shader.SetGlobalVector("_MapSize", new Vector4(map.Extent, map.Size, 0, 0));
        Shader.SetGlobalVector("_SunDir", map.SunDirection);
        Shader.SetGlobalFloat("_Mars", region.Planet.Dust);
        Shader.SetGlobalFloat("_PlanetRadius", region.Planet.Radius);
        flight.Planet = region.Planet;
        terrain = new GameObject("Terrain").AddComponent<TerrainView>();
        terrain.Build(map, terrainMaterial);
        scenery = new GameObject("Scenery").AddComponent<SceneryView>();
        scenery.Build(map, sceneryMaterial);

        landmarks = region.Landmarks(map);
        hud.Landmarks = landmarks;
        hud.PlacesName = region.PlacesName;
        hud.Target = null;
        nextSightCheck = 0;
    }

    Texture2D Upload(byte[] pixels)
    {
        var texture = new Texture2D(map.Size, map.Size, TextureFormat.RGBA32, true, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 8,
        };
        texture.SetPixelData(pixels, 0);
        texture.Apply(true, true);
        return texture;
    }

    void Update()
    {
        if (!ready) return;
        if (Controls.HelpPressed) hud.ShowHelp = !hud.ShowHelp;
        if (Controls.DisplayPressed) hud.ShowAttitude = !hud.ShowAttitude;
        if (Controls.ViewPressed) cockpit.gameObject.SetActive(!cockpit.gameObject.activeSelf);
        if (Controls.PausePressed) SetPaused(!paused);
        int chosen = Controls.StartPressed;
        if (chosen >= 0) Begin(Region.StartPoints[chosen]);
        else if (Controls.RestartPressed) Begin(startPoint);
        if (!ready) return;
        if (paused)
        {
            if (Controls.QuitPressed) Application.Quit();
            if (Controls.GlobePressed) StartCoroutine(ChooseCountry());
            return;
        }

        if (Controls.WingmanPressed)
        {
            wingman.Toggle(flight);
            radio.Volume = volume;
            SayOnRadio(wingman.Present ? radio.Greet() : radio.SayGoodbye());
        }
        if (Controls.HyperPressed && jump < 0 && !crashed)
        {
            if (flight.Aircraft.SpaceSpeed > 0) BeginJump();
            else Say("Only the Star Fighter can jump through hyperspace");
        }
        if (jump >= 0) Jump(Mathf.Min(Time.deltaTime, 0.05f));
        else if (crashed)
        {
            if (Time.time >= crashedUntil) Recover();
        }
        else if (landing != null) Land(Mathf.Min(Time.deltaTime, 0.05f));
        else Fly(Mathf.Min(Time.deltaTime, 0.05f));

        ShiftOrigin();
        aircraft.SetPositionAndRotation(flight.Position - Vector3.up * origin.y, flight.Rotation);
        cockpit.RefreshLight(flight, MapPosition, map.SunDirection);
        wingman.Refresh(flight, map, origin, Time.deltaTime);
        if (wingman.Present && !crashed) SayOnRadio(NextRadioLine());
        MoveHead();
        terrain.Refresh(MapPosition);
        scenery.Refresh(MapPosition);
        UpdateLandmarks();
        if (messageUntil > 0 && Time.time > messageUntil)
        {
            hud.Message = "";
            messageUntil = 0;
        }
    }

    /// <summary>Starts a jump to Mars, or from Mars back to where the flight came from. The world there loads meanwhile.</summary>
    void BeginJump()
    {
        if (region.Planet == Planet.Earth) home = startPoint;
        destination = region.Planet == Planet.Earth ? Region.MarsArrival : home ?? Region.StartPoints[0];
        string folder = Path.Combine(Application.streamingAssetsPath, destination.Region.Folder);
        string header = File.ReadAllText(Path.Combine(folder, "terrain.json"));
        arrival = Task.Run(() => MapData.Load(folder, header));
        jump = 0;
    }

    /// <summary>Breaks off a jump: the tunnel closes at once and the world that was loading is dropped.</summary>
    void EndJump()
    {
        if (jump < 0) return;
        jump = -1;
        arrival = null;
        hud.Flash = 0;
        Shader.SetGlobalFloat("_Hyper", 0);
        if (terrain == null) return;
        terrain.gameObject.SetActive(true);
        scenery.gameObject.SetActive(true);
    }

    /// <summary>
    /// A jump through hyperspace: the stars stretch into streaks, a tunnel of light opens with a flash, and
    /// with a second flash the craft is high above Mars, or back over the Earth if it was on Mars.
    /// </summary>
    void Jump(float dt)
    {
        float before = jump;
        jump += dt;
        // The tunnel holds until the world at its end has loaded, so that the second flash can hide the change.
        if (arrival != null && !arrival.IsCompleted) jump = Mathf.Min(jump, TunnelCloses - 0.4f);
        float Flash(float at) => Mathf.Clamp01(1 - Mathf.Abs(jump - at) / 0.35f);
        hud.Flash = Mathf.Max(Flash(TunnelOpens), Flash(TunnelCloses));
        sound.Power = 1.3f;
        sound.Wind = 0;
        sound.Volume = volume;

        if (before < TunnelOpens && jump >= TunnelOpens)
        {
            // Behind the flash the world goes away.
            terrain.gameObject.SetActive(false);
            scenery.gameObject.SetActive(false);
            hud.Warning = "";
            Say("Hyperspace", TunnelCloses - TunnelOpens);
        }
        if (before < TunnelCloses && jump >= TunnelCloses) Arrive();

        float strength = Mathf.Clamp01(jump / TunnelOpens) * Mathf.Clamp01((JumpEnds - jump) / (JumpEnds - TunnelCloses));
        if (jump >= JumpEnds)
        {
            jump = -1;
            strength = hud.Flash = 0;
        }
        Shader.SetGlobalFloat("_Hyper", strength);
        Shader.SetGlobalVector("_HyperForward", flight.Forward);
        Shader.SetGlobalVector("_HyperRight", flight.Rotation * Vector3.right);
        Shader.SetGlobalVector("_HyperUp", flight.Rotation * Vector3.up);
    }

    /// <summary>The end of the tunnel: the world changes behind the flash.</summary>
    void Arrive()
    {
        var loaded = arrival;
        arrival = null;
        if (loaded.IsFaulted)
        {
            Debug.LogException(loaded.Exception);
            terrain.gameObject.SetActive(true);
            scenery.gameObject.SetActive(true);
            Say("The jump failed: the terrain data could not be loaded. See the log for details.");
            return;
        }
        float heading = flight.Heading;
        Enter(destination.Region, loaded.Result);
        startPoint = destination;
        if (destination == Region.MarsArrival) Descend(heading);
        else
        {
            // Back in normal flight, 3000 m above the middle of the map the flight left.
            float middle = map.Extent / 2;
            Place(new Vector3(middle, map.Height(middle, middle) + 3000, middle), heading, flight.Aircraft.TopSpeed / 2);
            Say($"Back over {region.Title}");
        }
        inSpace = MapPosition.y - map.Datum > SpaceHeight;
        Ground();
        terrain.Refresh(MapPosition, 60);
        scenery.Refresh(MapPosition, 40);
    }

    /// <summary>Puts the craft high above the landing site on Mars, nose down, and hands it to the autopilot.</summary>
    void Descend(float heading)
    {
        var site = Autolander.FlatGround(map, map.FromGeo(Region.MarsArrival.Latitude, Region.MarsArrival.Longitude));
        Place(site, heading);
        landing = new Autolander(map, site, heading, Region.MarsArrival.Altitude, flight.EyeHeight);
        landing.Begin(flight, origin);
        handsOff = false;
        ShiftOrigin();
        Say("Mars  ·  the autopilot is landing  ·  move the stick to take over", 12);
    }

    /// <summary>The autopilot flies and the pilot watches. Touching the stick or the throttle takes over.</summary>
    void Land(float dt)
    {
        var input = Controls.Flight();
        bool touched = Mathf.Abs(input.Pitch) > 0.2f || Mathf.Abs(input.Roll) > 0.2f || Mathf.Abs(input.Yaw) > 0.2f
            || Mathf.Abs(input.Throttle) > 0.2f || input.Boost;
        // What was still held when the craft came out of the tunnel does not count.
        if (!touched) handsOff = true;
        else if (handsOff)
        {
            landing = null;
            inSpace = MapPosition.y - map.Datum > SpaceHeight;
            Say("You have control");
            Fly(dt);
            return;
        }

        bool down = landing.Step(flight, origin, dt);
        cockpit.Refresh(flight, default);
        sound.Power = flight.Throttle;
        sound.Wind = Mathf.Clamp01(flight.Speed / 200) * Mathf.Clamp01(flight.Air * 4);
        sound.Volume = volume;
        hud.Warning = "";
        hud.GroundClearance = down ? 0 : MapPosition.y - Ground();
        if (!down) return;
        landing = null;
        inSpace = false;
        Say($"Touchdown on Mars  ·  {Region.LandingSite}  ·  Shift to take off, pull the nose up (S) at {flight.RotateSpeed * 3.6f:0} km/h", 14);
    }

    /// <summary>Keeps the view and the sky right for the height of the craft. Returns the height of the ground below it.</summary>
    float Ground()
    {
        var p = MapPosition;
        // From far above, the whole map has to stay in sight.
        view.farClipPlane = 120000 + Mathf.Max(p.y - map.Datum, 0) * 2;
        Shader.SetGlobalFloat("_Altitude", p.y - map.Datum);
        return map.Height(p.x, p.z);
    }

    /// <summary>
    /// The step of a spacecraft near the edge of the map: the nearer the edge, the less it moves over the
    /// ground towards it. High up nothing shows that, and the craft always comes down over the map.
    /// </summary>
    Vector3 Held(Vector3 from, Vector3 to)
    {
        const float margin = 1500, slowing = 4500;
        float Axis(float before, float after, float shift)
        {
            float room = after > before ? map.Extent - margin - (before + shift) : before + shift - margin;
            return before + (after - before) * Mathf.Clamp01(room / slowing);
        }
        return new Vector3(Axis(from.x, to.x, origin.x), to.y, Axis(from.z, to.z, origin.z));
    }

    void Fly(float dt)
    {
        var input = Controls.Flight();
        var from = flight.Position;
        flight.Step(input, dt);
        cockpit.Refresh(flight, input);
        sound.Power = input.Boost ? 1.3f : flight.Throttle;
        sound.Wind = Mathf.Clamp01(flight.Speed / 200) * Mathf.Clamp01(flight.Air * 4);
        sound.Volume = volume;

        var p = MapPosition;
        if (flight.Aircraft.SpaceSpeed > 0)
        {
            // Faster than sound the craft would leave the map before it can turn.
            flight.Position = Held(from, flight.Position);
            p = MapPosition;
        }
        float above = p.y - map.Datum;
        if (above > SpaceHeight != inSpace)
        {
            inSpace = !inSpace;
            string over = region.Planet == Planet.Earth ? "the sea" : region.Planet.Name;
            Say(inSpace ? $"You are in space  ·  100 km above {over}" : "Back in the atmosphere");
        }
        float ground = Ground();
        if (flight.OnGround)
        {
            // The wheels follow the ground.
            flight.Position.y += ground + flight.EyeHeight - p.y;
            p = MapPosition;
        }
        hud.GroundClearance = flight.OnGround ? 0 : p.y - ground;

        float edge = Mathf.Min(Mathf.Min(p.x, p.z), map.Extent - Mathf.Max(p.x, p.z));
        // On the way to space the map shrinks to a patch far below: there is no edge to turn away from.
        float low = 1 - Mathf.InverseLerp(20000, 40000, above);
        if (edge < BorderTurn && low > 0)
        {
            // Bring the aircraft back before the terrain ends.
            var centre = new Vector3(map.Extent / 2 - p.x, 0, map.Extent / 2 - p.z).normalized;
            float strength = Mathf.Lerp(10, 60, (BorderTurn - edge) / 3000) * low;
            if (Vector3.Dot(flight.Forward, centre) < 0.7f) flight.TurnTowards(centre, strength * dt);
        }
        hud.Warning = flight.Stalling ? "STALL – nose down, add power"
            : edge < BorderWarning && low > 0 ? "End of the map – turn back" : "";

        if (flight.OnGround)
        {
            if (map.Tower is Vector3 standing && LookoutTower.Contains(standing, p)) Crash("You hit the tower");
            return;
        }
        // On an airport the wheels may touch the ground, if they do so gently and level.
        // A hovering spacecraft needs no airport, only ground that is flat enough to stand on.
        if ((map.OnAirport(p.x, p.z) || flight.Hovers) && hud.GroundClearance > 0)
        {
            // Just after lifting off the aircraft is this low too, but rising.
            if (hud.GroundClearance >= flight.EyeHeight || flight.Velocity.y > 0.5f) return;
            if (flight.Velocity.y > -MaxSinkRate && Mathf.Abs(flight.Bank) < 15 && flight.Forward.y > -0.1f
                && (!flight.Hovers || map.Relief(p.x, p.z, FlatRadius) < FlatRelief))
            {
                flight.Position.y += flight.EyeHeight - hud.GroundClearance;
                flight.TouchDown();
                Say(flight.Hovers ? $"Touchdown on {region.Planet.Name}  ·  Hold Ctrl to brake" : "Touchdown  ·  Hold Ctrl to brake");
                return;
            }
        }
        // A large aircraft sits higher than the height that counts as a crash for a small one.
        if (hud.GroundClearance < Mathf.Max(CrashHeight, flight.EyeHeight - 0.5f))
        {
            flight.Position.y += CrashHeight - hud.GroundClearance;
            Crash("You hit the ground");
        }
        else if (map.Tower is Vector3 tower && LookoutTower.Contains(tower, p)) Crash("You hit the tower");
    }

    void Crash(string title)
    {
        crashed = true;
        crashedUntil = Time.time + 2.5f;
        sound.Volume = 0;
        hud.Warning = "";
        hud.Title = title;
        hud.Message = "Back in the air in a moment…";
        messageUntil = 0;
    }

    /// <summary>Puts the aircraft above the crash site, higher than the terrain ahead.</summary>
    void Recover()
    {
        var p = MapPosition;
        float heading = flight.Heading;
        var ahead = Quaternion.AngleAxis(heading, Vector3.up) * Vector3.forward;
        float top = p.y;
        for (float d = 0; d < 5000; d += 100)
            top = Mathf.Max(top, map.Height(p.x + ahead.x * d, p.z + ahead.z * d));
        Place(new Vector3(p.x, top + 400, p.z), heading);
    }

    void Begin(StartPoint s)
    {
        EndJump();
        startPoint = s;
        if (s.Region != region)
        {
            StartCoroutine(LoadRegion(s));
            return;
        }
        if (s == Region.MarsArrival)
        {
            Descend(flight.Heading);
            Ground();
            terrain.Refresh(MapPosition, 60);
            scenery.Refresh(MapPosition, 40);
            return;
        }
        if (s.OnRunway)
        {
            var runway = map.RunwayStart();
            Place(runway.position + Vector3.up * flight.EyeHeight, runway.heading, 0);
            Say($"Runway {runway.name}  ·  Hold Shift for full throttle, pull the nose up (S) at {flight.RotateSpeed * 3.6f:0} km/h", 14);
            terrain.Refresh(MapPosition, 60);
            scenery.Refresh(MapPosition, 40);
            return;
        }
        var from = map.FromGeo(s.Latitude, s.Longitude);
        var to = map.FromGeo(s.TowardsLatitude, s.TowardsLongitude);
        float heading = s.Heading ?? Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        Place(new Vector3(from.x, Mathf.Max(s.Altitude, from.y + 30), from.z), heading, s.Speed);
        terrain.Refresh(MapPosition, 60);
        scenery.Refresh(MapPosition, 40);
    }

    void Place(Vector3 mapPosition, float heading, float speed = 85)
    {
        SetPaused(false);
        crashed = false;
        landing = null;
        hud.Title = hud.Message = hud.Warning = "";
        look = Vector2.zero;
        if (speed > 0) flight.Reset(Local(mapPosition), heading, speed);
        else flight.Park(Local(mapPosition), heading);
        ShiftOrigin();
    }

    void ShiftOrigin()
    {
        if (Mathf.Abs(flight.Position.x) > 2048 || Mathf.Abs(flight.Position.z) > 2048)
        {
            var shift = new Vector3(
                Mathf.Round(flight.Position.x / 1024) * 1024, 0, Mathf.Round(flight.Position.z / 1024) * 1024);
            origin += shift;
            flight.Position -= shift;
        }
        // Upwards only the scene moves: the height of the flight model stays the altitude.
        if (Mathf.Abs(flight.Position.y - origin.y) > 2048) origin.y = Mathf.Round(flight.Position.y / 1024) * 1024;
        terrain.transform.position = -origin;
        scenery.transform.position = -origin;
        hud.MapOrigin = origin;
        hud.Compact = cockpit.gameObject.activeSelf;
        // For the shaders: x and z lead to the place on the map, y to the height above its lowest level.
        Shader.SetGlobalVector("_MapOrigin", new Vector3(origin.x, origin.y - map.Datum, origin.z));
    }

    void MoveHead()
    {
        var delta = Controls.Look();
        lookIdle = delta.sqrMagnitude > 0.0001f ? 0 : lookIdle + Time.deltaTime;
        look += delta;
        look.x = Mathf.Clamp(look.x, -150, 150);
        look.y = Mathf.Clamp(look.y, -60, 80);
        if (lookIdle > 2) look = Vector2.Lerp(look, Vector2.zero, 1 - Mathf.Exp(-3 * Time.deltaTime));
        // Looking slightly down keeps the instruments in view.
        float rest = cockpit.gameObject.activeSelf ? 5 : 0;
        head.localRotation = Quaternion.Euler(rest - look.y, look.x, 0);
    }

    void UpdateLandmarks()
    {
        var p = MapPosition;
        bool checkSight = Time.time >= nextSightCheck;
        if (checkSight) nextSightCheck = Time.time + 0.3f;

        Landmark nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (var landmark in landmarks)
        {
            float distance = Vector3.Distance(p, landmark.Position);
            if (!landmark.Visited && !crashed && distance < Landmark.VisitDistance)
            {
                landmark.Visited = true;
                Say($"{landmark.Name}  ·  {landmark.Height} m");
            }
            if (checkSight)
                landmark.Visible = distance < 60000 && map.CanSee(p, landmark.Position + new Vector3(0, 30, 0));
            if (landmark.Visited || distance >= nearestDistance) continue;
            nearest = landmark;
            nearestDistance = distance;
        }
        if (nearest == null && hud.Target != null) Say(region.AllVisited, 12);
        hud.Target = nearest;
    }

    string NextRadioLine()
    {
        var p = MapPosition;
        bool Near(Vector3? place) => place is Vector3 q && Vector3.Distance(p, q) < 1200;
        string place = Near(map.Tower) ? "tower" : Near(map.Home) ? "evi" : region.Folder == "Alps" ? "alps" : null;
        bool sinking = hud.GroundClearance < 150 && flight.Velocity.y < -12;
        return radio.Next(flight.Stalling, sinking, place);
    }

    void SayOnRadio(string text)
    {
        if (text != null) Say(text, radio.Length + 1);
    }

    void Say(string text, float seconds = 5)
    {
        hud.Message = text;
        messageUntil = Time.time + seconds;
    }

    void SetPaused(bool value)
    {
        if (value != paused)
        {
            hud.Title = value ? "Paused" : "";
            hud.Message = value ? "Esc to continue  ·  G for the hangar and the globe  ·  X to quit" : "";
        }
        paused = value;
        Time.timeScale = value ? 0 : 1;
        sound.Volume = value || crashed ? 0 : volume;
        radio.SetPaused(value);
        Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = value;
    }

    void OnApplicationFocus(bool focused)
    {
        if (ready && !focused) SetPaused(true);
    }
}
