namespace Wildlands.Core;

[Flags]
public enum Surroundings { None=0, Water=1, Tree=2, Grass=4, Forage=8, Open=16 }

// A preference changes where an animal wanders and when it pauses. It never
// grants access to an otherwise blocked tile or consumes map resources.
public sealed record Routine(Surroundings Likes, int WalkMs, int RunMs, int BreathMs, int Start, int End)
{
    private static readonly Dictionary<string,Routine> Profiles = new()
    {
        ["tiger"]   = new(Surroundings.Water, 960,740,3300, 600, 900),
        ["leopard"] = new(Surroundings.Tree, 860,660,2800,1600,2100),
        ["snow"]    = new(Surroundings.None, 920,690,3700, 600,1100),
        ["lion"]    = new(Surroundings.Open, 990,780,3900,1100,1600),
        ["jaguar"]  = new(Surroundings.Water, 930,710,3200,1500,1900),
        ["cheetah"] = new(Surroundings.Open, 750,520,2300, 700,1400),
        ["cougar"]  = new(Surroundings.Grass | Surroundings.Tree, 890,630,2900,1700,2100),
        ["wolf"]    = new(Surroundings.None, 810,610,2600,1800,2100),
        ["bear"]    = new(Surroundings.Forage | Surroundings.Tree, 1000,840,4100,1200,1700),
        ["fox"]     = new(Surroundings.Grass | Surroundings.Forage, 730,550,2100,1700,2100),
        ["lynx"]    = new(Surroundings.Tree | Surroundings.Grass, 830,590,2700,600,1000),
        ["manul"]   = new(Surroundings.Grass, 970,770,3600,1200,1600)
    };
    public static Routine For(string species) => Profiles[species];
    public bool LikesTile(Surroundings terrain) => (Likes & terrain)!=0;
}

public sealed partial class Animal
{
    // Two host decisions, four animation keys per second. Older v7 snapshots
    // without this optional value start at zero.
    public int HabitTicks { get; set; }
    public bool Performing => Action==Activity.Rest && HabitTicks>0 && !Waiting;

    public int Interest(int time, Surroundings terrain, Tile? friend)
    {
        var profile=Routine.For(SpeciesId);
        int weight=time>=profile.Start && time<profile.End ? 2 : 1;
        if (profile.LikesTile(terrain)) weight+=2;
        if (SpeciesId=="snow" && Energy<45 || SpeciesId=="bear" && Fullness<50 ||
            SpeciesId=="leopard" && Tower || SpeciesId=="jaguar" && Pool) weight+=2;
        if (friend.HasValue && Position.Distance(friend.Value)<=4 && SpeciesId is "lion" or "wolf")
            weight+=2;
        return weight;
    }

    // Called only when no work (combat, play, etc.) has claimed this second.
    public bool PauseToObserve(Tile? player, bool lured, bool night, int time,
        Surroundings terrain, Tile? friend, Random rng)
    {
        int distance=player?.Distance(Position) ?? int.MaxValue;
        int previous=HabitTicks;
        HabitTicks=0;
        if (night || Waiting || Gesture>0 || Playing.HasValue || ChaseTime>0 || OreMark!=null ||
            Energy<15 || Fullness<20 || (Settled && !Following && Adult && Fullness<35 && LastCatch!=Day) ||
            (Following ? distance>1 : Position.Distance(Anchor)>Kind().Radius) ||
            (!Tame && distance<Kind().Flight+(Nature==Temperament.Shy ? 1 : 0)) ||
            (lured && LastFed!=Day && distance<=8)) return false;
        if (previous==2 && Action==Activity.Rest) { HabitTicks=1; return true; }
        if (previous!=0 || Action is Activity.Eat or Activity.Cuddle or Activity.Sleep ||
            rng.Next(14)>=Interest(time,terrain,friend)) return false;
        Action=Activity.Rest;
        HabitTicks=2;
        return true;
    }

    private Tile Wander(Tile[] options, Random rng, Func<Tile,Surroundings>? sense, Tile? friend)
    {
        Tile fallback=options[rng.Next(options.Length)];
        if (sense==null || rng.Next(4)==0) return fallback;
        int Score(Tile t)
        {
            int value=Routine.For(SpeciesId).LikesTile(sense(t)) ? 3 : 0;
            if (SpeciesId=="wolf" && friend is Tile mate)
                value-=Math.Abs(2-t.Distance(mate));
            if (SpeciesId is "snow" or "manul") value-=t.Distance(Anchor);
            if (SpeciesId=="tiger") value+=t.Distance(Anchor);
            return value;
        }
        int best=Score(fallback);
        foreach (Tile t in options)
        {
            if (t==fallback) continue;
            int score=Score(t);
            if (score>best) { fallback=t; best=score; }
        }
        return fallback;
    }
}
