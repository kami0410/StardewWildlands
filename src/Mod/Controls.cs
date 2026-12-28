using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry
{
    private enum Command { Feed, Pet, Home, Improve, Breed, Follow, Hunt, Play, Recall, Name, Rally, Lodge, Tower, Pool, Role, Offer, Cancel, Adopt, Meet, Respond, Accept, Pass, StopVisit }

    private Rectangle Paw => new(Math.Clamp(config.PawX,0,Math.Max(0,Game1.uiViewport.Width-52)),
        Math.Clamp(config.PawY,0,Math.Max(0,Game1.uiViewport.Height-52)),52,52);

    private bool HudAvailable() => Context.IsWorldReady && Context.IsPlayerFree && !locked &&
        Game1.displayHUD && !Game1.eventUp && Game1.activeClickableMenu == null && !Game1.player.UsingTool;

    private void Input(object? sender, ButtonPressedEventArgs e)
    {
        if (held!=null && pending!=null && Context.IsWorldReady && Game1.activeClickableMenu==null &&
            (e.Button.IsActionButton() || e.Button.IsUseToolButton() || e.Button is SButton.MouseLeft or SButton.MouseRight))
        { Helper.Input.Suppress(e.Button); return; }
        if (Helper.Input.IsSuppressed(e.Button)) return;
        bool shortcut=config.GuideButton!=SButton.None && e.Button==config.GuideButton;
        if (shortcut && Game1.activeClickableMenu is GuideMenu guide)
        {
            Helper.Input.Suppress(e.Button);
            guide.exitThisMenu(false);
            return;
        }
        if (!HudAvailable()) return;
        if (shortcut)
        {
            Helper.Input.Suppress(e.Button);
            Game1.activeClickableMenu=new GuideMenu(this);
            return;
        }
        if (e.Button == SButton.MouseLeft)
        {
            if (!config.ShowPaw || !Paw.Contains(Game1.getMousePosition(true))) return;
        }
        else
        {
            if (!config.DirectInteraction) return;
            bool mouse=e.Button==SButton.MouseRight;
            if (!mouse && !(e.Button.TryGetController(out _) && e.Button.IsActionButton())) return;
            var cursor=mouse ? e.Cursor.Tile : e.Cursor.GrabTile;
            var at=new Tile((int)cursor.X,(int)cursor.Y);
            cursor=new Vector2(at.X,at.Y);
            if (Player.Distance(at)>7) return;
            if (mouse && config.QuickCare && state.Animals.FirstOrDefault(a=>a.Map==Here &&
                a.Visit is Encounter v && v.Party.Contains(LocalOwner) && v.Mark==at && a.Prop()!=null) is Animal marked &&
                Game1.currentLocation.isTileOnMap(cursor) && !Game1.currentLocation.objects.ContainsKey(cursor) &&
                !(Game1.currentLocation.terrainFeatures.TryGetValue(cursor,out var ground) &&
                  ground is StardewValley.TerrainFeatures.HoeDirt { crop: not null }) &&
                !Game1.currentLocation.isActionableTile(at.X,at.Y,Game1.player) &&
                Game1.currentLocation.isCharacterAtTile(cursor)==null)
            {
                Helper.Input.Suppress(e.Button);
                Execute(Command.Respond,marked.Id);
                return;
            }
            var (target,den)=mouse ? HitTest(e.Cursor.AbsolutePixels) : AtTile(at);
            if (target==null) return;
            var action=CompanionClick.Resolve(target,Here,Player,den,mouse && config.QuickCare,Fish,
                Game1.player.CurrentItem is null or Tool,Today);
            if (action==Interaction.None) return;
            // Never take a native right-click intended for a chest, door, crop or NPC.
            var map=Game1.currentLocation;
            if (!map.isTileOnMap(cursor) || map.objects.ContainsKey(cursor) ||
                map.isCharacterAtTile(cursor)!=null || map.isActionableTile(at.X,at.Y,Game1.player) ||
                map.terrainFeatures.TryGetValue(cursor,out var feature) &&
                feature is StardewValley.TerrainFeatures.HoeDirt { crop: not null }) return;
            SelectTarget(target.Id);
            if (action is Interaction.Pet or Interaction.Feed or Interaction.Meet or Interaction.Accept or Interaction.Respond)
            {
                Helper.Input.Suppress(e.Button);
                var cmd=action switch
                {
                    Interaction.Feed=>Command.Feed, Interaction.Pet=>Command.Pet,
                    Interaction.Accept=>Command.Accept,
                    _=>target.Visit?.Party.Contains(LocalOwner)==true ? Command.Respond : Command.Meet
                };
                Execute(cmd,target.Id);
                return;
            }
        }
        Helper.Input.Suppress(e.Button);
        Game1.activeClickableMenu = new GuideMenu(this);
    }

    private (Animal? Target,bool Den) AtTile(Tile at)
    {
        var a=state.Animals.Find(a=>!a.Waiting && a.Map==Here && a.Position==at);
        if (a!=null) return (a,false);
        return (Here=="Farm" ? state.Animals.Find(a=>a.Settled && a.Anchor==at) : null,true);
    }

    private (Animal? Target,bool Den) HitTest(Vector2 world)
    {
        if (maskSheet==null || maskSheet.IsDisposed) return (null,false);
        HitSprite? best=null;
        foreach (var sprite in visible)
        {
            if (best.HasValue && sprite.Depth<best.Value.Depth) continue;
            var offset=world-sprite.Position;
            int pixel=CompanionClick.Pixel(offset.X,offset.Y,sprite.Scale,sprite.Flip);
            if (pixel<0) continue;
            if (!masks.TryGetValue(sprite.Frame,out var alpha))
            {
                var data=new Color[80*64];
                maskSheet.GetData(0,sprite.Frame,data,0,data.Length);
                masks[sprite.Frame]=alpha=Array.ConvertAll(data,c=>c.A);
            }
            if (alpha[pixel]>=128) best=sprite; // ignore transparent margins and ground shadows
        }
        return best is HitSprite hit ? (state.Animals.Find(a=>a.Id==hit.Id),hit.Den) : (null,false);
    }

    private static Tile FacingTile(Farmer who)
    {
        var at=At(who);
        return who.FacingDirection switch
        {
            0 => at with { Y = at.Y - 1 },
            1 => at with { X = at.X + 1 },
            2 => at with { Y = at.Y + 1 },
            _ => at with { X = at.X - 1 }
        };
    }

    private static long OwnerOf(Farmer who) => who==Game1.MasterPlayer ? 0 : who.UniqueMultiplayerID;
    private static long LocalOwner => OwnerOf(Game1.player);

    private void Execute(Command command, int id)
    {
        if (!Context.IsWorldReady || locked || Game1.eventUp || Game1.player.UsingTool ||
            state.Animals.Find(t => t.Id == id) is not Animal a) return;
        selected = id;
        if (command==Command.Name)
        {
            if (!a.ManagedBy(LocalOwner)) { Say(a.Tame ? "notYours" : "wild"); return; }
            Game1.activeClickableMenu = new NamingMenu(name =>
            {
                Game1.exitActiveMenu();
                if (Context.IsWorldReady && !locked && !Game1.eventUp &&
                    state.Animals.Find(t=>t.Id==id) is Animal current)
                    Submit(command,current,name);
            },Tr("rename"),NameOf(a));
            return;
        }
        Submit(command,a,"");
    }

    private static void SpendItem(Farmer who, StardewValley.Object item,int count)
    {
        if (item.Stack==count) who.removeItemFromInventory(item);
        else item.Stack-=count;
    }

    // Only runs on the host. Use the requesting farmer's position, inventory and team.
    private string Apply(Farmer who,Command command,Animal a,string name,out int cost)
    {
        cost=0;
        var map=who.currentLocation;
        string here=map.NameOrUniqueName;
        var player=At(who);
        long owner=OwnerOf(who);
        var item=who.ActiveObject;
        bool mining=Dungeon(map) || Expedition.Entrance(here);
        if (command is Command.Meet or Command.Respond or Command.Accept or Command.Pass or Command.StopVisit)
            return VisitCommand(who,command,a);
        if (a.Visit!=null) return "Busy";
        if (command is not (Command.Pet or Command.Feed or Command.Adopt) && !a.ManagedBy(owner))
            return a.Tame ? "notYours" : "wild";
        if (a.Offered && command is not (Command.Pet or Command.Feed or Command.Cancel or Command.Adopt))
            return "offered";
        switch (command)
        {
            case Command.Offer:
            case Command.Cancel:
            case Command.Adopt:
                if (here!="Farm" || !a.Settled || player.Distance(a.Anchor)>3) return "denNear";
                if (command==Command.Adopt) return a.Adopt(owner) ? "adopted" : "notYours";
                return a.Offer(owner,command==Command.Offer) ?
                    (command==Command.Offer ? "offered" : "cancelled") : "sendHome";
            case Command.Lodge:
            case Command.Tower:
            case Command.Pool:
                if (here!="Farm" || !a.Settled || player.Distance(a.Anchor)>3) return "denNear";
                if (a.Following) return "sendHome";
                if (state.Animals.Any(t=>t.Settled && t.Anchor==a.Anchor && t.Id<a.Id)) return "ownDen";
                var part=Enum.Parse<Facility>(command.ToString());
                if (item==null || !a.Build(part,player,item.QualifiedItemId,item.Stack)) return "cost"+part;
                cost=Animal.Cost(part).Count;
                return "built";
            case Command.Name:
                return a.Rename(name) ? "renamed" : "nameError";
            case Command.Home:
                if (here!="Farm") return "farmOnly";
                if (!state.Place(a,FacingTile(who),t=>Clear(map,t))) return "blocked";
                Survey();
                motion.Remove(a.Id);
                return "home";
            case Command.Improve:
            case Command.Breed:
                if (here!="Farm" || !a.Settled || player.Distance(a.Anchor)>3) return "denNear";
                if (command==Command.Improve)
                {
                    switch (item?.QualifiedItemId)
                    {
                        case "(O)388" when !a.Post: a.Post=true; break;
                        case "(O)771" when !a.Bedding: a.Bedding=true; break;
                        default: return "materials";
                    }
                    cost=1;
                    return "improved";
                }
                Survey();
                var result=state.Pair(a);
                return result==PairResult.Ready && state.Animals.Any(t=>t.Due==Today+a.Kind().Gestation-1 &&
                    (t.Id==a.Id || t.Mate==a.Id)) ? "sheltered" : result.ToString();
            case Command.Follow:
                return state.Toggle(a,here,Game1.timeOfDay>=2100,owner) switch
                {
                    TeamResult.Joined=>"follow", TeamResult.Returned=>"stay",
                    TeamResult.Full=>"teamFull", _=>"unavailable"
                };
            case Command.Role:
                if (!a.Following) return "unavailable";
                a.SwitchRole();
                if (!config.Guard && a.Role==MineRole.Guard) a.SwitchRole();
                return "job."+a.Role;
            case Command.Rally:
                if (!mining) return "unavailable";
                foreach (var member in state.Animals.Where(m=>m.Following && m.Owner==owner)) Regroup(member,who);
                return "rallyDone";
            case Command.Recall:
                state.RecallTeam(owner);
                return "allHome";
            case Command.Play:
                return !mining && Game1.timeOfDay<2100 && map.IsOutdoors &&
                    state.TossToys(here,player,t=>Clear(map,t),owner) ? "toss" : "noToss";
            case Command.Pet:
                if (!a.Pet(here,player,Today)) return "noPet";
                a.Keeper=who.UniqueMultiplayerID;
                a.NoticeCare(owner);
                return "pet";
            case Command.Hunt:
                if (here!="Forest" || Game1.timeOfDay>=2100) return "noHunt";
                Tile? site=Nearby(player,7).Where(t=>t.Distance(player)>=4 && Clear(map,t))
                    .Select(t=>(Tile?)t).FirstOrDefault();
                return site.HasValue && state.StartHunt(a,site.Value) ? "hunt" : "noHunt";
            case Command.Feed:
                if (here!=a.Map || a.Waiting) return "differentMap";
                var meal=a.Feed(a.Kind(),player,item is { Category: StardewValley.Object.FishCategory, Stack: >0 });
                if (meal==Meal.Fed)
                {
                    a.NoticeCare(owner);
                    a.Keeper=who.UniqueMultiplayerID;
                    cost=1;
                }
                return meal==Meal.Fed && a.Welcoming ? "meet.invite" : meal.ToString();
            default: return "unavailable";
        }
    }
}
