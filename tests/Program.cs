using System.Text.Json;
using Wildlands.Core;

var tiger = Species.Tiger;
var origin = new Tile(30, 17);
var near = new Tile(28, 17);
var far = new Tile(35, 17);
var random = new Random(42);
Animal Cub() => new() { Position = origin, Anchor = origin, Day = 5 };
void Think(Animal animal, Tile? owner = null, bool fish = false, bool night = false,
           Func<Tile, bool>? clear = null) =>
    animal.Think(tiger, owner, fish, night, clear ?? (_ => true), random);

void Check(bool ok)
{
    if (!ok) throw new Exception("Assertion failed");
}

int passes = 0;
void Test(string name, Action<Animal> scenario)
{
    try { scenario(Cub()); }
    catch (Exception ex) { throw new Exception(name, ex); }
    Console.WriteLine("PASS " + name);
    passes++;
}

Test("Rejected meals never change state", a =>
{
    var before = JsonSerializer.Serialize(a);
    Check(a.Feed(tiger, far, true) == Meal.TooFar);
    Check(a.Feed(tiger, near, false) == Meal.WrongFood);
    Check(before == JsonSerializer.Serialize(a));
});
Test("One fish per day, including at diagonal boundary", a =>
{
    Check(a.Feed(tiger, new Tile(33,20), true) == Meal.Fed);
    a.Advance(tiger, 5);
    Check(a.Feed(tiger, near, true) == Meal.AlreadyFed && a.Fullness == 85 && a.Trust == 25);
});
Test("Four days to tame, bounded stats and permanent bond", a =>
{
    for (int i=0; i<8; i++)
    {
        a.Advance(tiger, 5+i);
        Check(a.Feed(tiger, near, true) == (i == 3 ? Meal.Tamed : Meal.Fed));
        Check(a.Trust == Math.Min(100, (i+1)*25) && a.Fullness <= 100);
    }
    a.Advance(tiger, 30);
    Check(a.Tame && a.Fullness == 0);
});
Test("Growth threshold and backward day guard", a =>
{
    a.Advance(tiger, 18);
    Check(a.Age < tiger.AdultDays);
    a.Advance(tiger, 19);
    a.Advance(tiger, 12);
    Check(a.Age == tiger.AdultDays && a.Day == 19);
});
Test("No premature or blocked settlement", a =>
{
    Check(!a.SetHome(far, _ => true));
    a.Trust = 100;
    Check(!a.SetHome(far, _ => false) && a.Position == origin && a.Map == "Forest");
    Check(a.SetHome(far, _ => true) && a.Map == "Farm" && a.Anchor == far);
});
Test("Wild animal avoids close contact", a =>
{
    var owner = new Tile(29,17);
    Think(a, owner);
    Check(a.Action == Activity.Retreat && a.Position.Distance(owner) == 2);
});
Test("Approaches fish until in range", a =>
{
    for (int i=0; i<5; i++) Think(a, far, true);
    Check(a.Position.Distance(far) == 2 && a.Action == Activity.Rest);
});
Test("Trapped animal waits", a =>
{
    Think(a, far, true, clear: _ => false);
    Check(a.Position == origin);
});
Test("Roaming stays inside habitat and avoids blocked cells for 10000 ticks", a =>
{
    for (int i=0; i<10000; i++)
    {
        var before = a.Position;
        Think(a, clear: t => t.X != 33);
        Check(a.Position.X < 33 && a.Position.Distance(origin) <= tiger.Radius && a.Position.Distance(before) <= 1);
    }
});
Test("Follow stops at night and returns to den", a =>
{
    a.Trust = 100;
    a.SetHome(origin, _ => true);
    a.Following = true;
    Think(a, far);
    Check(a.Position.X == 31 && a.Action == Activity.Follow);
    Think(a, far, night: true);
    Think(a, far, night: true);
    Check(a.Action == Activity.Sleep && a.Position == origin && !a.Following);
});
Test("Snapshot roundtrip retains feeding guard and coordinates", a =>
{
    a.Feed(tiger, near, true);
    var restored = JsonSerializer.Deserialize<Animal>(JsonSerializer.Serialize(a))!;
    Check(restored.Position == origin && restored.Anchor == origin && restored.Trust == 25);
    Check(restored.Feed(tiger, near, true) == Meal.AlreadyFed);
});
Test("Second species rules do not depend on tiger thresholds", a =>
{
    var other = new Species("test", 3, 50, 10, 2);
    a.SpeciesId = other.Id;
    a.Advance(other,6);
    Check(a.Fullness == 40);
    a.Feed(other,near,true);
    Check(a.Trust == 50);
});
Test("Navigates around a wall without crossing it", a =>
{
    a.Trust = 100;
    a.SetHome(origin, _ => true);
    a.Following = true;
    bool Clear(Tile tile) => tile.X != 31 || tile.Y > 18;
    for (int i=0; i<10; i++)
    {
        Think(a, far, clear: Clear);
        Check(Clear(a.Position));
    }
    Check(a.Position.Distance(far) == 1);
});
Test("Discovery through adulthood and resettlement", a =>
{
    for (int day=5; day<=19; day++)
    {
        a.Advance(tiger, day);
        Check(a.Feed(tiger,a.Position,true) is Meal.Fed or Meal.Tamed);
        if (day == 8) Check(a.SetHome(far, _ => true));
        for (int i=0; i<10; i++) Think(a);
        a = JsonSerializer.Deserialize<Animal>(JsonSerializer.Serialize(a))!;
    }
    Check(a.Tame && a.Settled && a.Age == 14 && a.Anchor == far);
    Check(a.SetHome(near, _ => true) && a.Position == near);
});
Console.WriteLine($"{passes} scenarios passed.");
