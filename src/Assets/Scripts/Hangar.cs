using System.Collections.Generic;
using UnityEngine;

/// <summary>The very first screen: the aircraft stand in a row and you choose the one to fly.</summary>
public class Hangar : MonoBehaviour
{
    const int Layer = 31; // as the globe: keeps this screen and the world apart
    const float Spacing = 2.7f, Size = 2.1f; // metres between the models, and the length each is shown at
    const float ClickDistance = 6;
    const float FloorY = -0.85f; // the polished floor under the models, which hover above it

    static readonly Color Faint = new Color(1, 1, 1, 0.7f), Accent = new Color(1, 0.78f, 0.35f);
    static int selected = 1; // stays when you come back to the hangar

    /// <summary>The aircraft you chose, or null while you are still choosing.</summary>
    public Aircraft Chosen { get; private set; }

    [System.NonSerialized] public Hud Hud;

    readonly List<Transform> models = new List<Transform>();
    readonly List<Transform> images = new List<Transform>(); // the mirror image of every model in the floor
    readonly List<Mesh> meshes = new List<Mesh>();
    readonly Vector4[] stands = new Vector4[8];
    Material material, mirror, floor, wall;
    Camera view;
    float dragged;
    bool pressing;

    void Start()
    {
        view = new GameObject("Hangar camera").AddComponent<Camera>();
        view.transform.SetParent(transform, false);
        view.transform.localPosition = new Vector3(0, 1.5f, -15.5f);
        view.transform.localRotation = Quaternion.LookRotation(new Vector3(0, 0.1f, 0) - view.transform.localPosition);
        view.cullingMask = 1 << Layer;
        view.fieldOfView = 34;
        view.nearClipPlane = 1;
        view.farClipPlane = 60;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(0.012f, 0.02f, 0.04f);

        material = new Material(Resources.Load<Shader>("AlpsModel"));
        mirror = new Material(material);
        mirror.SetFloat("_Mirror", 1);
        mirror.SetFloat("_FloorY", transform.position.y + FloorY);
        floor = new Material(Resources.Load<Shader>("AlpsHangar"));
        floor.SetFloat("_FloorY", transform.position.y + FloorY);
        wall = new Material(floor);
        wall.SetFloat("_Wall", 1);

        // The floor reaches from behind the camera to the wall at the far end.
        var ground = new MeshData();
        ground.Quad(new Vector3(-45, FloorY, -18), new Vector3(45, FloorY, -18), new Vector3(45, FloorY, 14), new Vector3(-45, FloorY, 14), Vector3.up, Color.white);
        meshes.Add(Show(ground.ToObject("Floor", transform, floor)));
        var end = new MeshData();
        end.Quad(new Vector3(-45, FloorY, 14), new Vector3(45, FloorY, 14), new Vector3(45, 24, 14), new Vector3(-45, 24, 14), Vector3.back, Color.white);
        meshes.Add(Show(end.ToObject("Wall", transform, wall)));
        // Everything under this is upside down, under the floor.
        var below = new GameObject("Mirror images").transform;
        below.SetParent(transform, false);
        below.localPosition = new Vector3(0, FloorY, 0);
        below.localScale = new Vector3(1, -1, 1);

        for (int i = 0; i < Aircraft.All.Length; i++)
        {
            var aircraft = Aircraft.All[i];
            var stand = new GameObject(aircraft.Name).transform;
            stand.SetParent(transform, false);
            stand.localPosition = new Vector3((i - (Aircraft.All.Length - 1) / 2f) * Spacing, 0, 0);
            var shape = aircraft.Model();
            var model = shape.ToObject("Model", stand, material);
            // Every model is shown at the same length, whatever its real size.
            var mesh = Show(model);
            model.transform.localScale = Vector3.one * (Size / aircraft.Length);
            model.transform.localPosition = -mesh.bounds.center * (Size / aircraft.Length);
            meshes.Add(mesh);
            models.Add(stand);

            var image = new GameObject(aircraft.Name).transform;
            image.SetParent(below, false);
            image.localPosition = stand.localPosition - below.localPosition;
            var copy = shape.ToObject("Model", image, mirror);
            meshes.Add(Show(copy));
            copy.transform.localScale = model.transform.localScale;
            copy.transform.localPosition = model.transform.localPosition;
            images.Add(image);
        }
        Hud.Hangar = this;
    }

    void Update()
    {
        if (Chosen != null || models.Count == 0) return;
        float dt = Time.unscaledDeltaTime;

        selected = Mathf.Clamp(selected + Controls.MenuStep, 0, models.Count - 1);
        // The pointer selects the model it is over.
        if (Controls.PointerDelta != Vector2.zero || Controls.PointerPressed)
        {
            var pointer = Controls.Pointer;
            for (int i = 0; i < models.Count; i++)
            {
                var onScreen = view.WorldToScreenPoint(models[i].position);
                if (Mathf.Abs(onScreen.x - pointer.x) < Screen.height * 0.11f && Mathf.Abs(onScreen.y - pointer.y) < Screen.height * 0.2f) selected = i;
            }
        }

        for (int i = 0; i < models.Count; i++)
        {
            // The selected aircraft comes forward and turns; the others wait, seen from the front left.
            bool mine = i == selected;
            float scale = Mathf.Lerp(models[i].localScale.x, mine ? 1.35f : 0.85f, 1 - Mathf.Exp(-8 * dt));
            models[i].localScale = Vector3.one * scale;
            var rest = Quaternion.Euler(-8, 215, 0);
            models[i].localRotation = mine
                ? models[i].localRotation * Quaternion.Euler(0, 35 * dt, 0)
                : Quaternion.Slerp(models[i].localRotation, rest, 1 - Mathf.Exp(-4 * dt));
        }

        if (Controls.PointerPressed)
        {
            pressing = true;
            dragged = 0;
        }
        bool clicked = false;
        if (pressing)
        {
            dragged += Controls.PointerDelta.magnitude;
            if (!Controls.PointerHeld)
            {
                pressing = false;
                clicked = dragged < ClickDistance;
            }
        }
        if (clicked || Controls.GlobeChoosePressed)
        {
            Chosen = Aircraft.All[selected];
            Hud.Hangar = null;
        }
        if (Controls.QuitPressed) Application.Quit();
    }

    /// <summary>The mirror images and the shadows on the floor follow the models.</summary>
    void LateUpdate()
    {
        for (int i = 0; i < models.Count; i++)
        {
            images[i].localRotation = models[i].localRotation;
            images[i].localScale = models[i].localScale;
            stands[i] = new Vector4(models[i].position.x, models[i].position.z, models[i].localScale.x * Size * 0.55f);
        }
        floor.SetVectorArray("_Stands", stands);
        floor.SetFloat("_StandCount", models.Count);
    }

    /// <summary>Puts an object on the layer of this screen.</summary>
    static Mesh Show(GameObject shown)
    {
        shown.layer = Layer;
        return shown.GetComponent<MeshFilter>().sharedMesh;
    }

    /// <summary>Draws the names and the figures of the selected aircraft. Called by the HUD, in its layout for a height of 1080.</summary>
    public void Draw(Hud hud, float width, float scale)
    {
        hud.Label(new Rect(0, 60, width, 64), "Choose your aircraft", 50, Color.white, TextAnchor.MiddleCenter);
        hud.Label(new Rect(0, 130, width, 30), "Point or use the arrow keys  ·  Click or Enter to fly it  ·  X to quit", 20, Faint, TextAnchor.MiddleCenter);
        for (int i = 0; i < models.Count; i++)
        {
            float x = view.WorldToScreenPoint(models[i].position).x / scale;
            bool mine = i == selected;
            hud.Label(new Rect(x - 200, 660, 400, 40), Aircraft.All[i].Name, mine ? 32 : 24, mine ? Accent : Faint, TextAnchor.MiddleCenter);
        }
        var aircraft = Aircraft.All[selected];
        Hud.Panel(new Rect(width / 2 - 560, 800, 1120, 150));
        hud.Label(new Rect(0, 812, width, 36), aircraft.Description, 24, Color.white, TextAnchor.MiddleCenter);
        Figure(hud, width / 2 - 420, "TOP SPEED", aircraft.SpaceSpeed > 0
            ? $"Mach {aircraft.SpaceSpeed / Aircraft.Mach:0}" : $"{aircraft.TopSpeed * 3.6f:0} km/h");
        Figure(hud, width / 2 - 140, "TAKE-OFF", $"{aircraft.RotateSpeed * 3.6f:0} km/h");
        Figure(hud, width / 2 + 140, "STALL", $"{aircraft.StallSpeed * 3.6f:0} km/h");
        Figure(hud, width / 2 + 420, "ROLL", $"{aircraft.RollRate:0}° / s");
    }

    void Figure(Hud hud, float x, string name, string value)
    {
        hud.Label(new Rect(x - 130, 862, 260, 22), name, 15, Faint, TextAnchor.MiddleCenter);
        hud.Label(new Rect(x - 130, 886, 260, 44), value, 32, Color.white, TextAnchor.MiddleCenter);
    }

    void OnDestroy()
    {
        if (Hud != null && Hud.Hangar == this) Hud.Hangar = null;
        foreach (var mesh in meshes) Destroy(mesh);
        foreach (var used in new[] { material, mirror, floor, wall }) Destroy(used);
    }
}
