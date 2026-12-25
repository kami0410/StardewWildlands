namespace Wildlands.Core;

public enum MineRole { Guard, Scout, StayClose }

public static class Expedition
{
    public static bool Entrance(string map) => map is "Mine" or "SkullCave";

    public static bool CanTravel(string map, bool dungeon, bool night)
    {
        if (dungeon || Entrance(map)) return true;
        return !night && map is "Farm" or "Forest" or "Mountain" or "Town" or "Beach" or "BusStop"
            or "Backwoods" or "Railroad" or "Woods" or "Tunnel" or "Desert" or "IslandSouth"
            or "IslandNorth";
    }

    // Search from the farmer, without hopping through walls. Teammates may stand in a
    // narrow passage, so reserve their tiles for landing but allow searching past them.
    public static Tile? Landing(Tile farmer, Func<Tile,bool> walkable, Func<Tile,bool> occupied)
    {
        var queue = new Queue<Tile>();
        queue.Enqueue(farmer);
        var seen = new HashSet<Tile> { farmer };
        while (queue.TryDequeue(out var tile))
        {
            foreach (var next in tile.Neighbors())
            {
                if (farmer.Distance(next) > 5 || !seen.Add(next) || !walkable(next)) continue;
                if (!occupied(next)) return next;
                queue.Enqueue(next);
            }
        }
        return null;
    }

    public static T? Threat<T>(Animal guard, Tile farmer, IEnumerable<T> foes, Func<T,Tile> at,
        ISet<T> claimed) where T : class
    {
        if (!guard.ReadyFor(MineRole.Guard)) return null;
        var target = foes.Where(f => !claimed.Contains(f) && at(f).Distance(farmer) <= guard.Kind().GuardRange)
            .OrderBy(f => at(f).Distance(farmer)).ThenBy(f => at(f).Distance(guard.Position)).FirstOrDefault();
        if (target != null) claimed.Add(target);
        return target;
    }

    // Vanilla node IDs, distinct from the inventory IDs of ore drops.
    public static int OrePriority(string? id) => id switch
    {
        "(O)765" => 4,
        "(O)764" => 3,
        "(O)290" or "(O)850" => 2,
        "(O)751" or "(O)849" => 1,
        _ => 0
    };

    public static Tile? NearestOre(Tile farmer, int range, Func<Tile,bool> walkable,
        Func<Tile,string?> objectAt, ISet<Tile> claimed)
    {
        var seen = new HashSet<Tile> { farmer };
        var queue = new Queue<(Tile Tile,int Steps)>();
        queue.Enqueue((farmer,0));
        Tile? best = null;
        int priority = 0;
        while (queue.TryDequeue(out var path))
        {
            foreach (var t in path.Tile.Neighbors())
            {
                if (!seen.Add(t)) continue;
                int value = OrePriority(objectAt(t));
                if (value > 0)
                {
                    if (value > priority && !claimed.Contains(t))
                    {
                        best = t;
                        priority = value;
                    }
                }
                else if (path.Steps+1 < range && walkable(t))
                    queue.Enqueue((t,path.Steps+1));
            }
        }
        return best;
    }
}

public sealed partial class Animal
{
    public MineRole Role { get; set; }
    public Tile? OreMark { get; set; }
    public bool Waiting { get; set; }

    public void SwitchRole()
    {
        Role = Role switch
        {
            MineRole.Guard => MineRole.Scout,
            MineRole.Scout => MineRole.StayClose,
            _ => MineRole.Guard
        };
        OreMark = null;
    }

    public bool ReadyFor(MineRole job) => Following && Role == job && !Waiting && Adult &&
        Fullness >= 20 && (job == MineRole.Guard ? CanWork : Energy >= 5);

    public bool PrepareTravel(string map, bool dungeon, bool night, Tile farmer)
    {
        if (!Following) return false;
        if (!Expedition.CanTravel(map,dungeon,night))
        {
            Recall();
            return false;
        }
        return Waiting || Map != map || Position.Distance(farmer) > 12;
    }

    public bool KeepLanding(string map, Tile owner, Func<Tile,bool> ground, Func<Tile,bool> occupied) =>
        Following && !Waiting && Map==map && Position.Distance(owner) is >0 and <=5 &&
        ground(Position) && !occupied(Position);

    public void Arrive(string map, Tile farmer, Tile? landing)
    {
        EndPlay();
        OreMark = null;
        Travel = map;
        Position = landing ?? farmer;
        Waiting = !landing.HasValue;
        Action = Waiting ? Activity.Waiting : Activity.Follow;
    }
}
