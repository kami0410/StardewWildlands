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
        var map=Game1.currentLocation;
        bool OpenGround(Tile t)
        {
            if (!Dungeon(map) && !Expedition.Entrance(Here)) return Walkable(map,t);
            var v=new Vector2(t.X,t.Y);
            // A moving slime can block a landing, but must not disconnect the entire floor.
            return map.isTileOnMap(v) && !map.isWaterTile(t.X,t.Y) && map.isTilePassable(v) &&
                !map.IsTileBlockedBy(v,CollisionMask.All & ~CollisionMask.Characters & ~CollisionMask.Farmers);
        }
        var landing=Expedition.Landing(Player,OpenGround,t=>Occupied(a,t) || !Walkable(map,t));
        if (landing is null && a.KeepLanding(Here,Player,OpenGround,t=>Occupied(a,t))) return;
        a.Arrive(Here,Player,landing);
        motion.Remove(a.Id);
    }

    private void Tick(object? sender, OneSecondUpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer || locked || !Context.CanPlayerMove ||
            Game1.eventUp || !Game1.shouldTimePass()) return;
        bool night = Game1.timeOfDay >= 2100;
        var local = Game1.currentLocation;
        ClockSkills();
        bool full = pulse%10==0 || state.Quarry!=null;
        int badges=state.Badges.Count;
        var changes=new Movement();
        if (Species.Encounter(Here,Game1.timeOfDay) is Species kind && state.CanDiscover(Today, kind))
        {
            var candidates = kind == Species.Tiger
                ? from y in Enumerable.Range(17, 10)
                  from x in Enumerable.Range(33, 14)
                  select new Tile(x, y)
                : Nearby(Player, 9).Where(t => t.Distance(Player) >= 4);
            foreach (var spot in candidates)
            {
                if (state.Animals.Any(b=>b.Map==Here && b.Position==spot) || !Clear(local,spot) || spot.Neighbors().Count(t => Clear(local,t)) < 3) continue;
                selected = state.Discover(Today,spot,kind)!.Id;
                full=true;
                Say("found");
                break;
            }
        }
        if (state.Animals.Count == 0) return;
        if (Here != "Forest" || night) state.EndHunt();
        var claimedOre = new HashSet<Tile>();
        var claimedFoes = new HashSet<Monster>();
        var occupied=state.Animals.Where(t=>!t.Waiting).GroupBy(t=>(t.Map,t.Position))
            .ToDictionary(g=>g.Key,g=>g.Count());
        var tiles=new Dictionary<(GameLocation,Tile),bool>();
        foreach (var a in state.Animals)
        {
            if (a.Map!=Here && !a.Following && !night && (pulse+a.Id)%5!=0) continue;
            if (night && !a.Following && a.Action == Activity.Sleep && a.Position==a.Anchor) continue;
            var from = a.Position;
            var previous = a.Map;
            a.LastStepFrom=null;
            if (!a.Waiting) occupied[(previous,from)]--;
            var snapshot=(a.Position,a.Action,a.Map,a.Waiting,a.Cooldown,a.Energy,a.Gesture,a.OreMark,a.ChaseTime,a.LastFind);
            bool active=a.Playing!=null || a.Following;
            if (a.Cooldown > 0) a.Cooldown--;
            a.OreMark = null;
            if (a.PrepareTravel(Here,Dungeon(local),night,Player))
            {
                Regroup(a);
                if (a.Waiting) { changes.Changed.Add(a); continue; }
            }
            if (!a.Following && state.Hunter == a.Id) state.EndHunt();
            var map = a.Map == Here ? local : Game1.getLocationFromName(a.Map);
            if (map == null) { a.Recall(); full=true; continue; }
            bool here = map == local;
            bool Free(Tile t)
            {
                if (here && t==Player || occupied.GetValueOrDefault((a.Map,t))>0) return false;
                if (!tiles.TryGetValue((map,t),out bool open)) tiles[(map,t)]=open=Walkable(map,t);
                return open;
            }
            if (here && a.Following) Explore(a,map);

            if (!here || !Work(a, map, Free, claimedOre, claimedFoes))
            {
                var friend = !night && a.Settled && !a.Following
                    ? state.Animals.Where(b => b != a && b.SpeciesId == a.SpeciesId && b.Map == a.Map && !b.Following)
                        .MinBy(b => b.Position.Distance(a.Position)) : null;
                if (night || !a.HomeLife(here ? Player : null,Game1.player.UniqueMultiplayerID,friend,Free,random))
                    a.Think(a.Kind(), here ? Player : null, here && Fish && Current == a, night && !a.Following,
                        Free, random, friend?.Position);
                // Two walking steps per second keep a follower closer to the running farmer.
                if (a.Action == Activity.Follow && a.Position.Distance(Player) >= 3)
                    a.Think(a.Kind(), Player, false, false, Free, random);
            }
            if (a.OreMark != null && a.Action == Activity.Rest) a.Action = Activity.Scout;
            occupied[(a.Map,a.Position)]=occupied.GetValueOrDefault((a.Map,a.Position))+1;
            Animate(a, previous, from);
            if (active || snapshot!=(a.Position,a.Action,a.Map,a.Waiting,a.Cooldown,a.Energy,a.Gesture,a.OreMark,a.ChaseTime,a.LastFind))
                changes.Changed.Add(a);
        }
        if (pulse%10==0 && Here=="Farm") Survey();
        if (state.StarEvent(Here,Game1.timeOfDay,Player) is Animal star)
        {
            full=true;
            Notify(star,"starlight");
            effects[star.Id]=("starlight",Now+2800);
        }
        state.UpdateJournal();
        if (full || badges!=state.Badges.Count) Sync();
        else if (Context.IsMultiplayer && changes.Changed.Count>0)
        {
            changes.Revision=++state.Revision;
            Helper.Multiplayer.SendMessage(changes,"movement-v6",new[] { ModManifest.UniqueID });
        }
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
            StrikeTarget(a,foe,map);
        return true;
    }
}
