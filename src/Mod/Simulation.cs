using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Monsters;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry
{
    private static IEnumerable<Tile> Nearby(Tile center, int radius)
    {
        for (int r = 1; r <= radius; r++)
        for (int x = -r; x <= r; x++)
        for (int y = -r; y <= r; y++)
            if (Math.Max(Math.Abs(x), Math.Abs(y)) == r) yield return new(center.X+x, center.Y+y);
    }

    private static bool Dungeon(GameLocation map) => map is MineShaft or VolcanoDungeon;
    private static bool OnExpedition => Dungeon(Game1.currentLocation) || Expedition.Entrance(Here);

    private static bool Walkable(GameLocation map, Tile t)
    {
        var point = new Vector2(t.X,t.Y);
        if (!Dungeon(map) && !Expedition.Entrance(map.NameOrUniqueName)) return Clear(map,t);
        // Underground, item placement rules can reject otherwise walkable ground.
        return map.isTileOnMap(point) && !map.isWaterTile(t.X,t.Y) &&
               map.isTilePassable(point) && !map.IsTileBlockedBy(point);
    }

    private bool Occupied(Animal a, Tile t) => state.Animals.Any(b =>
        b != a && !b.Waiting && b.Map == Here && b.Position == t);

    private void Regroup(Animal a)
    {
        Tile? landing = Expedition.Landing(Player, t => Walkable(Game1.currentLocation,t), t => Occupied(a,t));
        a.Arrive(Here,Player,landing);
        motion.Remove(a.Id);
    }

    private void Tick(object? sender, OneSecondUpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer || locked || !Context.CanPlayerMove ||
            Game1.eventUp || !Game1.shouldTimePass()) return;
        bool night = Game1.timeOfDay >= 2100;
        var local = Game1.currentLocation;
        if (Species.Encounter(Here,Game1.timeOfDay) is Species kind && state.CanDiscover(Today, kind))
        {
            var candidates = kind == Species.Tiger
                ? from y in Enumerable.Range(17, 10)
                  from x in Enumerable.Range(33, 14)
                  select new Tile(x, y)
                : Nearby(Player, 9).Where(t => t.Distance(Player) >= 4);
            foreach (var spot in candidates)
            {
                if (!Clear(local,spot) || spot.Neighbors().Count(t => Clear(local,t)) < 3) continue;
                selected = state.Discover(Today,spot,kind)!.Id;
                Say("found");
                break;
            }
        }
        if (state.Animals.Count == 0) return;
        if (Here != "Forest" || night) state.EndHunt();
        var claimedOre = new HashSet<Tile>();
        var claimedFoes = new HashSet<Monster>();
        foreach (var a in state.Animals)
        {
            if (a.Map != Here && !a.Following && a.Settled && !night && !e.IsMultipleOf(300)) continue;
            if (night && !a.Following && a.Action == Activity.Sleep) continue;
            var from = a.Position;
            var previous = a.Map;
            if (a.Cooldown > 0) a.Cooldown--;
            a.OreMark = null;
            if (a.PrepareTravel(Here,Dungeon(local),night,Player))
            {
                Regroup(a);
                if (a.Waiting) continue;
            }
            if (!a.Following && state.Hunter == a.Id) state.EndHunt();
            var map = a.Map == Here ? local : Game1.getLocationFromName(a.Map);
            if (map == null) { a.Recall(); continue; }
            bool here = map == local;
            bool Free(Tile t) => (!here || t != Player) && Walkable(map, t) && !state.Animals.Any(b =>
                b != a && !b.Waiting && b.Map == a.Map && b.Position == t && (a.Following || t != a.Anchor));

            if (!here || !Work(a, map, Free, claimedOre, claimedFoes))
            {
                Tile? pride = a.SpeciesId == Species.Lion.Id && a.Settled
                    ? state.Animals.Where(b => b != a && b.SpeciesId == a.SpeciesId && b.Map == a.Map && !b.Following)
                        .OrderBy(b => b.Position.Distance(a.Position)).Select(b => (Tile?)b.Position).FirstOrDefault()
                    : null;
                a.Think(a.Kind(), here ? Player : null, here && Fish && Current == a, night && !a.Following, Free, random, pride);
                // Two walking steps per second keep a follower closer to the running farmer.
                if (a.Action == Activity.Follow && a.Position.Distance(Player) >= 3)
                    a.Think(a.Kind(), Player, false, false, Free, random);
            }
            if (a.OreMark != null && a.Action == Activity.Rest) a.Action = Activity.Scout;
            Animate(a, previous, from);
        }
        if (e.IsMultipleOf(600) && Here == "Farm") Survey();
        Sync();
    }

    private bool Work(Animal a, GameLocation map, Func<Tile,bool> free,
        HashSet<Tile> claimedOre, HashSet<Monster> claimedFoes)
    {
        if (a.Playing.HasValue)
        {
            var result = a.PlayStep(Player,free);
            if (result is PlayResult.Returned or PlayResult.Bonus or PlayResult.Practice or PlayResult.Expired)
                Game1.addHUDMessage(new HUDMessage(NameOf(a) + "  " + Tr("play." + result),HUDMessage.newQuest_type));
            return true;
        }
        if (Dungeon(map) && a.ReadyFor(MineRole.Scout))
        {
            string? ObjectAt(Tile t) => map.objects.TryGetValue(new Vector2(t.X,t.Y),out var obj) &&
                obj.IsBreakableStone() ? obj.QualifiedItemId : null;
            a.OreMark = Expedition.NearestOre(Player,6+a.Bond/4,t => Walkable(map,t),ObjectAt,claimedOre);
            if (a.OreMark is Tile mark) claimedOre.Add(mark);
            // A scout keeps following while pointing out ore.
            return false;
        }
        if (!a.CanWork) return false;
        if (state.Hunter == a.Id && state.Quarry is Tile prey && Here == "Forest")
        {
            if (--state.HuntTime <= 0) { state.EndHunt(); Say("escape"); return false; }
            if (state.HuntTime % 3 == 0)
            {
                var options = prey.Neighbors().Where(free).ToArray();
                if (options.Length > 0) state.Quarry = prey = options.MaxBy(t => t.Distance(a.Position));
            }
            if (a.Pursue(prey, Activity.Hunt, free) && state.Catch(a))
            {
                Game1.createItemDebris(ItemRegistry.Create("(O)176"), Center(prey), -1, map);
                Say("caught");
            }
            return true;
        }
        if (!config.Guard || !Dungeon(map) || !a.ReadyFor(MineRole.Guard)) return false;
        var threats = map.characters.OfType<Monster>().Where(m => (m is GreenSlime or Bat) && m.Health > 0);
        var foe = Expedition.Threat(a,Player,threats,At,claimedFoes);
        if (foe == null) return false;
        if (a.Pursue(At(foe), Activity.Guard, free))
        {
            var point = foe.GetBoundingBox().Center;
            var hit = new Rectangle(point.X-2,point.Y-2,4,4);
            int bonus = a.Rank * 2 + a.Kind().Power;
            if (map.damageMonster(hit, 5+bonus, 9+bonus, false, Game1.player)) a.Spend();
        }
        return true;
    }
}
