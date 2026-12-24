using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Wildlands.Core;

namespace StardewWildlands;

public sealed class ModEntry : Mod
{
    private const string Key = "tiger-v1";
    private const string Texture = "Mods/Wildlands.Wildlife/Tiger";
    private static readonly Species Tiger = Species.Tiger;
    private readonly Random random = new();
    private Animal? animal;
    private ModConfig config = new();
    private Vector2 start;
    private double movedAt;
    private bool locked;
    private static double Now => Game1.currentGameTime.TotalGameTime.TotalMilliseconds;
    private static Tile Player => new(Game1.player.TilePoint.X, Game1.player.TilePoint.Y);
    private static bool Fish => Game1.player.ActiveObject?.Category == StardewValley.Object.FishCategory;
    private static int Today => (int)Game1.stats.DaysPlayed;

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();
        var events = helper.Events;
        events.GameLoop.ReturnedToTitle += (_, _) => { animal = null; locked = false; };
        events.GameLoop.SaveLoaded += (_, _) =>
        {
            if (!Context.IsMainPlayer) return;
            try
            {
                animal = Helper.Data.ReadSaveData<Animal>(Key);
                locked = animal != null && (animal.Version != 1 || animal.SpeciesId != Tiger.Id);
                if (locked) Monitor.Log("Unsupported wildlife save. Writes disabled.", LogLevel.Error);
            }
            catch (Exception ex)
            {
                locked = true;
                Monitor.Log($"Wildlife save unreadable. Writes disabled. {ex}", LogLevel.Error);
            }
            if (locked) animal = null;
            Snap();
        };
        events.GameLoop.DayStarted += (_, _) =>
        {
            if (!Context.IsMainPlayer) return;
            animal?.Advance(Tiger, Today);
            Snap();
            Sync();
        };
        events.GameLoop.Saving += (_, _) =>
        {
            if (Context.IsMainPlayer && !locked && animal != null)
                Helper.Data.WriteSaveData(Key, animal);
        };
        events.GameLoop.OneSecondUpdateTicked += Tick;
        events.Input.ButtonPressed += Input;
        events.Display.RenderedWorld += Draw;
        events.Multiplayer.ModMessageReceived += Receive;
        events.Multiplayer.PeerConnected += (_, _) => Sync();
    }

    private void Sync()
    {
        if (Context.IsMainPlayer && Context.IsMultiplayer && animal != null)
            Helper.Multiplayer.SendMessage(animal, Key, new[] { ModManifest.UniqueID });
    }

    private void Receive(object? sender, ModMessageReceivedEventArgs e)
    {
        if (Context.IsMainPlayer || !Context.IsWorldReady || e.FromModID != ModManifest.UniqueID ||
            e.Type != Key || e.FromPlayerID != Game1.MasterPlayer.UniqueMultiplayerID) return;
        var incoming = e.ReadAs<Animal>();
        if (incoming.Version != 1 || incoming.SpeciesId != Tiger.Id) return;
        var previous = animal;
        animal = incoming;
        Transition(previous?.Position, previous?.Map);
    }

    private void Snap()
    {
        if (animal != null) start = Center(animal.Position);
        movedAt = -1000;
    }

    private void Transition(Tile? from, string? map)
    {
        if (animal == null) return;
        if (from == null || map != animal.Map || from.Value.Distance(animal.Position) > 1) Snap();
        else if (from != animal.Position)
        {
            start = Center(from.Value);
            movedAt = Now;
        }
    }

    private static bool Clear(GameLocation map, Tile t) =>
        map.isTileOnMap(new Vector2(t.X, t.Y)) &&
        map.CanItemBePlacedHere(new Vector2(t.X, t.Y)) &&
        !map.isWaterTile(t.X, t.Y);

    private void Tick(object? sender, OneSecondUpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer || locked || !Context.CanPlayerMove ||
            Game1.eventUp || !Game1.shouldTimePass()) return;
        if (animal == null && Game1.currentLocation.Name == "Forest")
        {
            var forest = Game1.currentLocation;
            // Search open ground near the ranch, avoiding the exit and warp tiles.
            var candidates = from y in Enumerable.Range(17, 10)
                             from x in Enumerable.Range(33, 14)
                             select new Tile(x, y);
            foreach (var spot in candidates)
            {
                if (!Clear(forest, spot) ||
                    spot.Neighbors().Count(t => Clear(forest, t)) < 3) continue;
                animal = new Animal { Day = Today, Position = spot, Anchor = spot };
                Snap();
                Say("found");
                Sync();
                break;
            }
        }
        if (animal == null) return;
        var map = Game1.getLocationFromName(animal.Map);
        if (map == null) return;
        var last = animal.Position;
        bool here = Game1.currentLocation == map;
        animal.Think(Tiger, here ? Player : null, here && Fish, Game1.timeOfDay >= 2100,
            tile => Clear(map, tile), random);
        Transition(last, animal.Map);
        // Periodic snapshots also repair a missed handshake during save loading.
        if (last != animal.Position || e.IsMultipleOf(300)) Sync();
    }

    private void Say(string key) => Game1.addHUDMessage(new HUDMessage(
        Helper.Translation.Get(key, new { statusKey = config.Status, homeKey = config.Home, feedKey = config.Feed,
            followKey = config.Follow, trust = animal?.Trust, food = animal?.Fullness,
            age = animal?.Age, x = animal?.Position.X, y = animal?.Position.Y }), HUDMessage.newQuest_type));

    private void Input(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || Game1.eventUp || animal == null) return;
        bool here = Game1.currentLocation.Name == animal.Map;
        bool home = e.Button == config.Home && Game1.currentLocation.Name == "Farm" && animal.Tame;
        if (!home && (!here || e.Button != config.Feed && e.Button != config.Follow && e.Button != config.Status)) return;
        Helper.Input.Suppress(e.Button);
        if (e.Button == config.Status) { Say("status"); return; }
        if (!Context.IsMainPlayer) { Say("host"); return; }
        if (home)
        {
            var target = Game1.player.GetGrabTile();
            var tile = new Tile((int)target.X, (int)target.Y);
            if (!animal.SetHome(tile, t => Clear(Game1.currentLocation, t)))
            { Say("blocked"); return; }
            Snap();
            Say("home");
        }
        else if (e.Button == config.Follow)
        {
            if (!animal.Settled || Game1.timeOfDay >= 2100) { Say("unavailable"); return; }
            animal.Following = !animal.Following;
            Say(animal.Following ? "follow" : "stay");
        }
        else
        {
            var result = animal.Feed(Tiger, Player, Fish);
            if (result is Meal.Fed or Meal.Tamed)
                Game1.player.reduceActiveItemByOne();
            Say(result.ToString());
        }
        Sync();
    }

    private static Vector2 Center(Tile t) => new(t.X * 64 + 32, t.Y * 64 + 32);

    private void Draw(object? sender, RenderedWorldEventArgs e)
    {
        if (!Context.IsWorldReady || animal == null || Game1.eventUp || Game1.currentLocation.Name != animal.Map) return;
        var sheet = Helper.GameContent.Load<Texture2D>(Texture);
        void Sprite(int index, Vector2 pos, float size, bool flip = false)
        {
            e.SpriteBatch.Draw(sheet, Game1.GlobalToLocal(Game1.viewport, pos),
                new Rectangle(index * 40, 0, 40, 32), Color.White, 0, new Vector2(20, 27), size,
                flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 1f);
        }
        if (animal.Settled) Sprite(5, Center(animal.Anchor), 3);
        float progress = Math.Clamp((float)(Now - movedAt) / 700, 0, 1);
        int frame = progress < 1 ? ((int)(progress * 4) % 2 + 1)
            : animal.Action == Activity.Sleep ? 4
            : animal.Action == Activity.Eat || Now % 4000 < 180 ? 3 : 0;
        Sprite(frame, Vector2.Lerp(start, Center(animal.Position), progress),
            animal.Age >= Tiger.AdultDays ? 3.5f : 2.5f, animal.FacingLeft);
    }
}
