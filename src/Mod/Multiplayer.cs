using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry
{
    private sealed class Request
    {
        public long Number { get; set; }
        public int Day { get; set; }
        public int Id { get; set; }
        public Command Action { get; set; }
        public string Name { get; set; } = "";
        public string Map { get; set; } = "";
        public long Meeting { get; set; }
        public int Stage { get; set; }
        public int Slot { get; set; }
        public string? Item { get; set; }
        public int Quality { get; set; }
        public int Count { get; set; }
        public Tile Target { get; set; }
        public bool Following { get; set; }
        public MineRole Role { get; set; }
    }

    private sealed class Reply
    {
        public long Number { get; set; }
        public string Message { get; set; } = "retry";
        public int Cost { get; set; }
    }

    private readonly Dictionary<long,long> requests=new();
    private readonly Dictionary<long,int> focus=new();
    private long sequence, sentAt;
    private Request? pending;
    private StardewValley.Object? held;

    private void ClearPeers()
    {
        requests.Clear();
        focus.Clear();
        pending=null;
        held=null;
    }

    private void SendTo<T>(long id,string tag,T data) where T:notnull =>
        Helper.Multiplayer.SendMessage(data,tag,new[]{ModManifest.UniqueID},new[]{id});

    private void SelectTarget(int id)
    {
        if (selected==id) return;
        trail.Clear();
        selected=id;
        if (!Context.IsMainPlayer) SendTo(Game1.MasterPlayer.UniqueMultiplayerID,"focus-v8",id);
    }

    private static bool UsesItem(Command action) => action is Command.Improve or Command.Feed
        or Command.Lodge or Command.Tower or Command.Pool;

    private void Submit(Command action,Animal a,string name)
    {
        var farmer=Game1.player;
        var item=farmer.ActiveObject;
        if (Context.IsMainPlayer)
        {
            var message=Apply(farmer,action,a,name,out int cost);
            if (cost>0) SpendItem(farmer,item!,cost);
            state.UpdateJournal();
            Sync();
            if (action!=Command.Role) Say(message);
            return;
        }
        if (pending!=null) { Say("request"); return; }
        held=UsesItem(action) ? item : null;
        pending=new Request
        {
            Id=a.Id, Meeting=a.MeetingNumber, Stage=a.Visit?.Stage??-1, Day=Today, Action=action, Name=name, Number=++sequence,
            Map=Here, Slot=farmer.CurrentToolIndex, Item=held?.QualifiedItemId,
            Quality=held?.Quality??0, Count=held?.Stack??0, Target=FacingTile(farmer),
            Following=a.Following, Role=a.Role
        };
        sentAt=Environment.TickCount64;
        SendTo(Game1.MasterPlayer.UniqueMultiplayerID,"command-v8",pending);
    }

    private void CheckPending()
    {
        if (pending==null || Environment.TickCount64-sentAt<8000) return;
        held=null;
        pending=null;
        if (Context.IsWorldReady && !Context.IsMainPlayer) { Say("retry"); RequestState(); }
    }

    private void ReceiveCommand(ModMessageReceivedEventArgs e)
    {
        if (e.Type is not ("command-v8" or "focus-v8")) return;
        var id=e.FromPlayerID;
        var who=Game1.getOnlineFarmers().FirstOrDefault(p=>p.UniqueMultiplayerID==id);
        if (id==0 || who==null || who==Game1.MasterPlayer) return;
        if (e.Type=="focus-v8")
        {
            var target=e.ReadAs<int>();
            if (state.Animals.Any(a=>a.Id==target)) focus[id]=target;
            return;
        }
        var q=e.ReadAs<Request>();
        if (q==null || q.Number<=requests.GetValueOrDefault(id)) return;
        requests[id]=q.Number;
        var answer=new Reply { Number=q.Number };
        var a=state.Animals.Find(t=>t.Id==q.Id);
        if (a!=null && CanApply(q,who,a))
        {
            answer.Message=Apply(who,q.Action,a,q.Name,out int cost);
            answer.Cost=cost;
            state.UpdateJournal();
            Sync();
        }
        SendTo(id,"result-v8",answer);
    }

    private static bool CanApply(Request q,Farmer who,Animal a)
    {
        if (!Enum.IsDefined(q.Action) || q.Name==null || q.Name.Length>12 || q.Day!=Today ||
            a.Day!=Today || Game1.eventUp || !Game1.shouldTimePass() || who.UsingTool ||
            who.currentLocation==null || q.Map!=who.currentLocation.NameOrUniqueName ||
            q.Action is Command.Meet or Command.Respond or Command.Accept or Command.Pass or Command.StopVisit &&
            !a.MatchesVisit(q.Meeting,q.Stage,q.Action==Command.Meet,q.Action==Command.StopVisit) ||
            q.Action==Command.Home && FacingTile(who)!=q.Target ||
            q.Action==Command.Follow && a.Following!=q.Following ||
            q.Action==Command.Role && a.Role!=q.Role) return false;
        if (!UsesItem(q.Action)) return true;
        var item=who.ActiveObject;
        return q.Slot==who.CurrentToolIndex && q.Item==item?.QualifiedItemId &&
            q.Count==(item?.Stack??0) && q.Quality==(item?.Quality??0);
    }

    private void ReceiveResult(Reply result)
    {
        var request=pending;
        if (request==null || result.Number!=request.Number) return;
        pending=null;
        var item=held;
        held=null;
        if (result.Cost>0)
        {
            // A farmhand owns their net inventory. Never spend a replacement stack or
            // debit twice if the host response is delivered more than once.
            if (item==null || !Game1.player.Items.Any(i=>ReferenceEquals(i,item)) ||
                item.QualifiedItemId!=request.Item || item.Stack!=request.Count ||
                item.Quality!=request.Quality || result.Cost>item.Stack)
            { Say("stackChanged"); return; }
            SpendItem(Game1.player,item,result.Cost);
        }
        if (request.Action!=Command.Role || result.Message=="retry") Say(result.Message);
    }
}
