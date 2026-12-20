using System.Collections.Generic;
using UnityEngine;

public class Landmark
{
    /// <summary>How close you have to fly to collect a landmark, in metres.</summary>
    public const float VisitDistance = 1500;

    public string Name;
    public int Height; // metres above sea level
    public Vector3 Position; // map coordinates
    public bool Visited, Visible;
}

/// <summary>A start position in the air, facing a point on the ground or a compass heading.</summary>
public class StartPoint
{
    public Region Region;
    public double Latitude, Longitude, TowardsLatitude, TowardsLongitude;
    public float Altitude, Speed = 85;
    /// <summary>Degrees clockwise from north; replaces the point to face.</summary>
    public float? Heading;
    /// <summary>Shown when the flight starts, instead of the goal of the region.</summary>
    public string Title;
    /// <summary>Starts standing on the runway of the region's airport; the position and direction come from its data.</summary>
    public bool OnRunway;
}

/// <summary>A map with its places to visit. The terrain comes from Tools/build_terrain.py.</summary>
public class Region
{
    public string Folder, Title, PlacesName, Goal, AllVisited;
    /// <summary>Code of the country on the globe that leads here, as in Tools/build_globe.py.</summary>
    public string Country;
    /// <summary>Code of the airport that Tools/build_airport.py built for this map, if any.</summary>
    public string Airport;
    public bool HasTower, HasEviHouse;
    /// <summary>The world this map is on.</summary>
    public Planet Planet = Planet.Earth;

    (string name, int height, double latitude, double longitude)[] places;
    List<Landmark> landmarks;

    /// <summary>The places to visit. They stay visited when you change to another region and back.</summary>
    public List<Landmark> Landmarks(MapData map)
    {
        if (landmarks != null) return landmarks;
        landmarks = new List<Landmark>();
        foreach (var place in places)
        {
            // Summits move to the highest grid point nearby; places without a height stay where they are.
            var position = map.FromGeo(place.latitude, place.longitude);
            if (place.height > 0) position = map.HighestNear(position, 200);
            // The marker of the hill with the tower points at the top of the tower.
            if (map.Tower is Vector3 tower && Vector3.Distance(position, tower) < 250)
                position = tower + Vector3.up * LookoutTower.Height;
            int height = place.height > 0 ? place.height : Mathf.RoundToInt(position.y);
            landmarks.Add(new Landmark { Name = place.name, Height = height, Position = position });
        }
        return landmarks;
    }

    static readonly Region Alps = new Region
    {
        Folder = "Alps",
        Country = "CHE",
        Title = "Swiss Alps",
        PlacesName = "Summits",
        Goal = "Fly close to every marked summit",
        AllVisited = "You have visited every summit. Enjoy the view!",
        places = new[]
        {
            ("Niesen", 2362, 46.6450, 7.6517),
            ("Schilthorn", 2970, 46.5572, 7.8350),
            ("Eiger", 3967, 46.5776, 8.0054),
            ("Mönch", 4110, 46.5584, 7.9973),
            ("Jungfrau", 4158, 46.5368, 7.9626),
            ("Finsteraarhorn", 4274, 46.5372, 8.1260),
            ("Aletschhorn", 4194, 46.4650, 7.9936),
            ("Blüemlisalphorn", 3661, 46.4889, 7.7725),
            ("Weisshorn", 4506, 46.1014, 7.7161),
            ("Dom", 4546, 46.0939, 7.8589),
            ("Dent Blanche", 4357, 46.0342, 7.6119),
            ("Matterhorn", 4478, 45.9764, 7.6586),
            ("Dufourspitze", 4634, 45.9369, 7.8668),
        },
    };

    static readonly Region Budakeszi = new Region
    {
        Folder = "Budakeszi",
        Country = "HUN",
        HasTower = true,
        HasEviHouse = true,
        Title = "Budakeszi",
        PlacesName = "Places",
        Goal = "Budakeszi is ahead. Fly close to every marked place",
        AllVisited = "You have visited every place. Enjoy the view!",
        places = new[]
        {
            ("Budakeszi", 0, 47.5110, 18.9280),
            ("Évi háza", 0, EviHouse.Latitude, EviHouse.Longitude),
            ("János-hegyi kilátó", 527, 47.5183, 18.9592),
            ("Nagy-Hárs-hegy", 454, 47.5333, 18.9551),
            ("Hármashatár-hegy", 495, 47.5553, 18.9969),
            ("Gellért-hegy", 235, 47.4866, 19.0460),
            ("Buda Castle", 0, 47.4961, 19.0397),
            ("Nagy-Kopasz", 559, 47.5514, 18.8653),
            ("Nagy-Szénás", 550, 47.5897, 18.8756),
            ("Pilis-tető", 756, 47.6906, 18.8719),
            ("Dobogókő", 699, 47.7194, 18.8953),
        },
    };

    static readonly Region Ferihegy = new Region
    {
        Folder = "Ferihegy",
        Country = "HUN",
        Airport = "LHBP",
        Title = "Budapest Airport",
        PlacesName = "Places",
        Goal = "Take off, then fly close to every marked place",
        AllVisited = "You have visited every place. Enjoy the view!",
        places = new[]
        {
            ("Liszt Ferenc Airport", 0, 47.4335, 19.2620),
            ("Buda Castle", 0, 47.4961, 19.0397),
            ("Parliament", 0, 47.5071, 19.0457),
            ("Gellért-hegy", 235, 47.4866, 19.0460),
            ("Margit-sziget", 0, 47.5270, 19.0470),
            ("Hungaroring", 0, 47.5820, 19.2510),
            ("Gödöllő Palace", 0, 47.5966, 19.3477),
            ("Csepel-sziget", 0, 47.3700, 19.0300),
            ("János-hegyi kilátó", 527, 47.5183, 18.9592),
        },
    };

    static readonly Region Basel = new Region
    {
        Folder = "Basel",
        Country = "CHE",
        Airport = "LFSB",
        Title = "Basel",
        PlacesName = "Places",
        Goal = "Take off, then fly close to every marked place",
        AllVisited = "You have visited every place. Enjoy the view!",
        places = new[]
        {
            ("EuroAirport", 0, 47.5900, 7.5290),
            ("Basel Minster", 0, 47.5564, 7.5923),
            ("Roche Tower", 0, 47.5589, 7.6080),
            ("Dreiländereck", 0, 47.5885, 7.5898),
            ("Lörrach", 0, 47.6156, 7.6614),
            ("Mulhouse", 0, 47.7490, 7.3390),
            ("Gempen", 759, 47.4760, 7.6600),
            ("Blauen", 837, 47.4530, 7.5170),
            ("Istein", 0, 47.6620, 7.5330),
        },
    };

    static readonly Region Schiphol = new Region
    {
        Folder = "Schiphol",
        Country = "NLD",
        Airport = "EHAM",
        Title = "Amsterdam",
        PlacesName = "Places",
        Goal = "Take off, then fly close to every marked place",
        AllVisited = "You have visited every place. Enjoy the view!",
        places = new[]
        {
            ("Schiphol", 0, 52.3086, 4.7639),
            ("Amsterdam Centraal", 0, 52.3791, 4.9003),
            ("Johan Cruijff ArenA", 0, 52.3143, 4.9419),
            ("Haarlem", 0, 52.3810, 4.6370),
            ("Zandvoort circuit", 0, 52.3888, 4.5409),
            ("Keukenhof", 0, 52.2710, 4.5460),
            ("Leiden", 0, 52.1600, 4.4900),
            ("Aalsmeer", 0, 52.2620, 4.7620),
            ("Zaanse Schans", 0, 52.4740, 4.8170),
        },
    };

    static readonly Region Paris = new Region
    {
        Folder = "Paris",
        Country = "FRA",
        Airport = "LFPG",
        Title = "Paris",
        PlacesName = "Places",
        Goal = "Take off, then fly close to every marked place",
        AllVisited = "You have visited every place. Enjoy the view!",
        places = new[]
        {
            ("Charles de Gaulle", 0, 49.0097, 2.5479),
            ("Le Bourget", 0, 48.9694, 2.4414),
            ("Stade de France", 0, 48.9245, 2.3601),
            ("Sacré-Cœur", 0, 48.8867, 2.3431),
            ("Eiffel Tower", 0, 48.8584, 2.2945),
            ("Notre-Dame", 0, 48.8530, 2.3499),
            ("La Défense", 0, 48.8920, 2.2380),
            ("Château de Vincennes", 0, 48.8427, 2.4353),
            ("Parc Astérix", 0, 49.1340, 2.5710),
            ("Chantilly", 0, 49.1940, 2.4850),
        },
    };

    /// <summary>
    /// Jezero crater on Mars, from Tools/build_mars.py. It is not in the list of regions: no country on the
    /// globe leads here and no number key, only hyperspace.
    /// </summary>
    public static readonly Region Mars = new Region
    {
        Folder = "Mars",
        Planet = Planet.Mars,
        Title = "Mars",
        PlacesName = "Places",
        Goal = "Jezero crater. Fly close to every marked place",
        AllVisited = "You have visited every place in Jezero crater. Enjoy the view!",
        places = new[]
        {
            // Planetocentric latitude and east longitude, as on the maps of the Mars 2020 mission.
            (LandingSite, 0, 18.4447, 77.4508),
            ("Jezero delta", 0, 18.497, 77.360),
            ("Belva crater", 0, 18.484, 77.379),
            ("Neretva Vallis", 0, 18.585, 77.225),
            ("Jezero crater rim", 0, 18.407, 77.259),
        },
    };
    /// <summary>Where the rover Perseverance came down in 2021, and where the autopilot lands.</summary>
    public const string LandingSite = "Octavia E. Butler Landing";

    /// <summary>Where a jump through hyperspace comes out: high above the landing site, which the autopilot then flies to.</summary>
    public static readonly StartPoint MarsArrival = new StartPoint { Region = Mars, Latitude = 18.4447, Longitude = 77.4508, Altitude = 150000 };

    public static readonly Region[] All = { Alps, Budakeszi, Ferihegy, Basel, Schiphol, Paris };

    /// <summary>Index of the first start point in a country, or -1 if there is no map of it.</summary>
    public static int StartIn(string country) => System.Array.FindIndex(StartPoints, s => s.Region.Country == country);

    /// <summary>Start positions for the number keys. The first one of a region is where you start from the globe.</summary>
    public static readonly StartPoint[] StartPoints =
    {
        // Lake Thun near Interlaken, facing the Jungfrau
        new StartPoint { Region = Alps, Latitude = 46.690, Longitude = 7.800, TowardsLatitude = 46.5368, TowardsLongitude = 7.9626, Altitude = 2300 },
        // Lower Aletsch glacier, facing Konkordiaplatz
        new StartPoint { Region = Alps, Latitude = 46.400, Longitude = 8.060, TowardsLatitude = 46.500, TowardsLongitude = 8.035, Altitude = 3300 },
        // Mattertal, facing the Matterhorn
        new StartPoint { Region = Alps, Latitude = 46.075, Longitude = 7.780, TowardsLatitude = 45.9764, TowardsLongitude = 7.6586, Altitude = 3500 },
        // West of Budakeszi, facing the town with János-hegy behind it
        new StartPoint { Region = Budakeszi, Latitude = 47.503, Longitude = 18.900, TowardsLatitude = 47.5110, TowardsLongitude = 18.9280, Altitude = 650 },
        // South-west of János-hegy, facing the lookout tower with Budapest behind it
        new StartPoint
        {
            Region = Budakeszi, Latitude = 47.5145, Longitude = 18.9537, Altitude = 556, Speed = 50,
            TowardsLatitude = LookoutTower.Latitude, TowardsLongitude = LookoutTower.Longitude,
        },
        // West of Évi háza, flying past its garden side with the house on the right
        new StartPoint
        {
            Region = Budakeszi, Latitude = 47.5004, Longitude = 18.9268, Altitude = 284, Speed = 45,
            TowardsLatitude = EviHouse.Latitude + 0.0003, TowardsLongitude = EviHouse.Longitude,
        },
        // Budapest Liszt Ferenc airport, standing on the runway
        new StartPoint { Region = Ferihegy, OnRunway = true },
        // The airports of Basel, Amsterdam and Paris; no number keys, they start from the map of their country
        new StartPoint { Region = Basel, OnRunway = true },
        new StartPoint { Region = Schiphol, OnRunway = true },
        new StartPoint { Region = Paris, OnRunway = true },
    };
}
