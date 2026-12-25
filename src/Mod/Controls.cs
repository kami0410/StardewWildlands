using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry
{
    private enum Command { Feed, Pet, Home, Improve, Breed, Follow, Hunt, Play, Recall, Name, Rally, Lodge, Tower, Pool }

    private Rectangle Paw => new(Math.Clamp(config.PawX,0,Math.Max(0,Game1.uiViewport.Width-52)),
        Math.Clamp(config.PawY,0,Math.Max(0,Game1.uiViewport.Height-52)),52,52);

    private bool HudAvailable() => Context.IsWorldReady && Context.IsPlayerFree && !locked &&
        Game1.displayHUD && !Game1.eventUp && Game1.activeClickableMenu == null && !Game1.player.UsingTool;

    private void Input(object? sender, ButtonPressedEventArgs e)
    {
        if (!HudAvailable() || Helper.Input.IsSuppressed(e.Button)) return;
        if (e.Button == SButton.MouseLeft)
        {
            if (!Paw.Contains(Game1.getMousePosition(true))) return;
        }
        else
        {
            if (!config.DirectInteraction || !(e.Button == SButton.MouseRight || e.Button.TryGetController(out _)) ||
                !e.Button.IsActionButton()) return;
            var cursor = e.Button == SButton.MouseRight ? e.Cursor.Tile : e.Cursor.GrabTile;
            var at = new Tile((int)cursor.X,(int)cursor.Y);
            if (Player.Distance(at) > 2) return;
            var target = state.Animals.FirstOrDefault(a => !a.Waiting && a.Map == Here && a.Position == at)
                ?? state.Animals.FirstOrDefault(a => Here == "Farm" && a.Settled && a.Anchor == at);
            var map = Game1.currentLocation;
            if (target == null || !Clear(map,at) || map.isActionableTile(at.X,at.Y,Game1.player) ||
                map.isCharacterAtTile(cursor) != null || map.objects.ContainsKey(cursor)) return;
            selected = target.Id;
        }
        Helper.Input.Suppress(e.Button);
        Game1.activeClickableMenu = new GuideMenu(this);
    }

    private static Tile FacingTile() => Game1.player.FacingDirection switch
    {
        0 => Player with { Y = Player.Y - 1 },
        1 => Player with { X = Player.X + 1 },
        2 => Player with { Y = Player.Y + 1 },
        _ => Player with { X = Player.X - 1 }
    };

    private void Execute(Command command, int id)
    {
        if (!Context.IsWorldReady || locked || Game1.eventUp || Game1.player.UsingTool ||
            state.Animals.Find(t => t.Id == id) is not Animal a) return;
        selected = id;
        if (!Context.IsMainPlayer)
        {
            if (command != Command.Pet) { Say("host"); return; }
            if (a.PetDay == Today || Here != a.Map || Player.Distance(a.Position) > 2 || !a.Tame)
            { Say("noPet"); return; }
            Helper.Multiplayer.SendMessage(new PetRequest { Id = a.Id, Day = Today }, "pet",
                new[] { ModManifest.UniqueID }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });
            Say("request");
            return;
        }

        switch (command)
        {
            case Command.Lodge:
            case Command.Tower:
            case Command.Pool:
                if (Here!="Farm" || !a.Settled || Player.Distance(a.Anchor)>3) { Say("denNear"); return; }
                if (a.Following) { Say("sendHome"); return; }
                if (state.Animals.Any(t=>t.Settled && t.Anchor==a.Anchor && t.Id<a.Id))
                { Say("ownDen"); return; }
                var material=Game1.player.ActiveObject;
                var part=Enum.Parse<Facility>(command.ToString());
                if (material==null || !a.Build(part,Player,material.QualifiedItemId,material.Stack))
                { Say("cost"+part); return; }
                int amount=Animal.Cost(part).Count;
                if (material.Stack==amount) Game1.player.removeItemFromInventory(material);
                else material.Stack-=amount;
                Say("built");
                break;
            case Command.Name:
                if (!a.Tame) { Say("wild"); return; }
                Game1.activeClickableMenu = new NamingMenu(name =>
                {
                    Game1.exitActiveMenu();
                    if (!Context.IsWorldReady || !state.Animals.Contains(a) || !a.Rename(name))
                    { Say("nameError"); return; }
                    Sync();
                },Tr("rename"),NameOf(a));
                return;
            case Command.Home:
                if (!a.Tame) { Say("wild"); return; }
                if (Here != "Farm") { Say("farmOnly"); return; }
                if (!state.Place(a,FacingTile(),t => Clear(Game1.currentLocation,t)))
                { Say("blocked"); return; }
                Survey();
                motion.Remove(a.Id);
                Say("home");
                break;
            case Command.Improve:
            case Command.Breed:
                if (Here != "Farm" || !a.Settled || Player.Distance(a.Anchor) > 3) { Say("denNear"); return; }
                if (command == Command.Improve)
                {
                    switch (Game1.player.ActiveObject?.QualifiedItemId)
                    {
                        case "(O)388" when !a.Post: a.Post = true; break;
                        case "(O)771" when !a.Bedding: a.Bedding = true; break;
                        default: Say("materials"); return;
                    }
                    Game1.player.reduceActiveItemByOne();
                    Say("improved");
                }
                else
                {
                    Survey();
                    var result = state.Pair(a);
                    Say(result == PairResult.Ready && state.Animals.Any(t => t.Due == Today+a.Kind().Gestation-1 &&
                        (t.Id == a.Id || t.Mate == a.Id)) ? "sheltered" : result.ToString());
                }
                break;
            case Command.Follow:
                Say(state.Toggle(a,Here,Game1.timeOfDay >= 2100) switch
                {
                    TeamResult.Joined => "follow", TeamResult.Returned => "stay",
                    TeamResult.Full => "teamFull", _ => "unavailable"
                });
                break;
            case Command.Rally:
                if (!OnExpedition) return;
                foreach (var member in state.Animals.Where(m => m.Following)) Regroup(member);
                Say("rallyDone");
                break;
            case Command.Recall:
                foreach (var member in state.Animals.Where(m => m.Following)) member.Recall();
                state.EndHunt();
                Say("allHome");
                break;
            case Command.Play:
                bool ok = !OnExpedition && Game1.timeOfDay < 2100 && Game1.currentLocation.IsOutdoors &&
                    state.TossToys(Here, Player, t => Clear(Game1.currentLocation,t));
                Say(ok ? "toss" : "noToss");
                break;
            case Command.Pet:
                if (a.Pet(Here, Player, Today))
                {
                    a.Keeper=Game1.player.UniqueMultiplayerID;
                    Say("pet");
                }
                else Say("noPet");
                break;
            case Command.Hunt:
                Tile? site = Nearby(Player, 7).Where(t => t.Distance(Player) >= 4 && Clear(Game1.currentLocation, t))
                    .Select(t => (Tile?)t).FirstOrDefault();
                Say(Here == "Forest" && site.HasValue && Game1.timeOfDay < 2100 &&
                    state.StartHunt(a, site.Value) ? "hunt" : "noHunt");
                break;
            case Command.Feed:
                if (Here != a.Map || a.Waiting) { Say("differentMap"); return; }
                var meal = a.Feed(a.Kind(), Player, Fish);
                if (meal is Meal.Fed or Meal.Tamed)
                {
                    a.Keeper=Game1.player.UniqueMultiplayerID;
                    Game1.player.reduceActiveItemByOne();
                }
                Say(meal.ToString());
                break;
        }
        state.UpdateJournal();
        Sync();
    }
}
