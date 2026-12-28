using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry
{
    private static Surroundings Surrounding(GameLocation map,Tile tile)
    {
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
        return result;
    }

    private void TellParty(IEnumerable<long> party,string message)
    {
        foreach (long farmer in party)
            if (farmer==0) Say(message);
            else SendTo(farmer,"notice-v8",message);
    }

    private static Dictionary<long,Tile> Present(Animal a,IEnumerable<Farmer> farmers) =>
        farmers.Where(p=>p.currentLocation?.NameOrUniqueName==a.Map && At(p).Distance(a.Position)<=12)
            .ToDictionary(OwnerOf,At);

    private string VisitCommand(Farmer who,Command cmd,Animal a)
    {
        long id=OwnerOf(who);
        var map=who.currentLocation;
        var at=At(who);
        if (a.Day!=Today || a.Waiting) return "unavailable";
        if (cmd==Command.Pass) return a.Pass(id) ? "meet.shared" : "meet.priority";
        if (cmd==Command.StopVisit)
        {
            a.Leave(id);
            return "meet.ended";
        }
        if (map.NameOrUniqueName!=a.Map) return "differentMap";
        if (Game1.timeOfDay>=2100 || Game1.eventUp || who.UsingTool) return "unavailable";
        if (cmd==Command.Accept)
        {
            if (!a.CanAccept(id)) return "meet.priority";
            if (!a.Accept(id,at)) return "meet.near";
            a.Keeper=who.UniqueMultiplayerID;
            return "Tamed";
        }
        if (a.Welcoming) return "meet.invite";
        var present=Present(a,Game1.getOnlineFarmers());
        if (a.Visit is Encounter active)
            foreach (long player in active.Party.Where(x=>!present.ContainsKey(x)).ToArray()) a.Leave(player);
        bool Free(Tile tile) => !present.ContainsValue(tile) && !Occupied(a,tile,a.Map) &&
            Clear(map,tile) && !map.isActionableTile(tile.X,tile.Y,who);
        Surroundings Sense(Tile tile) => Surrounding(map,tile);
        if (cmd==Command.Meet)
        {
            if (state.Animals.Any(b=>b!=a && b.Visit?.Party.Contains(id)==true)) return "meet.busy";
            if (a.Tame && a.Visit==null && !a.ManagedBy(id)) return "notYours";
            var result=a.Meet(id,at,Free,Sense);
            if (result=="meet.jaguar" && a.Visit is Encounter pool)
            {
                // Only draw ripples on water. Inland, use a model fish as a lure.
                var edge=Nearby(a.Position,2).FirstOrDefault(t=>map.isTileOnMap(new Vector2(t.X,t.Y)) &&
                    map.isWaterTile(t.X,t.Y) && t.Neighbors().Any(n=>Free(n) || n==at),new Tile(-1,-1));
                if (edge.X<0) return "meet.lure";
                pool.Mark=edge;
                pool.Waterside=true;
            }
            return result;
        }
        if (a.Visit is not Encounter v || !present.ContainsKey(id)) return "meet.near";
        string outcome=a.Respond(id,at,Free,Sense);
        if (a.Visit==null) TellParty(v.Party.Where(x=>x!=id),outcome);
        return outcome;
    }

    private string VisitLabel(Animal a)
    {
        if (a.Welcoming)
        {
            if (a.CanAccept(LocalOwner)) return Tr("meet.confirm");
            var favorite=Game1.getOnlineFarmers().FirstOrDefault(f=>OwnerOf(f)==a.Favorite());
            return Tr("meet.first")+(favorite?.Name??Tr("offline"));
        }
        if (a.Visit!=null && !a.Visit.Party.Contains(LocalOwner)) return Tr("meet.help");
        if (a.Memory(LocalOwner)?.LastVisit==a.Day) return Tr("meet.tomorrow");
        return Tr(a.StepHint());
    }
}
