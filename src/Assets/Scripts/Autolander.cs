using UnityEngine;

/// <summary>
/// The autopilot that brings a spacecraft down from space: a dive that flattens into an approach low
/// over the landing site, then straight down onto the wheels. The path is half a parabola with its
/// lowest point above the site, and the craft slows down along it in proportion to what is left of it.
/// </summary>
public class Autolander
{
    const float Run = 14000;    // metres over the ground from the arrival to the site
    const float HoverHeight = 12; // metres between the wheels and the ground where the approach ends
    const float Gain = 0.42f;   // per second: the speed is this times the way to go
    const float Creep = 1.5f;   // m/s: the speed at which the approach ends
    const float SearchRadius = 1500, Footprint = 50; // metres
    const float FirstLook = 40;        // degrees below level: where the nose points on arrival, to show the planet and its edge
    const float LookFrom = 2, LookTo = 8; // seconds: when the nose goes from there down to the way the craft falls

    /// <summary>The ground where the craft will stand, in map coordinates.</summary>
    public readonly Vector3 Site;

    readonly MapData map;
    readonly Vector3 along; // level, the way the craft flies
    readonly float heading, drop;
    float way = 1; // 1 at the arrival, 0 above the site
    float sink;    // m/s, of the last metres
    float time;    // seconds since the arrival

    /// <summary>The flattest ground near a place: the least difference in height under the craft, and not far away.</summary>
    public static Vector3 FlatGround(MapData map, Vector3 near)
    {
        var best = near;
        float bestScore = float.MaxValue;
        float step = map.Cell * 2;
        for (float dz = -SearchRadius; dz <= SearchRadius; dz += step)
        {
            for (float dx = -SearchRadius; dx <= SearchRadius; dx += step)
            {
                float distance = Mathf.Sqrt(dx * dx + dz * dz);
                if (distance > SearchRadius) continue;
                float x = near.x + dx, z = near.z + dz;
                // A metre of relief counts as much as 400 m of distance.
                float score = map.Relief(x, z, Footprint) + distance / 400;
                if (score >= bestScore) continue;
                bestScore = score;
                best = new Vector3(x, map.Height(x, z), z);
            }
        }
        return best;
    }

    /// <summary>Plans a landing at a site, flown in a compass direction from a height above the datum.</summary>
    public Autolander(MapData map, Vector3 site, float heading, float altitude, float eyeHeight)
    {
        this.map = map;
        this.heading = heading;
        Site = site;
        along = Quaternion.AngleAxis(heading, Vector3.up) * Vector3.forward;
        drop = altitude - (site.y + eyeHeight + HoverHeight);
    }

    /// <summary>Where the pilot's eyes are on the path, in map coordinates.</summary>
    Vector3 Path(float w, float eyeHeight)
    {
        var p = Site - along * (Run * w);
        float height = eyeHeight + HoverHeight;
        // Never lower above the ground on the way than above the site at the end.
        p.y = Mathf.Max(Site.y + height + drop * w * w, map.Height(p.x, p.z) + height);
        return p;
    }

    Vector3 FirstNose => Quaternion.AngleAxis(heading, Vector3.up) * Quaternion.AngleAxis(FirstLook, Vector3.right) * Vector3.forward;

    /// <summary>Puts the craft at the start of the descent, falling along the path with the nose towards the planet.</summary>
    public void Begin(FlightModel flight, Vector3 origin)
    {
        way = 1;
        sink = time = 0;
        var direction = (Path(0.999f, flight.EyeHeight) - Path(1, flight.EyeHeight)).normalized;
        flight.Guide(Local(Path(1, flight.EyeHeight), origin), direction * flight.Aircraft.SpaceSpeed,
            Quaternion.LookRotation(FirstNose, Vector3.up), 1);
    }

    /// <summary>Flies the craft for a moment. Returns true when it stands on the ground.</summary>
    public bool Step(FlightModel flight, Vector3 origin, float dt)
    {
        float eye = flight.EyeHeight;
        var before = flight.Position + new Vector3(origin.x, 0, origin.z);
        Vector3 position, nose;
        if (way > 0)
        {
            float run = Run * way, fall = drop * way * way;
            float left = Mathf.Sqrt(run * run + fall * fall);
            // As fast as the craft can go far out, slower and slower close in.
            float speed = 1 / (1 / flight.Aircraft.SpaceSpeed + 1 / (Gain * left + Creep));
            float perWay = Mathf.Sqrt(Run * Run + 4 * drop * drop * way * way);
            way = Mathf.Max(way - speed * dt / perWay, 0);
            position = Path(way, eye);
            // The nose follows the flight while it is fast and comes up to level for the hover.
            var moved = position - before;
            var flown = moved.sqrMagnitude > 1e-6f ? moved.normalized : along;
            nose = Vector3.Slerp(along, flown, Mathf.Clamp01((speed - 15) / 65));
        }
        else
        {
            float ground = map.Height(before.x, before.z);
            float clearance = before.y - ground - eye;
            sink = Mathf.MoveTowards(sink, Mathf.Clamp(0.8f + 0.35f * clearance, 0.8f, 5), 4 * dt);
            position = before + Vector3.down * (sink * dt);
            nose = along;
            if (position.y <= ground + eye)
            {
                position.y = ground + eye;
                flight.Park(Local(position, origin), heading);
                return true;
            }
        }
        time += dt;
        if (time < LookTo) nose = Vector3.Slerp(FirstNose, nose, Mathf.SmoothStep(0, 1, (time - LookFrom) / (LookTo - LookFrom)));
        var velocity = (position - before) / dt;
        var rotation = Quaternion.Slerp(flight.Rotation, Quaternion.LookRotation(nose, Vector3.up), 1 - Mathf.Exp(-4 * dt));
        flight.Guide(Local(position, origin), velocity, rotation, Mathf.Clamp(velocity.magnitude / 300, 0.15f, 1));
        return false;
    }

    static Vector3 Local(Vector3 mapPosition, Vector3 origin) =>
        new Vector3(mapPosition.x - origin.x, mapPosition.y, mapPosition.z - origin.z);
}
