namespace Wildlands.Core;

// Stable save keys. Sheet is an explicit art index, independent of discovery order.
public sealed record Species(string Id, int AdultDays, int TrustPerMeal, int DailyHunger, int Radius,
    string Habitat = "Forest", int Sheet = 0, int Start = 600, int End = 2100,
    int Flight = 2, int Recovery = 60, int Gestation = 5, int DiscoveryGap = 5,
    int Pursuit = 1, int Power = 0, int Cost = 10, int GuardRange = 5, int MinimumArea = 16)
{
    public static readonly Species Tiger = new("tiger",14,25,20,5);
    public static readonly Species Leopard = new("leopard",12,20,16,6,"Woods",1,
        Start:1500, Flight:3, Gestation:4, Cost:7, MinimumArea:14);
    public static readonly Species Snow = new("snow",16,20,15,4,"Mountain",2,
        End:1200, Recovery:85, Gestation:6, DiscoveryGap:6, Cost:8);
    public static readonly Species Lion = new("lion",18,25,24,6,"Desert",3,
        Start:1400, Gestation:6, Power:3, GuardRange:7, MinimumArea:20);
    public static readonly Species Jaguar = new("jaguar",17,20,22,5,"IslandSouth",4,
        Gestation:6, Power:6, Cost:14, MinimumArea:18);
    public static readonly Species Cheetah = new("cheetah",11,25,19,7,"Desert",5,
        End:1400, Flight:3, Gestation:4, DiscoveryGap:4, Pursuit:2, Cost:12, MinimumArea:20);
    public static readonly Species Cougar = new("cougar",13,20,17,6,"Backwoods",6,
        Start:1600, Flight:3, Gestation:4, GuardRange:6, Cost:8, MinimumArea:14);
    public static readonly Species Wolf = new("wolf",15,20,18,6,"Railroad",7,
        Start:1600, GuardRange:7, MinimumArea:16);
    public static readonly Species Bear = new("bear",20,20,22,5,"Mountain",8,
        Start:1200, Gestation:6, Power:4, Cost:13, MinimumArea:20);
    public static readonly Species Fox = new("fox",10,25,14,6,"BusStop",9,
        Start:1700, Flight:3, Pursuit:2, Cost:6, MinimumArea:12);
    public static readonly Species Lynx = new("lynx",12,20,16,6,"Backwoods",10,
        End:1600, Flight:3, Gestation:5, Pursuit:2, Cost:8, GuardRange:7, MinimumArea:14);
    public static readonly Species Manul = new("manul",10,25,12,3,"Railroad",11,
        End:1600, Flight:3, Recovery:75, Gestation:4, Cost:6, GuardRange:4, MinimumArea:12);
    public static readonly IReadOnlyList<Species> All =
        Array.AsReadOnly(new[] { Tiger, Leopard, Snow, Lion, Jaguar, Cheetah, Cougar, Wolf, Bear, Fox, Lynx, Manul });

    public static Species Find(string id) => All.First(s => s.Id == id);
    public static Species? Encounter(string map, int time) =>
        All.FirstOrDefault(s => s.Habitat == map && time >= s.Start && time < s.End);

    public int ArtRow(bool adult, bool female, Coat fur) =>
        (this == Lion && adult && !female ? 56 : (Sheet < 7 ? Sheet * 8 : 61 + (Sheet-7)*8) + (adult ? 0 : 4)) + (int)fur;
}
