namespace Wildlands.Core;

public enum Toy { Yarn, Feather, Fish }
public enum TeamResult { Joined, Returned, Full, Ineligible }
public enum PlayResult { Moving, PickedUp, Returned, Bonus, Practice, Expired }

public sealed partial class Animal
{
    public int Bond { get; set; }
    public int LastPlay { get; set; } = -1;
    public Toy? Playing { get; set; }
    public Tile Toss { get; set; }
    public bool Carrying { get; set; }
    public int SecondsLeft { get; set; }
    public int WorkCost => Kind().Cost - Bond / 4;

    public void EndPlay()
    {
        Playing = null;
        SecondsLeft = 0;
        Carrying = false;
        if (Action is Activity.Fetch or Activity.Carry) Action = Activity.Rest;
    }

    public PlayResult PlayStep(Tile farmer, Func<Tile,bool> clear)
    {
        if (!Playing.HasValue || !Following || SecondsLeft-- <= 0)
        {
            EndPlay();
            return PlayResult.Expired;
        }
        var target = Carrying ? farmer : Toss;
        if (Position.Distance(target) > 1)
            Move(FindStep(target, 1, tile => tile != farmer && clear(tile)));
        if (Position.Distance(target) > 1) return PlayResult.Moving;
        if (!Carrying)
        {
            Carrying = true;
            Action = Activity.Carry;
            return PlayResult.PickedUp;
        }

        EndPlay();
        if (LastPlay == Day) return PlayResult.Practice;
        LastPlay = Day;
        Affection = Math.Min(100, Affection + 5);
        bool bonus = Map == Reserve.Outing(Day);
        Bond = Math.Min(12, Bond + (bonus ? 2 : 1));
        Energy = Math.Min(100, Energy + 10);
        return bonus ? PlayResult.Bonus : PlayResult.Returned;
    }
}

public sealed partial class Reserve
{
    public const int TeamSize = 3;
    public int Hunter { get; set; }
    private static readonly string[] Destinations = { "Farm", "Forest", "Mountain", "Beach" };
    public static string Outing(int day) => Destinations[day % Destinations.Length];

    public TeamResult Toggle(Animal animal, string map, bool night, long owner=0)
    {
        if (!Animals.Contains(animal) || animal.Owner!=owner || animal.Offered) return TeamResult.Ineligible;
        if (animal.Following)
        {
            if (Hunter == animal.Id) EndHunt();
            animal.Recall();
            return TeamResult.Returned;
        }
        if (animal.Visit!=null || !animal.Tame || !animal.Settled || animal.Due > 0 || night || animal.Map != map)
            return TeamResult.Ineligible;
        if (Animals.Count(a => a.Following && a.Owner==owner) >= TeamSize) return TeamResult.Full;
        animal.ChaseTime = 0;
        animal.Ritual=0;
        animal.Following = true;
        return TeamResult.Joined;
    }

    public void EndHunt()
    {
        Hunter = 0;
        HuntTime = 0;
        Quarry = null;
    }

    // The team needs a distinct, reachable spot per toy. Commit only after finding all of them.
    public bool TossToys(string map, Tile owner, Func<Tile,bool> free, long leader=0)
    {
        var team = Animals.Where(a => a.Owner==leader && a.Following && !a.Waiting && a.Map == map).ToArray();
        if (team.Length is 0 or > TeamSize || Animals.Any(a=>a.Id==Hunter && a.Owner==leader) ||
            Animals.Any(a => a.Owner==leader && a.Playing.HasValue)) return false;
        var queue = new Queue<Tile>();
        var seen = new HashSet<Tile> { owner };
        var options = new List<Tile>();
        queue.Enqueue(owner);
        while (queue.TryDequeue(out var t))
        {
            foreach (Tile step in t.Neighbors())
            {
                int d = step.Distance(owner);
                if (d > 5 || !seen.Add(step) || !free(step)) continue;
                queue.Enqueue(step);
                if (d >= 3 && !team.Any(a => a.Position == step)) options.Add(step);
            }
        }
        var positions = new List<Tile>();
        foreach (var member in team)
        {
            if (options.Count == 0) return false;
            Tile next = options.MaxBy(p => positions.Count == 0 ? -p.Distance(member.Position) :
                positions.Min(previous => p.Distance(previous)));
            positions.Add(next);
            options.RemoveAll(p => next.Distance(p) < 2);
        }
        for (int i = 0; i < team.Length; i++)
        {
            var a = team[i];
            a.Playing = (Toy)((a.Day + i) % TeamSize);
            a.Action = Activity.Fetch;
            a.Toss = positions[i];
            a.SecondsLeft = 30;
            a.Carrying = false;
        }
        return true;
    }
}
