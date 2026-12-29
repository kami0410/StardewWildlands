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
Test("Fish alone never tame, including after repeated dawns", a =>
{
    for (int i=0; i<8; i++)
    {
        a.Advance(tiger, 5+i);
        Check(a.Feed(tiger, near, true) == Meal.Fed);
        Check(a.Trust == Math.Min(40, (i+1)*25) && a.Fullness <= 100);
    }
    a.Advance(tiger, 30);
    Check(!a.Tame && a.Fullness == 0 && !a.Welcoming);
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
    Check(a.Trust == 40);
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
        Check(a.Feed(tiger,a.Position,true)==Meal.Fed);
        if (day==5 || day==6) CompleteVisit(a,0);
        if (day==6) Check(a.Accept(0,a.Position));
        if (day == 8) Check(a.SetHome(far, _ => true));
        for (int i=0; i<10; i++) Think(a);
        a = JsonSerializer.Deserialize<Animal>(JsonSerializer.Serialize(a))!;
    }
    Check(a.Tame && a.Settled && a.Age == 14 && a.Anchor == far);
    Check(a.SetHome(near, _ => true) && a.Position == near);
});
Reserve PairOfAdults()
{
    var r = new Reserve();
    for (int id=1; id<=2; id++)
    {
        var a = new Animal { Id=id, Female=id==1, Day=20, Age=15, Trust=100,
            Fullness=80, Post=true, Bedding=true };
        r.Animals.Add(a);
        Check(r.Place(a,new Tile(20+id*5,20),_=>true));
    }
    return r;
}
Test("Migrates v1 and retains trust, age and den", a =>
{
    a.Trust=100;
    a.Age=30;
    a.SetHome(far,_=>true);
    var r=Reserve.Migrate(a);
    Check(r.Valid() && r.Animals.Single().Id==1 && a.Anchor==far && a.Age==30 && a.Tame);
});
Test("Refuses incompatible versions and duplicate identifiers", a =>
{
    a.Version=5;
    try { Reserve.Migrate(a); Check(false); } catch (InvalidDataException) {}
    var r=PairOfAdults();
    r.Schema=99;
    Check(!r.Valid());
    r.Schema=8;
    r.Animals[1].Id=1;
    Check(!r.Valid());
});
Test("One discovery at a time with five day interval", a =>
{
    var r=new Reserve();
    var first=r.Discover(1,origin,tiger)!;
    Check(!r.CanDiscover(10,tiger));
    first.Trust=100;
    r.Place(first,origin,_=>true);
    Check(!r.CanDiscover(5,tiger) && r.Discover(6,far,tiger)!.Female!=first.Female);
});
Test("Flood fill excludes disconnected habitat", a =>
{
    Check(Reserve.Survey(origin, t=>t.X!=31)==15);
    Check(Reserve.Survey(origin, _=>true)==25);
    Check(Reserve.Survey(origin, t=>t!=origin)==0);
});
Test("Crowded and blocked dens rejected atomically", a =>
{
    var r=PairOfAdults();
    var first=r.Animals[0];
    var before=first.Anchor;
    Check(!r.Place(first,r.Animals[1].Anchor,_=>true));
    Check(!r.Place(first,far,t=>t==far));
    Check(first.Anchor==before);
});
Test("Reproduction requires food, furnishings and adult age", a =>
{
    var r=PairOfAdults();
    var mother=r.Animals[0];
    var father=r.Animals[1];
    father.Fullness=59;
    Check(r.Pair(mother)==PairResult.Condition);
    father.Fullness=60;
    mother.Age=13;
    Check(r.Pair(father)==PairResult.Condition);
    mother.Age=14;
    father.Post=false;
    Check(r.Pair(mother)==PairResult.Habitat && mother.Due==0);
});
Test("Pregnancy survives reload and delivers only once", a =>
{
    var r=PairOfAdults();
    Check(r.Pair(r.Animals[1])==PairResult.Ready);
    Check(r.SlotsFor(tiger)==5 && r.Pair(r.Animals[0])==PairResult.Resting);
    r=JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(r))!;
    Check(r.Valid() && r.Dawn(24,random)==0 && r.Dawn(25,random)==1);
    Check(r.Dawn(25,random)==0 && r.SlotsFor(tiger)==5 && r.Valid());
    var cub=r.Animals.Last();
    Check(cub.Mother==1 && cub.Father==2 && cub.Age==0 && cub.Tame && cub.Settled);
});
Test("No parent-child pairing", a =>
{
    var r=PairOfAdults();
    var child=new Animal { Id=3, Mother=1, Father=2, Female=false, Settled=true,
        Trust=100, Age=20, Area=20, Post=true, Bedding=true, Fullness=100, Anchor=r.Animals[0].Anchor };
    r.Animals.Add(child);
    Check(r.Pair(child)==PairResult.Related);
});
Test("Capacity reserves unborn cub slot", a =>
{
    var r=PairOfAdults();
    for (int i=3;i<=7;i++) r.Animals.Add(new Animal{Id=i});
    Check(r.Pair(r.Animals[0])==PairResult.Ready && r.SlotsFor(tiger)==0);
    Check(r.Pair(r.Animals[1])==PairResult.Capacity);
    Check(r.Dawn(25,random)==1 && r.Animals.Count==8 && r.Valid());
});
Test("Two recessive loci produce all four phenotypes", a =>
{
    Check(Reserve.Inherit(0,2,random)==1 && Reserve.Inherit(2,2,random)==2);
    int[] counts=new int[4];
    for (int i=0;i<16000;i++)
    {
        a.White=Reserve.Inherit(1,1,random);
        a.Gold=Reserve.Inherit(1,1,random);
        counts[(int)a.Fur]++;
    }
    Check(counts.Zip(new[]{9000,3000,3000,1000}).All(p=>Math.Abs(p.First-p.Second)<250));
});
Test("Pet validation rejects wrong map, wrong day, distance and replay", a =>
{
    a.Trust=100;
    a.Energy=40;
    Check(!a.Pet("Farm",near,5) && !a.Pet("Forest",near,4) && !a.Pet("Forest",far,5));
    Check(a.Pet("Forest",near,5) && !a.Pet("Forest",near,5) && a.Energy==55);
});
Test("Trip can be recalled and resets at dawn", a =>
{
    a.Trust=100;
    a.SetHome(origin,_=>true);
    a.Following=true;
    a.Travel="UndergroundMine20";
    a.Position=far;
    Check(a.Map=="UndergroundMine20");
    a.Advance(tiger,6);
    Check(a.Map=="Farm" && a.Position==origin && !a.Following && a.Travel==null);
});
Test("Quarry requires pursuit, yields at most one reward", a =>
{
    var r=PairOfAdults();
    var t=r.Animals[0];
    Check(!r.StartHunt(t,origin));
    t.Travel="Forest";
    t.Following=true;
    Check(r.StartHunt(t,origin) && !r.Catch(t));
    for(int i=0;i<10;i++) t.Pursue(origin,Activity.Hunt,_=>true);
    Check(r.Catch(t) && !r.Catch(t) && t.Energy==90 && t.Fullness==100);
    t.Cooldown=0;
    Check(!r.StartHunt(t,far));
});
Test("Combat cooldown, age and exhaustion gate", a =>
{
    var t=PairOfAdults().Animals[0];
    t.Following=true;
    Check(t.Spend() && !t.Spend() && t.Skill==1);
    t.Cooldown=0;
    t.Age=13;
    Check(!t.Spend());
    t.Age=14;
    t.Energy=9;
    Check(!t.Spend());
});
Test("Enclosure detects open gates, cramped pens and missing fences", a =>
{
    bool Boundary(Tile t) => t.Distance(origin)==3;
    Check(Reserve.Fenced(origin,Boundary));
    Check(!Reserve.Fenced(origin,t=>Boundary(t) && t!=new Tile(33,17)));
    Check(!Reserve.Fenced(origin,t=>t.Distance(origin)==2));
    Check(!Reserve.Fenced(origin,_=>false));
});
Test("Fenced dens reduce pregnancy duration once", a =>
{
    var r=PairOfAdults();
    foreach(var t in r.Animals) t.Enclosed=true;
    Check(r.Pair(r.Animals[0])==PairResult.Ready && r.Dawn(24,random)==1);
    Check(r.Dawn(25,random)==0);
});
Test("Cousins with no common direct parent cannot breed", a =>
{
    var r=PairOfAdults();
    r.Animals[0].Anchor = r.Animals[1].Anchor = far;
    r.Animals.Add(new Animal {Id=3});
    r.Animals.Add(new Animal {Id=4,Mother=1,Father=2,Female=true});
    r.Animals.Add(new Animal {Id=5,Mother=1,Father=3,Female=true});
    for(int i=6;i<=7;i++) r.Animals.Add(new Animal { Id=i, Mother=i-2, Father=9-i,
        Female=i==7, Age=20, Trust=100, Settled=true, Area=20, Bedding=true, Post=true, Fullness=80 });
    Check(r.Valid() && r.Pair(r.Animals.Last())==PairResult.Related);
});
Test("Snapshot roundtrip with two generations, companion and prey", a =>
{
    var r=PairOfAdults();
    r.Pair(r.Animals[0]);
    r.Dawn(25,random);
    var companion=r.Animals[1];
    companion.Following=true;
    companion.Fullness=90;
    companion.Travel="Forest";
    Check(r.StartHunt(companion,origin));
    r.Revision=17;
    var copy=JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(r))!;
    Check(copy.Valid() && copy.Quarry==origin && copy.Animals[1].Map=="Forest" &&
        copy.Animals.Last().Father==2 && copy.Revision==17);
});
Test("Names persist and unsupported text is rejected", a =>
{
    Check(!a.Rename("Pine"));
    a.Trust=100;
    Check(a.Rename(" 松针 2 ") && !a.Rename("1234567890123") && !a.Rename("bad\nkey"));
    Check(JsonSerializer.Deserialize<Animal>(JsonSerializer.Serialize(a))!.Nickname=="松针 2");
    Check(a.Rename("") && a.Nickname=="");
});
Test("Curious and shy animals use different thresholds", a =>
{
    a.Nature=Temperament.Shy;
    Think(a,near);
    Check(a.Action==Activity.Retreat);
    a.Nature=Temperament.Curious;
    a.Position=origin;
    Think(a,new Tile(38,17),true);
    Check(a.Action==Activity.Approach);
});
Test("All twelve species are independently discoverable at the listed times", a =>
{
    var r=new Reserve();
    foreach(var s in Species.All)
    {
        Check(Species.Encounter(s.Habitat,s.Start)==s && Species.Encounter(s.Habitat,s.End)!=s);
        var wild=r.Discover(1,origin,s)!;
        Check(wild.Map==s.Habitat && wild.Kind()==s && !r.CanDiscover(1,s));
        Check(wild.Feed(s,near,true)==Meal.Fed && wild.Trust==s.TrustPerMeal);
    }
    Check(r.Valid() && r.Animals.Count==Species.All.Count);
});
Test("No cross-species mating or parent substitution", a =>
{
    var r=PairOfAdults();
    r.Animals[1].SpeciesId=Species.Leopard.Id;
    Check(r.Pair(r.Animals[0])==PairResult.NoMate);
    r.Animals[0].Mate=2;
    r.Animals[0].Due=25;
    Check(!r.Valid());
});
Test("Every species can produce same-species cubs at its own gestation", a =>
{
    foreach(var s in Species.All)
    {
        var r=PairOfAdults();
        foreach(var t in r.Animals)
        {
            t.SpeciesId=s.Id;
            t.Age=s.AdultDays-1;
            Check(!t.Adult);
            t.Age++;
        }
        Check(r.Pair(r.Animals[0])==PairResult.Ready);
        Check(r.Dawn(19+s.Gestation,random)==0 && r.Dawn(20+s.Gestation,random)==1);
        Check(r.Animals.Last().SpeciesId==s.Id && r.Valid());
    }
});
Test("A full reserve of tigers leaves room for the other cats", a =>
{
    var r=PairOfAdults();
    for (int i=3;i<=8;i++) r.Animals.Add(new Animal{ Id=i });
    Check(r.SlotsFor(tiger)==0 && r.Discover(20,near,Species.Snow)!=null && r.Valid());
});
Test("V2 migration preserves names, dates and pregnancy", a =>
{
    var r=PairOfAdults();
    r.Schema=2;
    r.Animals[0].Nickname="山岚";
    r.Pair(r.Animals[0]);
    var old=JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(r))!;
    var converted=Reserve.Upgrade(old);
    Check(converted.Valid() && converted.Animals[0].Nickname=="山岚" && converted.Dawn(25,random)==1);
    try { Reserve.Upgrade(converted); Check(false); } catch(InvalidDataException) {}
});
Test("Lion moves towards pride while tiger remains independent", a =>
{
    a.Trust=100;
    a.SetHome(origin,_=>true);
    a.SpeciesId="lion";
    a.Think(a.Kind(),null,false,false,_=>true,random,far);
    Check(a.Action==Activity.Social && a.Position.Distance(far)==4);
    a.SpeciesId="tiger";
    a.Think(a.Kind(),null,false,false,_=>true,random,far);
    Check(a.Action!=Activity.Social);
});
Test("Cheetah sprint respects each intermediate tile", a =>
{
    var c=PairOfAdults().Animals[0];
    c.SpeciesId="cheetah";
    c.Position=origin;
    c.Following=true;
    c.Pursue(far,Activity.Hunt,_=>true);
    Check(c.Position.X==origin.X+2);
    c.Position=origin;
    c.Pursue(far,Activity.Hunt,t=>t.X!=31);
    Check(c.Position.X<=30);
});
Test("Snow leopard recovers overnight and jaguar spends extra on strikes", a =>
{
    var s=PairOfAdults().Animals[0];
    s.SpeciesId="snow";
    s.Energy=0;
    s.Advance(s.Kind(),21);
    Check(s.Energy==85 && s.Fullness==65);
    s.SpeciesId="jaguar";
    s.Age=17;
    s.Following=true;
    Check(s.Spend() && s.Energy==71);
});
Test("Sprite rows separate species, cubs, mane and equipment", a =>
{
    var rows=new HashSet<int>();
    foreach(var species in Species.All)
    foreach(bool adult in new[]{false,true})
    foreach(bool female in new[]{false,true})
    foreach(var fur in Enum.GetValues<Coat>())
        rows.Add(species.ArtRow(adult,female,fur));
    Check(rows.SetEquals(Enumerable.Range(0,101).Except(new[]{60})));
});
Reserve Team()
{
    var r = new Reserve();
    foreach (var s in new[] { Species.Tiger, Species.Snow, Species.Cheetah, Species.Lion })
    {
        int id = r.Animals.Count+1;
        var a = new Animal { Id=id, Day=20, Age=20, Trust=100, SpeciesId=s.Id, Fullness=80,
            Energy=60, Anchor=new Tile(12+id*4,15), Position=new Tile(28+id,16), Settled=true };
        r.Animals.Add(a);
        if (id<=3) Check(r.Toggle(a,"Farm",false)==TeamResult.Joined);
    }
    return r;
}

Test("Three species follow, fourth never ejects earlier friends", _ =>
{
    var r=Team();
    Check(r.Valid() && r.Toggle(r.Animals[3],"Farm",false)==TeamResult.Full);
    Check(r.Animals.Take(3).All(t=>t.Following));
    Check(r.Toggle(r.Animals[1],"Farm",false)==TeamResult.Returned);
    Check(r.Toggle(r.Animals[3],"Farm",false)==TeamResult.Joined && r.Valid());
    r.Animals[1].Following=true;
    Check(!r.Valid());
});
Test("Joining checks map, pregnancy, night and membership", a =>
{
    var r=PairOfAdults();
    var m=r.Animals[0];
    Check(r.Toggle(m,"Forest",false)==TeamResult.Ineligible);
    Check(r.Toggle(m,"Farm",true)==TeamResult.Ineligible);
    Check(r.Toggle(a,"Farm",false)==TeamResult.Ineligible);
    Check(r.Pair(m)==PairResult.Ready && r.Toggle(m,"Farm",false)==TeamResult.Ineligible);
});
Test("Team fetch allocates separate toys and all three can return", _ =>
{
    var r=Team();
    r.Animals[0].Age=1;
    Check(r.TossToys("Farm",origin,_=>true));
    Check(!r.TossToys("Farm",origin,_=>true));
    var pets=r.Animals.Take(3).ToList();
    Check(pets.Select(a=>a.Playing).Distinct().Count()==3 && pets.Select(a=>a.Toss).Distinct().Count()==3);
    int pickups=0, bonuses=0;
    for(int i=0;i<30;i++)
    foreach(var member in pets.Where(a=>a.Playing.HasValue))
    {
        var result=member.PlayStep(origin,t=>pets.All(other=>other==member||other.Position!=t));
        if(result==PlayResult.PickedUp) pickups++;
        if(result==PlayResult.Bonus) bonuses++;
    }
    Check(pickups==3 && bonuses==3 && pets.All(t=>t.Bond==2 && t.Energy==70 && !t.Carrying));
    Check(r.Valid());
});
Test("No partial round when only one toy fits", _ =>
{
    var r=Team();
    Check(!r.TossToys("Farm",origin,t=>t.X==origin.X && t.Y>=origin.Y && t.Y<=origin.Y+3));
    Check(r.Animals.All(t=>t.Playing==null));
});
Test("Practice is repeatable with one daily reward, bounded bond discount", _ =>
{
    var r=PairOfAdults();
    var t=r.Animals[0];
    t.Following=true;
    t.Travel="Forest";
    t.Bond=11;
    t.Energy=30;
    for(int i=0;i<2;i++)
    {
        Check(r.TossToys("Forest",origin,_=>true));
        for(int n=0;n<30 && t.Playing!=null;n++) t.PlayStep(origin,_=>true);
        Check(t.Bond==12 && t.Energy==40 && t.Playing==null);
    }
    Check(t.Spend() && t.Energy==33);
});
Test("Blocked toys time out and night clears the round", _ =>
{
    var r=Team();
    Check(r.TossToys("Farm",origin,_=>true));
    var t=r.Animals[0];
    t.Position=far;
    t.Toss=near;
    for(int i=0;i<30;i++) Check(t.PlayStep(origin,_=>false)==PlayResult.Moving);
    Check(t.PlayStep(origin,_=>false)==PlayResult.Expired && t.Playing==null && t.Bond==0);
    r.Dawn(21,random);
    Check(r.Valid() && r.Animals.All(a=>!a.Following && !a.Carrying && a.Playing==null));
});
Test("Hunter owns the only catch even with other followers", _ =>
{
    var r=Team();
    var t=r.Animals[0];
    var other=r.Animals[1];
    t.Travel=other.Travel="Forest";
    Check(r.StartHunt(t,origin) && !r.Catch(other) && other.Energy==60);
    Check(!r.TossToys("Forest",origin,_=>true));
    r.Toggle(other,"Forest",false);
    Check(r.Hunter==t.Id && r.Valid());
    r.Toggle(t,"Forest",false);
    Check(r.Quarry==null && r.Hunter==0 && r.Valid());
});
Test("Upgrade RC2 records and reject unknown schemas", _ =>
{
    var old=PairOfAdults();
    old.Schema=3;
    old.Animals[0].SpeciesId="lion";
    old.Animals[0].Following=true;
    old.Animals[0].Travel="Forest";
    old.Quarry=near;
    old.HuntDay=20;
    var r=Reserve.FromV3(old);
    Check(r.Schema==8 && r.Animals[0].Map=="Forest" && r.Animals[0].SpeciesId=="lion");
    Check(r.Valid() && r.Quarry==null && r.HuntDay==20);
    try { Reserve.FromV3(r); Check(false); } catch(InvalidDataException) {}
});
Test("Three simultaneous fetches survive a network snapshot", _ =>
{
    var r=Team();
    Check(r.TossToys("Farm",origin,_=>true));
    r.Animals[1].Position=r.Animals[1].Toss;
    r.Animals[1].PlayStep(origin,_=>true);
    var copy=JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(r))!;
    Check(copy.Valid() && copy.Animals[1].Carrying && copy.Animals[1].Toss==r.Animals[1].Toss);
    copy.Toggle(copy.Animals[1],"Farm",false);
    Check(copy.Valid() && !copy.Animals[1].Carrying && copy.Animals[0].Playing!=null);
});
Test("Farm route, elevator, mine ladders, skull shafts and volcano retain three followers", _ =>
{
    var r=Team();
    foreach (var (map, dungeon) in new (string,bool)[] {
        ("BusStop",false), ("Town",false), ("Mountain",false), ("Mine",false),
        ("UndergroundMine5",true), ("UndergroundMine6",true), ("UndergroundMine65",true),
        ("Mine",false), ("Desert",false), ("SkullCave",false), ("UndergroundMine121",true),
        ("UndergroundMine130",true), ("IslandSouth",false), ("IslandNorth",false),
        ("VolcanoDungeon0",true), ("VolcanoDungeon1",true), ("Farm",false) })
    {
        var used=new HashSet<Tile>();
        foreach (var a in r.Animals.Take(3))
        {
            Check(a.PrepareTravel(map,dungeon,false,origin));
            var landing=Expedition.Landing(origin,t=>t.Y==origin.Y && t.X>origin.X,used.Contains);
            a.Arrive(map,origin,landing);
            Check(a.Following && !a.Waiting && a.Map==map && used.Add(a.Position));
            Check(!a.PrepareTravel(map,dungeon,false,origin));
        }
        Check(r.Valid());
    }
});
Test("A crowded landing waits, retries, and cannot place through a wall", _ =>
{
    var a=Team().Animals[0];
    var space=Expedition.Landing(origin,t=>t.Distance(origin)>1,_=>false);
    Check(space==null);
    a.Arrive("UndergroundMine10",origin,space);
    Check(a.Waiting && a.Following && !a.CanWork && !a.Pet(a.Map,origin,20));
    Check(a.PrepareTravel(a.Map,true,false,origin));
    a.Arrive(a.Map,origin,Expedition.Landing(origin,_=>true,_=>false));
    Check(!a.Waiting && a.CanWork && a.Position.Distance(origin)==1);
});
Test("Night keeps the team underground, then recalls on exit", _ =>
{
    var a=Team().Animals[1];
    a.Arrive("UndergroundMine75",origin,near);
    Check(!a.PrepareTravel(a.Map,true,true,origin) && a.Following);
    Check(a.PrepareTravel("Mine",false,true,origin));
    a.Arrive("Mine",origin,near);
    Check(!a.PrepareTravel("Mountain",false,true,origin));
    Check(!a.Following && a.Map=="Farm" && a.Position==a.Anchor);
    Check(!Expedition.CanTravel("FarmHouse",false,false));
});
Test("An expedition ends fetch and clears the previous floor's markers", _ =>
{
    var r=Team();
    Check(r.TossToys("Farm",origin,_=>true));
    var a=r.Animals[1];
    a.Arrive("UndergroundMine1",origin,near);
    Check(a.Playing==null && !a.Carrying);
    a.SwitchRole();
    a.OreMark=far;
    a.Arrive("UndergroundMine2",origin,near);
    Check(a.OreMark==null && a.Role==MineRole.Scout);
    a.OreMark=far;
    a.Recall();
    Check(a.OreMark==null && !a.Following);
});
Test("Guards prioritize the farmer, split targets and respect range", _ =>
{
    var r=Team();
    var foes=new Dictionary<string,Tile> { ["far"]=new Tile(42,17), ["bat"]=far, ["slime"]=near };
    var claims=new HashSet<string>();
    string? Select(int i)=>Expedition.Threat(r.Animals[i],origin,foes.Keys,f=>foes[f],claims);
    Check(Select(0)=="slime" && Select(1)=="bat" && Select(2)==null);
    r.Animals[0].SwitchRole();
    claims.Clear();
    Check(Select(0)==null && claims.Count==0);
});
Test("Scouts prefer iridium and never claim one node twice", _ =>
{
    var ore=new Dictionary<Tile,string> { [near]="(O)751", [far]="(O)765", [new(30,18)]="(O)390" };
    var claimed=new HashSet<Tile>();
    Tile? Find()=>Expedition.NearestOre(origin,6,t=>!ore.ContainsKey(t),t=>ore.GetValueOrDefault(t),claimed);
    Check(Find()==far);
    claimed.Add(far);
    Check(Find()==near);
    claimed.Add(near);
    Check(Find()==null && Expedition.OrePriority("(O)386")==0);
});
Test("Scouting respects obstacles and bond range", _ =>
{
    string? Ore(Tile t)=>t==far ? "(O)764" : null;
    Check(Expedition.NearestOre(origin,6,t=>t.X!=31,Ore,new HashSet<Tile>())==null);
    Check(Expedition.NearestOre(origin,4,_=>true,Ore,new HashSet<Tile>())==null);
    Check(Expedition.NearestOre(origin,5,_=>true,Ore,new HashSet<Tile>())==far);
});
Test("Young, hungry and exhausted followers can travel but cannot work", _ =>
{
    var a=Team().Animals[0];
    a.Age=1;
    Check(!a.ReadyFor(MineRole.Guard));
    a.SwitchRole();
    Check(!a.ReadyFor(MineRole.Scout));
    a.Age=20;
    a.Fullness=19;
    Check(!a.ReadyFor(MineRole.Scout));
    a.Fullness=20;
    a.Energy=4;
    Check(!a.ReadyFor(MineRole.Scout));
    a.Energy=5;
    Check(a.ReadyFor(MineRole.Scout));
    a.SwitchRole();
    Check(a.Role==MineRole.StayClose && !a.ReadyFor(MineRole.Guard) && !a.ReadyFor(MineRole.Scout));
    a.SwitchRole();
    Check(a.Role==MineRole.Guard && a.Following);
});
Test("RC3 migration and dungeon snapshot retain all team members and roles", _ =>
{
    var old=Team();
    old.Schema=4;
    var r=Reserve.FromV4(old);
    Check(r.Schema==8 && r.Valid() && r.Animals.All(a=>a.Role==MineRole.Guard));
    var scout=r.Animals[1];
    scout.SwitchRole();
    scout.Arrive("UndergroundMine5",origin,near);
    scout.OreMark=far;
    var snapshot=JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(r))!;
    Check(snapshot.Valid() && snapshot.Animals[1].Role==MineRole.Scout && snapshot.Animals[1].OreMark==far);
    snapshot.Dawn(21,random);
    Check(snapshot.Animals.All(a=>a.OreMark==null && !a.Following && !a.Waiting));
    snapshot.Animals[0].Role=(MineRole)99;
    Check(!snapshot.Valid());
    try { Reserve.FromV4(snapshot); Check(false); } catch(InvalidDataException) {}
});
Test("RC4 reserve migration retains den, bond, pregnancy and role", a =>
{
    var r=PairOfAdults(); r.Schema=5;
    Check(r.Pair(r.Animals[0])==PairResult.Ready);
    r.Animals[1].Bond=9; r.Animals[1].Role=MineRole.Scout;
    var next=Reserve.FromV5(JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(r))!);
    Check(next.Schema==8 && next.Valid() && next.Animals[1].Role==MineRole.Scout);
    Check(next.Animals[1].Affection==38 && next.Animals[0].Due==25);
    Check(next.Dawn(25,random)==1 && next.Dawn(25,random)==0);
    Check(next.Badges.Contains(Badge.Family));
});
Test("Unsupported schemas cannot be accepted as v5 or saved as v8", a =>
{
    foreach (var schema in new[]{-1,0,1,2,3,4,6,7,9,99})
    {
        var old=Team(); old.Schema=schema;
        try { Reserve.FromV5(old); Check(false); } catch (InvalidDataException) {}
        Check(old.Schema==schema && !old.Valid());
    }
});
Test("Affection is bounded, daily and responds to hunger and rest", a =>
{
    a.Trust=100; a.Affection=97;
    Check(a.Pet("Forest",near,5) && !a.Pet("Forest",near,5));
    Check(a.Affection==100 && a.Feeling()==Mood.Devoted);
    a.Energy=3; Check(a.Feeling()==Mood.Sleepy);
    a.Fullness=0; Check(a.Feeling()==Mood.Hungry);
    a.Fullness=80; a.Energy=40; a.Trust=0;
    Check(a.Feeling()==Mood.Wary);
});
Test("Keeper greeting and grooming stay within the den", a =>
{
    var cat=PairOfAdults().Animals[0];
    cat.Affection=60; cat.Keeper=73;
    var seen=new HashSet<Activity>();
    for(int i=0;i<250;i++)
    {
        cat.HomeLife(cat.Anchor,73,null,_=>true,random);
        seen.Add(cat.Action);
    }
    Check(seen.IsSupersetOf(new[]{Activity.Groom,Activity.Roll,Activity.Cuddle}));
    cat.Action=Activity.Rest;
    for(int i=0;i<100;i++)
    {
        cat.HomeLife(cat.Anchor,71,null,_=>true,random);
        Check(cat.Action!=Activity.Cuddle);
    }
});
Test("A missed day cannot duplicate the adult milestone", a =>
{
    a.Age=13; a.Advance(tiger,8); Check(a.Milestone && a.Age==16);
    a.Milestone=false; a.Advance(tiger,10); Check(!a.Milestone);
});
Test("Lodge, tower and pool require proximity, material, order and unique installation", a =>
{
    var cat=PairOfAdults().Animals[0];
    Check(!cat.Build(Facility.Tower,cat.Anchor,"(O)709",5));
    Check(!cat.Build(Facility.Lodge,far,"(O)388",30));
    Check(!cat.Build(Facility.Lodge,cat.Anchor,"(O)388",29));
    Check(!cat.Build(Facility.Lodge,cat.Anchor,"(O)390",30));
    foreach (var kind in Enum.GetValues<Facility>())
    {
        var cost=Animal.Cost(kind);
        Check(cat.Build(kind,cat.Anchor,cost.Item,cost.Count));
        Check(!cat.Build(kind,cat.Anchor,cost.Item,cost.Count));
    }
    cat.Energy=30; cat.Enclosed=true; cat.Advance(tiger,21);
    Check(cat.Fullness==65 && cat.Energy==100);
});
Test("Enrichment gives one reward per day and a fenced habitat badge", a =>
{
    var r=PairOfAdults(); var cat=r.Animals[0];
    cat.Lodge=cat.Tower=cat.Pool=cat.Enclosed=true; cat.Energy=50;
    for(int i=0;i<100;i++) cat.HomeLife(null,0,null,_=>true,random);
    Check(cat.Energy==58 && cat.Affection==2 && cat.LastRest==cat.Day);
    r.UpdateJournal(); Check(r.Badges.Contains(Badge.Sanctuary));
});
Test("Home hunting is bounded to one vole per day; no hunting on a blocked tile", a =>
{
    var cat=PairOfAdults().Animals[0];cat.Fullness=5;
    Check(!cat.HomeLife(null,0,null,_=>false,random) && cat.Fullness==5);
    for (int i=0;i<100;i++) cat.HomeLife(null,0,null,_=>true,random);
    Check(cat.Fullness==23 && cat.LastCatch==cat.Day);
});
Test("Tracks keep six most recent distinct steps", a =>
{
    for (int i=0;i<50;i++) a.RememberTrack(new Tile(i,6));
    Check(a.Trail.Count==6 && a.Trail[0].X==44);
    a.Advance(tiger,6); Check(a.Trail.Count==0);
});
Test("Forest secret requires friendship, bond, proximity and twilight", a =>
{
    var team=Team(); var cat=team.Animals[0];
    cat.Arrive("Forest",origin,near);cat.Affection=59;cat.Bond=4;
    Check(team.StarEvent("Forest",1900,origin)==null);
    cat.Affection=60;cat.Bond=3;Check(team.StarEvent("Forest",1900,origin)==null);cat.Bond=4;
    Check(team.StarEvent("Farm",1900,origin)==null && team.StarEvent("Forest",2100,origin)==null);
    Check(team.StarEvent("Forest",1900,far)==null);
    Check(team.StarEvent("Forest",1950,origin)==cat && cat.Star && team.Valid());
    var saved=JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(team))!;
    Check(saved.StarEvent("Forest",1900,origin)==null && saved.Badges.Contains(Badge.Starlight));
});
Test("Animal actions and life values fail closed", a =>
{
    var r=Team();var cat=r.Animals[0];
    cat.Affection=101;Check(!r.Valid());cat.Affection=0;cat.Action=(Activity)255;
    Check(!r.Valid());cat.Action=Activity.Rest;cat.Pool=true;Check(!r.Valid());
    cat.Pool=false; r.Badges.Add((Badge)88); Check(!r.Valid());
});
Test("Guard profiles differ by species and combo", a =>
{
    a.SpeciesId="leopard"; Check(Skills.Plan(a,false,false,34).Critical);
    Check(!Skills.Plan(a,false,false,35).Critical);
    a.Skill=25;Check(Skills.Plan(a,false,false,59).Critical);
    a.SpeciesId="tiger";Check(Skills.Plan(a,false,false,50).Radius==2);
    a.SpeciesId="bear";Check(Skills.Plan(a,false,false,50).StunMs==1200);
    a.SpeciesId="snow";Check(Skills.Plan(a,false,false,50).Restore==4);
    a.SpeciesId="wolf";Check(Skills.Plan(a,true,true,50).Bonus-Skills.Plan(a,false,false,50).Bonus==11);
});
Test("Passive exploration gates", a =>
{
    var cat=Team().Animals[0];Check(Skills.CanExplore(cat));
    cat.Role=MineRole.StayClose;Check(!Skills.CanExplore(cat));
    cat.Role=MineRole.Scout;cat.Energy=4;Check(!Skills.CanExplore(cat));
    cat.Energy=40;cat.Waiting=true;Check(!Skills.CanExplore(cat));
});
Test("Movement update is atomic; missing revisions require a full state", a =>
{
    var r=Team();var changed=Team().Animals[0];changed.Energy=46;
    var delta=new Movement { Revision=1,Changed={changed} };
    Check(delta.TryApply(r,out var next) && r.Animals[0].Energy==60 && next.Animals[0].Energy==46);
    Check(!delta.TryApply(next,out _));
    delta.Revision=4;Check(!delta.TryApply(next,out _));
    delta.Revision=2;delta.Changed.Add(changed);Check(!delta.TryApply(next,out _));
    delta.Changed.Clear();delta.Changed.Add(new Animal { Id=999 });Check(!delta.TryApply(next,out _));
});
Test("Full twelve-species reserve roundtrip and capacity", a =>
{
    var r=new Reserve();
    foreach(var s in Species.All)
    {
        for (int i=0;i<8;i++) r.Animals.Add(new Animal{Id=r.Animals.Count+1,SpeciesId=s.Id,Age=20,Day=20,Settled=true,Trust=100});
        Check(r.SlotsFor(s)==0 && !r.CanDiscover(20,s));
    }
    r.UpdateJournal();
    var data=JsonSerializer.Serialize(r);
    var read=JsonSerializer.Deserialize<Reserve>(data)!;
    Check(read.Valid() && read.Animals.Count==96 && read.Badges.Contains(Badge.Explorer));
    read.Animals.Add(new Animal{Id=97});Check(!read.Valid());
});
Test("Regroup preserves a safe teammate when enemies obstruct new landings", a =>
{
    var scout=Team().Animals[1];
    scout.Arrive("UndergroundMine5",origin,near);
    Check(scout.KeepLanding("UndergroundMine5",origin,_=>true,_=>false));
    Check(!scout.KeepLanding("UndergroundMine6",origin,_=>true,_=>false));
    Check(!scout.KeepLanding("UndergroundMine5",origin,_=>false,_=>false));
    Check(!scout.KeepLanding("UndergroundMine5",origin,_=>true,_=>true));
    Check(!scout.KeepLanding("UndergroundMine5",far,_=>true,_=>false));
    scout.Arrive("UndergroundMine5",origin,null);
    Check(!scout.KeepLanding("UndergroundMine5",origin,_=>true,_=>false));
});
Test("Lodge reduces hunger even at full satiety", a =>
{
    var cat=PairOfAdults().Animals[0];
    cat.Fullness=100;cat.Lodge=true;cat.Advance(tiger,21);
    Check(cat.Fullness==85);
});
Test("A two-step turn exposes its reachable waypoint", a =>
{
    var cat=Team().Animals[0];
    cat.Position=new Tile(3,3);
    var tiles=new[]{new Tile(4,3),new Tile(4,4)};
    cat.Pursue(new Tile(5,5),Activity.Guard,t=>tiles.Contains(t));
    Check(cat.LastStepFrom==tiles[0] && cat.Position==tiles[1]);
});
Test("v6 caretaker has no claim to legacy animals", _ =>
{
    var old=Team(); old.Schema=6; old.Animals[0].Keeper=-44;
    var r=Reserve.FromV6(JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(old))!);
    Check(r.Valid() && r.Schema==8 && r.Animals.All(a=>a.ManagedBy(0)));
    Check(r.Animals[0].Keeper==-44 && !r.Animals[0].ManagedBy(-44));
});
Test("Malformed or newer records cannot replace the v7 reserve", _ =>
{
    foreach (var schema in new[]{5,6,7,8,99})
    {
        var r=Team(); r.Schema=schema; r.Animals[0].Owner=44;
        try { Reserve.FromV6(r); Check(false); } catch(InvalidDataException) {}
        Check(r.Schema==schema);
    }
});
Test("Offers require a settled idle companion and explicit owner consent", a =>
{
    Check(!a.Offer(0,true) && !a.Adopt(33));
    var r=PairOfAdults(); a=r.Animals[0];
    Check(!a.Offer(33,true) && a.Offer(0,true) && !a.Adopt(0));
    Check(r.Toggle(a,"Farm",false)==TeamResult.Ineligible && r.Pair(a)!=PairResult.Ready);
    Check(!a.Offer(33,false) && a.Offer(0,false) && !a.Adopt(33));
    Check(a.Offer(0,true) && a.Adopt(-77) && !a.Adopt(12));
    Check(a.ManagedBy(-77) && !a.ManagedBy(0) && r.Valid());
});
Test("Offering never reassigns an active team or expecting mother", _ =>
{
    var r=PairOfAdults();var a=r.Animals[0];
    Check(r.Toggle(a,"Farm",false)==TeamResult.Joined && !a.Offer(0,true));
    r.RecallTeam(0); Check(r.Pair(a)==PairResult.Ready && !a.Offer(0,true));
});
Test("Guest pairing protects other farmers and cub inherits ownership", _ =>
{
    var r=PairOfAdults(); r.Animals[0].Owner=44;
    Check(r.Pair(r.Animals[0])==PairResult.NoMate);
    r.Animals[1].Owner=44;
    Check(r.Pair(r.Animals[0])==PairResult.Ready && r.Dawn(25,random)==1);
    Check(r.Animals.Last().ManagedBy(44) && r.Valid());
});
Test("Three team slots and toys per farmer, disconnect recalls only one team", _ =>
{
    var r=new Reserve();
    foreach (var owner in new long[]{0,-77})
    for (int i=0;i<4;i++)
    {
        var a=new Animal{Owner=owner,Id=r.Animals.Count+1,Settled=true,Trust=100,Day=5,Position=origin,Anchor=origin};
        r.Animals.Add(a);
        Check(r.Toggle(a,"Farm",false,owner)==(i<3 ? TeamResult.Joined : TeamResult.Full));
    }
    Check(r.Valid() && r.TossToys("Farm",origin,_=>true,0) && r.TossToys("Farm",far,_=>true,-77));
    Check(r.Valid() && r.Toggle(r.Animals[0],"Farm",false,-77)==TeamResult.Ineligible);
    var copy=JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(r))!;
    Check(copy.Valid() && copy.Animals.Count(a=>a.Following)==6);
    copy.RecallTeam(-77);
    Check(copy.Valid() && copy.Animals.Count(a=>a.Playing.HasValue)==3 && copy.Animals.All(a=>a.Owner==0 || !a.Following));
});
Test("Guest cannot trigger the host companion's star", _ =>
{
    var r=PairOfAdults(); var a=r.Animals[0]; a.Owner=123;
    Check(r.Toggle(a,"Farm",false,123)==TeamResult.Joined);
    a.Travel="Forest"; a.Bond=5;a.Affection=65;
    Check(r.StarEvent("Forest",2000,a.Position)==null);
    Check(r.StarEvent("Forest",2000,a.Position,123)==a);
});
Test("An offered or owned wild animal is invalid", a =>
{
    var r=new Reserve();a.Id=1;r.Animals.Add(a);
    a.Owner=23;Check(!r.Valid());a.Owner=0;a.Offered=true;Check(!r.Valid());
});
Test("Unselected and discovered animals leave no implicit trail", a =>
{
    a.Id=1;
    var trail=new TrailGuide();
    Check(!trail.Active(a,"Forest",0));
    trail.Begin(a,"Forest",0,10);
    Check(!trail.Active(a,"Forest",11));
});
Test("Manual trails time out and are local to one animal and one map", a =>
{
    a.Id=1;
    var trail=new TrailGuide();
    trail.Begin(a,"Forest",20,100);
    Check(trail.Active(a,"Forest",20099) && !trail.Active(a,"Forest",20100));
    Check(!trail.Active(new Animal { Id=2 },"Forest",500));
    Check(!trail.Active(a,"Farm",500));
    trail.Clear();
    Check(!trail.Active(a,"Forest",500));
});
Test("No footprints for a settled, absent or waiting animal", a =>
{
    a.Id=1;
    var trail=new TrailGuide();
    trail.Begin(a,"Farm",20,0);
    Check(!trail.Active(a,"Forest",1));
    trail.Begin(a,"Forest",20,0);
    Check(!trail.Active(null,"Forest",1));
    a.Waiting=true;
    Check(!trail.Active(a,"Forest",1));
    a.Waiting=false; a.Settled=true;
    Check(!trail.Active(a,"Farm",1));
});
Test("Right-click maps the displayed body back through scale and horizontal flip", _ =>
{
    Check(CompanionClick.Pixel(34,-58,2,false)==25*80+57);
    Check(CompanionClick.Pixel(-35,-58,2,true)==25*80+57);
    Check(CompanionClick.Pixel(80,0,2,false)==-1 && CompanionClick.Pixel(0,-55,1,true)==-1);
    Check(CompanionClick.Pixel(0,0,0,false)==-1);
});
Test("Fish right-click feeds within three tiles and never feeds twice", a =>
{
    Interaction Click(Tile t)=>CompanionClick.Resolve(a,"Forest",t,false,true,true,false,5);
    Check(Click(far)==Interaction.None);
    var edge=new Tile(33,17);
    Check(Click(edge)==Interaction.Feed && a.Feed(tiger,edge,true)==Meal.Fed);
    Check(Click(edge)==Interaction.Guide);
});
Test("Quick pet requires an eligible hand, tame animal and two tiles", a =>
{
    Interaction Click(bool hand,Tile t)=>CompanionClick.Resolve(a,"Forest",t,false,true,false,hand,5);
    Check(Click(true,near)==Interaction.Meet);
    a.Trust=100;
    Check(Click(false,near)==Interaction.Guide && Click(true,far)==Interaction.None);
    Check(Click(true,near)==Interaction.Pet && a.Pet("Forest",near,5));
    Check(Click(true,near)==Interaction.Guide);
});
Test("Clicking a den or disabling quick care never spends inventory", a =>
{
    a.Trust=100; a.Settled=true; a.Following=true; a.Travel="Forest";
    Check(CompanionClick.Resolve(a,"Farm",near,true,true,true,false,5)==Interaction.Guide);
    Check(CompanionClick.Resolve(a,"Farm",far,true,true,true,false,5)==Interaction.None);
    Check(CompanionClick.Resolve(a,"Forest",near,false,false,true,false,5)==Interaction.Guide);
    Check(CompanionClick.Resolve(a,"Farm",near,false,true,true,false,5)==Interaction.None);
    a.Waiting=true;
    Check(CompanionClick.Resolve(a,"Forest",near,false,true,true,false,5)==Interaction.None);
});
Test("All species have their own gait and peak hours", a =>
{
    Check(Species.All.Select(s=>Routine.For(s.Id).WalkMs).Distinct().Count()==Species.All.Count);
    foreach (var kind in Species.All)
    {
        a.SpeciesId=kind.Id;
        var profile=Routine.For(kind.Id);
        Check(profile.RunMs<profile.WalkMs && profile.WalkMs<=1000);
        Check(a.Interest(profile.Start,0,null)>a.Interest(profile.End,0,null));
    }
});
Test("Habitat and company change the odds of a pause", a =>
{
    foreach (var kind in Species.All)
    {
        a.SpeciesId=kind.Id;
        int baseline=a.Interest(1200,0,null);
        var likes=Routine.For(kind.Id).Likes;
        if (likes!=0) Check(a.Interest(1200,likes,null)>baseline);
        if (kind==Species.Lion || kind==Species.Wolf)
            Check(a.Interest(1200,0,near)>baseline && a.Interest(1200,0,far)==baseline);
        if (kind==Species.Snow) { a.Energy=30; Check(a.Interest(1200,0,null)>baseline); a.Energy=100; }
    }
});
Test("Two host ticks complete one gesture without a reward or immediate replay", a =>
{
    var rng=new Random(35);
    bool Pause()=>a.PauseToObserve(far,false,false,800,Surroundings.Water,null,rng);
    Check(Enumerable.Range(0,100).Any(_=>Pause()) && a.HabitTicks==2 && a.Performing);
    Check(Pause() && a.HabitTicks==1);
    Check(!Pause() && !a.Performing);
    Check(a.Position==origin && a.Energy==100 && a.Fullness==50 && a.Affection==0);
});
Test("Danger, fish, work, hunger, tiredness and travel interrupt a pose", a =>
{
    void Interrupt(Tile player,bool fish=false,bool night=false)
    {
        a.HabitTicks=2;
        Check(!a.PauseToObserve(player,fish,night,900,0,null,random) && a.HabitTicks==0);
    }
    Interrupt(origin); Interrupt(near,true); Interrupt(far,night:true);
    a.Gesture=1; Interrupt(far); a.Gesture=0;
    a.Energy=12; Interrupt(far); a.Energy=100;
    a.Settled=true; a.Age=25; a.Trust=100; a.Fullness=30; Interrupt(far);
    a.Fullness=60; a.Following=true; Interrupt(far);
    a.OreMark=near; Interrupt(origin);
});
Test("A stroking hand, meal, recall or new day releases the pose", a =>
{
    a.HabitTicks=2; a.Feed(tiger,near,true); Check(!a.Performing && a.HabitTicks==0);
    a.HabitTicks=2; a.Trust=100; Check(a.Pet("Forest",near,5) && a.HabitTicks==0);
    a.HabitTicks=2; a.Recall(); Check(a.HabitTicks==0);
    a.HabitTicks=2; a.Advance(tiger,6); Check(a.HabitTicks==0);
});
Test("Wandering prefers cover but never enters blocked cells", a =>
{
    a.SpeciesId="leopard";
    var rng=new Random(21);
    Tile tree=new(31,17);
    int moved=0, toward=0;
    for(int i=0;i<400;i++)
    {
        a.Position=origin;
        a.Think(a.Kind(),null,false,false,t=>t.Y==17,rng,null,t=>t==tree ? Surroundings.Tree : 0);
        Check(a.Position.Y==17 && a.Position.Distance(origin)<=1);
        if(a.Position!=origin)moved++;
        if(a.Position==tree)toward++;
    }
    Check(moved>60 && toward*4>3*moved);
});
Test("A cheetah checks both tiles of an open-ground sprint", a =>
{
    a.SpeciesId="cheetah";
    var rng=new Random(22);
    int sprints=0;
    for(int i=0;i<200;i++)
    {
        a.Position=origin;
        bool blocked=i%2==0;
        a.Think(a.Kind(),null,false,false,t=>t.Distance(origin)<=(blocked ? 1 : 2),rng,null,_=>Surroundings.Open);
        if(a.Position.Distance(origin)==2)
        {
            Check(!blocked && a.LastStepFrom?.Distance(origin)==1);
            sprints++;
        }
    }
    Check(sprints>0);
});
Test("New motion data is optional in v7 and invalid patches fail atomically", a =>
{
    var reserve=PairOfAdults();
    var copy=JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(reserve).Replace("\"HabitTicks\":0,",""))!;
    Check(copy.Valid() && copy.Animals.All(t=>t.HabitTicks==0));
    var changed=reserve.Animals[0];
    var patch=new Movement { Revision=copy.Revision+1, Changed=new(){changed} };
    changed.HabitTicks=3;
    Check(!patch.TryApply(copy,out var rejected) && rejected==copy && !copy.Animals[0].Performing);
    changed.HabitTicks=2; changed.Action=Activity.Rest;
    Check(patch.TryApply(copy,out var ok) && ok.Animals[0].Performing);
});
Test("Animation covers all walk, passing and habit keys without wrapping early", _ =>
{
    var phases=Enumerable.Range(0,8).Select(i=>i/8f).ToArray();
    Check(phases.Select(t=>Gait.StepFrame(t,0,false,false)).SequenceEqual(Enumerable.Range(32,8)));
    foreach(int direction in new[]{-1,1})
        Check(phases.Select(t=>Gait.StepFrame(t,direction,false,false)).Distinct().Count()==4);
    foreach (var species in Species.All)
    {
        var sequence=Enumerable.Range(0,200).Select(i=>Gait.HabitFrame(species.Id,2-i/100,i%100*10));
        Check(sequence.Distinct().SequenceEqual(Enumerable.Range(24,8)));
        Check(sequence.SequenceEqual(sequence.OrderBy(t=>t)));
    }
    Check(Gait.HabitFrame("wolf",2,2500)==27 && Gait.HabitFrame("fox",0,0)==0);
    Check(Gait.HabitFrame("fox",1,250)==30 && Gait.HabitFrame("snow",1,250)==28);
    Check(Gait.StepFrame(1,0,true,false)==13 && Gait.Running(Activity.Roam,2));
});
Test("Animal calls align with all twelve gestures and never repeat on a held frame", _ =>
{
    foreach (var species in Species.All)
    {
        var gate=new CallGate(new AlwaysCall());
        int cue=CallGate.Cue(species.Id);
        Check(cue is >=25 and <=30);
        int count=0;
        for(int t=0;t<2000;t+=16)
        {
            int frame=Gait.HabitFrame(species.Id,2-t/1000,t%1000);
            if (gate.Begin(1,species.Id,frame,15000+t,2,45,true))
            {
                Check(frame==cue);
                count++;
            }
        }
        Check(count==1 && !gate.Begin(1,species.Id,cue,300000,1,45,true));
    }
});
Test("A skipped cue stays silent when unmuted, approached, or redrawn", _ =>
{
    var gate=new CallGate(new AlwaysCall());
    Check(!gate.Begin(1,"lion",26,30000,1,45,true));
    foreach (var pair in new[]{(9,true),(1,false)})
    {
        gate.Begin(1,"lion",25,35000,1,45,true);
        Check(!gate.Begin(1,"lion",26,36000,pair.Item1,45,pair.Item2));
        Check(!gate.Begin(1,"lion",26,36500,1,45,true));
    }
    Check(!gate.Begin(1,"lion",0,37000,1,45,true));
});
Test("A crowd shares one interval and every species has two minutes of quiet", _ =>
{
    var gate=new CallGate(new AlwaysCall());
    bool Hear(string kind,int id,int ms,int interval=45)
    {
        int frame=CallGate.Cue(kind);
        gate.Begin(id,kind,frame-1,ms-1,1,interval,true);
        return gate.Begin(id,kind,frame,ms,1,interval,true);
    }
    Check(!Hear("wolf",1,11999) && Hear("wolf",1,12000));
    Check(!Hear("fox",2,12000) && !Hear("tiger",3,56999));
    Check(Hear("fox",2,57000) && !Hear("wolf",4,131999) && Hear("wolf",4,132000));
    gate.EnterMap(167000);
    Check(!Hear("bear",6,178999) && Hear("bear",6,179000));
    gate.EnterMap(180000);
    Check(!Hear("snow",7,195000) && !Hear("snow",7,358999,180) && Hear("snow",7,359000,180));
});
Test("Ninety-six animals over ten minutes respect the global sound budget", _ =>
{
    var gate=new CallGate(new Random(24));
    var counts=new Dictionary<string,int>();
    int previous=-45000;
    for(int t=0;t<600000;t+=3000)
    for(int i=0;i<Species.All.Count*Reserve.Limit;i++)
    {
        string k=Species.All[(i+t/3000)%Species.All.Count].Id;
        int frame=CallGate.Cue(k);
        gate.Begin(i,k,frame-1,t-1,2,45,true);
        if (!gate.Begin(i,k,frame,t,2,45,true)) continue;
        Check(t-previous>=45000 && t-counts.GetValueOrDefault(k,-120000)>=120000);
        counts[k]=previous=t;
    }
    Check(counts.Count>2);
});
Test("Attenuation and both volume controls are independent", _ =>
{
    Check(CallGate.Gain(0,35,1)==.35f && CallGate.Gain(4,35,1)<.35f);
    Check(CallGate.Gain(8,35,.5f)>0 && CallGate.Gain(9,100,1)==0);
    Check(CallGate.Gain(1,0,1)==0 && CallGate.Gain(1,100,0)==0);
});
Test("Morning wildcats hand off to the cougar and wolf at 16:00", _ =>
{
    Check(Species.Encounter("Backwoods",600)==Species.Lynx);
    Check(Species.Encounter("Backwoods",1550)==Species.Lynx);
    Check(Species.Encounter("Backwoods",1600)==Species.Cougar);
    Check(Species.Encounter("Railroad",600)==Species.Manul);
    Check(Species.Encounter("Railroad",1550)==Species.Manul);
    Check(Species.Encounter("Railroad",1600)==Species.Wolf);
    foreach(var s in Species.All)
        Check(!Species.All.Any(other=>s!=other && s.Habitat==other.Habitat && s.Start<other.End && s.End>other.Start));
});
Test("Both new species require their encounter and use distinct skills", _ =>
{
    foreach(var species in new[]{Species.Lynx,Species.Manul})
    {
        var r=new Reserve();
        var cat=r.Discover(1,origin,species)!;
        for(int i=1;i<=2;i++)
        {
            cat.Advance(species,i);
            Check(cat.Feed(species,near,true)==Meal.Fed);
            Check(cat.Feed(species,near,true)==Meal.AlreadyFed);
            CompleteVisit(cat,0);
        }
        Check(cat.Accept(0,cat.Position));
        Check(cat.Tame && r.Valid());
        var hit=Skills.Plan(cat,false,false,99);
        if(species==Species.Lynx) Check(Skills.Stride(cat.SpeciesId)==2 && hit.Bonus==3 && hit.StunMs==550);
        else Check(hit.Radius==1 && hit.StunMs==650 && Skills.Stride(cat.SpeciesId)==1);
    }
});
Test("Existing v7 explorer keeps their badge and old sprite rows stay fixed", _ =>
{
    var r=new Reserve();
    int[] rows={0,8,16,24,32,40,48,61,69,77,85,93};
    foreach(var s in Species.All) Check(s.ArtRow(true,true,Coat.Amber)==rows[s.Sheet]);
    foreach(var s in Species.All.Take(10)) r.Discover(1,origin,s);
    r.UpdateJournal();
    Check(!r.Badges.Contains(Badge.Explorer));
    r.Badges.Add(Badge.Explorer);
    r.Schema=7;
    var old=Reserve.FromV7(JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(r))!);
    old.UpdateJournal();
    Check(old.Valid() && old.Badges.Contains(Badge.Explorer));
});
void CompleteVisit(Animal a,long owner,long? helper=null)
{
    bool Free(Tile t)=>t.X>0 && t.Y>0;
    Surroundings Sense(Tile t)=>Surroundings.Open;
    Tile spot=a.Position with { X=a.Position.X-2 };
    var party=new Dictionary<long,Tile>{{owner,spot}};
    Check(a.Meet(owner,spot,Free,Sense)=="meet."+a.SpeciesId);
    if (helper.HasValue)
    {
        Check(a.Meet(helper.Value,spot,Free,Sense)=="meet.joined");
        party[helper.Value]=spot;
    }
    for (int n=0;n<40 && a.Visit is Encounter v;n++)
    {
        Check(a.RelationsValid());
        var at=a.Position;
        var mark=v.Mark;
        var beside=at with { X=at.X-1 };
        party[owner]=a.SpeciesId switch
        {
            "lynx" when v.Stage==0=>at with { X=at.X-4 },
            "manul"=>at with { X=at.X-5 },
            "wolf" or "leopard" or "lynx"=>beside,
            "snow"=>spot,
            "bear" when v.Stage==2=>beside,
            "fox" when v.Stage==1=>beside,
            _=>mark
        };
        if (a.SpeciesId is "cougar" or "bear" or "leopard" or "fox" or "lion" or "jaguar" or "lynx")
            a.Respond(owner,party[owner],Free,Sense);
        if (helper.HasValue && a.SpeciesId=="manul") party[helper.Value]=party[owner];
        if (a.Visit!=null) a.Observe(party,Free,Sense);
    }
    Check(a.Visit==null && a.Memory(owner)?.LastVisit==a.Day);
}
foreach (var s in Species.All)
{
    Test("Encounter, daily limits, ownership and farm routine "+s.Id, a=>
    {
        a.SpeciesId=s.Id;
        Check(a.Meet(-39,new Tile(1,1),_=>true,_=>0)=="meet.near");
        for (int d=5;d<=7;d++)
        {
            a.Advance(s,d);
            CompleteVisit(a,-39);
            Check(a.RelationsValid() && a.Trust==Math.Min(99,40*(d-4)));
            Check(a.Memory(-39)?.Visits==d-4 && !a.Tame);
            if (d!=7) Check(a.Meet(-39,a.Position,_=>true,_=>0)=="meet.tomorrow");
        }
        Check(a.Welcoming && !a.Accept(0,a.Position) && a.Accept(-39,a.Position));
        Check(!a.Accept(0,a.Position) && a.ManagedBy(-39) && a.RelationsValid());
        Check(a.SetHome(origin,_=>true));
        Check(a.FarmHabit(near,-39,null,_=>true,_=>Surroundings.Open,new AlwaysCall()));
        Check(a.Ritual==4);
        for(int t=0;t<4;t++) Check(a.FarmHabit(near,-39,null,_=>true,_=>0,new AlwaysCall()));
        Check(a.Ritual==0 && a.Position.Distance(origin)<=s.Radius);
    });
}
Test("Two farmers share credit, feeding cannot steal, owner can pass", a=>
{
    a.SpeciesId="manul";
    CompleteVisit(a,-88,0);
    Check(a.Memory(0)?.Visits==1 && a.Memory(-88)?.Visits==1);
    a.Advance(a.Kind(),6);
    CompleteVisit(a,-88);
    Check(a.Feed(a.Kind(),near,true)==Meal.Fed && a.Welcoming);
    Check(!a.Pass(0) && !a.Accept(0,near) && a.Pass(-88));
    Check(!a.Pass(-88) && a.Accept(0,near) && !a.Accept(-88,near));
    Check(a.RelationsValid());
});
Test("Leaving, timeout, interruption, no free site and midnight give no free trust", a=>
{
    Check(a.Meet(0,near,_=>false,_=>0)=="meet.room");
    a.Meet(0,near,_=>true,_=>0);
    Check(a.Feed(tiger,near,true)==Meal.Busy && a.LastFed==-1);
    a.Meet(-25,near,_=>true,_=>0);
    a.Leave(0);
    Check(a.Visit!.Party.SequenceEqual(new long[]{-25}));
    a.Observe(new Dictionary<long,Tile>(),_=>true,_=>0);
    Check(a.Visit==null && a.Trust==0);
    a.SpeciesId="manul";
    a.Meet(0,near,_=>true,_=>0);
    for (int i=0;i<60;i++) a.Observe(new Dictionary<long,Tile>{{0,near}},_=>true,_=>0);
    Check(a.Visit==null && a.Trust==0);
    a.Meet(0,near,_=>true,_=>0);
    a.Advance(a.Kind(),6);
    Check(a.Visit==null && a.Trust==0 && a.Friends.Count==0);
});
Test("Saves retain prior trust and protect invitations for two days", a=>
{
    a.Id=1; a.Trust=78;
    var old=new Reserve{ Schema=7, Animals=new(){a} };
    var migrated=Reserve.FromV7(old);
    Check(migrated.Valid() && a.Trust==78 && !a.Welcoming);
    CompleteVisit(a,-2);
    var loaded=JsonSerializer.Deserialize<Reserve>(JsonSerializer.Serialize(migrated))!;
    var cat=loaded.Animals[0];
    Check(loaded.Valid() && cat.Welcoming && !cat.CanAccept(0));
    cat.Advance(tiger,6); Check(!cat.CanAccept(0));
    cat.Advance(tiger,7); Check(cat.Accept(0,near));
    Check(loaded.Valid());
});
Test("Malformed visits cannot replace a synchronized snapshot", a=>
{
    a.Id=1;
    var old=new Reserve{Animals=new(){a}};
    var changed=JsonSerializer.Deserialize<Animal>(JsonSerializer.Serialize(a))!;
    changed.Meet(0,near,_=>true,_=>0);
    var patch=new Movement {Revision=1,Changed=new(){changed}};
    Check(patch.TryApply(old,out var next) && next.Animals[0].Visit!=null);
    changed.Visit!.Party.Add(0);
    Check(!patch.TryApply(old,out _) && old.Animals[0].Visit==null);
    changed.Visit=null;
    changed.Friends.Add(new Acquaintance{Visits=-1});
    Check(!patch.TryApply(old,out _));
    old.Schema=9;
    try {Reserve.FromV7(old); Check(false);} catch(InvalidDataException) {}
    Check(old.Schema==9);
});
Test("Concurrent start joins once, stale answers and previous rounds are refused", a=>
{
    a.SpeciesId="cougar";
    Check(a.MatchesVisit(0,-1,true));
    a.Meet(0,near,_=>true,_=>0);
    Check(a.MatchesVisit(0,-1,true) && !a.MatchesVisit(0,-1,false));
    a.Meet(-1,near,_=>true,_=>0);
    long round=a.MeetingNumber;
    a.Respond(-1,a.Visit!.Mark,_=>true,_=>0);
    Check(!a.MatchesVisit(round,0,false));
    a.StopVisit();
    Check(!a.MatchesVisit(round,0,true));
});
Test("A snow leopard sleeping during an encounter still needs night cleanup", a=>
{
    a.SpeciesId="snow";
    a.Meet(0,near,_=>true,_=>0);
    a.Observe(new Dictionary<long,Tile>{{0,near}},_=>true,_=>0);
    Check(a.Action==Activity.Sleep && a.Position==a.Anchor && !a.SleepingAtHome());
    a.StopVisit();
    Think(a,night:true);
    Check(a.SleepingAtHome() && a.Friends.Count==0);
    a.Ritual=1;
    Check(!a.SleepingAtHome());
});
Test("Late joins and exits survive a cue change but cannot cross encounters", a=>
{
    a.SpeciesId="jaguar";
    a.Meet(0,near,_=>true,_=>0);
    long first=a.MeetingNumber;
    for (int i=0;i<3;i++) a.Observe(new Dictionary<long,Tile>{{0,near}},_=>true,_=>0);
    Check(a.Visit?.Stage==1 && a.RelationsValid());
    Check(a.MatchesVisit(0,-1,true) && a.MatchesVisit(first,0,true));
    Check(a.MatchesVisit(first,0,false,true) && !a.MatchesVisit(first,0,false));
    Check(!a.MatchesVisit(a.MeetingNumber+1,1,true));
    Check(a.Meet(-1,near,_=>true,_=>0)=="meet.joined");
    Check(a.Meet(-1,near,_=>true,_=>0)=="meet.active" && a.Visit!.Party.Count==2);
    a.Leave(0);
    Check(a.Visit!.Party.Single()==-1);
    a.Recall();
    Check(a.Visit==null && !a.MatchesVisit(first,0,true));
    a.Meet(0,near,_=>true,_=>0);
    Check(!a.MatchesVisit(0,-1,true) && !a.MatchesVisit(first,0,false,true));
    Check(!a.MatchesVisit(first,0,true) && a.RelationsValid());
    a.Visit!.Started=a.MeetingNumber+1;
    Check(!a.RelationsValid());
});
Test("A settled companion can revisit without changing owner or trust",a=>
{
    a.Id=1; a.Trust=100; a.Owner=-3;
    Check(a.SetHome(origin,_=>true));
    var r=new Reserve{Animals=new(){a}};
    a.Meet(-3,near,_=>true,_=>0);
    Check(r.Valid() && !a.CanOffer() && !a.Offer(-3,true) && !a.SetHome(near,_=>true));
    Check(r.Toggle(a,"Farm",false,-3)==TeamResult.Ineligible);
    a.StopVisit();
    CompleteVisit(a,-3,0);
    Check(a.Trust==100 && a.Owner==-3 && a.Affection==6 && a.CanOffer() && r.Valid());
    Check(a.Memory(0)?.Visits==1 && !a.Pass(0) && !a.Accept(0,near));
});
Test("A cub imitates a nearby parent one beat later, never a stranger",a=>
{
    var mother=new Animal { Id=1, Age=25, Trust=100, Position=near, Settled=true,
        FacingLeft=true, HabitTicks=1, Action=Activity.Rest };
    a.Trust=100;
    a.SetHome(origin,_=>true);
    Check(!a.Imitate(mother));
    a.Mother=1;
    Check(a.Imitate(mother) && a.HabitTicks==2 && a.FacingLeft);
    Check(!a.Imitate(mother));
    a.HabitTicks=0; a.Age=30;
    Check(!a.Imitate(mother));
});
Test("Manul waits for all participants and the leader can leave",a=>
{
    a.SpeciesId="manul";
    a.Meet(0,near,_=>true,_=>0);
    a.Meet(-7,near,_=>true,_=>0);
    var players=new Dictionary<long,Tile>{{0,far},{-7,near}};
    for(int i=0;i<8;i++) a.Observe(players,_=>true,_=>0);
    Check(a.Visit!=null && a.Trust==0);
    players.Remove(0);players[-7]=far;
    for(int i=0;i<7;i++) a.Observe(players,_=>true,_=>0);
    Check(a.Visit==null && a.Trust==40 && a.Memory(0)==null && a.Memory(-7)!.Visits==1);
});
Test("Silver lynx label preserves all inherited colors and sprite slots", a=>
{
    Check(a.CoatLabel()=="Amber");
    a.SpeciesId="lynx";
    Check(a.CoatLabel()=="Silver" && a.Fur==Coat.Amber);
    foreach(int white in new[]{1,2})
    foreach(int gold in new[]{1,2})
    {
        a.White=white; a.Gold=gold;
        Check(a.CoatLabel()==new[]{"Silver","Snow","Honey","Pearl"}[(int)a.Fur]);
        Check(a.Kind().ArtRow(a.Adult,false,a.Fur)==89+(int)a.Fur);
    }
});
Console.WriteLine($"{passes} scenarios passed.");

sealed class AlwaysCall : Random
{
    public override int Next(int maxValue) => 0;
}
