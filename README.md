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
| Star Fighter | 1500 km/h, Mach 20 in space | 110 km/h | A spacecraft of our own design, for when everything else is too slow; the only one that reaches Mars |

Then comes a globe. Drag it with the mouse to spin it, zoom with the wheel and click one of the
highlighted countries: Hungary, Switzerland, the Netherlands or France. That opens a relief map of
the country with its borders, rivers, towns and all its airports: drag it, zoom, point at an
airport to read about it, and click one of the highlighted airports inside a framed flying area.
The music plays until the flight begins.

There are six flying areas on Earth, and one on Mars:

- **Swiss Alps** (108 x 108 km), from Lake Thun to the Matterhorn and Monte Rosa, with 13 summits to visit.
- **Budakeszi, Hungary** (53 x 53 km), with the Buda Hills, Budapest and the Pilis, and 11 places to visit.
- **Budapest Airport** (53 x 53 km), around Liszt Ferenc airport, and 9 places to visit.
- **Basel** (53 x 53 km), around EuroAirport Basel Mulhouse Freiburg, where Switzerland, France and
  Germany meet, and 9 places to visit. Over the city the landmarks stand where they really are: the
  two stepped Roche towers, the minster with its patterned roof, the Rathaus, the Spalentor, the
  Messeturm and the exhibition halls, the round BIS tower and the SBB station, St. Jakob-Park, the
  Roche site and the Novartis Campus, the television tower on St. Chrischona, and the bridges over the
  Rhine from the Schwarzwaldbrücke to the Dreiländerbrücke. Outlines and heights are those of
  OpenStreetMap; the textures are painted, not photographs, and you fly through them without crashing.
- **Amsterdam** (48 x 48 km), around Schiphol with its six runways, and 9 places to visit.
- **Paris** (51 x 51 km), around Charles de Gaulle, with the Eiffel Tower and 9 more places to visit.
- **Mars: Jezero crater** (64 x 64 km), the dry lake where the rover Perseverance landed in 2021, with
  its river delta, the valley Neretva Vallis that fed it, the crater rim and 5 places to visit. It is
  not on the globe: only the Star Fighter gets there, through hyperspace.

**To Mars.** In the Star Fighter press H, anywhere and at any height. The stars stretch into a tunnel
of light, and when it closes you are 150 km above Mars with the round, rust-coloured planet under a
black sky. The autopilot then lands the craft by itself in a little under a minute: a dive towards
the crater, a pull-out low over the floor, and straight down onto the wheels on flat ground beside
Octavia E. Butler Landing, the place where Perseverance came down. Sit back and watch, look around
with the mouse, or move the stick or the throttle to take over and fly yourself.

On Mars the sky is butterscotch, the sun small and pale with a blue glow, and the haze is dust.
Gravity is 3.71 m/s² and the air has a hundredth of the Earth's density, so the Star Fighter hangs on
its engines there: it cannot stall, and its computer holds it to the same speeds low over the ground
as on Earth. To take off, hold Shift and pull the nose up (S) at 110 km/h; rough ground does not
matter. To land, come down low over flat ground, pull the throttle back to idle and keep holding
Ctrl: the craft slows to a hover and settles on its wheels. Ground that is too steep to stand on
is still a crash. Altitudes on Mars are measured from the Martian datum, so the floor of Jezero
reads about -2570 m. Press H again to jump back: you come out 3000 m above the middle of the map you
left, and R restarts there as before. On Mars R starts the arrival and the landing again.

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
| H | | Star Fighter: jump through hyperspace to Mars, where the autopilot lands, and back to the Earth |
| Stick or throttle, during the landing on Mars | Left stick, triggers | Take over from the autopilot |
| Ctrl at idle, on Mars | Left trigger | Slow down to a hover and settle on the ground |
| F1 | Select | Show / hide help |

Let go of the controls and the aircraft levels its wings. If it stalls, lower the nose and add power.

## Where to change things

| What | File |
|---|---|
| The aircraft: speeds, turn rates, eye height | `Assets/Scripts/Aircraft.cs` |
| The shapes of the aircraft in the hangar | `Assets/Scripts/AircraftGeometry.cs`, `Hangar.cs` |
| Paint, glass and metal of the aircraft in the hangar | `Assets/Resources/AlpsModel.shader` |
| Lamps, floor and wall of the hangar | `Assets/Resources/AlpsStudio.cginc`, `AlpsHangar.shader` |
| Menu music: the notes and the beat | `Tools/build_music.py`; loudness in `Assets/Scripts/MenuMusic.cs` |
| How an aircraft flies | `Assets/Scripts/FlightModel.cs` |
| Gravity and air of the Earth and of Mars, hovering | `Assets/Scripts/Planet.cs`, `Hovers` in `FlightModel.cs` |
| Hyperspace: the tunnel, where a jump leads | `Jump`, `BeginJump` and `Arrive` in `Assets/Scripts/Game.cs`; the streaks in `AlpsSky.shader` |
| The landing on Mars: path, speeds, choice of the landing ground | `Assets/Scripts/Autolander.cs` |
| Mars: the map, its places, the landing site | `Mars` and `MarsArrival` in `Assets/Scripts/Region.cs` |
| Mars: terrain data, the area, the sun direction | `Tools/build_mars.py` |
| Mars: colours of the ground, the sky, the dust, the planet from space | the `_Mars` parts of `AlpsTerrain.shader`, `AlpsCommon.cginc`, `AlpsSky.shader` |
| Landing a spacecraft on open ground: how flat it must be | `FlatRadius`, `FlatRelief` in `Assets/Scripts/Game.cs` |
| Maps, places to visit, start points, the country of a map | `Assets/Scripts/Region.cs` |
| Globe: colours, zoom limits | `Assets/Scripts/Globe.cs`, `Assets/Resources/AlpsGlobe.shader` |
| Take-off and landing: brakes, steering | `Assets/Scripts/FlightModel.cs` |
| Airport: markings, building shapes and materials | `Assets/Scripts/AirportGeometry.cs` |
| Airport layout from OpenStreetMap, start runway | `Tools/build_airport.py` |
| Pavement and facade textures | `Tools/build_airport_textures.py` |
| Basel landmarks: which buildings and bridges, from OpenStreetMap | `Tools/build_city.py` |
| Basel landmarks: plain blocks, walls and roofs | `Assets/Scripts/CityGeometry.cs` |
| Basel landmarks: minster, Spalentor, station, stadium, towers | `Assets/Scripts/CityLandmarks.cs` |
| Basel bridges: arches, piers, trusses, deck height | `Assets/Scripts/CityBridges.cs` |
| Shadows of the landmarks, no houses under them | `AddCity` in `Assets/Scripts/MapData.cs` |
| Stone, roof tile and facade textures of the landmarks | `Tools/build_city_textures.py` |
| Head-up display | `DrawAttitude` in `Assets/Scripts/Hud.cs` |
| Country borders on the globe | `Tools/build_globe.py` |
| Map of a country: screen, start height above an airport | `Assets/Scripts/CountryMap.cs` |
| Map of a country: data, colours, a new country | `Tools/build_country.py` |
| Map border, crash, the hold of a spacecraft at the edge of the map | `Fly` and `Held` in `Assets/Scripts/Game.cs` |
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
- Mars, elevation and image of Jezero crater: the mosaics of the Mars 2020 mission from stereo images of
  the Context Camera (CTX) on Mars Reconnaissance Orbiter, 20 m and 5 m per pixel (NASA / JPL-Caltech /
  MSSS), published by the [USGS Astrogeology Science Center](https://astrogeology.usgs.gov/search/map/mars_2020_science_investigation_ctx_dem_mosaic)
  (public domain).
- Borders, counties, rivers, lakes and towns: [Natural Earth](https://www.naturalearthdata.com/) (public domain).
- Airport layout and buildings, the landmarks and bridges of Basel: © [OpenStreetMap](https://www.openstreetmap.org/copyright) contributors, ODbL.
- Airports: [OurAirports](https://ourairports.com/data/) (public domain).
- Menu music: composed for this game by `Tools/build_music.py`; no samples.
- Radio voice: [Piper](https://github.com/OHF-Voice/piper1-gpl) with the Hungarian voice
  [imre](https://huggingface.co/rhasspy/piper-voices/tree/main/hu/hu_HU/imre/medium) (CC0).
- Land cover: © ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021)
  processed by ESA WorldCover consortium, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
