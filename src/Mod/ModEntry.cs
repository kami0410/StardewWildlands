using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry : Mod
{
    private const string Key = "reserve-v8";
    private const string Texture = "Mods/Wildlands.Wildlife/Cats";
    private readonly Random random = new();
    private Reserve state = new();
    private ModConfig config = new();
    private readonly TrailGuide trail=new();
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
        config.Normalize();
        var events = helper.Events;
        events.GameLoop.GameLaunched += (_,_) => RegisterSettings();
        events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            state = new();
            trail.Clear();
            visible.Clear();
            motion.Clear();
            poses.Clear();
            ResetField();
            ClearPeers();
            ClearCalls();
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
                foreach (var a in state.Animals) a.StopVisit();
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
            trail.Clear();
            visible.Clear();
            motion.Clear();
            poses.Clear();
            StopCall();
            calls.EnterMap(animationMs);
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
        events.Player.Warped += (_, e) =>
        {
            if (!e.IsLocalPlayer) return;
            visible.Clear();
            poses.Clear();
            motion.Clear();
            trail.Clear();
            ResetField();
            StopCall();
            calls.EnterMap(animationMs);
        };
        events.Display.RenderedHud += DrawPaw;
        events.Multiplayer.ModMessageReceived += Receive;
        events.Multiplayer.PeerConnected += (_, e) =>
        {
            var version=e.Peer.GetMod(ModManifest.UniqueID)?.Version;
            if (version?.ToString()!=ModManifest.Version.ToString())
            {
                Monitor.Log(Tr("meet.version"),LogLevel.Warn);
                if (Context.IsWorldReady) Say("meet.version");
            }
            Sync();
        };
        events.Multiplayer.PeerDisconnected += (_, e) =>
        {
            long id=e.Peer.PlayerID;
            requests.Remove(id);
            focus.Remove(id);
            if (!Context.IsMainPlayer || locked || id==0) return;
            foreach (var a in state.Animals) a.Leave(id);
            state.RecallTeam(id);
            Sync();
        };
        events.GameLoop.UpdateTicked += (_, _) =>
        {
            CheckPending();
            if (playingCall!=null && (!CanHear || playingCall.State==Microsoft.Xna.Framework.Audio.SoundState.Stopped))
                StopCall();
            if (Context.IsWorldReady && !Game1.eventUp && Game1.shouldTimePass())
                animationMs+=Game1.currentGameTime.ElapsedGameTime.TotalMilliseconds;
        };
    }

    private Reserve ReadReserve()
    {
        if (Helper.Data.ReadSaveData<Reserve>(Key) is Reserve latest) return latest;
        if (Helper.Data.ReadSaveData<Reserve>("reserve-v7") is Reserve v7) return Reserve.FromV7(v7);
        if (Helper.Data.ReadSaveData<Reserve>("reserve-v6") is Reserve v6) return Reserve.FromV6(v6);
        if (Helper.Data.ReadSaveData<Reserve>("reserve-v5") is Reserve v5) return Reserve.FromV5(v5);
        if (Helper.Data.ReadSaveData<Reserve>("reserve-v4") is Reserve v4) return Reserve.FromV4(v4);
        if (Helper.Data.ReadSaveData<Reserve>("reserve-v3") is Reserve v3) return Reserve.FromV3(v3);
        if (Helper.Data.ReadSaveData<Reserve>("reserve-v2") is Reserve v2) return Reserve.Upgrade(v2);
        return Reserve.Migrate(Helper.Data.ReadSaveData<Animal>("tiger-v1"));
    }

    private void Discovery(int id)
    {
        if (state.Animals.Find(a=>a.Id==id) is not Animal found || found.Map!=Here) return;
        selected=id;
        trail.Clear();
        if (config.AutoTrackOnDiscovery) trail.Begin(found,Here,config.TrackSeconds,Environment.TickCount64);
        if (config.DiscoveryAlerts) Say("found");
    }

    private void RequestState() => Helper.Multiplayer.SendMessage(8,"hello-v8",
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
            if (e.Type == "hello-v8") { Sync(); return; }
            ReceiveCommand(e);
            return;
        }
        if (e.FromPlayerID != Game1.MasterPlayer.UniqueMultiplayerID) return;
        if (e.Type=="result-v8") { ReceiveResult(e.ReadAs<Reply>()); return; }
        if (e.Type=="found-v8") { Discovery(e.ReadAs<int>()); return; }
        if (e.Type=="notice-v8") { Say(e.ReadAs<string>()); return; }
        if (e.Type == "movement-v8")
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
