namespace Wildlands.Core;

public static class Gait
{
    public static bool Running(Activity action,int steps) =>
        steps>1 || action is Activity.Chase or Activity.Guard or Activity.Hunt or Activity.Fetch or Activity.Retreat or Activity.Pounce;

    public static int StepFrame(float progress,int vertical,bool run,bool pounce)
    {
        progress=Math.Clamp(progress,0,.99999f);
        if (pounce) return 14+(int)(progress*3);
        if (vertical!=0)
        {
            int start=vertical>0 ? 6 : 8;
            return (int)(progress*4) switch { 0=>start, 1=>start+34, 2=>start+1, _=>start+35 };
        }
        return run ? 10+(int)(progress*4) : 32+(int)(progress*8);
    }

    // Each beat ends at the next host tick. Long holds give weight to a
    // stretch or a howl. Short keys capture the fox's takeoff and landing.
    private static readonly Dictionary<string,int[]> Beats = new()
    {
        ["tiger"]   = new[] { 180,400,680, 310,610,810 },
        ["leopard"] = new[] { 230,410,790, 180,480,650 },
        ["snow"]    = new[] { 180,370,630, 370,710,870 },
        ["lion"]    = new[] { 210,450,710, 400,700,840 },
        ["jaguar"]  = new[] { 220,420,610, 140,330,550 },
        ["cheetah"] = new[] { 120,270,700, 330,530,790 },
        ["cougar"]  = new[] { 170,350,580, 430,650,830 },
        ["wolf"]    = new[] { 210,370,550, 410,720,890 },
        ["bear"]    = new[] { 260,510,680, 180,510,700 },
        ["fox"]     = new[] { 340,690,840, 110,240,480 },
        ["lynx"]    = new[] { 190,350,620, 260,490,800 },
        ["manul"]   = new[] { 180,410,730, 170,420,770 }
    };

    public static int HabitFrame(string species,int ticks,double elapsed)
    {
        if (ticks is not (1 or 2)) return 0;
        int half=2-ticks;
        var keys=Beats[species];
        int frame=0;
        while (frame<3 && elapsed>=keys[half*3+frame]) frame++;
        return 24+half*4+frame;
    }

    public static int IdleFrame(Animal a,double clock)
    {
        var profile=Routine.For(a.SpeciesId);
        double local=clock+a.Id*473.0;
        double breath=local%profile.BreathMs/profile.BreathMs;
        int beat=(int)(local/175);
        return a.Action switch
        {
            Activity.Sleep=>breath<.48 ? 46 : 4,
            Activity.Groom or Activity.Eat=>20+beat%2,
            Activity.Cuddle or Activity.Social=>22+beat%2,
            Activity.Roll or Activity.Splash=>17+Math.Abs(beat%4-2),
            Activity.Pounce=>14+beat%3,
            _ when local%4970<150=>3,
            _ when local%7230<200=>47,
            _ when breath<.35=>44,
            _ when breath>.75=>45,
            _=>0
        };
    }
}
