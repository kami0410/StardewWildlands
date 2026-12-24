namespace Wildlands.Core;

public record Species(string Id, int AdultDays, int TrustPerMeal, int DailyHunger, int Radius)
{
    public static readonly Species Tiger = new("tiger", 14, 25, 20, 5);
}

public readonly record struct Tile(int X, int Y)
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

public enum Activity { Rest, Roam, Retreat, Approach, Follow, Return, Sleep, Eat }
public enum Meal { TooFar, WrongFood, AlreadyFed, Fed, Tamed }

public sealed class Animal
{
    public int Version { get; set; } = 1;
    public string SpeciesId { get; set; } = Species.Tiger.Id;
    public Tile Position { get; set; }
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
    public string Map => Settled ? "Farm" : "Forest";

    public void Advance(Species species, int day)
    {
        if (day <= Day) return;
        int elapsed = day - Day;
        Age += elapsed;
        Fullness = Math.Max(0, Fullness - elapsed * species.DailyHunger);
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
        bool before = Tame;
        LastFed = Day;
        Fullness = Math.Min(100, Fullness + 35);
        Trust = Math.Min(100, Trust + species.TrustPerMeal);
        Action = Activity.Eat;
        return !before && Tame ? Meal.Tamed : Meal.Fed;
    }

    public bool SetHome(Tile tile, Func<Tile, bool> clear)
    {
        if (!Tame || !clear(tile)) return false;
        Anchor = Position = tile;
        Settled = true;
        Following = false;
        Action = Activity.Rest;
        return true;
    }

    public void Think(Species species, Tile? owner, bool food, bool night, Func<Tile, bool> clear, Random rng)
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
        else if (!Tame && !food && range < 2)
        {
            goal = owner!.Value;
            Action = Activity.Retreat;
        }
        else if (food && range <= 6 && LastFed != Day)
        {
            goal = owner!.Value;
            Action = range > 2 ? Activity.Approach : Activity.Rest;
        }
        else
            Action = rng.Next(Fullness < 30 ? 2 : 4) == 0 ? Activity.Roam : Activity.Rest;

        if (Action is Activity.Rest or Activity.Sleep) return;
        var options = Position.Neighbors()
            .Where(t => t != owner && (Action is Activity.Follow or Activity.Return || t.Distance(Anchor) <= species.Radius))
            .Where(clear).ToArray();
        if (options.Length == 0) return;
        int Cost(Tile t) => Math.Abs(t.X - goal.X) + Math.Abs(t.Y - goal.Y);
        Tile next = Action switch
        {
            Activity.Roam => options[rng.Next(options.Length)],
            Activity.Retreat => options.MaxBy(Cost),
            _ => options.MinBy(Cost)
        };
        if (Action == Activity.Retreat && Cost(next) <= Cost(Position)) return;
        if (next.X != Position.X) FacingLeft = next.X < Position.X;
        Position = next;
    }
}
