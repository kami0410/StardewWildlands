namespace Wildlands.Core;

public sealed partial class Animal
{
    public int Ritual { get; set; }
    public Tile InterestPoint { get; set; }

    public FieldProp? Keepsake() => !Settled || Following || Ritual==0 ? null : SpeciesId switch
    {
        "tiger"=>FieldProp.Feather, "bear"=>FieldProp.Berry, "fox"=>FieldProp.Cone,
        "jaguar" when !Pool=>FieldProp.Fish, _=>null
    };

    // Short sequences give the animal time to respond to a place or a friend.
    // They never compete with hunger, the player's team or a queued cuddle.
    public bool Imitate(Animal parent)
    {
        if (Adult || !Settled || Following || Visit!=null || Gesture>0 || ChaseTime>0 || Ritual>0 ||
            HabitTicks!=0 || Energy<15 || Fullness<35 || parent.Id<=0 ||
            (parent.Id!=Mother && parent.Id!=Father) || !parent.Performing ||
            parent.HabitTicks!=1 || parent.Map!=Map || parent.SpeciesId!=SpeciesId ||
            Position.Distance(parent.Position)>4) return false;
        HabitTicks=2;
        Action=Activity.Rest;
        FacingLeft=parent.FacingLeft;
        return true;
    }

    public bool FarmHabit(Tile player,long farmer,Animal? friend,Func<Tile,bool> free,
        Func<Tile,Surroundings> sense,Random rng)
    {
        if (!Settled || Following || Gesture>0 || Fullness<35 || Energy<15 || ChaseTime>0 ||
            Position.Distance(Anchor)>Kind().Radius || HabitTicks>0 && Ritual==0)
        { Ritual=0; return false; }
        bool Within(Tile t) => t.Distance(Anchor)<=Kind().Radius && free(t);
        bool familiar=ManagedBy(farmer) || Memory(farmer)?.Score>=2;
        if (Ritual==0)
        {
            if (rng.Next(Nature==Temperament.Active ? 14 : 21)!=0) return false;
            var nearby=Site(Within,sense,Position,3,Routine.For(SpeciesId).Likes);
            InterestPoint=nearby??Position;
            Ritual=5;
        }
        Ritual--;
        if (HabitTicks>0) HabitTicks--;
        void Approach(Tile goal,Activity job,int stop=0)
        {
            if (Position.Distance(goal)<=stop) { Action=Activity.Rest; return; }
            Action=job;
            Move(FindStep(goal,stop,Within));
        }
        void Watch()
        {
            Action=Activity.Rest;
            if (Ritual==2) HabitTicks=2;
        }
        switch (SpeciesId)
        {
            case "tiger":
                if (Ritual>2) { FacingLeft=InterestPoint.X<Position.X; Watch(); }
                else Approach(InterestPoint,Activity.Pounce);
                break;
            case "leopard":
                if (Tower && Position.Distance(Anchor)<=1) Action=Activity.Climb;
                else if (Ritual>1) Approach(Tower ? Anchor : InterestPoint,Activity.Roam);
                else Action=Activity.Groom;
                break;
            case "snow":
                Action=Activity.Sleep;
                if (Ritual==0) Energy=Math.Min(100,Energy+2);
                break;
            case "lion":
                var pride=friend?.Position??(familiar ? player : Anchor);
                if (Position.Distance(pride)>1) Approach(pride,Activity.Social,1);
                else Action=Activity.Cuddle;
                break;
            case "jaguar":
                if (Pool && Position.Distance(Anchor)<=1) Action=Activity.Splash;
                else if (Ritual>2) Approach(Pool ? Anchor : InterestPoint,Activity.Roam);
                else Watch();
                break;
            case "cheetah":
                var goal=Ritual>=2 ? InterestPoint : Anchor;
                Approach(goal,Activity.Chase);
                Approach(goal,Activity.Chase);
                break;
            case "cougar":
                if (Ritual>1) Approach(InterestPoint,Activity.Roam);
                else { FacingLeft=!FacingLeft; Watch(); }
                break;
            case "wolf":
                if (Ritual>2) Approach(friend?.Position??player,Activity.Social,1);
                else { FacingLeft=player.X<Position.X; Watch(); }
                break;
            case "bear":
                if (Ritual>1) Approach(InterestPoint,Activity.Roam);
                else Action=Activity.Eat;
                break;
            case "fox":
                Approach(Anchor,Activity.Carry);
                InterestPoint=Position;
                if (Ritual==1) Action=Activity.Roll;
                break;
            case "lynx":
                FacingLeft=Ritual>=3 ? InterestPoint.X<Position.X : player.X<Position.X;
                Watch();
                break;
            case "manul":
                if (!familiar && player.Distance(Position)<=3) Approach(Anchor,Activity.Return);
                else if (Ritual>=3) Action=Activity.Sleep;
                else Watch();
                break;
        }
        return true;
    }
}
