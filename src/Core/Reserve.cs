namespace Wildlands.Core;

public enum Temperament { Calm, Curious, Shy, Active }
public enum Coat { Amber, Snow, Honey, Pearl }
public enum PairResult { Ready, NoMate, Capacity, Condition, Habitat, Related, Resting }
public sealed partial class Animal
{
    public int Id { get; set; }
    public string Nickname { get; set; } = "";
    public Temperament Nature { get; set; }

    public bool Rename(string name)
    {
        name = name.Trim();
        if (!Tame || name.Length > 12 || name.Any(c => !char.IsLetterOrDigit(c) && c != ' ')) return false;
        Nickname = name;
        return true;
    }
    public bool Female { get; set; }
    public int Mother { get; set; }
    public int Father { get; set; }
    public int Mate { get; set; }
    public int Due { get; set; }
    public int RestUntil { get; set; }
    public int PetDay { get; set; } = -1;
    public int Energy { get; set; } = 100;
    public int Skill { get; set; }
    public int Cooldown { get; set; }
    public string? Travel { get; set; }
    public bool Post { get; set; }
    public bool Bedding { get; set; }
    public bool Enclosed { get; set; }
    public int Area { get; set; }
    // Each locus counts recessive alleles. Only two copies change the phenotype.
    public int White { get; set; } = 1;
    public int Gold { get; set; } = 1;
    public Coat Fur => (Coat)((White == 2 ? 1 : 0) + (Gold == 2 ? 2 : 0));
    public string CoatLabel() => SpeciesId=="lynx" && Fur==Coat.Amber ? "Silver" : Fur.ToString();
    public bool Adult => Age >= Kind().AdultDays;
    public bool Equipped => Post && Bedding && Area >= Kind().MinimumArea;
    public bool Fit => Visit==null && Adult && Settled && !Following && Fullness >= 60 && Tame;
    public bool CanWork => !Waiting && Adult && Following && Settled && Fullness >= 20 && Energy >= WorkCost && Cooldown == 0;
    public int Rank => Math.Min(5, Skill / 5);

    public void Recall()
    {
        StopVisit();
        Ritual=0;
        HabitTicks=0;
        EndPlay();
        Waiting = false;
        OreMark = null;
        Travel = null;
        Following = false;
        Action = Activity.Rest;
        Position = Anchor;
        ChaseTime=0;
    }

    public bool Pet(string map, Tile tile, int day)
    {
        if (Visit!=null || Waiting || !Tame || Day != day || PetDay == day || Map != map || tile.Distance(Position) > 2) return false;
        PetDay = day;
        Affection = Math.Min(100, Affection + 6);
        HabitTicks=0;
        Gesture = 3;
        Energy = Math.Min(100, Energy + 15);
        return true;
    }

    public bool Pursue(Tile target, Activity task, Func<Tile,bool> clear)
    {
        if (!CanWork || task is not (Activity.Guard or Activity.Hunt)) return false;
        Action = task;
        int steps = task == Activity.Hunt ? Kind().Pursuit : Skills.Stride(SpeciesId);
        for (int i = 0; i < steps && Position.Distance(target) > 1; i++)
            Move(FindStep(target, 1, clear));
        return Position.Distance(target) <= 1;
    }

    public bool Spend()
    {
        if (!CanWork) return false;
        Cooldown = 3;
        Energy -= WorkCost;
        Skill = Math.Min(25, Skill + 1);
        return true;
    }
}

public sealed partial class Reserve
{
    public const int Limit = 8;
    public int Schema { get; set; } = 8;
    public long Revision { get; set; }
    public List<Animal> Animals { get; set; } = new();
    public int HuntDay { get; set; } = -1;
    public Tile? Quarry { get; set; }
    public int HuntTime { get; set; }
    public int SlotsFor(Species s) => Limit - Animals.Where(a => a.SpeciesId == s.Id)
        .Sum(a => a.Due > 0 ? 2 : 1);

    public static Reserve FromV4(Reserve old)
    {
        if (old.Schema != 4) throw new InvalidDataException("Unsupported v4 save");
        old.Schema = 8;
        if (!old.Valid()) throw new InvalidDataException("Invalid v4 reserve");
        return old;
    }

    public static Reserve FromV3(Reserve old)
    {
        if (old.Schema != 3 || old.Animals.Count(a => a.Following) > 1)
            throw new InvalidDataException("Unsupported v3 save");
        old.Schema = 8;
        old.EndHunt(); // No leader was stored in v3. Preserve the day's quota.
        if (!old.Valid()) throw new InvalidDataException("Invalid v3 reserve");
        return old;
    }

    public static Reserve Upgrade(Reserve old)
    {
        if (old.Schema != 2 || old.Animals.Any(a => a.SpeciesId != Species.Tiger.Id))
            throw new InvalidDataException("Unsupported v2 save");
        old.Schema = 8;
        old.EndHunt();
        if (!old.Valid()) throw new InvalidDataException("Invalid v2 reserve");
        return old;
    }

    public static Reserve Migrate(Animal? old)
    {
        var reserve = new Reserve();
        if (old == null) return reserve;
        if (old.Version != 1 || old.SpeciesId != Species.Tiger.Id)
            throw new InvalidDataException("Unsupported v1 animal");
        old.Id = 1;
        old.Female = true;
        if (old.Following) old.Recall();
        reserve.Animals.Add(old);
        return reserve;
    }

    public bool Valid()
    {
        if (Schema != 8 || Revision is < 0 or long.MaxValue || !JournalValid() || Animals == null || Animals.Count > Limit * Species.All.Count ||
            Animals.Any(a => a == null || a.Version != 1 || !a.LifeValid() || !a.RelationsValid() || !a.OwnershipValid() || !Species.All.Any(s => s.Id == a.SpeciesId) ||
                a.Bond is < 0 or > 12 || a.Day < 0 || a.Carrying && !a.Playing.HasValue ||
                a.Playing is Toy toy && (!a.Following || !Enum.IsDefined(toy) || a.SecondsLeft is < 0 or > 30) ||
                !Enum.IsDefined(a.Role) || a.Waiting && !a.Following ||
                a.Id <= 0 || !Enum.IsDefined(a.Nature) || a.Nickname == null || a.Nickname.Length > 12 ||
                a.White is < 0 or > 2 || a.Gold is < 0 or > 2 ||
                a.Trust is < 0 or > 100 || a.Fullness is < 0 or > 100 ||
                a.Energy is < 0 or > 100 || a.Age < 0 || a.Skill is < 0 or > 25 ||
                a.Settled && !a.Tame || a.Following && !a.Settled)) return false;
        var ids = Animals.Select(a => a.Id).ToHashSet();
        bool Same(Animal a, int id) => Animals.Any(b => b.Id == id && b.SpeciesId == a.SpeciesId);
        return Species.All.All(s => SlotsFor(s) >= 0) && ids.Count == Animals.Count && Animals.Where(a=>a.Following).GroupBy(a=>a.Owner).All(g=>g.Count()<=TeamSize) &&
            (Quarry == null ? Hunter == 0 : Animals.Any(a => a.Id == Hunter && a.Following)) &&
            Animals.Where(a => a.Playing.HasValue).GroupBy(a => (a.Owner,a.Playing)).All(g => g.Count()==1) &&
            Animals.All(a => (a.Due == 0 || (a.Female && Same(a, a.Mate) && a.Mate != a.Id)) &&
            (a.Mother == 0 && a.Father == 0 || a.Mother < a.Id && a.Father < a.Id &&
            Same(a, a.Mother) && Same(a, a.Father) && a.Mother != a.Father));
    }

    public bool CanDiscover(int day, Species species)
    {
        var family = Animals.Where(a => a.SpeciesId == species.Id);
        var wild = family.Where(a => a.Mother == 0).ToArray();
        return wild.Length < 4 && SlotsFor(species) > 0 && family.All(a => a.Settled) &&
            wild.All(a => day - (a.Day - a.Age) >= species.DiscoveryGap);
    }

    public Animal? Discover(int day, Tile at, Species species)
    {
        if (!CanDiscover(day, species)) return null;
        int index = Animals.Count(a => a.Mother == 0 && a.SpeciesId == species.Id);
        var a = new Animal { Id = NextId(), SpeciesId = species.Id, Female = index % 2 == 0,
            Position = at, Anchor = at, Day = day, Nature = (Temperament)index,
            White = index == 2 ? 2 : 1, Gold = index == 3 ? 2 : 1 };
        Animals.Add(a);
        return a;
    }

    private int NextId() => Animals.Select(a => a.Id).DefaultIfEmpty().Max() + 1;

    // A natural obstacle cannot substitute for a closed fence. Bound scans on open farms.
    public static bool Fenced(Tile center, Func<Tile,bool> fence)
    {
        if (fence(center)) return false;
        var visited = new HashSet<Tile> { center };
        var queue = new Queue<Tile>();
        queue.Enqueue(center);
        int area = 0;
        while (queue.TryDequeue(out var tile))
        {
            area++;
            foreach (var near in tile.Neighbors())
            {
                if (!visited.Add(near) || fence(near)) continue;
                if (near.Distance(center) > 8) return false;
                queue.Enqueue(near);
            }
        }
        return area >= 16;
    }

    public static int Survey(Tile center, Func<Tile,bool> free)
    {
        if (!free(center)) return 0;
        var seen = new HashSet<Tile> { center };
        var queue = new Queue<Tile>();
        queue.Enqueue(center);
        int count = 0;
        while (queue.TryDequeue(out var tile))
        {
            count++;
            foreach (var near in tile.Neighbors())
                if (near.Distance(center) <= 2 && seen.Add(near) && free(near)) queue.Enqueue(near);
        }
        return count;
    }

    public bool Place(Animal a, Tile at, Func<Tile,bool> free)
    {
        if (Animals.Any(other => other != a && other.Settled && other.Anchor.Distance(at) < 3)) return false;
        int area = Survey(at, free);
        if (area < 10 || !a.SetHome(at, free)) return false;
        if (a.Id == Hunter) EndHunt();
        a.Area = area;
        return true;
    }

    private HashSet<int> Family(Animal a)
    {
        var family = new HashSet<int> { a.Id };
        foreach (var relative in Animals.OrderByDescending(t => t.Id))
            if (family.Contains(relative.Id) && relative.Mother != 0)
            {
                family.Add(relative.Mother);
                family.Add(relative.Father);
            }
        return family;
    }

    public PairResult Pair(Animal a)
    {
        if (SlotsFor(a.Kind()) <= 0) return PairResult.Capacity;
        if (!a.Fit || a.Offered) return PairResult.Condition;
        if (!a.Equipped) return PairResult.Habitat;
        if (a.RestUntil > a.Day || a.Due > 0) return PairResult.Resting;
        var reason = PairResult.NoMate;
        foreach (var b in Animals.Where(t => t.Owner == a.Owner && !t.Offered && t.SpeciesId == a.SpeciesId && t.Female != a.Female && t.Settled &&
                 t.Anchor.Distance(a.Anchor) <= 12).OrderBy(t => t.Anchor.Distance(a.Anchor)))
        {
            if (Family(a).Overlaps(Family(b))) { reason = PairResult.Related; continue; }
            if (!b.Fit) { reason = PairResult.Condition; continue; }
            if (!b.Equipped) { reason = PairResult.Habitat; continue; }
            if (b.RestUntil > a.Day || b.Due > 0) { reason = PairResult.Resting; continue; }
            var mother = a.Female ? a : b;
            mother.Mate = a.Female ? b.Id : a.Id;
            mother.Due = a.Day + a.Kind().Gestation - (a.Enclosed && b.Enclosed ? 1 : 0);
            a.RestUntil = b.RestUntil = a.Day + 12;
            return PairResult.Ready;
        }
        return reason;
    }

    public static int Inherit(int x, int y, Random rng) =>
        (rng.Next(2) < x ? 1 : 0) + (rng.Next(2) < y ? 1 : 0);

    public int Dawn(int day, Random rng)
    {
        int before = Animals.Count;
        foreach (var a in Animals) a.Advance(a.Kind(), day);
        foreach (var mother in Animals.Where(t => t.Due > 0 && t.Due <= day).ToArray())
        {
            var father = Animals.Single(t => t.Id == mother.Mate);
            Animals.Add(new Animal { Id = NextId(), SpeciesId = mother.SpeciesId, Day = day, Age = day - mother.Due, Settled = true,
                Trust = 100, Position = mother.Anchor, Anchor = mother.Anchor, Female = rng.Next(2) == 0,
                Owner = mother.Owner, Mother = mother.Id, Father = father.Id, Nature = (Temperament)rng.Next(4), White = Inherit(mother.White, father.White, rng),
                Star = rng.Next(mother.Star || father.Star ? 8 : 64) == 0,
                Gold = Inherit(mother.Gold, father.Gold, rng) });
            mother.Due = mother.Mate = 0;
        }
        UpdateJournal();
        if (HuntDay != day) EndHunt();
        return Animals.Count - before;
    }

    public bool StartHunt(Animal a, Tile at)
    {
        if (a.Map != "Forest" || !a.CanWork || HuntDay == a.Day ||
            !Animals.Contains(a) || Animals.Any(t => t.Owner==a.Owner && t.Playing.HasValue)) return false;
        Hunter = a.Id;
        HuntDay = a.Day;
        Quarry = at;
        HuntTime = 25;
        return true;
    }

    public bool Catch(Animal a)
    {
        if (a.Id != Hunter || a.Map != "Forest" || Quarry is not Tile prey || prey.Distance(a.Position) > 1 || !a.Spend()) return false;
        EndHunt();
        a.Fullness = Math.Min(100, a.Fullness + 25);
        return true;
    }
}
