using UnityEngine;

/// <summary>Villám, who flies in on request, waves, and stays in formation until sent away.</summary>
public class Wingman : MonoBehaviour
{
    const float Arrival = 2.5f, Departure = 2.5f, Waving = 4, RollEvery = 14, RollTime = 1.4f; // seconds
    static readonly Vector3 Slot = new Vector3(2.7f, 0.9f, 8), Behind = new Vector3(14, -5, -25), Away = new Vector3(60, 90, 420);

    Transform leftArm, rightArm, scarf, leftFlame, rightFlame;
    Quaternion heading;
    float time; // since arriving, or since leaving

    /// <summary>True from the call until the wingman is sent away.</summary>
    public bool Present { get; private set; }

    public void Build(Material material)
    {
        WingmanGeometry.Body().ToObject("Body", transform, material);
        leftArm = Part(WingmanGeometry.Arm(), "Left arm", material, Mirror(WingmanGeometry.Shoulder));
        leftArm.localScale = new Vector3(-1, 1, 1);
        rightArm = Part(WingmanGeometry.Arm(), "Right arm", material, WingmanGeometry.Shoulder);
        scarf = Part(WingmanGeometry.Scarf(), "Scarf", material, WingmanGeometry.Neck);
        leftFlame = Part(WingmanGeometry.Flame(), "Left flame", material, Mirror(WingmanGeometry.Nozzle));
        rightFlame = Part(WingmanGeometry.Flame(), "Right flame", material, WingmanGeometry.Nozzle);
        transform.localScale = Vector3.one * 1.25f;
        gameObject.SetActive(false);
    }

    Transform Part(MeshData data, string title, Material material, Vector3 position)
    {
        var part = data.ToObject(title, transform, material).transform;
        part.localPosition = position;
        return part;
    }

    static Vector3 Mirror(Vector3 v) => new Vector3(-v.x, v.y, v.z);

    public void Toggle(FlightModel flight)
    {
        if (!gameObject.activeSelf) heading = flight.Rotation;
        Present = !Present;
        time = 0;
        gameObject.SetActive(true);
    }

    /// <summary>Moves with the aircraft. The ground height keeps the wingman out of the terrain.</summary>
    public void Refresh(FlightModel flight, MapData map, Vector3 origin, float dt)
    {
        if (!gameObject.activeSelf) return;
        time += dt;
        if (!Present && time > Departure)
        {
            gameObject.SetActive(false);
            return;
        }

        // Follow the aircraft's turns a little late, so that the formation looks flown.
        heading = Quaternion.Slerp(heading, flight.Rotation, 1 - Mathf.Exp(-4 * dt));
        float t = Time.time, progress = Mathf.Clamp01(time / (Present ? Arrival : Departure));
        var place = Present
            ? Vector3.Lerp(Behind, Slot, Mathf.SmoothStep(0, 1, progress))
            : Vector3.Lerp(Slot, Away, progress * progress);
        place += new Vector3(Mathf.Sin(t * 0.9f) * 0.5f, Mathf.Sin(t * 1.3f) * 0.35f, Mathf.Sin(t * 0.6f) * 0.8f);
        var position = flight.Position + heading * place;
        position.y = Mathf.Max(position.y, map.Height(position.x + origin.x, position.z + origin.z) + 4);

        float roll = Mathf.Sin(t * 0.9f + 1.5f) * -12;
        float sinceRoll = Present ? (time - Waving) % RollEvery - (RollEvery - RollTime) : -1;
        if (time > Waving && sinceRoll > 0) roll += Mathf.SmoothStep(0, 360, sinceRoll / RollTime);
        float climb = Present ? -8 : -8 - 20 * progress;
        // The scene is as far below the map as its origin is high.
        transform.SetPositionAndRotation(position - Vector3.up * origin.y, heading * Quaternion.Euler(climb, 0, roll));

        // The left arm points ahead; the right one waves on arrival and then rests at the side.
        bool waving = Present && time > Arrival * 0.6f && time < Arrival * 0.6f + Waving;
        leftArm.localRotation = Quaternion.Euler(-4, 6, 0);
        var target = waving ? Quaternion.Euler(-50, 35 + 30 * Mathf.Sin(t * 9), 0) : Quaternion.Euler(6, 168, 0);
        rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, target, 1 - Mathf.Exp(-12 * dt));
        scarf.localRotation = Quaternion.Euler(Mathf.Sin(t * 11) * 7, Mathf.Sin(t * 7) * 9, 0);
        float thrust = (Present && progress >= 1 ? 0.8f : 1.5f) * (0.85f + 0.15f * Mathf.Sin(t * 47));
        leftFlame.localScale = rightFlame.localScale = new Vector3(1, 1, thrust);
    }
}
