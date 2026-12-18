# AIDevMe Simulator

A first-person flying game over real terrain, made with Unity 6.

The game starts in the hangar, with hip hop on the speakers. Choose one of five aircraft: point at
it or use the arrow keys, then click or press Enter.

| Aircraft | Top speed | Take-off | Character |
|---|---|---|---|
| Villám | 500 km/h | 50 km/h | The flying hero himself: no cabin around you, turns on the spot |
| Cessna | 240 km/h | 110 km/h | Light and slow, leaves the ground after a short roll |
| Private Jet | 860 km/h | 220 km/h | Fast and still nimble |
| Boeing 747 | 920 km/h | 295 km/h | Heavy: needs most of the runway and turns slowly |
| Star Fighter | 1500 km/h | 110 km/h | A spacecraft of our own design, for when everything else is too slow |

Then comes a globe. Drag it with the mouse to spin it, zoom with the wheel and click one of the
highlighted countries: Hungary, Switzerland, the Netherlands or France. That opens a relief map of
the country with its borders, rivers, towns and all its airports: drag it, zoom, point at an
airport to read about it, and click one of the highlighted airports inside a framed flying area.
The music plays until the flight begins.

There are six flying areas:

- **Swiss Alps** (108 x 108 km), from Lake Thun to the Matterhorn and Monte Rosa, with 13 summits to visit.
- **Budakeszi, Hungary** (53 x 53 km), with the Buda Hills, Budapest and the Pilis, and 11 places to visit.
- **Budapest Airport** (53 x 53 km), around Liszt Ferenc airport, and 9 places to visit.
- **Basel** (53 x 53 km), around EuroAirport Basel Mulhouse Freiburg, where Switzerland, France and
  Germany meet, and 9 places to visit.
- **Amsterdam** (48 x 48 km), around Schiphol with its six runways, and 9 places to visit.
- **Paris** (51 x 51 km), around Charles de Gaulle, with the Eiffel Tower and 9 more places to visit.

At the four large airports (Liszt Ferenc, Basel, Schiphol, Charles de Gaulle) the runways, taxiways,
aprons, terminals, hangars and control towers are laid out as in OpenStreetMap, and clicking the
airport on the map puts you on a runway with the engine idling. Hold Shift for full throttle, keep
straight with Q / E or A / D, and pull the nose up (S) at the take-off speed of your aircraft; the
game tells you the speed. You can land again anywhere on the airport: come down gently with the
wings level, then hold Ctrl to brake. Other airports inside a flying area start you in the air
above them. The buildings have painted textures, not photographs, and you fly through them without
crashing. Every aircraft is flown from the same cockpit.

## Play

1. Install [Unity Hub](https://unity.com/download), sign in (the free Personal licence is enough)
   and install editor **6000.3 LTS** with Windows build support.
2. Double-click `Play.cmd`. The first run builds `Build/AIDevMeSimulator.exe` and takes several
   minutes; after that it starts the game directly.

Run `Play.cmd -Rebuild` after changing something. To share the game, copy the whole `Build` folder.

To work on it, add this folder in Unity Hub, open `Assets/Scenes/Main.unity` and press Play.

## Controls

In the hangar, on the globe and on the map of a country:

| Keyboard and mouse | Gamepad | Action |
|---|---|---|
| Point, or Left / Right, then click or Enter | D-pad, A | Choose the aircraft |
| Drag, or W A S D / arrows | Left stick | Spin the globe, move the map |
| Wheel, or Shift / Ctrl, Page Up / Down | Triggers | Zoom in / out |
| Click, or Enter for what is in the middle | A | Choose the country or the airport |
| Esc, Backspace or right click | B | From the map back to the globe |
| X | B | Quit, in the hangar and on the globe |

In flight:

| Keyboard and mouse | Gamepad | Action |
|---|---|---|
| S / W or Down / Up | Left stick | Nose up / down |
| A / D or Left / Right | Left stick | Bank left / right |
| Q / E | Shoulder buttons | Rudder |
| Shift / Ctrl | Triggers | Throttle up / down |
| Space | A | Boost |
| Mouse | Right stick | Look around |
| V | X | Cockpit on / off |
| U | | Head-up display (horizon, pitch ladder, bank, altitude, throttle) on / off |
| I | | Call Villám, a flying hero who joins your formation and talks to you in Hungarian on the radio; press again to say goodbye |
| 1, 2, 3 | | Swiss Alps: start at Interlaken, Aletsch glacier, Zermatt |
| 4 | | Budakeszi |
| 5 | | János-hegy, facing the lookout tower (Erzsébet-kilátó) |
| 6 | | Évi háza in Budakeszi |
| 7 | | Budapest Liszt Ferenc airport, standing on runway 31L |
| R | Y | Restart |
| Esc, then X | Start, then B | Pause, then quit |
| Esc, then G | | Pause, then back to the hangar and the globe |
| H | Select | Show / hide help |

Let go of the controls and the aircraft levels its wings. If it stalls, lower the nose and add power.

## Where to change things

| What | File |
|---|---|
| The aircraft: speeds, turn rates, eye height | `Assets/Scripts/Aircraft.cs` |
| The shapes of the aircraft in the hangar | `Assets/Scripts/AircraftGeometry.cs`, `Hangar.cs` |
| Menu music: the notes and the beat | `Tools/build_music.py`; loudness in `Assets/Scripts/MenuMusic.cs` |
| How an aircraft flies | `Assets/Scripts/FlightModel.cs` |
| Maps, places to visit, start points, the country of a map | `Assets/Scripts/Region.cs` |
| Globe: colours, zoom limits | `Assets/Scripts/Globe.cs`, `Assets/Resources/AlpsGlobe.shader` |
| Take-off and landing: brakes, steering | `Assets/Scripts/FlightModel.cs` |
| Airport: markings, building shapes and materials | `Assets/Scripts/AirportGeometry.cs` |
| Airport layout from OpenStreetMap, start runway | `Tools/build_airport.py` |
| Pavement and facade textures | `Tools/build_airport_textures.py` |
| Head-up display | `DrawAttitude` in `Assets/Scripts/Hud.cs` |
| Country borders on the globe | `Tools/build_globe.py` |
| Map of a country: screen, start height above an airport | `Assets/Scripts/CountryMap.cs` |
| Map of a country: data, colours, a new country | `Tools/build_country.py` |
| Map border, crash | `Assets/Scripts/Game.cs` |
| Lookout tower on János-hegy | `Assets/Scripts/LookoutTower.cs` |
| Évi háza | `Assets/Scripts/EviHouse.cs` |
| Villám, the wingman | `Assets/Scripts/Wingman.cs`, `WingmanGeometry.cs` |
| What Villám says | `Assets/Resources/Radio/lines.txt`, then run `Tools/build_radio.py` |
| Cockpit shape | `Assets/Scripts/CockpitGeometry.cs` |
| Cockpit materials and light | `Assets/Resources/AlpsCockpit.shader` |
| Dial artwork | `Tools/build_cockpit_atlas.py` |
| Terrain colours, snow, lakes | `Assets/Resources/AlpsTerrain.shader` |
| Sky, haze, brightness | `Assets/Resources/AlpsCommon.cginc` |
| Terrain data and sun direction | `Tools/build_terrain.py` |

Terrain shadows are part of the generated data, so the sun does not move. Alpine summits are
30 to 145 m lower than in reality because the elevation grid has one sample every 26 m.

## Data sources

Keep these credits if you share the game.

- Elevation: [Terrain Tiles](https://registry.opendata.aws/terrain-tiles/), see the
  [list of sources and attributions](https://github.com/tilezen/joerd/blob/master/docs/attribution.md).
- Borders, counties, rivers, lakes and towns: [Natural Earth](https://www.naturalearthdata.com/) (public domain).
- Airport layout and buildings: © [OpenStreetMap](https://www.openstreetmap.org/copyright) contributors, ODbL.
- Airports: [OurAirports](https://ourairports.com/data/) (public domain).
- Menu music: composed for this game by `Tools/build_music.py`; no samples.
- Radio voice: [Piper](https://github.com/OHF-Voice/piper1-gpl) with the Hungarian voice
  [imre](https://huggingface.co/rhasspy/piper-voices/tree/main/hu/hu_HU/imre/medium) (CC0).
- Land cover: © ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021)
  processed by ESA WorldCover consortium, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
