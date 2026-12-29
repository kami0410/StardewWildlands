namespace Wildlands.Core;

// Long-lived memories use farmer IDs. Zero denotes the farm owner, as in Owner.
public sealed class Acquaintance
{
    public long Farmer { get; set; }
    public int Visits { get; set; }
    public int LastVisit { get; set; } = -1;
    public int Care { get; set; }
    public int Score => Visits*5+Math.Min(Care,4);
}

public sealed class Encounter
{
    public long Started { get; set; }
    public List<long> Party { get; set; } = new();
    public Tile Origin { get; set; }
    public Tile Mark { get; set; }
    public Tile Previous { get; set; }
    public bool Waterside { get; set; }
    public int Stage { get; set; }
    public int Seconds { get; set; }
    public int Count { get; set; }
    public int Wait { get; set; }
}

public enum FieldProp { Feather, Leaf, Fish, Berry, Branch, Cone, Ripple, Flag, Nest, Spark, Heart, Acorn }

public sealed partial class Animal
{
    public List<Acquaintance> Friends { get; set; } = new();
    public Encounter? Visit { get; set; }
    public int FoodTrust { get; set; }
    public int Invitation { get; set; } = -1;
    public bool Shared { get; set; }
    public long MeetingNumber { get; set; }
    public bool CanRevisit => Tame && Settled && !Following && !Offered && !Waiting && Due==0;
    public bool Welcoming => !Tame && Invitation>=0;
    public Acquaintance? Memory(long id) => Friends.Find(f=>f.Farmer==id);
    public long? Favorite() => Friends.Where(f=>f.Visits>0).MaxBy(f=>f.Score)?.Farmer;
    public bool CanAccept(long id) => Welcoming && (Shared || Day-Invitation>=2 || Favorite()==id);
    public bool SleepingAtHome() => !Following && Visit==null && Ritual==0 && Action==Activity.Sleep && Position==Anchor;

    public bool MatchesVisit(long meeting,int stage,bool joining,bool leaving=false)
    {
        // Joining and leaving concern the whole encounter. Answers are valid
        // only for the exact revision of the cue the player saw.
        if ((joining || leaving) && Visit is Encounter v)
        {
            if (stage==-1) return joining && meeting==v.Started-1;
            return stage>=0 && meeting>=v.Started && meeting<=MeetingNumber;
        }
        return meeting==MeetingNumber && stage==(Visit?.Stage??-1);
    }

    public bool RelationsValid()
    {
        if (Friends is not { Count: <=64 } || Friends.Any(f=>f==null || f.Visits is <0 or >10000 ||
            f.Care is <0 or >10000 || f.LastVisit < -1 || f.LastVisit>Day || (f.Visits==0)!=(f.LastVisit<0)) ||
            Friends.Select(f=>f.Farmer).Distinct().Count()!=Friends.Count || MeetingNumber is <0 or long.MaxValue ||
            FoodTrust is <0 or >40 || Invitation < -1 || Invitation>Day || Shared && !Welcoming ||
            Invitation>=0 && (Trust!=99 || Favorite()==null)) return false;
        if (Visit is not Encounter v) return true;
        static bool Safe(Tile t) => t.X is >=0 and <100000 && t.Y is >=0 and <100000;
        return v.Started>=0 && v.Started<=MeetingNumber && (!Tame || CanRevisit) && !Welcoming &&
            v.Party is { Count: >0 and <=16 } && v.Party.Distinct().Count()==v.Party.Count &&
            v.Party.All(id=>Memory(id)?.LastVisit!=Day) && v.Stage is >=0 and <=6 && v.Seconds is >=0 and <=60 &&
            v.Wait is >=0 and <=60 && v.Count is >=0 and <=100 && Safe(v.Mark) && Safe(v.Origin) && Safe(v.Previous);
    }

    private Acquaintance? Remember(long id)
    {
        if (Memory(id) is Acquaintance old) return old;
        if (Friends.Count>=64) return null;
        var f=new Acquaintance { Farmer=id };
        Friends.Add(f);
        return f;
    }

    public void NoticeCare(long id)
    {
        if (!Welcoming && Remember(id) is Acquaintance f) f.Care=Math.Min(10000,f.Care+1);
    }

    public bool Accept(long id,Tile at)
    {
        if (!CanAccept(id) || at.Distance(Position)>4) return false;
        Trust=100;
        Owner=id;
        Invitation=-1;
        Shared=false;
        Action=Activity.Cuddle;
        HabitTicks=0;
        return true;
    }

    public bool Pass(long id)
    {
        if (!Welcoming || Shared || Favorite()!=id) return false;
        Shared=true;
        return true;
    }

    public void Leave(long id)
    {
        if (Visit is not Encounter v || !v.Party.Remove(id)) return;
        if (v.Party.Count==0) StopVisit();
        else { v.Wait=0; MeetingNumber++; }
    }

    public void StopVisit()
    {
        if (Visit==null) return;
        Visit=null;
        HabitTicks=0;
        Action=Activity.Rest;
        MeetingNumber++;
    }

    // Bounded flood fill. All props are cosmetic, never inserted into the map.
    private Tile? Site(Func<Tile,bool> free, Func<Tile,Surroundings> sense,Tile avoid,int reach,
        Surroundings likes=Surroundings.None)
    {
        var queue=new Queue<(Tile T,int N)>();
        var seen=new HashSet<Tile>{Position};
        queue.Enqueue((Position,0));
        Tile? best=null;
        int score=int.MinValue;
        while (queue.Count>0)
        {
            var (t,n)=queue.Dequeue();
            if (n==reach) continue;
            foreach (var next in t.Neighbors())
            {
                if (!seen.Add(next) || !free(next) || next.Distance(Anchor)>Kind().Radius+4) continue;
                queue.Enqueue((next,n+1));
                int value=next.Distance(Position)*3+Math.Min(5,next.Distance(avoid))*2+
                    (likes!=0 && (sense(next)&likes)!=0 ? 5 : 0);
                if (value>score) { best=next; score=value; }
            }
        }
        return best;
    }

    public string Meet(long id,Tile at,Func<Tile,bool> free,Func<Tile,Surroundings> sense)
    {
        if (Tame && !CanRevisit) return "meet.rest";
        if (Welcoming || Waiting || Position.Distance(at)>5) return "meet.near";
        if (Memory(id)?.LastVisit==Day) return "meet.tomorrow";
        if (Visit is Encounter current)
        {
            if (current.Party.Contains(id)) return "meet.active";
            if (current.Party.Count>=16 || Friends.Count+current.Party.Count>=64) return "meet.busy";
            current.Party.Add(id);
            return "meet.joined";
        }
        if (Friends.Count>=64 && Memory(id)==null) return "meet.busy";
        int radius=SpeciesId switch { "manul" or "fox" or "lion"=>1, "jaguar" or "tiger"=>2,
            "cheetah"=>5, _=>3 };
        var site=Site(free,sense,at,radius,Routine.For(SpeciesId).Likes);
        if (site==null && SpeciesId is not ("lynx" or "snow" or "manul")) return "meet.room";
        Ritual=0;
        ChaseTime=0;
        Gesture=0;
        MeetingNumber++;
        Visit=new Encounter { Started=MeetingNumber, Party=new(){id}, Origin=Position, Previous=at, Mark=site??Position };
        Action=Activity.Rest;
        HabitTicks=2;
        FacingLeft=at.X<Position.X;
        return "meet."+SpeciesId;
    }

    private string Finish()
    {
        var v=Visit!;
        foreach (long id in v.Party)
        {
            var f=Remember(id)!;
            f.LastVisit=Day;
            f.Visits=Math.Min(10000,f.Visits+1);
        }
        StopVisit();
        if (Tame)
        {
            Affection=Math.Min(100,Affection+6);
            Energy=Math.Min(100,Energy+5);
            HabitTicks=2;
            return "meet.replayed";
        }
        Trust=Math.Min(99,Trust+40);
        Affection=Math.Min(100,Affection+6);
        Fullness=Math.Min(100,Fullness+12);
        if (Trust==99) Invitation=Day;
        HabitTicks=2;
        return Welcoming ? "meet.invite" : "meet.good";
    }

    public FieldProp? Prop() => Visit is not Encounter v ? null : SpeciesId switch
    {
        "tiger"=>FieldProp.Feather, "bear"=>FieldProp.Berry, "cougar"=>FieldProp.Branch,
        "fox"=>v.Stage==0 ? FieldProp.Cone : FieldProp.Acorn, "manul"=>FieldProp.Fish,
        "jaguar"=>v.Stage==1 ? FieldProp.Spark : v.Waterside ? FieldProp.Ripple : FieldProp.Fish,
        "cheetah"=>FieldProp.Flag, "lion"=>FieldProp.Nest,
        "wolf"=>FieldProp.Leaf, "leopard" when v.Stage==1=>FieldProp.Leaf,
        _=>null
    };

    public string StepHint() => Visit is not Encounter v ? "meet."+SpeciesId :
        v.Stage==0 ? SpeciesId=="jaguar" && !v.Waterside ? "meet.lure" : "meet."+SpeciesId :
        "step."+SpeciesId+v.Stage;

    // A right-click is only accepted for the current step. No item is taken.
    public string Respond(long id,Tile at,Func<Tile,bool> free,Func<Tile,Surroundings> sense)
    {
        if (Visit is not Encounter v || !v.Party.Contains(id)) return "meet.near";
        int range=at.Distance(Position), gap=at.Distance(v.Mark);
        switch (SpeciesId)
        {
            case "cougar" when gap<=2:
                if (v.Stage==1) return Finish();
                var other=Site(free,sense,v.Mark,3);
                if (other==null || other==v.Mark) return Finish();
                v.Mark=other.Value;
                break;
            case "fox" when v.Stage==0 && gap<=2:
                Action=Activity.Roll;
                break;
            case "fox" when v.Stage==1 && range<=2 && v.Wait>=1:
            case "lynx" when v.Stage==1 && range<=2:
            case "leopard" when v.Stage==1 && range<=3 && v.Count==1:
            case "lion" when v.Stage==1 && gap<=1 && range<=2:
            case "jaguar" when v.Stage==1 && gap<=3:
            case "bear" when v.Stage==2 && range<=2:
                return Finish();
            case "leopard" when v.Stage==1 && range<=3:
                v.Count++;
                MeetingNumber++;
                v.Mark=Site(free,sense,v.Origin,4,Surroundings.Tree)??Position;
                v.Stage=0;
                v.Wait=0;
                return StepHint();
            default: return StepHint();
        }
        v.Stage++;
        MeetingNumber++;
        v.Wait=0;
        return StepHint();
    }

    // One step per unpaused host second. Participants have already been filtered
    // by the host for map, range and connection. The leader controls quiet tasks.
    public string? Observe(IReadOnlyDictionary<long,Tile> farmers,Func<Tile,bool> free,
        Func<Tile,Surroundings> sense)
    {
        if (Visit is not Encounter v) return null;
        foreach (var id in v.Party.ToArray())
            if (!farmers.TryGetValue(id,out var spot) || spot.Distance(Position)>12) Leave(id);
        if (Visit==null) return "meet.ended";
        if (++v.Seconds>=60) { StopVisit(); return "meet.ended"; }
        var p=farmers[v.Party[0]];
        int distance=p.Distance(Position);
        bool still=p==v.Previous;
        v.Previous=p;
        int gap=v.Party.Min(id=>farmers[id].Distance(v.Mark));
        int stage=v.Stage;
        v.Wait++;
        Action=Activity.Rest;
        if (HabitTicks>0) HabitTicks--;
        bool Allowed(Tile t)=>free(t) && !farmers.Values.Contains(t) && t.Distance(Anchor)<=Kind().Radius+4;
        bool Walk(Tile dest,Activity action,int stop=0,int speed=1)
        {
            for (int i=0;i<speed && Position.Distance(dest)>stop;i++)
            {
                var step=FindStep(dest,stop,Allowed);
                if (step==Position) break;
                Action=action;
                Move(step);
            }
            return Position.Distance(dest)<=stop;
        }
        if (distance>0) FacingLeft=p.X<Position.X;
        if (SpeciesId is "tiger" or "jaguar" or "bear" or "manul") FacingLeft=v.Mark.X<Position.X;
        switch (SpeciesId)
        {
            case "tiger":
                // The farmer takes the far side of the quarry while the tiger closes in.
                var prey=v.Mark;
                bool flank=v.Party.Any(id=>{
                    Tile t=farmers[id];
                    return t.Distance(prey)<=2 && (t.X-prey.X)*(v.Origin.X-prey.X)+(t.Y-prey.Y)*(v.Origin.Y-prey.Y)<=0;
                });
                if (flank && Walk(prey,Activity.Pounce,1,2)) return Finish();
                if (flank && Position.Distance(prey)<=2 && v.Wait>=3) return Finish();
                break;
            case "leopard":
                if (v.Stage==0 && (Walk(v.Mark,Activity.Roam) || v.Wait>=5))
                { v.Stage=1; v.Mark=Position; HabitTicks=2; }
                break;
            case "snow":
                Action=Activity.Sleep;
                if (!still || distance is <1 or >2) v.Wait=0;
                if (v.Wait>=(Nature==Temperament.Shy ? 6 : 4)) return Finish();
                break;
            case "lion":
                if (gap<=1 && v.Stage==0 && v.Wait>=2) { v.Stage=1; HabitTicks=2; }
                break;
            case "jaguar":
                if (v.Stage==0 && v.Wait>=3) { v.Stage=1; HabitTicks=2; }
                else if (v.Stage==1 && v.Wait>=4) v.Stage=0;
                break;
            case "cheetah":
                if (v.Stage==0)
                {
                    Walk(v.Mark,Activity.Chase,1,2);
                    if (gap<=1) { v.Stage=1; v.Mark=v.Origin; }
                }
                else
                {
                    Walk(v.Origin,Activity.Chase,1,2);
                    if (gap<=1 && v.Wait<=9) return Finish();
                    if (v.Wait>9) { v.Stage=0; v.Mark=Site(free,sense,p,5)??v.Origin; }
                }
                break;
            case "cougar":
                if (v.Stage==1) Walk(v.Mark,Activity.Roam,1);
                break;
            case "wolf":
                if (v.Stage==0 && distance<=4 && (Walk(v.Mark,Activity.Roam) || v.Wait>=6))
                { v.Stage=1; HabitTicks=2; }
                else if (v.Stage==1 && v.Party.Any(id=>farmers[id].Distance(Position)<=1))
                {
                    if (++v.Count>=3) return Finish();
                    v.Stage=0;
                    v.Mark=Site(free,sense,p,3)??v.Origin;
                }
                break;
            case "bear":
                if (v.Stage<2 && gap<=1)
                {
                    v.Stage++;
                    v.Mark=v.Stage==2 ? Position : Site(free,sense,v.Mark,4,Surroundings.Tree)??v.Origin;
                }
                if (v.Stage==2) HabitTicks=v.Wait%5==0 ? 2 : HabitTicks;
                break;
            case "fox":
                if (v.Stage==1)
                {
                    Walk(p,Activity.Approach,1);
                    v.Mark=p;
                }
                break;
            case "lynx":
                if (v.Stage==0)
                {
                    if (distance is <3 or >5 || !still) v.Wait=0;
                    if (distance is >=3 and <=5 && v.Wait>=(Nature==Temperament.Curious ? 1 : 2))
                    { v.Stage=1; HabitTicks=2; }
                }
                else Walk(p,Activity.Approach,1);
                break;
            case "manul":
                if (v.Party.Any(id=>farmers[id].Distance(Position)<4)) { v.Wait=0; v.Stage=0; }
                else if (v.Stage==0 && v.Wait>=2) { v.Stage=1; HabitTicks=2; }
                else if (v.Stage==1 && v.Wait>=3) { Action=Activity.Eat; return Finish(); }
                break;
        }
        if (stage!=v.Stage)
        {
            v.Wait=0;
            MeetingNumber++;
        }
        return null;
    }
}

public sealed partial class Reserve
{
    public static Reserve FromV7(Reserve old)
    {
        if (old.Schema!=7) throw new InvalidDataException("Unsupported v7 reserve");
        old.Schema=8;
        if (!old.Valid()) throw new InvalidDataException("Invalid v7 reserve");
        return old;
    }
}
