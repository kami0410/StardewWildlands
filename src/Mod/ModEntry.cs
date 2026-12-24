using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry : Mod
{
    private const string Key = "reserve-v3";
    private const string Texture = "Mods/Wildlands.Wildlife/Cats";
    private bool sightings;
    private readonly Random random = new();
    private Reserve state = new();
    private ModConfig config = new();
    private int selected;
    private bool locked;
    private bool journal;
    private static double Now => Game1.currentGameTime.TotalGameTime.TotalMilliseconds;
    private static Tile Player => At(Game1.player);
    private static Tile At(Character who) => new(who.TilePoint.X, who.TilePoint.Y);
    private static string Here => Game1.currentLocation.NameOrUniqueName;
    private static bool Fish => Game1.player.ActiveObject?.Category == StardewValley.Object.FishCategory;
    private static int Today => (int)Game1.stats.DaysPlayed;
    private Animal? Current => state.Animals.FirstOrDefault(t => t.Id == selected) ?? state.Animals.FirstOrDefault();
    private static Vector2 Center(Tile t) => new(t.X * 64 + 32, t.Y * 64 + 32);
    private static bool Clear(GameLocation map, Tile t) =>
        map.isTileOnMap(new Vector2(t.X, t.Y)) &&
        map.CanItemBePlacedHere(new Vector2(t.X, t.Y)) && !map.isWaterTile(t.X, t.Y);

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();
        helper.ConsoleCommands.Add("wildlands_name", "Name the selected tame cat. Omit the name to reset.", (_, args) =>
        {
            if (!Context.IsWorldReady || !Context.IsMainPlayer || locked || Current is not Animal animal ||
                !animal.Rename(string.Join(" ",args)))
            {
                Monitor.Log(Tr("nameError"), LogLevel.Warn);
                return;
            }
            Monitor.Log($"#{animal.Id} {NameOf(animal)}", LogLevel.Info);
            Sync();
        });
        var events = helper.Events;
        events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            state = new();
            motion.Clear();
            selected = 0;
            locked = journal = sightings = false;
        };
        events.GameLoop.SaveLoaded += (_, _) =>
        {
            if (!Context.IsMainPlayer) return;
            try
            {
                state = Helper.Data.ReadSaveData<Reserve>(Key) ??
                    (Helper.Data.ReadSaveData<Reserve>("reserve-v2") is Reserve old
                    ? Reserve.Upgrade(old) : Reserve.Migrate(Helper.Data.ReadSaveData<Animal>("tiger-v1")));
                if (!state.Valid()) throw new InvalidDataException("Unsupported or malformed reserve.");
            }
            catch (Exception ex)
            {
                state = new();
                locked = true;
                Monitor.Log($"Wildlands save locked. No writes will be made. {ex}", LogLevel.Error);
            }
        };
        events.GameLoop.DayStarted += (_, _) =>
        {
            motion.Clear();
            if (!Context.IsMainPlayer || locked) return;
            if (state.Dawn(Today, random) > 0) Say("birth");
            Survey();
            Sync();
        };
        events.GameLoop.Saving += (_, _) =>
        {
            if (Context.IsMainPlayer && !locked && state.Valid() && state.Animals.Count > 0)
                Helper.Data.WriteSaveData(Key, state);
        };
        events.GameLoop.OneSecondUpdateTicked += Tick;
        events.Input.ButtonPressed += Input;
        events.Display.RenderedWorld += Draw;
        events.Display.RenderedHud += Journal;
        events.Multiplayer.ModMessageReceived += Receive;
        events.Multiplayer.PeerConnected += (_, _) => Sync();
    }

    private void Sync()
    {
        if (!Context.IsMainPlayer || !Context.IsMultiplayer || locked) return;
        state.Revision++;
        Helper.Multiplayer.SendMessage(state, Key, new[] { ModManifest.UniqueID });
    }

    private void Receive(object? sender, ModMessageReceivedEventArgs e)
    {
        if (!Context.IsWorldReady || locked || e.FromModID != ModManifest.UniqueID) return;
        if (Context.IsMainPlayer)
        {
            if (e.Type != "pet" || Game1.eventUp) return;
            var visitor = Game1.getOnlineFarmers().FirstOrDefault(f => f.UniqueMultiplayerID == e.FromPlayerID);
            var request = e.ReadAs<PetRequest>();
            var a = state.Animals.Find(t => t.Id == request.Id);
            if (visitor != null && a != null && request.Day == Today &&
                a.Pet(visitor.currentLocation.NameOrUniqueName, At(visitor), Today)) Sync();
            return;
        }
        if (e.Type != Key || e.FromPlayerID != Game1.MasterPlayer.UniqueMultiplayerID) return;
        var incoming = e.ReadAs<Reserve>();
        if (!incoming.Valid() || incoming.Revision <= state.Revision) return;
        foreach (var a in incoming.Animals)
            if (state.Animals.Find(t => t.Id == a.Id) is Animal old) Animate(a, old.Map, old.Position);
        state = incoming;
    }

    private void Survey()
    {
        var map = Game1.getFarm();
        foreach (var a in state.Animals.Where(t => t.Settled))
        {
            a.Area = Reserve.Survey(a.Anchor, t => Clear(map, t));
            a.Enclosed = Reserve.Fenced(a.Anchor, t => map.objects.TryGetValue(new Vector2(t.X,t.Y),out var item)
                && item is Fence fence && !fence.isPassable());
        }
    }

    private string Tr(string key) => Helper.Translation.Get(key);
    private void Say(string key) => Game1.addHUDMessage(new HUDMessage(
        Helper.Translation.Get(key, new { species = Current == null ? "" : Tr("species." + Current.SpeciesId),
            area = Current?.Kind().MinimumArea, statusKey = config.Status, homeKey = config.Home, feedKey = config.Feed,
            followKey = config.Follow, trust = Current?.Trust, food = Current?.Fullness,
            age = Current?.Age, x = Current?.Position.X, y = Current?.Position.Y }), HUDMessage.newQuest_type));
}

public sealed class PetRequest
{
    public int Id { get; set; }
    public int Day { get; set; }
}
