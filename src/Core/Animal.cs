namespace Wildlands.Core;

public record struct Tile(int X, int Y)
{
    public int Distance(Tile other) => Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y));
    public IEnumerable<Tile> Neighbors()
    {
        yield return this with { X = X + 1 };
        yield return this with { X = X - 1 };
        yield return this with { Y = Y + 1 };
        yield return this with { Y = Y - 1 };
    }
}

public enum Activity { Rest, Roam, Retreat, Approach, Follow, Return, Sleep, Eat, Hunt, Guard, Social, Fetch, Carry, Waiting, Scout, Groom, Roll, Cuddle, Chase, Climb, Splash, Pounce }
public enum Meal { TooFar, WrongFood, AlreadyFed, Fed, Busy }

public sealed partial class Animal
{
    public int Version { get; set; } = 1;
    public string SpeciesId { get; set; } = Species.Tiger.Id;
    public Tile Position { get; set; }
    public Tile? LastStepFrom { get; set; }
    public Tile Anchor { get; set; }
    public bool Settled { get; set; }
    public bool Following { get; set; }
    public int Trust { get; set; }
    public int Fullness { get; set; } = 50;
    public int LastFed { get; set; } = -1;
    public int Day { get; set; }
    public int Age { get; set; }
    public Activity Action { get; set; }
    public bool FacingLeft { get; set; }
    public bool Tame => Trust >= 100;
    public string Map => Following && Travel != null ? Travel : Settled ? "Farm" : Kind().Habitat;
    public Species Kind() => Species.Find(SpeciesId);

    public void Advance(Species species, int day)
    {
        if (day <= Day) return;
        StopVisit();
        Ritual=0;
        int elapsed = day - Day;
        Energy = Math.Min(100, Energy + (Fullness >= 30 ? species.Recovery : 20) * elapsed);
        EndPlay();
        Waiting = false;
        OreMark = null;
        Travel = null;
        Cooldown = 0;
        if (Age < species.AdultDays && Age + elapsed >= species.AdultDays) Milestone = true;
        if (Settled && Enclosed && Pool && Tower) Energy = Math.Min(100, Energy + 10);
        Gesture = 0;
        HabitTicks = 0;
        ChaseTime = 0;
        Trail.Clear();
        LastStepFrom=null;
        Age += elapsed;
        Fullness = Math.Max(0, Fullness - elapsed * Math.Max(0,species.DailyHunger-(Settled && Lodge ? 5 : 0)));
        Day = day;
        Following = false;
        Position = Anchor;
        Action = Activity.Rest;
    }

    public Meal Feed(Species species, Tile player, bool edible)
    {
        if (Position.Distance(player) > 3) return Meal.TooFar;
        if (!edible) return Meal.WrongFood;
        if (LastFed == Day) return Meal.AlreadyFed;
        if (Visit!=null) return Meal.Busy;
        LastFed = Day;
        Affection = Math.Min(100, Affection + 4);
        Fullness = Math.Min(100, Fullness + 35);
        if (!Tame && !Welcoming)
        {
            int bonus=Math.Min(species.TrustPerMeal,40-FoodTrust);
            FoodTrust+=bonus;
            Trust=Math.Min(99,Trust+bonus);
            if (Trust==99 && Favorite()!=null) Invitation=Day;
        }
        HabitTicks = 0;
        Action = Activity.Eat;
        return Meal.Fed;
    }

    public bool SetHome(Tile tile, Func<Tile, bool> clear)
    {
        if (Visit!=null || !Tame || !clear(tile)) return false;
        Ritual=0;
        EndPlay();
        Waiting = false;
        OreMark = null;
        Travel = null;
        ChaseTime = 0;
        HabitTicks=0;
        Anchor = Position = tile;
        Settled = true;
        Following = false;
        Action = Activity.Rest;
        return true;
    }

    public void Think(Species species, Tile? owner, bool food, bool night, Func<Tile, bool> clear, Random rng, Tile? pride = null,
        Func<Tile,Surroundings>? sense = null)
    {
        var goal = Anchor;
        int range = owner?.Distance(Position) ?? int.MaxValue;
        if (night)
        {
            Following = false;
            Action = Position == Anchor ? Activity.Sleep : Activity.Return;
        }
        else if (Following && Settled && owner.HasValue)
        {
            goal = owner.Value;
            Action = range > 1 ? Activity.Follow : Activity.Rest;
        }
        else if (Position.Distance(Anchor) > species.Radius)
            Action = Activity.Return;
        else if (!Tame && !food && range < species.Flight + (Nature == Temperament.Shy ? 1 : 0))
        {
            goal = owner!.Value;
            Action = Activity.Retreat;
        }
        else if (food && range <= (Nature == Temperament.Curious ? 8 : 6) && LastFed != Day)
        {
            goal = owner!.Value;
            Action = range > 2 ? Activity.Approach : Activity.Rest;
        }
        else if (species == Species.Lion && pride.HasValue && Position.Distance(pride.Value) > 2 &&
                 pride.Value.Distance(Anchor) <= species.Radius + 2)
        {
            goal = pride.Value;
            Action = Activity.Social;
        }
        else
            Action = rng.Next(Fullness < 30 ? 2 : Nature == Temperament.Active ? 3 : 4) == 0 ? Activity.Roam : Activity.Rest;

        if (Action is Activity.Rest or Activity.Sleep) return;
        bool Allowed(Tile t) => t != owner &&
            (Action is Activity.Follow or Activity.Return || t.Distance(Anchor) <= species.Radius) && clear(t);
        if (Action is Activity.Follow or Activity.Return or Activity.Approach or Activity.Social)
        {
            int stop = Action is Activity.Approach or Activity.Social ? 2 : Action == Activity.Follow ? 1 : 0;
            Move(FindStep(goal, stop, Allowed));
            return;
        }
        var options = Position.Neighbors().Where(Allowed).ToArray();
        if (options.Length == 0) return;
        int Cost(Tile t) => Math.Abs(t.X - goal.X) + Math.Abs(t.Y - goal.Y);
        Tile next = Action == Activity.Roam ? Wander(options,rng,sense,pride) : options.MaxBy(Cost);
        if (Action == Activity.Retreat && Cost(next) <= Cost(Position)) return;
        var past=Position;
        Move(next);
        if (Action==Activity.Roam && species==Species.Cheetah && sense!=null &&
            (sense(next) & Surroundings.Open)!=0 && rng.Next(3)==0)
        {
            var ahead=new Tile(2*next.X-past.X,2*next.Y-past.Y);
            if (Allowed(ahead)) Move(ahead);
        }
    }

    // Bound map queries per decision. For distant goals resume from the best frontier tile.
    private Tile FindStep(Tile goal, int stop, Func<Tile, bool> allowed)
    {
        var queue = new Queue<(Tile At, Tile First)>();
        var seen = new HashSet<Tile> { Position };
        queue.Enqueue((Position, Position));
        Tile best = Position;
        int distance = Position.Distance(goal);
        while (queue.Count > 0 && seen.Count < 128)
        {
            var (at, first) = queue.Dequeue();
            foreach (var tile in at.Neighbors())
            {
                if (!seen.Add(tile) || !allowed(tile)) continue;
                Tile step = at == Position ? tile : first;
                int remaining = tile.Distance(goal);
                if (remaining <= stop) return step;
                if (remaining < distance)
                {
                    best = step;
                    distance = remaining;
                }
                queue.Enqueue((tile, step));
            }
        }
        return best;
    }

    private void Move(Tile next)
    {
        if (next.X != Position.X) FacingLeft = next.X < Position.X;
        if (Position != next)
        {
            LastStepFrom=Position;
            if (!Settled) RememberTrack(Position);
        }
        Position = next;
    }
}
