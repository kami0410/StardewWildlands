namespace Wildlands.Core;

// Each listener has one shared quiet period, even across maps. Check once
// as the displayed sprite crosses the cue, never once per render tick.
public sealed class CallGate
{
    private readonly Dictionary<int,int> previous=new();
    private readonly Dictionary<string,double> lastSpecies=new();
    private readonly Random chance;
    private double lastCall=double.NegativeInfinity;
    private double quietUntil=12000;

    public CallGate(Random? chance=null) => this.chance=chance ?? new Random();

    public void EnterMap(double now)
    {
        previous.Clear();
        quietUntil=now+12000;
    }

    public static int Cue(string species) => species switch
    {
        "tiger"=>26, "leopard"=>26, "snow"=>27, "lion"=>26, "jaguar"=>27,
        "cheetah"=>26, "cougar"=>26, "wolf"=>26, "bear"=>26, "fox"=>28,
        "lynx"=>26, "manul"=>28,
        _=>-1
    };

    public bool Begin(int id,string species,int frame,double now,int distance,int interval,bool audible)
    {
        if (frame is <24 or >31) { previous.Remove(id); return false; }
        int prior=previous.GetValueOrDefault(id);
        previous[id]=frame;
        if (frame!=Cue(species) || prior<24 || prior>=frame || !audible || distance>8 ||
            now<quietUntil || now-lastCall<Math.Clamp(interval,20,180)*1000 ||
            lastSpecies.TryGetValue(species,out double time) && now-time<120000 ||
            chance.Next(4)!=0) return false;
        lastSpecies[species]=lastCall=now;
        return true;
    }

    public static float Gain(int distance,int level,float gameVolume)
    {
        float fade=Math.Clamp((9-distance)/7f,0,1);
        return Math.Clamp(level,0,100)*.01f*Math.Clamp(gameVolume,0,1)*fade;
    }
}
