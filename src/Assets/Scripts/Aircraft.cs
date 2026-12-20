using System;
using UnityEngine;

/// <summary>An aircraft to choose in the hangar: how it flies and what it looks like there.</summary>
public class Aircraft
{
    public string Name, Description;
    /// <summary>Metres per second: level flight at full throttle, the stall, and leaving the runway.</summary>
    public float TopSpeed, StallSpeed, RotateSpeed;
    /// <summary>
    /// Metres per second above the air, for a craft that can leave it; 0 for one whose engine needs air.
    /// The top speed holds near the ground and rises to this as the air thins.
    /// </summary>
    public float SpaceSpeed;
    public const float Mach = 343; // the speed of sound near the ground, m/s
    /// <summary>m/s² at full throttle and no speed.</summary>
    public float Acceleration;
    /// <summary>Degrees per second, and the bank in degrees that the stick holds.</summary>
    public float PitchRate, RollRate, YawRate = 14, MaxBank = 65;
    /// <summary>Height of the pilot's eyes above the ground when it stands on the runway.</summary>
    public float EyeHeight = 1.7f;
    /// <summary>Length in metres, to show every model at the same size.</summary>
    public float Length;
    /// <summary>The cabin around the pilot; None for a flyer without one.</summary>
    public CockpitStyle Style = CockpitStyle.Propeller;
    public bool Cockpit => Style != CockpitStyle.None;
    /// <summary>What it sounds like.</summary>
    public EngineKind Engine = EngineKind.Piston;
    public Func<MeshData> Model;

    /// <summary>Air resistance that makes the engine reach exactly the top speed.</summary>
    public float Drag => Acceleration / (TopSpeed * TopSpeed);
    /// <summary>How much stronger a rocket pushes where no air holds it back.</summary>
    public const float SpaceThrust = 10;
    /// <summary>What is left of the resistance where there is no air: it makes the engine reach exactly the speed in space.</summary>
    public float SpaceDrag => SpaceSpeed > 0 ? Acceleration * SpaceThrust / (SpaceSpeed * SpaceSpeed) : 0;

    public static readonly Aircraft[] All =
    {
        new Aircraft
        {
            Name = "Villám", Description = "The flying hero: jets on the back, off the ground in a few steps",
            TopSpeed = 140, StallSpeed = 18, RotateSpeed = 14, Acceleration = 10, PitchRate = 60, RollRate = 150, YawRate = 25,
            Length = 2.2f, Style = CockpitStyle.None, Engine = EngineKind.Jet, Model = AircraftGeometry.Hero,
        },
        new Aircraft
        {
            Name = "Cessna", Description = "Four seats and a propeller: slow, forgiving, at home on any runway",
            TopSpeed = 66, StallSpeed = 26, RotateSpeed = 30, Acceleration = 2.6f, PitchRate = 40, RollRate = 80,
            Length = 8.3f, Model = AircraftGeometry.Cessna,
        },
        new Aircraft
        {
            Name = "Private Jet", Description = "Two engines at the tail: fast, and still light on the controls",
            TopSpeed = 240, StallSpeed = 52, RotateSpeed = 62, Acceleration = 5.5f, PitchRate = 34, RollRate = 75,
            EyeHeight = 2.3f, Length = 15, Style = CockpitStyle.Jet, Engine = EngineKind.Jet, Model = AircraftGeometry.PrivateJet,
        },
        new Aircraft
        {
            Name = "Boeing 747", Description = "Four engines and 70 metres of airliner: needs a long runway and wide turns",
            TopSpeed = 255, StallSpeed = 70, RotateSpeed = 82, Acceleration = 3.2f, PitchRate = 14, RollRate = 26, YawRate = 6, MaxBank = 35,
            EyeHeight = 8.7f, Length = 70, Style = CockpitStyle.Airliner, Engine = EngineKind.HeavyJet, Model = AircraftGeometry.Jumbo,
        },
        new Aircraft
        {
            Name = "Star Fighter", Description = "Not from this planet: climbs straight up into space and reaches Mach 20 there",
            TopSpeed = 420, SpaceSpeed = 20 * Mach, StallSpeed = 20, RotateSpeed = 30, Acceleration = 18, PitchRate = 62, RollRate = 170, YawRate = 22,
            EyeHeight = 1.9f, Length = 13, Style = CockpitStyle.Fighter, Engine = EngineKind.Rocket, Model = AircraftGeometry.StarFighter,
        },
    };
}
