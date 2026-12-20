using UnityEngine;

public struct FlightInput
{
    public float Pitch;    // +1 = nose up
    public float Roll;     // +1 = right wing down
    public float Yaw;      // +1 = nose right
    public float Throttle; // change, -1..1
    public bool Boost;
}

/// <summary>
/// Forgiving flight model: the aircraft flies where its nose points, banking turns it,
/// climbing costs speed, and too little speed makes it stall.
/// </summary>
public class FlightModel
{
    /// <summary>The aircraft chosen in the hangar: it sets the speeds and how quickly the controls answer.</summary>
    public Aircraft Aircraft = Aircraft.All[1];

    public float StallSpeed => Aircraft.StallSpeed;
    /// <summary>Height of the pilot's eyes above the ground when the aircraft stands on its wheels.</summary>
    public float EyeHeight => Aircraft.EyeHeight;
    /// <summary>From this speed the aircraft leaves the ground when you pull the nose up.</summary>
    public float RotateSpeed => Aircraft.RotateSpeed;

    const float RollingFriction = 0.4f, Brakes = 7; // m/s²
    const float LiftOffPitch = 5, MaxGroundPitch = 11; // degrees

    /// <summary>The world the aircraft flies over: its pull and its air.</summary>
    public Planet Planet = Planet.Earth;
    // A banked turn feels the same on every world: the engines of a spacecraft pull it round where the air cannot.
    const float TurnPull = 9.81f;
    const float RetroBrake = 14, SettleRate = 3; // m/s² and m/s of a hovering spacecraft
    float EngineAcceleration => Aircraft.Acceleration; // m/s² at full throttle
    float BoostAcceleration => Aircraft.Acceleration * 4; // twice the top speed
    float Drag => Aircraft.Drag;
    float PitchRate => Aircraft.PitchRate;
    float RollRate => Aircraft.RollRate;
    float YawRate => Aircraft.YawRate;
    float MaxBank => Aircraft.MaxBank; // degrees, reached by holding the stick to one side

    public Vector3 Position;
    public Vector3 Velocity { get; private set; }
    public Quaternion Rotation { get; private set; } = Quaternion.identity;
    public float Speed { get; private set; }
    public float Throttle { get; private set; }
    public bool Stalling => !OnGround && !Hovers && Speed < StallSpeed;
    /// <summary>True for a spacecraft over a world without air to fly in: it hangs on its engines and cannot stall.</summary>
    public bool Hovers => Planet.Hover && Aircraft.SpaceSpeed > 0;
    /// <summary>True while the wheels are on the ground: before take-off and after a landing.</summary>
    public bool OnGround { get; private set; }

    public Vector3 Forward => Rotation * Vector3.forward;

    /// <summary>How much air there is at the height of the aircraft: 1 at sea level on Earth, next to nothing from 60 km up.</summary>
    public float Air => Planet.Air * Thickness;
    /// <summary>The same, compared with the ground of this world: 1 at its datum.</summary>
    float Thickness => Mathf.Exp(-Mathf.Max(Position.y, 0) / Planet.AirScale);

    /// <summary>Degrees clockwise from north.</summary>
    public float Heading => Mathf.Repeat(Mathf.Atan2(Forward.x, Forward.z) * Mathf.Rad2Deg, 360);

    /// <summary>Degrees, positive with the right wing down.</summary>
    public float Bank
    {
        get
        {
            float y = -(Rotation * Vector3.right).y;
            float bank = Mathf.Asin(Mathf.Clamp(y, -1, 1)) * Mathf.Rad2Deg;
            return (Rotation * Vector3.up).y >= 0 ? bank : (y >= 0 ? 180 : -180) - bank;
        }
    }

    Vector3 rates; // smoothed pitch, yaw, roll in degrees per second
    float groundPitch; // nose up in degrees while rolling

    public void Reset(Vector3 position, float heading, float speed)
    {
        Position = position;
        Rotation = Quaternion.AngleAxis(heading, Vector3.up);
        Speed = speed;
        Velocity = Forward * speed;
        Throttle = 0.7f;
        rates = Vector3.zero;
        OnGround = false;
    }

    /// <summary>Stands the aircraft on the ground with the engine idling. The position is that of the pilot's eyes.</summary>
    public void Park(Vector3 position, float heading)
    {
        Reset(position, heading, 0);
        Velocity = Vector3.zero;
        Throttle = 0;
        groundPitch = 0;
        OnGround = true;
    }

    /// <summary>
    /// Puts the craft where an autopilot flies it. The speed is what it has along its nose, so that the
    /// pilot who takes over goes on from there.
    /// </summary>
    public void Guide(Vector3 position, Vector3 velocity, Quaternion rotation, float throttle)
    {
        Position = position;
        Velocity = velocity;
        Rotation = rotation;
        Speed = Mathf.Max(Vector3.Dot(velocity, Forward), 0);
        Throttle = throttle;
        rates = Vector3.zero;
        OnGround = false;
    }

    /// <summary>Puts the wheels on the ground at the present speed and direction.</summary>
    public void TouchDown()
    {
        groundPitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(Forward.y, -1, 1)) * Mathf.Rad2Deg, 0, MaxGroundPitch);
        Rotation = Quaternion.AngleAxis(Heading, Vector3.up) * Quaternion.AngleAxis(-groundPitch, Vector3.right);
        rates = Vector3.zero;
        OnGround = true;
    }

    /// <summary>
    /// Rolling on the ground: the throttle speeds up, pulling it back at idle brakes, the rudder or the
    /// stick steers. Above the rotation speed, pulling the nose up lifts the aircraft off.
    /// The caller keeps the height at the ground.
    /// </summary>
    void Roll(FlightInput input, float dt)
    {
        float thrust = input.Boost ? BoostAcceleration : EngineAcceleration * Throttle;
        float slowing = RollingFriction + (Throttle <= 0 && input.Throttle < 0 ? Brakes : 0);
        Speed += (thrust - Drag * Speed * Speed) * dt;
        Speed = Mathf.Max(Speed - slowing * dt, 0);

        // The nose wheel steers well at walking pace and gently at speed.
        float steer = Mathf.Clamp(input.Yaw + input.Roll, -1, 1);
        float rate = Mathf.Lerp(28, 5, Speed / RotateSpeed) * Mathf.Clamp01(Speed / 4);
        float heading = Heading + steer * rate * dt;

        float wanted = Speed > RotateSpeed * 0.8f ? Mathf.Clamp01(input.Pitch) * MaxGroundPitch : 0;
        groundPitch = Mathf.MoveTowards(groundPitch, wanted, 9 * dt);
        Rotation = Quaternion.AngleAxis(heading, Vector3.up) * Quaternion.AngleAxis(-groundPitch, Vector3.right);

        var along = Quaternion.AngleAxis(heading, Vector3.up) * Vector3.forward;
        Velocity = along * Speed;
        Position += Velocity * dt;
        if (Speed >= RotateSpeed && groundPitch >= LiftOffPitch)
        {
            OnGround = false;
            Velocity = Forward * Speed;
            Position += Vector3.up * 0.1f;
        }
    }

    public void Step(FlightInput input, float dt)
    {
        Throttle = Mathf.Clamp01(Throttle + input.Throttle * 0.6f * dt);
        if (OnGround)
        {
            Roll(input, dt);
            return;
        }

        // Control surfaces need airflow.
        float authority = Mathf.Clamp(Speed / (StallSpeed * 1.3f), 0.25f, 1);
        float roll = input.Roll * RollRate;
        // The stick sets the bank angle, so letting go levels the wings. Bank has no meaning in vertical flight.
        if (Mathf.Abs(Forward.y) < 0.9f)
            roll = Mathf.Clamp((input.Roll * MaxBank - Bank) * 1.5f, -RollRate, RollRate);
        roll *= authority;
        var wanted = new Vector3(input.Pitch * PitchRate * authority, input.Yaw * YawRate * authority, roll);
        rates = Vector3.Lerp(rates, wanted, 1 - Mathf.Exp(-5 * dt));

        Rotation = Rotation
            * Quaternion.AngleAxis(rates.y * dt, Vector3.up)
            * Quaternion.AngleAxis(-rates.x * dt, Vector3.right)
            * Quaternion.AngleAxis(-rates.z * dt, Vector3.forward);

        // A banked wing pulls the aircraft around the vertical axis.
        float sine = -(Rotation * Vector3.right).y;
        float tangent = sine / Mathf.Sqrt(Mathf.Max(1 - sine * sine, 0.15f));
        float turn = 1.5f * TurnPull * tangent / Mathf.Max(Speed, StallSpeed) * Mathf.Rad2Deg;
        Rotation = Quaternion.AngleAxis(turn * dt, Vector3.up) * Rotation;

        float thrust = input.Boost ? BoostAcceleration : EngineAcceleration * Throttle;
        float drag = Drag;
        if (Aircraft.SpaceSpeed > 0)
        {
            // A rocket needs no air: the thinner it gets, the harder the engine pushes and the less holds the craft back.
            // Its computer measures the air against the ground of the world below, so the craft is as easy to
            // handle low over Mars as low over the Earth.
            thrust *= Mathf.Lerp(Aircraft.SpaceThrust, 1, Thickness);
            drag = Drag * Thickness + Aircraft.SpaceDrag;
        }
        else
        {
            // The air gets too thin for the engine between 6500 and 8500 m.
            thrust *= Mathf.Clamp01((8500 - Position.y) / 2000);
        }
        Speed += (thrust - drag * Speed * Speed - Planet.Gravity * Forward.y) * dt;
        // Pulling the throttle back at idle fires the engines against the flight, down to a standstill.
        if (Hovers && Throttle <= 0 && input.Throttle < 0) Speed = Mathf.MoveTowards(Speed, 0, RetroBrake * dt);
        Speed = Mathf.Max(Speed, Hovers ? 0 : 5);
        if (Aircraft.SpaceSpeed > 0) Speed = Mathf.Min(Speed, Aircraft.SpaceSpeed);

        float lost = 1 - Mathf.Clamp01(Speed * Speed / (StallSpeed * StallSpeed));
        float sink = lost * 25;
        // A hovering craft keeps its nose where it is and settles slowly while the engine idles.
        if (Hovers) sink = lost * SettleRate * (1 - Mathf.Clamp01(Throttle * 5));
        else if (lost > 0) TurnTowards(Vector3.down, lost * 45 * dt);

        var target = Forward * Speed + Vector3.down * sink;
        Velocity = Vector3.Lerp(Velocity, target, 1 - Mathf.Exp(-3 * dt));
        Position += Velocity * dt;
        Rotation = Rotation.normalized;
    }

    /// <summary>Rotates the nose towards a direction by the given angle.</summary>
    public void TurnTowards(Vector3 direction, float degrees)
    {
        var axis = Vector3.Cross(Forward, direction);
        if (axis.magnitude < 0.01f) return;
        Rotation = Quaternion.AngleAxis(degrees, axis.normalized) * Rotation;
    }
}
