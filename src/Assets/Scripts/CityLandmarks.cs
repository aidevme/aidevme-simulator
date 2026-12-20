using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The hand-made landmarks of Basel. Outlines, positions and total heights come from the map data;
/// the heights of eaves, stages and roofs are estimated from photos.
/// </summary>
public partial class CityGeometry
{
    /// <summary>The minster: aisles on the outline, the nave and the transept above them, two towers at the west front.</summary>
    void Minster(List<Vector2> ring, float floor, List<(List<Vector2> ring, float height)> towers)
    {
        var frame = Around(ring);
        // The frame runs from the towers to the choir.
        var front = Vector2.zero;
        foreach (var tower in towers) front += AirportGeometry.Centre(tower.ring) / towers.Count;
        if (towers.Count > 0 && Vector2.Dot(front - frame.Centre, frame.U) > 0)
            frame = new Frame { Centre = frame.Centre, U = -frame.U, V = -frame.V, HalfLength = frame.HalfLength, HalfWidth = frame.HalfWidth };
        // The outline also holds chapels on one side: the nave lies on the line between the towers.
        if (towers.Count > 0) frame.Centre += frame.V * Vector2.Dot(front - frame.Centre, frame.V);
        const float nave = 7, aisles = 16.5f, arm = 20;
        float length = frame.HalfLength, crossing = length * 0.45f;
        float aisle = floor + 14, eaves = floor + 24, ridge = floor + 33;

        Walls(Gothic, ring, ring, floor - 4, aisle, floor, 8, 16, White);
        Top(RoofTiles, ring, aisle, 4, new Color32(200, 200, 200, 255));
        // The roofs of the aisles lean against the nave.
        foreach (int side in new[] { -1, 1 })
            Quad(RoofTiles, Point(frame.At(-length + 7, side * aisles), aisle - 0.3f), Point(frame.At(crossing, side * aisles), aisle - 0.3f),
                Point(frame.At(crossing, side * nave), aisle + 5), Point(frame.At(-length + 7, side * nave), aisle + 5), White, 4, 4);

        var box = frame.Box(-length + 7, length - 6, -nave, nave);
        Walls(Sandstone, box, box, aisle, eaves, floor, 4, 4, White);
        Gable(frame, -length + 7, length - 6, nave, eaves, ridge, Tiles, 6, White, Sandstone, White);

        var cross = frame.Turned;
        cross.Centre = frame.At(crossing, 0);
        box = cross.Box(-arm, arm, -nave, nave);
        Walls(Gothic, box, box, floor - 4, eaves, floor, 7, 24, White);
        Gable(cross, -arm, arm, nave, eaves, ridge - 0.5f, Tiles, 6, White, Sandstone, White);

        float turn = Mathf.Atan2(frame.U.y, frame.U.x) / (Mathf.PI / 4) + 0.5f;
        foreach (var (outline, height) in towers)
        {
            // A square shaft, an eight-sided belfry and the stone spire.
            var centre = AirportGeometry.Centre(outline);
            float size = Around(outline).HalfWidth, shaft = floor + height * 0.58f, belfry = floor + height * 0.76f;
            Walls(Sandstone, outline, outline, floor - 4, shaft, floor, 4, 4, White);
            Top(Sandstone, outline, shaft, 4, White);
            var octagon = Circle(centre, size * 0.98f, 8, turn);
            Walls(Gothic, octagon, octagon, shaft, belfry, shaft - 4, size * 0.75f, 12, White);
            Pyramid(Sandstone, Circle(centre, size * 1.05f, 8, turn), belfry, centre, floor + height, 4, new Color32(235, 225, 225, 255));
            foreach (var corner in outline)
            {
                var pinnacle = Vector2.Lerp(corner, centre, 0.14f);
                Pyramid(Sandstone, Circle(pinnacle, size * 0.2f, 4, turn), shaft, pinnacle, shaft + height * 0.11f, 4, White);
            }
        }
    }

    /// <summary>
    /// The second tower of Roche. The map has only its outline, so the steps are made here like those
    /// of the first tower, along the length of the outline: the steps face south, the top is at the north end.
    /// </summary>
    void SteppedTower(List<Vector2> ring, float floor, float top)
    {
        const int steps = 16;
        var frame = Around(ring);
        var north = frame.U.y > 0 ? frame.U : -frame.U;
        float start = Vector2.Dot(frame.Centre, north) - frame.HalfLength, height = top - floor;
        for (int k = 0; k < steps; k++)
        {
            var part = Cut(ring, north, start + frame.HalfLength * 2 * 0.55f * k / (steps - 1));
            if (part.Count < 3) break;
            float y0 = k == 0 ? floor - 3 : floor + height * k / steps, y1 = floor + height * (k + 1) / steps;
            Walls(Bands, part, part, y0, y1, floor, 8, 8, White);
            Top(Roof, part, y1, 10, White);
        }
    }

    void RathausTower(List<Vector2> ring, float floor, float top)
    {
        float eaves = floor + (top - floor) * 0.7f;
        Walls(Facade, ring, ring, floor - 3, eaves, floor, 8, 7, new Color32(214, 88, 70, 255));
        Pyramid(Tiles, Inset(ring, -0.4f), eaves, AirportGeometry.Centre(ring), top, 4, White);
    }

    /// <summary>Basel SBB: the long stone front, the hall with its great window and the two clock towers.</summary>
    void Station(List<Vector2> ring, float floor, float top)
    {
        var frame = Around(ring);
        // The front looks north, to the Centralbahnplatz.
        if (frame.V.y < 0) frame = new Frame { Centre = frame.Centre, U = -frame.U, V = -frame.V, HalfLength = frame.HalfLength, HalfWidth = frame.HalfWidth };
        Walls(Facade, ring, ring, floor - 3, top, floor, 8, 7.5f, PaleStone);
        Hipped(ring, top, 4, 6, RoofTiles, Slate);

        float front = frame.HalfWidth;
        var hall = frame.Box(-16, 16, front - 24, front + 1.5f);
        Walls(Masonry, hall, hall, floor - 3, floor + 22, floor, 4, 4, White);
        var across = frame.Turned;
        across.Centre = frame.At(0, front - 11.25f);
        Gable(across, -12.75f, 12.75f, 16, floor + 22, floor + 29, Metal, 4, Copper, Masonry, White);
        Quad(Glass, Point(frame.At(-9, front + 1.7f), floor + 4), Point(frame.At(9, front + 1.7f), floor + 4),
            Point(frame.At(9, front + 1.7f), floor + 19), Point(frame.At(-9, front + 1.7f), floor + 19), White, 6, 8);
        foreach (int side in new[] { -1, 1 })
        {
            var tower = frame.Box(side * 21 - 3.5f, side * 21 + 3.5f, front - 7.5f, front - 0.5f);
            Walls(Masonry, tower, tower, floor - 3, floor + 27, floor, 4, 4, White);
            Pyramid(Metal, Inset(tower, -0.4f), floor + 27, frame.At(side * 21, front - 4), floor + 35, 4, Copper);
        }
    }

    /// <summary>The round tower of the Bank for International Settlements: wide at the foot, a waist, a wider top.</summary>
    void BisTower(List<Vector2> ring, float floor, float top)
    {
        var bronze = new Color32(196, 156, 116, 255);
        float height = top - floor;
        var foot = AirportGeometry.Scaled(ring, 1.16f);
        var crown = AirportGeometry.Scaled(ring, 1.05f);
        Walls(Glass, foot, ring, floor - 3, floor + height * 0.24f, floor, 6, 8, bronze);
        Walls(Glass, ring, ring, floor + height * 0.24f, floor + height * 0.78f, floor, 6, 8, bronze);
        Walls(Glass, ring, crown, floor + height * 0.78f, top, floor, 6, 8, bronze);
        Top(Roof, crown, top, 10, White);
    }

    /// <summary>The Markthalle: a low market building under a concrete dome.</summary>
    void Dome(List<Vector2> ring, float floor, float top)
    {
        const float wall = 12;
        Walls(Facade, ring, ring, floor - 3, floor + wall, floor, 8, 6, PaleStone);
        Top(Roof, ring, floor + wall, 10, White);
        float radius = Mathf.Min(Around(ring).HalfWidth * 0.95f, 30), rise = top - floor - wall;
        var profile = new float[14];
        for (int i = 0; i < 7; i++)
        {
            profile[i * 2] = radius * Mathf.Cos(i * Mathf.PI / 12);
            profile[i * 2 + 1] = wall + rise * Mathf.Sin(i * Mathf.PI / 12);
        }
        Turned(AirportGeometry.Centre(ring), floor, new Color32(176, 178, 174, 255), 32, profile);
    }

    /// <summary>St. Jakob-Park: pale walls, a roof over the stands, seats in the blue and red of the club, the pitch.</summary>
    void Stadium(List<Vector2> ring, float floor, float top)
    {
        List<Vector2> Size(float scale) => AirportGeometry.Scaled(ring, scale);
        Walls(Metal, ring, ring, floor - 3, top - 3, floor, 4, 4, new Color32(236, 240, 248, 255));
        Walls(Metal, Size(1.03f), Size(0.66f), top, top - 3.5f, top, 4, 4, White, true);
        float middle = Mathf.Lerp(floor + 1, top - 7, 0.5f);
        Walls(Plain, Size(0.5f), Size(0.71f), floor + 1, middle, floor, 1, 1, new Color32(44, 74, 168, 255), true);
        Walls(Plain, Size(0.71f), Size(0.92f), middle, top - 7, floor, 1, 1, new Color32(196, 44, 44, 255), true);
        Top(Plain, Size(0.5f), floor + 0.6f, 1, new Color32(70, 136, 62, 255));
    }

    /// <summary>The Spalentor: the square gate tower with its pointed tiled roof between two round towers.</summary>
    void Spalentor(List<Vector2> ring, float floor, float top)
    {
        var stone = new Color32(226, 214, 196, 255);
        // The gate looks out of the old town along the Spalenvorstadt, to the west-north-west.
        const float bearing = 295 * Mathf.Deg2Rad;
        var outward = new Vector2(Mathf.Sin(bearing), Mathf.Cos(bearing));
        var gate = new Frame { Centre = Around(ring).Centre, U = outward, V = new Vector2(-outward.y, outward.x) };
        float eaves = top - 15;

        var tower = gate.Box(-5.5f, 4, -5, 5);
        Walls(Masonry, tower, tower, floor - 3, eaves, floor, 4, 4, stone);
        Pyramid(Tiles, Inset(tower, -0.5f), eaves, gate.At(-0.75f, 0), top, 4, White);
        foreach (int side in new[] { -1, 1 })
        {
            var centre = gate.At(5, side * 6.5f);
            List<Vector2> round = Circle(centre, 3.3f, 12), battlements = Circle(centre, 3.9f, 12);
            Walls(Masonry, round, round, floor - 3, eaves + 0.5f, floor, 4, 4, stone);
            Walls(Masonry, round, battlements, eaves + 0.5f, eaves + 1.5f, floor, 4, 4, stone);
            Walls(Masonry, battlements, battlements, eaves + 1.5f, eaves + 3, floor, 4, 4, stone);
            Top(Roof, battlements, eaves + 2.4f, 10, White);
        }
        var fore = gate.Box(8, 13, -6, 6);
        Walls(Masonry, fore, fore, floor - 3, floor + 7, floor, 4, 4, stone);
        Top(Roof, fore, floor + 6.2f, 10, White);
        // The dark gateway on the town side and on the outside.
        var dark = new Color32(44, 40, 38, 255);
        foreach (float a in new[] { -5.6f, 13.1f })
            Quad(Plain, Point(gate.At(a, -2.2f), floor), Point(gate.At(a, 2.2f), floor),
                Point(gate.At(a, 2.2f), floor + 6), Point(gate.At(a, -2.2f), floor + 6), dark, 1, 1);
    }

    /// <summary>The television tower of St. Chrischona: a concrete shaft, the decks, and the red and white mast.</summary>
    void TvTower(Vector2 centre, float floor)
    {
        Turned(centre, floor, new Color32(206, 204, 196, 255), 20,
            8, -5, 6.5f, 20, 5, 60, 4.2f, 96, 9.5f, 101, 9.5f, 107, 7.5f, 107.5f, 7.5f, 112,
            11, 115, 11, 122, 6.5f, 125, 4, 126, 3.6f, 152, 1.8f, 153);
        for (int k = 0; k < 7; k++)
        {
            var paint = k % 2 == 0 ? new Color32(204, 52, 40, 255) : new Color32(236, 236, 232, 255);
            Turned(centre, floor, paint, 8, 1.8f - k * 0.2f, 153 + k * 14, 1.6f - k * 0.2f, 167 + k * 14);
        }
    }

    /// <summary>The pylon at the point where the three countries meet: a silver spindle with three wings.</summary>
    void Pylon(Vector2 place, float floor, float top)
    {
        var silver = new Color32(200, 205, 212, 255);
        float height = top - floor;
        Turned(place, floor - 1, silver, 10, 1.5f, 0, 1.0f, height * 0.55f, 0.12f, height + 1);
        for (int wing = 0; wing < 3; wing++)
        {
            float a = wing * 2 * Mathf.PI / 3;
            var tip = place + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4.5f;
            var normal = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
            Mesh(Plain).Triangle(Point(place, floor), Point(tip, floor), Point(place, floor + height * 0.7f), normal, silver);
        }
    }
}
