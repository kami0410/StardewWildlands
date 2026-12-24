using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry
{
    private void Input(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || Game1.eventUp || locked) return;
        var key = e.Button;
        if (key == config.Atlas)
        {
            Helper.Input.Suppress(key);
            sightings = !sightings;
            journal = false;
            return;
        }
        if (key == config.Status)
        {
            Helper.Input.Suppress(key);
            sightings = false;
            journal = !journal;
            return;
        }
        if (Current is not Animal a) return;
        if (key == config.Next)
        {
            Helper.Input.Suppress(key);
            selected = state.Animals[(state.Animals.IndexOf(a) + 1) % state.Animals.Count].Id;
            sightings = false;
            journal = true;
            return;
        }
        bool home = key == config.Home && Here == "Farm";
        bool care = Here == "Farm" && a.Settled && (key == config.Improve || key == config.Breed);
        bool interact = Here == a.Map && (key == config.Feed || key == config.Pet ||
            key == config.Follow || key == config.Hunt);
        if (!home && !care && !interact) return;
        Helper.Input.Suppress(key);
        if (!Context.IsMainPlayer)
        {
            if (key != config.Pet) { Say("host"); return; }
            if (a.PetDay == Today || Player.Distance(a.Position) > 2 || !a.Tame) { Say("noPet"); return; }
            Helper.Multiplayer.SendMessage(new PetRequest { Id = a.Id, Day = Today }, "pet",
                new[] { ModManifest.UniqueID }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });
            Say("request");
            return;
        }
        if (home)
        {
            var target = Game1.player.GetGrabTile();
            if (!a.Tame) { Say("wild"); return; }
            if (!state.Place(a, new Tile((int)target.X, (int)target.Y), t => Clear(Game1.currentLocation, t)))
            { Say("blocked"); return; }
            Survey();
            motion.Remove(a.Id);
            Say("home");
        }
        else if (care)
        {
            if (Player.Distance(a.Anchor) > 3) { Say("denNear"); return; }
            if (key == config.Improve)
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
        }
        else if (key == config.Follow)
        {
            if (!a.Settled || Game1.timeOfDay >= 2100 || a.Due > 0) { Say("unavailable"); return; }
            bool stop = a.Following;
            foreach (var other in state.Animals.Where(t => t.Following)) other.Recall();
            state.Quarry = null;
            a.Following = !stop;
            Say(stop ? "stay" : "follow");
        }
        else if (key == config.Pet) Say(a.Pet(Here, Player, Today) ? "pet" : "noPet");
        else if (key == config.Hunt)
        {
            Tile? site = Nearby(Player, 7).Where(t => t.Distance(Player) >= 4 && Clear(Game1.currentLocation, t))
                .Select(t => (Tile?)t).FirstOrDefault();
            Say(site.HasValue && Game1.timeOfDay < 2100 && state.StartHunt(a, site.Value) ? "hunt" : "noHunt");
        }
        else
        {
            var result = a.Feed(a.Kind(), Player, Fish);
            if (result is Meal.Fed or Meal.Tamed) Game1.player.reduceActiveItemByOne();
            Say(result.ToString());
        }
        Sync();
    }
}
