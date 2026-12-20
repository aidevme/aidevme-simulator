using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Builds the cockpit of the chosen aircraft, moves its instruments and controls, and renders its sun shadows.</summary>
public class Cockpit : MonoBehaviour
{
    const int ShadowSize = 2048;

    Transform airspeed, altitude, altitudeThousands, climb, rpm, turn, headingCard, propeller, stick, wheel;
    readonly List<Transform> throttles = new List<Transform>();
    readonly List<Mesh> meshes = new List<Mesh>();
    CockpitParts parts;
    Mesh body;
    Material surface, glass, shadowMaterial;
    RenderTexture shadowMap;
    CommandBuffer commands;
    Vector3 stickPosition; // smoothed pitch, yaw, roll input
    float shownRpm = 2000;

    /// <summary>Builds the cockpit of an aircraft, in place of the one before.</summary>
    public void Build(Aircraft aircraft)
    {
        if (surface == null)
        {
            var atlas = Resources.Load<Texture2D>("CockpitAtlas");
            atlas.anisoLevel = 8;
            Shader.SetGlobalTexture("_CockpitAtlas", atlas);
            surface = new Material(Resources.Load<Shader>("AlpsCockpit"));
            glass = new Material(Resources.Load<Shader>("AlpsGlass"));
            shadowMaterial = new Material(Resources.Load<Shader>("AlpsCockpitShadow"));
            shadowMap = new RenderTexture(ShadowSize, ShadowSize, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            commands = new CommandBuffer { name = "Cockpit shadows" };
            Shader.SetGlobalTexture("_CockpitShadow", shadowMap);
        }
        Clear();
        // A flyer without a cabin still gets one, for when you switch it on with V.
        parts = CockpitGeometry.Build(aircraft.Style);

        Transform Add(string name, MeshData data, Vector3 position, Material material, Transform parent = null)
        {
            var part = data.ToObject(name, parent != null ? parent : transform, material);
            meshes.Add(part.GetComponent<MeshFilter>().sharedMesh);
            part.transform.localPosition = position;
            return part.transform;
        }
        Vector3 Above(Vector3 dial, float distance) => dial - new Vector3(0, 0, distance);

        body = Add("Body", parts.Body, Vector3.zero, surface).GetComponent<MeshFilter>().sharedMesh;
        if (parts.Dials)
        {
            var needle = CockpitGeometry.Needle(CockpitGeometry.DialRadius * 0.82f, 0.0024f);
            airspeed = Add("Airspeed", needle, Above(CockpitGeometry.Airspeed, 0.003f), surface);
            altitudeThousands = Add("Altitude, 10 000 m per turn", CockpitGeometry.Needle(CockpitGeometry.DialRadius * 0.5f, 0.0042f),
                Above(CockpitGeometry.Altimeter, 0.0025f), surface);
            altitude = Add("Altitude, 1000 m per turn", needle, Above(CockpitGeometry.Altimeter, 0.0045f), surface);
            climb = Add("Climb rate", needle, Above(CockpitGeometry.Climb, 0.003f), surface);
            rpm = Add("RPM", CockpitGeometry.Needle(CockpitGeometry.SmallDialRadius * 0.8f, 0.0021f), Above(CockpitGeometry.Rpm, 0.003f), surface);
            turn = Add("Turn coordinator", CockpitGeometry.TurnSymbol(), Above(CockpitGeometry.TurnRate, 0.003f), surface);
            headingCard = Add("Heading card", CockpitGeometry.HeadingCard(), Above(CockpitGeometry.Heading, 0.0008f), surface);
            Add("Heading marker", CockpitGeometry.HeadingMarker(), Above(CockpitGeometry.Heading, 0.003f), surface);
        }
        stick = Add("Controls", parts.Stick, parts.StickPivot, surface);
        if (parts.Wheel != null) wheel = Add("Yoke", parts.Wheel, parts.WheelHub, surface, stick);
        foreach (var pivot in parts.ThrottlePivots) throttles.Add(Add("Throttle", parts.Throttle, pivot, surface));
        if (parts.Propeller) propeller = Add("Propeller", CockpitGeometry.Propeller(), CockpitGeometry.PropellerHub, glass);
        Add("Windows", parts.Glass, Vector3.zero, glass);
        Shader.SetGlobalVector("_CockpitShield", parts.Shield);
        Shader.SetGlobalVector("_EngineData", new Vector4(0.3f, parts.Holographic ? 1 : 0, 0, 0));
    }

    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
        foreach (var mesh in meshes)
        {
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
        meshes.Clear();
        throttles.Clear();
        airspeed = altitude = altitudeThousands = climb = rpm = turn = headingCard = propeller = stick = wheel = null;
    }

    /// <summary>Updates instruments and controls. The dial scales are drawn by Tools/build_cockpit_atlas.py.</summary>
    public void Refresh(FlightModel flight, FlightInput input)
    {
        if (parts == null) return;
        float dt = Time.deltaTime;
        shownRpm = Mathf.Lerp(shownRpm, input.Boost ? 3000 : 900 + 1800 * flight.Throttle, 1 - Mathf.Exp(-3 * dt));
        if (parts.Dials)
        {
            Point(airspeed, Mathf.Lerp(-150, 150, flight.Speed * 3.6f / 900));
            Point(altitudeThousands, flight.Position.y * 0.036f);
            Point(altitude, flight.Position.y % 1000 * 0.36f);
            Point(climb, Mathf.Lerp(-150, 150, flight.Velocity.y / 100 + 0.5f));
            Point(turn, Mathf.Clamp(flight.Bank, -60, 60) * 0.5f);
            Point(headingCard, -flight.Heading);
            Point(rpm, Mathf.Lerp(-150, 150, shownRpm / 3500));
        }
        // The screens are drawn by the shader from these numbers.
        Shader.SetGlobalVector("_FlightData", new Vector4(flight.Speed * 3.6f, flight.Position.y, flight.Heading, flight.Velocity.y));
        Shader.SetGlobalVector("_EngineData", new Vector4(Mathf.InverseLerp(900, 3000, shownRpm), parts.Holographic ? 1 : 0, 0, 0));

        stickPosition = Vector3.Lerp(stickPosition, new Vector3(input.Pitch, input.Yaw, input.Roll), 1 - Mathf.Exp(-9 * dt));
        switch (parts.Control)
        {
            case ControlKind.Stick:
                stick.localRotation = Quaternion.Euler(-stickPosition.x * 12, 0, -stickPosition.z * 12);
                break;
            case ControlKind.PanelYoke:
                // Pulled towards you for nose up, turned like a steering wheel to bank.
                stick.localPosition = parts.StickPivot - new Vector3(0, 0, stickPosition.x * 0.04f);
                stick.localRotation = Quaternion.Euler(0, 0, -stickPosition.z * 50);
                break;
            case ControlKind.ColumnYoke:
                stick.localRotation = Quaternion.Euler(-stickPosition.x * 7, 0, 0);
                wheel.localRotation = Quaternion.Euler(0, 0, -stickPosition.z * 45);
                break;
        }
        for (int i = 0; i < throttles.Count; i++)
        {
            if (parts.Plunger) throttles[i].localPosition = parts.ThrottlePivots[i] - new Vector3(0, 0, (1 - flight.Throttle) * 0.05f);
            else throttles[i].localRotation = Quaternion.Euler(Mathf.Lerp(-35, 35, flight.Throttle), 0, 0);
        }
        if (propeller != null) propeller.Rotate(0, 0, -110 * dt, Space.Self); // the blur appears to turn slowly, as on film
    }

    /// <summary>Passes the attitude and position to the shaders and renders the shadow map.</summary>
    public void RefreshLight(FlightModel flight, Vector3 mapPosition, Vector3 sunDirection)
    {
        if (!gameObject.activeSelf || parts == null) return;
        float bank = flight.Bank * Mathf.Deg2Rad, heading = flight.Heading * Mathf.Deg2Rad;
        Shader.SetGlobalVector("_Attitude", new Vector4(Mathf.Sin(bank), Mathf.Cos(bank),
            Mathf.Asin(Mathf.Clamp(flight.Forward.y, -1, 1)) * Mathf.Rad2Deg, 0));
        Shader.SetGlobalVector("_MapCentre", new Vector4(mapPosition.x, mapPosition.z, Mathf.Sin(heading), Mathf.Cos(heading)));
        Shader.SetGlobalMatrix("_WorldToCockpit", transform.worldToLocalMatrix);

        CockpitGeometry.ShadowAxes(Quaternion.Inverse(flight.Rotation) * sunDirection, parts.ShadowCentre, parts.ShadowExtent,
            out var right, out var up, out var toSun);
        Shader.SetGlobalVector("_ShadowRight", right);
        Shader.SetGlobalVector("_ShadowUp", up);
        Shader.SetGlobalVector("_ShadowToSun", toSun);
        commands.Clear();
        commands.SetRenderTarget(shadowMap);
        commands.ClearRenderTarget(false, true, Color.clear);
        commands.DrawMesh(body, Matrix4x4.identity, shadowMaterial, 0, 0);
        Graphics.ExecuteCommandBuffer(commands);
    }

    static void Point(Transform part, float clockwise) => part.localRotation = Quaternion.Euler(0, 0, -clockwise);

    void OnDestroy()
    {
        if (shadowMap != null) shadowMap.Release();
        commands?.Release();
    }
}
