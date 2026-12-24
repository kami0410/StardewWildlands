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
    public bool Adult => Age >= Species.Tiger.AdultDays;
    public bool Equipped => Post && Bedding && Area >= 16;
    public bool Fit => Adult && Settled && !Following && Fullness >= 60 && Tame;
    public bool CanWork => Adult && Following && Settled && Fullness >= 20 && Energy >= 10 && Cooldown == 0;
    public int Rank => Math.Min(5, Skill / 5);

    public void Recall()
    {
        Travel = null;
        Following = false;
        Action = Activity.Rest;
        Position = Anchor;
    }

    public bool Pet(string map, Tile tile, int day)
    {
        if (!Tame || Day != day || PetDay == day || Map != map || tile.Distance(Position) > 2) return false;
        PetDay = day;
        Energy = Math.Min(100, Energy + 15);
        return true;
    }

    public bool Pursue(Tile target, Activity task, Func<Tile,bool> clear)
    {
        if (!CanWork || task is not (Activity.Guard or Activity.Hunt)) return false;
        Action = task;
        if (Position.Distance(target) > 1) Move(FindStep(target, 1, clear));
        return Position.Distance(target) <= 1;
    }

    public bool Spend()
    {
        if (!CanWork) return false;
        Cooldown = 3;
        Energy -= 10;
        Skill = Math.Min(25, Skill + 1);
        return true;
    }
}

public sealed class Reserve
{
    public const int Limit = 8;
    public int Schema { get; set; } = 2;
    public long Revision { get; set; }
    public List<Animal> Animals { get; set; } = new();
    public int HuntDay { get; set; } = -1;
    public Tile? Quarry { get; set; }
    public int HuntTime { get; set; }
    public int Founders => Animals.Count(a => a.Mother == 0);
    public int Slots => Limit - Animals.Count - Animals.Count(a => a.Due > 0);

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
        if (Schema != 2 || Animals == null || Animals.Count > Limit ||
            Animals.Any(a => a == null || a.Version != 1 || a.SpeciesId != Species.Tiger.Id ||
                a.Id <= 0 || !Enum.IsDefined(a.Nature) || a.Nickname == null || a.Nickname.Length > 12 ||
                a.White is < 0 or > 2 || a.Gold is < 0 or > 2 ||
                a.Trust is < 0 or > 100 || a.Fullness is < 0 or > 100 ||
                a.Energy is < 0 or > 100 || a.Age < 0 || a.Skill is < 0 or > 25 ||
                a.Settled && !a.Tame || a.Following && !a.Settled)) return false;
        var ids = Animals.Select(a => a.Id).ToHashSet();
        return Slots >= 0 && ids.Count == Animals.Count && Animals.Count(a => a.Following) <= 1 &&
            Animals.All(a => (a.Due == 0 || (a.Female && ids.Contains(a.Mate) && a.Mate != a.Id)) &&
            (a.Mother == 0 && a.Father == 0 || a.Mother < a.Id && a.Father < a.Id &&
            ids.Contains(a.Mother) && ids.Contains(a.Father) && a.Mother != a.Father));
    }

    public bool CanDiscover(int day) => Founders < 4 && Slots > 0 && Animals.All(a => a.Settled) &&
        Animals.Where(a => a.Mother == 0).All(a => day - (a.Day - a.Age) >= 5);

    public Animal? Discover(int day, Tile at)
    {
        if (!CanDiscover(day)) return null;
        var a = new Animal { Id = NextId(), Female = Founders % 2 == 0, Position = at, Anchor = at,
            Day = day, Nature = (Temperament)Founders, White = Founders == 2 ? 2 : 1, Gold = Founders == 3 ? 2 : 1 };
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
        if (Slots <= 0) return PairResult.Capacity;
        if (!a.Fit) return PairResult.Condition;
        if (!a.Equipped) return PairResult.Habitat;
        if (a.RestUntil > a.Day || a.Due > 0) return PairResult.Resting;
        var reason = PairResult.NoMate;
        foreach (var b in Animals.Where(t => t.Female != a.Female && t.Settled &&
                 t.Anchor.Distance(a.Anchor) <= 12).OrderBy(t => t.Anchor.Distance(a.Anchor)))
        {
            if (Family(a).Overlaps(Family(b))) { reason = PairResult.Related; continue; }
            if (!b.Fit) { reason = PairResult.Condition; continue; }
            if (!b.Equipped) { reason = PairResult.Habitat; continue; }
            if (b.RestUntil > a.Day || b.Due > 0) { reason = PairResult.Resting; continue; }
            var mother = a.Female ? a : b;
            mother.Mate = a.Female ? b.Id : a.Id;
            mother.Due = a.Day + (a.Enclosed && b.Enclosed ? 4 : 5);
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
        foreach (var a in Animals) a.Advance(Species.Tiger, day);
        foreach (var mother in Animals.Where(t => t.Due > 0 && t.Due <= day).ToArray())
        {
            var father = Animals.Single(t => t.Id == mother.Mate);
            Animals.Add(new Animal { Id = NextId(), Day = day, Age = day - mother.Due, Settled = true,
                Trust = 100, Position = mother.Anchor, Anchor = mother.Anchor, Female = rng.Next(2) == 0,
                Mother = mother.Id, Father = father.Id, Nature = (Temperament)rng.Next(4), White = Inherit(mother.White, father.White, rng),
                Gold = Inherit(mother.Gold, father.Gold, rng) });
            mother.Due = mother.Mate = 0;
        }
        if (HuntDay != day) Quarry = null;
        return Animals.Count - before;
    }

    public bool StartHunt(Animal a, Tile at)
    {
        if (a.Map != "Forest" || !a.CanWork || HuntDay == a.Day) return false;
        HuntDay = a.Day;
        Quarry = at;
        HuntTime = 25;
        return true;
    }

    public bool Catch(Animal a)
    {
        if (a.Map != "Forest" || Quarry is not Tile prey || prey.Distance(a.Position) > 1 || !a.Spend()) return false;
        Quarry = null;
        a.Fullness = Math.Min(100, a.Fullness + 25);
        return true;
    }
}
