using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Monsters;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry
{
    private int pulse, nextWarning;
    private readonly Dictionary<long,(int LastGuard,int LastHit,int RallyUntil,string Map)> combos=new();
    private readonly Dictionary<Monster,int> sundered=new();
    private readonly Dictionary<Monster,(float Before,int End)> chilled=new();
    private readonly Dictionary<int,(string Key,double End)> effects=new();
    private Tile? resource, danger;

    private void Notify(Animal a,string key) =>
        Game1.addHUDMessage(new HUDMessage(NameOf(a)+"  "+Tr(key),HUDMessage.newQuest_type));

    private void ResetField()
    {
        foreach (var (m,cold) in chilled) Thaw(m,cold.Before);
        chilled.Clear();
        sundered.Clear();
        effects.Clear();
        pulse=nextWarning=0;
        combos.Clear();
        resource=danger=null;
    }

    private static void Thaw(Monster m,float baseline)
    {
        if (m.addedSpeed==baseline-1) m.addedSpeed=baseline;
    }

    private void ClockSkills()
    {
        pulse++;
        resource=danger=null;
        foreach (var m in chilled.Where(p=>p.Value.End<=pulse || p.Key.Health<=0).Select(p=>p.Key).ToArray())
        {
            Thaw(m,chilled[m].Before);
            chilled.Remove(m);
        }
        foreach (var m in sundered.Where(p=>p.Value<=pulse || p.Key.Health<=0).Select(p=>p.Key).ToArray())
            sundered.Remove(m);
    }

    private void StrikeTarget(Animal a, Monster foe, GameLocation map,Farmer who)
    {
        var (lastGuard,lastHit,rallyUntil,lastMap)=combos.GetValueOrDefault(a.Owner);
        if (lastMap!=a.Map) lastGuard=rallyUntil=0;
        bool combo=lastGuard!=0 && lastGuard!=a.Id && pulse-lastHit<=2;
        var hit=Skills.Plan(a,combo,pulse<rallyUntil,random.Next(100));
        var point=foe.GetBoundingBox().Center;
        int power=hit.Bonus;
        if (a.SpeciesId=="jaguar" || sundered.ContainsKey(foe))
            power+=Math.Clamp(foe.resilience.Value,0,12)+2;
        if (!map.damageMonster(new Rectangle(point.X-2,point.Y-2,4,4),5+power,9+power,false,who) ||
            !a.Spend()) return;
        lastGuard=a.Id;
        lastHit=pulse;
        a.Action=Activity.Pounce;
        effects[a.Id]=(combo ? "combo" : hit.Critical ? "critical" : "skill."+a.SpeciesId,Now+920);
        if (hit.StunMs>0)
        {
            foreach (var m in map.characters.OfType<Monster>().Where(m=>m is GreenSlime or Bat))
                if (m==foe || hit.Radius>0 && At(m).Distance(At(foe))<=hit.Radius)
                    m.stunTime.Value=Math.Max(m.stunTime.Value,hit.StunMs);
        }
        if (a.SpeciesId=="lion") rallyUntil=pulse+5;
        combos[a.Owner]=(lastGuard,lastHit,rallyUntil,a.Map);
        if (a.SpeciesId=="jaguar") sundered[foe]=pulse+5;
        if (a.SpeciesId=="snow")
        {
            if (!chilled.ContainsKey(foe))
            {
                chilled[foe]=(foe.addedSpeed,pulse+3);
                foe.addedSpeed-=1;
            }
            foreach (var ally in state.Animals.Where(t=>t.Following && t.Owner==a.Owner && t.Map==a.Map && !t.Waiting))
                ally.Energy=Math.Min(100,ally.Energy+hit.Restore);
        }
    }

    private void Detect(Animal a,GameLocation map)
    {
        if (!Skills.CanExplore(a)) return;
        if (a.SpeciesId=="cougar" || a.SpeciesId=="fox")
        {
            if (a.SpeciesId=="cougar")
            {
                var foe=map.characters.OfType<Monster>().Where(m=>m.Health>0 && Player.Distance(At(m))<=8)
                    .MinBy(m=>Player.Distance(At(m)));
                if (foe!=null)
                {
                    danger=At(foe);
                    if (pulse>=nextWarning) { Notify(a,"warning"); nextWarning=pulse+18; }
                }
            }
            if (resource==null)
                resource=Nearby(Player,9).Where(t=>map.objects.TryGetValue(new Vector2(t.X,t.Y),out var obj) &&
                    (obj.QualifiedItemId is "(O)590" or "(O)SeedSpot" || obj.IsSpawnedObject ||
                     a.SpeciesId=="cougar" && Expedition.OrePriority(obj.QualifiedItemId)>0))
                    .Select(t=>(Tile?)t).FirstOrDefault();
        }
    }

    private void Explore(Animal a,GameLocation map)
    {
        if (!Skills.CanExplore(a)) return;
        if (a.Owner==LocalOwner) Detect(a,map);
        if (a.SpeciesId=="jaguar" && a.LastFind!=Today && map.IsOutdoors &&
            Nearby(a.Position,2).Any(t=>map.isTileOnMap(t.X,t.Y) && map.isWaterTile(t.X,t.Y)))
        {
            a.LastFind=Today;
            Game1.createItemDebris(ItemRegistry.Create("(O)372"),Center(a.Position),-1,map);
            if (a.Owner==0) Notify(a,"shore"); else SendTo(a.Owner,"notice-v8","shore");
        }
        // Single player only: let the native collect method own all inventory and pickup effects.
        if (a.SpeciesId!="cheetah" || !config.AutoPickup || Context.IsMultiplayer) return;
        foreach (var drop in map.debris.ToArray())
        {
            if (drop.debrisType.Value!=Debris.DebrisType.OBJECT || drop.Chunks.Count!=1 ||
                drop.isEssentialItem() || drop.player.Value is not null ||
                Vector2.DistanceSquared(drop.Chunks[0].GetVisualPosition(),Center(a.Position))>256*256) continue;
            if (drop.item is StardewValley.Object obj && !obj.questItem.Value &&
                Game1.player.couldInventoryAcceptThisItem(obj) && drop.collect(Game1.player,drop.Chunks[0]))
            {
                map.debris.Remove(drop);
                effects[a.Id]=("pickup",Now+850);
                break;
            }
        }
    }
}
