using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry : Mod
{
    private const string Key = "reserve-v6";
    private const string Texture = "Mods/Wildlands.Wildlife/Cats";
    private readonly Random random = new();
    private Reserve state = new();
    private ModConfig config = new();
    private int selected;
    private bool locked;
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
        var events = helper.Events;
        events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            state = new();
            motion.Clear();
            ResetField();
            selected = 0;
            locked = false;
        };
        events.GameLoop.SaveLoaded += (_, _) =>
        {
            if (!Context.IsMainPlayer)
            {
                RequestState();
                return;
            }
            try
            {
                state = ReadReserve();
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
            ResetField();
            if (!Context.IsMainPlayer || locked) return;
            if (state.Dawn(Today, random) > 0) Say("birth");
            foreach (var a in state.Animals.Where(t=>t.Milestone))
            {
                Notify(a,"grown");
                a.Milestone=false;
            }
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
        events.Display.RenderedStep += Draw;
        events.Player.Warped += (_, e) => { if (e.IsLocalPlayer) ResetField(); };
        events.Display.RenderedHud += DrawPaw;
        events.Multiplayer.ModMessageReceived += Receive;
        events.Multiplayer.PeerConnected += (_, _) => Sync();
    }

    private Reserve ReadReserve()
    {
        if (Helper.Data.ReadSaveData<Reserve>(Key) is Reserve latest) return latest;
        if (Helper.Data.ReadSaveData<Reserve>("reserve-v5") is Reserve v5) return Reserve.FromV5(v5);
        if (Helper.Data.ReadSaveData<Reserve>("reserve-v4") is Reserve v4) return Reserve.FromV4(v4);
        if (Helper.Data.ReadSaveData<Reserve>("reserve-v3") is Reserve v3) return Reserve.FromV3(v3);
        if (Helper.Data.ReadSaveData<Reserve>("reserve-v2") is Reserve v2) return Reserve.Upgrade(v2);
        return Reserve.Migrate(Helper.Data.ReadSaveData<Animal>("tiger-v1"));
    }

    private void RequestState() => Helper.Multiplayer.SendMessage(6,"hello-v6",
        new[] { ModManifest.UniqueID }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });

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
            if (e.Type == "hello-v6") { Sync(); return; }
            if (e.Type != "pet" || Game1.eventUp || !Game1.shouldTimePass()) return;
            var visitor = Game1.getOnlineFarmers().FirstOrDefault(f => f.UniqueMultiplayerID == e.FromPlayerID);
            var request = e.ReadAs<PetRequest>();
            var a = state.Animals.Find(t => t.Id == request.Id);
            if (visitor != null && a != null && request.Day == Today &&
                a.Pet(visitor.currentLocation.NameOrUniqueName, At(visitor), Today))
            {
                a.Keeper=visitor.UniqueMultiplayerID;
                state.UpdateJournal();
                Sync();
            }
            return;
        }
        if (e.FromPlayerID != Game1.MasterPlayer.UniqueMultiplayerID) return;
        if (e.Type == "movement-v6")
        {
            var patch=e.ReadAs<Movement>();
            if (patch.Revision<=state.Revision) return;
            if (!patch.TryApply(state, out var updated)) { RequestState(); return; }
            foreach (var a in patch.Changed)
                if (state.Animals.Find(t=>t.Id==a.Id) is Animal old) Animate(a,old.Map,old.Position);
            state=updated;
            return;
        }
        if (e.Type != Key) return;
        var incoming = e.ReadAs<Reserve>();
        if (!incoming.Valid() || incoming.Revision <= state.Revision) return;
        foreach (var a in incoming.Animals)
            if (state.Animals.Find(t => t.Id == a.Id) is Animal old) Animate(a, old.Map, old.Position);
        state = incoming;
    }

    private void Survey()
    {
        var map = Game1.getFarm();
        var tiles = new Dictionary<Tile,bool>();
        bool Free(Tile t) => tiles.TryGetValue(t,out bool b) ? b : tiles[t]=Clear(map,t);
        foreach (var a in state.Animals.Where(t => t.Settled))
        {
            a.Area = Reserve.Survey(a.Anchor, Free);
            a.Enclosed = Reserve.Fenced(a.Anchor, t => map.objects.TryGetValue(new Vector2(t.X,t.Y),out var item)
                && item is Fence fence && !fence.isPassable());
        }
    }

    private string Tr(string key) => Helper.Translation.Get(key);
    private void Say(string key) => Game1.addHUDMessage(new HUDMessage(
        Helper.Translation.Get(key, new { species = Current == null ? "" : Tr("species." + Current.SpeciesId),
            area = Current?.Kind().MinimumArea, trust = Current?.Trust, food = Current?.Fullness,
            age = Current?.Age, x = Current?.Position.X, y = Current?.Position.Y }), HUDMessage.newQuest_type));
}

public sealed class PetRequest
{
    public int Id { get; set; }
    public int Day { get; set; }
}
