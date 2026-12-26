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

    private bool Occupied(Animal a, Tile t,string here) => state.Animals.Any(b =>
        b != a && !b.Waiting && b.Map == here && b.Position == t);

    private void Regroup(Animal a,Farmer who)
    {
        var map=who.currentLocation;
        var here=map.NameOrUniqueName;
        var player=At(who);
        bool OpenGround(Tile t)
        {
            if (!Dungeon(map) && !Expedition.Entrance(here)) return Walkable(map,t);
            var v=new Vector2(t.X,t.Y);
            // A moving slime can block a landing, but must not disconnect the entire floor.
            return map.isTileOnMap(v) && !map.isWaterTile(t.X,t.Y) && map.isTilePassable(v) &&
                !map.IsTileBlockedBy(v,CollisionMask.All & ~CollisionMask.Characters & ~CollisionMask.Farmers);
        }
        var landing=Expedition.Landing(player,OpenGround,t=>Occupied(a,t,here) || !Walkable(map,t));
        if (landing is null && a.KeepLanding(here,player,OpenGround,t=>Occupied(a,t,here))) return;
        a.Arrive(here,player,landing);
        motion.Remove(a.Id);
    }

    private void Tick(object? sender, OneSecondUpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || locked || Game1.eventUp || !Game1.shouldTimePass()) return;
        if (!Context.IsMainPlayer)
        {
            pulse++;
            resource=danger=null;
            foreach (var pet in state.Animals.Where(a=>a.Owner==LocalOwner && a.Following && a.Map==Here))
                Detect(pet,Game1.currentLocation);
            return;
        }
        if (!Context.CanPlayerMove && !Context.IsMultiplayer) return;
        bool night=Game1.timeOfDay>=2100;
        var online=Game1.getOnlineFarmers().Where(p=>p.currentLocation!=null).ToArray();
        if (online.Length==0) return;
        ClockSkills();
        bool full=pulse%10==0 || state.Quarry!=null;
        int badges=state.Badges.Count;
        var changes=new Movement();
        var discoveries=new List<(long Player,int Id)>();
        foreach (var who in online)
        {
            var local=who.currentLocation;
            var here=local.NameOrUniqueName;
            var player=At(who);
            if (Species.Encounter(here,Game1.timeOfDay) is not Species kind || !state.CanDiscover(Today,kind)) continue;
            var candidates = kind == Species.Tiger
                ? from y in Enumerable.Range(17, 10)
                  from x in Enumerable.Range(33, 14)
                  select new Tile(x, y)
                : Nearby(player, 9).Where(t => t.Distance(player) >= 4);
            foreach (var spot in candidates)
            {
                if (state.Animals.Any(b=>b.Map==here && b.Position==spot) || !Clear(local,spot) || spot.Neighbors().Count(t => Clear(local,t)) < 3) continue;
                var found=state.Discover(Today,spot,kind)!;
                if (who==Game1.player) Discovery(found.Id);
                else
                {
                    focus[who.UniqueMultiplayerID]=found.Id;
                    discoveries.Add((who.UniqueMultiplayerID,found.Id));
                }
                full=true;
                break;
            }
        }
        if (state.Animals.Count == 0) return;
        if (night) state.EndHunt();
        var oreByMap=new Dictionary<GameLocation,HashSet<Tile>>();
        var claimedFoes = new HashSet<Monster>();
        var occupied=state.Animals.Where(t=>!t.Waiting).GroupBy(t=>(t.Map,t.Position))
            .ToDictionary(g=>g.Key,g=>g.Count());
        var tiles=new Dictionary<(GameLocation,Tile),bool>();
        var terrain=new Dictionary<(GameLocation,Tile),Surroundings>();
        foreach (var a in state.Animals)
        {
            bool Luring(Farmer p) => p.ActiveObject?.Category==StardewValley.Object.FishCategory &&
                (p==Game1.player ? Current==a : focus.GetValueOrDefault(p.UniqueMultiplayerID)==a.Id);
            var who=a.Following ? online.FirstOrDefault(p=>OwnerOf(p)==a.Owner) :
                online.Where(p=>p.currentLocation.NameOrUniqueName==a.Map)
                    .OrderByDescending(p=>Luring(p) && At(p).Distance(a.Position)<=8)
                    .ThenBy(p=>At(p).Distance(a.Position)).FirstOrDefault();
            if (who==null && a.Following)
            {
                if (state.Hunter==a.Id) state.EndHunt();
                a.Recall();
                full=true;
                continue;
            }
            if (who==null && !night && (pulse+a.Id)%5!=0) continue;
            who ??=Game1.player;
            var local=who.currentLocation;
            var hereName=local.NameOrUniqueName;
            var player=At(who);
            if (state.Hunter==a.Id && hereName!="Forest") state.EndHunt();
            if (night && !a.Following && a.Action == Activity.Sleep && a.Position==a.Anchor) continue;
            var from = a.Position;
            var previous = a.Map;
            a.LastStepFrom=null;
            if (!a.Waiting) occupied[(previous,from)]--;
            int oldHabit=a.HabitTicks;
            var snapshot=(a.Position,a.Action,a.Map,a.Waiting,a.Cooldown,a.Energy,a.Gesture,a.OreMark,a.ChaseTime,a.LastFind);
            bool active=a.Playing!=null || a.Following;
            if (a.Cooldown > 0) a.Cooldown--;
            a.OreMark = null;
            if (a.PrepareTravel(hereName,Dungeon(local),night,player))
            {
                a.HabitTicks=0;
                Regroup(a,who);
                if (a.Waiting) { changes.Changed.Add(a); continue; }
            }
            if (!a.Following && state.Hunter == a.Id) state.EndHunt();
            var map = a.Map == hereName ? local : Game1.getLocationFromName(a.Map);
            if (map == null) { a.Recall(); full=true; continue; }
            bool here = map == local;
            bool Free(Tile t)
            {
                if (here && t==player || occupied.GetValueOrDefault((a.Map,t))>0) return false;
                if (!tiles.TryGetValue((map,t),out bool open)) tiles[(map,t)]=open=Walkable(map,t);
                return open;
            }
            if (!oreByMap.TryGetValue(map,out var claimedOre)) oreByMap[map]=claimedOre=new();
            if (here && a.Following) Explore(a,map);

            Surroundings Sense(Tile tile)
            {
                if (terrain.TryGetValue((map,tile),out var cached)) return cached;
                var result=Surroundings.None;
                int open=0;
                foreach (var n in tile.Neighbors())
                {
                    var v=new Vector2(n.X,n.Y);
                    if (!map.isTileOnMap(v)) continue;
                    if (map.isWaterTile(n.X,n.Y)) result|=Surroundings.Water;
                    else if (map.terrainFeatures.TryGetValue(v,out var plant))
                    {
                        if (plant is StardewValley.TerrainFeatures.Tree) result|=Surroundings.Tree;
                        if (plant is StardewValley.TerrainFeatures.Grass) result|=Surroundings.Grass;
                    }
                    else if (map.objects.TryGetValue(v,out var item))
                    {
                        if (item.isForage()) result|=Surroundings.Forage;
                    }
                    else if (map.isTilePassable(v)) open++;
                }
                if (open==4) result|=Surroundings.Open;
                return terrain[(map,tile)]=result;
            }
            if (here && Work(a, who, map, Free, claimedOre, claimedFoes))
                a.HabitTicks=0;
            else
            {
                var friend = !night && a.Settled && !a.Following
                    ? state.Animals.Where(b => b != a && b.SpeciesId == a.SpeciesId && b.Map == a.Map && !b.Following)
                        .MinBy(b => b.Position.Distance(a.Position)) : null;
                bool observe=here && !night && !Dungeon(map);
                if (!observe) a.HabitTicks=0;
                bool lured=here && Luring(who);
                bool paused=observe && a.PauseToObserve(player,lured,night,Game1.timeOfDay,
                    Sense(a.Position),friend?.Position,random);
                if (!paused && (night || !a.HomeLife(here ? player : null,who.UniqueMultiplayerID,friend,Free,random)))
                    a.Think(a.Kind(), here ? player : null, lured, night && !a.Following,
                        Free, random, friend?.Position,observe ? Sense : null);
                // Two walking steps per second keep a follower closer to the running farmer.
                if (a.Action == Activity.Follow && a.Position.Distance(player) >= 3)
                    a.Think(a.Kind(), player, false, false, Free, random);
            }
            if (a.OreMark != null && a.Action == Activity.Rest) a.Action = Activity.Scout;
            occupied[(a.Map,a.Position)]=occupied.GetValueOrDefault((a.Map,a.Position))+1;
            Animate(a, previous, from);
            if (active || oldHabit!=a.HabitTicks || snapshot!=(a.Position,a.Action,a.Map,a.Waiting,a.Cooldown,a.Energy,a.Gesture,a.OreMark,a.ChaseTime,a.LastFind))
                changes.Changed.Add(a);
        }
        if (pulse%10==0 && online.Any(p=>p.currentLocation.NameOrUniqueName=="Farm")) Survey();
        foreach (var who in online)
        if (state.StarEvent(who.currentLocation.NameOrUniqueName,Game1.timeOfDay,At(who),OwnerOf(who)) is Animal star)
        {
            full=true;
            if (who==Game1.player) Notify(star,"starlight");
            else SendTo(who.UniqueMultiplayerID,"notice-v7","starlight");
            effects[star.Id]=("starlight",Now+2800);
        }
        state.UpdateJournal();
        if (full || badges!=state.Badges.Count) Sync();
        else if (Context.IsMultiplayer && changes.Changed.Count>0)
        {
            changes.Revision=++state.Revision;
            Helper.Multiplayer.SendMessage(changes,"movement-v7",new[] { ModManifest.UniqueID });
        }
        foreach (var d in discoveries) SendTo(d.Player,"found-v7",d.Id);
    }

    private bool Work(Animal a, Farmer who, GameLocation map, Func<Tile,bool> free,
        HashSet<Tile> claimedOre, HashSet<Monster> claimedFoes)
    {
        var player=At(who);
        void Report(string key)
        {
            if (who==Game1.player) Notify(a,key);
            else SendTo(who.UniqueMultiplayerID,"notice-v7",key);
        }
        if (a.Playing.HasValue)
        {
            var result = a.PlayStep(player,free);
            if (result is PlayResult.Returned or PlayResult.Bonus or PlayResult.Practice or PlayResult.Expired)
                Report("play."+result);
            return true;
        }
        if (Dungeon(map) && a.ReadyFor(MineRole.Scout))
        {
            string? ObjectAt(Tile t) => map.objects.TryGetValue(new Vector2(t.X,t.Y),out var obj) &&
                obj.IsBreakableStone() ? obj.QualifiedItemId : null;
            a.OreMark = Expedition.NearestOre(player,6+a.Bond/4,t => Walkable(map,t),ObjectAt,claimedOre);
            if (a.OreMark is Tile mark) claimedOre.Add(mark);
            // A scout keeps following while pointing out ore.
            return false;
        }
        if (!a.CanWork) return false;
        if (state.Hunter == a.Id && state.Quarry is Tile prey && map.NameOrUniqueName == "Forest")
        {
            if (--state.HuntTime <= 0) { state.EndHunt(); Report("escape"); return false; }
            if (state.HuntTime % 3 == 0)
            {
                var options = prey.Neighbors().Where(free).ToArray();
                if (options.Length > 0) state.Quarry = prey = options.MaxBy(t => t.Distance(a.Position));
            }
            if (a.Pursue(prey, Activity.Hunt, free) && state.Catch(a))
            {
                Game1.createItemDebris(ItemRegistry.Create("(O)176"), Center(prey), -1, map);
                Report("caught");
            }
            return true;
        }
        if (!config.Guard || !Dungeon(map) || !a.ReadyFor(MineRole.Guard)) return false;
        var threats = map.characters.OfType<Monster>().Where(m => (m is GreenSlime or Bat) && m.Health > 0);
        var foe = Expedition.Threat(a,player,threats,At,claimedFoes);
        if (foe == null) return false;
        if (a.Pursue(At(foe), Activity.Guard, free))
            StrikeTarget(a,foe,map,who);
        return true;
    }
}
