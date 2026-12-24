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

    private void Tick(object? sender, OneSecondUpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer || locked || !Context.CanPlayerMove ||
            Game1.eventUp || !Game1.shouldTimePass()) return;
        bool night = Game1.timeOfDay >= 2100;
        var local = Game1.currentLocation;
        if (!night && Here == "Forest" && state.CanDiscover(Today))
        {
            var candidates = from y in Enumerable.Range(17, 10)
                             from x in Enumerable.Range(33, 14)
                             select new Tile(x, y);
            foreach (var spot in candidates)
            {
                if (!Clear(local,spot) || spot.Neighbors().Count(t => Clear(local,t)) < 3) continue;
                selected = state.Discover(Today,spot)!.Id;
                Say("found");
                break;
            }
        }
        if (state.Animals.Count == 0) return;
        if (Here != "Forest" || night) state.Quarry = null;
        foreach (var a in state.Animals)
        {
            var from = a.Position;
            var previous = a.Map;
            if (a.Cooldown > 0) a.Cooldown--;
            if (a.Following && night) a.Recall();
            if (a.Following && (a.Map != Here || a.Position.Distance(Player) > 12))
            {
                // Keep companions out of cutscenes, homes and festival maps.
                if (Here is "Farm" or "Forest" or "Mountain" or "Town" or "Beach" or "BusStop" or "Backwoods" or "Mine" or "Railroad" or "Woods" or "Tunnel"
                    || local is MineShaft)
                {
                    var space = Nearby(Player,3).Where(t => Clear(local,t)).Select(t => (Tile?)t).FirstOrDefault();
                    if (space.HasValue) { a.Position = space.Value; a.Travel = Here; }
                    else a.Recall();
                }
                else a.Recall();
            }
            var map = a.Map == Here ? local : Game1.getLocationFromName(a.Map);
            if (map == null) { a.Recall(); continue; }
            bool here = map == local;
            bool Free(Tile t) => Clear(map, t) && !state.Animals.Any(b =>
                b != a && b.Map == a.Map && b.Position == t && t != a.Anchor);

            if (!here || !Work(a, map, Free))
            {
                a.Think(Tiger, here ? Player : null, here && Fish && Current == a, night, Free, random);
                // Two walking steps per second keep a follower closer to the running farmer.
                if (a.Action == Activity.Follow && a.Position.Distance(Player) >= 3)
                    a.Think(Tiger, Player, false, false, Free, random);
            }
            Animate(a, previous, from);
        }
        if (e.IsMultipleOf(600) && Here == "Farm") Survey();
        Sync();
    }

    private bool Work(Animal a, GameLocation map, Func<Tile,bool> free)
    {
        if (!a.CanWork) return false;
        if (state.Quarry is Tile prey && Here == "Forest")
        {
            if (--state.HuntTime <= 0) { state.Quarry = null; Say("escape"); return false; }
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
        if (!config.Guard || map is not MineShaft) return false;
        var foe = map.characters.OfType<Monster>()
            .Where(m => m is GreenSlime or Bat && m.Health > 0 && At(m).Distance(Player) <= 5)
            .MinBy(m => At(m).Distance(a.Position));
        if (foe == null) return false;
        if (a.Pursue(At(foe), Activity.Guard, free))
        {
            var point = foe.GetBoundingBox().Center;
            var hit = new Rectangle(point.X-2,point.Y-2,4,4);
            if (map.damageMonster(hit, 5+a.Rank*2, 9+a.Rank*2, false, Game1.player)) a.Spend();
        }
        return true;
    }
}
