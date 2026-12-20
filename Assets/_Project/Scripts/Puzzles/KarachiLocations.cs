namespace Riddler.Puzzles
{
    public class Landmark
    {
        public string id, name, area;
        public double lat, lon;
        public bool inSaddarBlock;     // physically built in the Prologue street scene
        public string[] aliases;
        public Landmark(string id, string name, string area, double lat, double lon, bool saddar, params string[] aliases)
        { this.id = id; this.name = name; this.area = area; this.lat = lat; this.lon = lon; inSaddarBlock = saddar; this.aliases = aliases; }
    }

    /// <summary>Real Karachi landmarks (approximate public coordinates) used by puzzles and the city map.</summary>
    public static class KarachiLocations
    {
        public static readonly Landmark[] All =
        {
            new Landmark("empress", "Empress Market", "Saddar", 24.86072, 67.03078, true, "Empress"),
            new Landmark("burns", "Burns Road Food Street", "Burns Road", 24.85783, 67.01676, true, "Burns Road", "Burns Road Food St"),
            new Landmark("bolton", "Bolton Market", "Old City", 24.85085, 66.99987, true, "Bolton"),
            new Landmark("frere", "Frere Hall", "Civil Lines", 24.84776, 67.03306, true, "Frere"),
            new Landmark("mazar", "Mazar-e-Quaid", "Jamshed Town", 24.87525, 67.04098, false, "Quaid's Mausoleum", "Mazar e Quaid"),
            new Landmark("merewether", "Merewether Clock Tower", "Tower", 24.85051, 66.99543, false, "Merewether Tower"),
            new Landmark("portgrand", "Port Grand", "Native Jetty", 24.84447, 66.98633, false),
            new Landmark("seaview", "Sea View", "Clifton", 24.79873, 67.03147, false, "Clifton Beach"),
            new Landmark("boatbasin", "Boat Basin", "Clifton", 24.82263, 67.03349, false),
            new Landmark("tariq", "Tariq Road", "PECHS", 24.87203, 67.06427, false),
            new Landmark("kpt", "KPT Head Office", "Keamari", 24.84661, 66.99602, false, "Karachi Port Trust"),
            new Landmark("pressclub", "Karachi Press Club", "Saddar", 24.85463, 67.02765, false, "Press Club"),
        };

        public static Landmark Get(string id)
        {
            foreach (var l in All) if (l.id == id) return l;
            return All[0];
        }
    }
}
