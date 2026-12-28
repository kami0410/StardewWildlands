namespace Wildlands.Core;

public enum Mood { Hungry, Sleepy, Wary, Happy, Devoted, Content }
public enum Facility { Lodge, Tower, Pool }
public enum Badge { Tracks, Family, Sanctuary, Rainbow, Veteran, Friends, Starlight, Explorer }

public sealed partial class Animal
{
    public int Affection { get; set; }
    public long Keeper { get; set; }
    public bool Lodge { get; set; }
    public bool Tower { get; set; }
    public bool Pool { get; set; }
    public bool Star { get; set; }
    public bool Milestone { get; set; }
    public int Gesture { get; set; }
    public int ChaseTime { get; set; }
    public Tile Mouse { get; set; }
    public int LastCatch { get; set; } = -1;
    public int LastFind { get; set; } = -1;
    public int LastRest { get; set; } = -1;
    public List<Tile> Trail { get; set; } = new();

    public Mood Feeling() => Fullness < 20 ? Mood.Hungry :
        Energy < 15 || Action == Activity.Sleep ? Mood.Sleepy :
        !Tame ? Mood.Wary : Affection >= 60 ? Mood.Devoted :
        PetDay == Day || LastPlay == Day || LastFed == Day ? Mood.Happy : Mood.Content;

    public bool LifeValid() => Ritual is >=0 and <=5 && Affection is >= 0 and <= 100 && Gesture is >= 0 and <= 3 && HabitTicks is >= 0 and <= 2 &&
        ChaseTime is >= 0 and <= 12 && Trail is { Count: <= 6 } && Enum.IsDefined(Action)
        && (!(Tower || Pool) || Lodge) && (!Lodge || Settled);

    public void RememberTrack(Tile t)
    {
        if (Trail.Count == 6) Trail.RemoveAt(0);
        Trail.Add(t);
    }

    public static (string Item, int Count) Cost(Facility kind) => kind switch
    {
        Facility.Lodge => ("(O)388", 30),
        Facility.Tower => ("(O)709", 5),
        Facility.Pool => ("(O)390", 20),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public bool Build(Facility kind, Tile owner, string? item, int stack)
    {
        var cost = Cost(kind);
        if (!Settled || Following || Anchor.Distance(owner)>3 || cost.Item != item || stack < cost.Count)
            return false;
        switch (kind)
        {
            case Facility.Lodge when !Lodge: Lodge = true; break;
            case Facility.Tower when Lodge && !Tower: Tower = true; break;
            case Facility.Pool when Lodge && !Pool: Pool = true; break;
            default: return false;
        }
        return true;
    }

    // Autonomous hunting is restricted to the simulated den mouse. No vanilla loot is created.
    public bool HomeLife(Tile? farmer, long farmerId, Animal? friend, Func<Tile,bool> free, Random rng)
    {
        if (!Settled || Following || Position.Distance(Anchor)>Kind().Radius) return false;
        if (Gesture > 0)
        {
            Gesture--;
            Action = Activity.Cuddle;
            return true;
        }
        if (Adult && Fullness < 35 && LastCatch != Day)
        {
            if (ChaseTime == 0)
            {
                var mice = Anchor.Neighbors().Where(free).ToList();
                if (mice.Count == 0) return false;
                Mouse = mice[rng.Next(mice.Count)];
                ChaseTime = 12;
            }
            ChaseTime--;
            if (!free(Mouse) && Position != Mouse) { ChaseTime=0; return false; }
            if (Position.Distance(Mouse)>1) Move(FindStep(Mouse,1,free));
            Action = Activity.Chase;
            if (Position.Distance(Mouse)<=1)
            {
                Fullness = Math.Min(100,Fullness+18);
                LastCatch = Day;
                ChaseTime=0;
                Action = Activity.Pounce;
            }
            return true;
        }
        ChaseTime=0;
        if (farmer.HasValue && Keeper!=0 && Keeper==farmerId && Affection>=24 &&
            farmer.Value.Distance(Anchor)<=Kind().Radius && rng.Next(3)==0)
        {
            Action = Activity.Cuddle;
            Move(FindStep(farmer.Value,1,free));
            return true;
        }
        if (Energy < 15)
        {
            Action=Activity.Sleep;
            Energy=Math.Min(100,Energy+(Bedding ? 5 : 2));
            return true;
        }
        if (friend!=null && friend.SpeciesId==SpeciesId && Position.Distance(friend.Position)<=4 &&
            friend.Position.Distance(Anchor)<=Kind().Radius && rng.Next(5)==0)
        {
            Action=Activity.Social;
            Move(FindStep(friend.Position,1,free));
            return true;
        }
        int choice=rng.Next(Nature==Temperament.Active ? 7 : 12);
        if (choice<2 && (Tower || Pool))
        {
            if (Position.Distance(Anchor)>1)
            {
                Move(FindStep(Anchor,1,free));
                Action=Activity.Return;
            }
            else
            {
                Action=Tower && (choice==0 || !Pool) ? Activity.Climb : Activity.Splash;
                if (LastRest!=Day)
                {
                    LastRest=Day;
                    Energy=Math.Min(100,Energy+8);
                    Affection=Math.Min(100,Affection+2);
                }
            }
            return true;
        }
        if (choice is 2 or 3)
        {
            Action=choice==2 ? Activity.Groom : Activity.Roll;
            return true;
        }
        return false;
    }
}

public sealed partial class Reserve
{
    public HashSet<Badge> Badges { get; set; } = new();
    public int StarFriend { get; set; }
    public bool JournalValid() => Badges!=null && Badges.All(b=>Enum.IsDefined(b)) &&
        (StarFriend==0 || Animals?.Any(a=>a?.Id==StarFriend && a.Star)==true);

    public static Reserve FromV5(Reserve old)
    {
        if (old.Schema!=5) throw new InvalidDataException("Unsupported v5 reserve");
        old.Schema=8;
        foreach (var a in old.Animals)
            a.Affection=Math.Min(100,a.Trust/5+2*a.Bond);
        if (!old.Valid()) throw new InvalidDataException("Invalid v5 reserve");
        old.UpdateJournal();
        return old;
    }

    public void UpdateJournal()
    {
        if (Animals.Count>0) Badges.Add(Badge.Tracks);
        if (Animals.Any(a=>a.Mother!=0)) Badges.Add(Badge.Family);
        if (Animals.Any(a=>a.Lodge && a.Tower && a.Pool && a.Enclosed)) Badges.Add(Badge.Sanctuary);
        if (Animals.Select(a=>a.Fur).Distinct().Count()==4) Badges.Add(Badge.Rainbow);
        if (Animals.Any(a=>a.Rank>=3)) Badges.Add(Badge.Veteran);
        if (Animals.Any(a=>a.Affection>=60)) Badges.Add(Badge.Friends);
        if (Animals.Any(a=>a.Star)) Badges.Add(Badge.Starlight);
        if (Animals.Select(a=>a.SpeciesId).Distinct().Count()==Species.All.Count) Badges.Add(Badge.Explorer);
    }

    public Animal? StarEvent(string map,int time,Tile owner,long leader=0)
    {
        if (StarFriend!=0 || map!="Forest" || time<1900 || time>=2100) return null;
        var a=Animals.FirstOrDefault(t=>t.Owner==leader && t.Following && t.Map==map && !t.Waiting && !t.Star &&
            t.Affection>=60 && t.Bond>=4 && t.Position.Distance(owner)<=3);
        if (a==null) return null;
        StarFriend=a.Id;
        a.Star=true;
        UpdateJournal();
        return a;
    }
}
