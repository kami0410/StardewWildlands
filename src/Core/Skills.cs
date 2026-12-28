namespace Wildlands.Core;

public readonly record struct Strike(int Bonus, int StunMs, int Radius, int Restore, bool Critical);

public static class Skills
{
    public static Strike Plan(Animal a, bool combo, bool rally, int roll)
    {
        int power = a.Rank * 2 + a.Kind().Power + (a.Star ? 2 : 0) + (rally ? 3 : 0);
        if (combo) power += a.SpeciesId=="wolf" ? 8 : 3;
        bool crit=a.SpeciesId=="leopard" && roll < 35 + a.Rank * 5;
        return a.SpeciesId switch
        {
            "tiger" => new(power,750,2,0,false),
            "leopard" when crit => new(power*2+8,0,0,0,true),
            "snow" => new(power,400,0,4,false),
            "bear" => new(power,1200,1,0,false),
            "fox" => new(power,350,0,0,false),
            "lynx" => new(power+3,550,0,0,false),
            "manul" => new(power,650,1,0,false),
            _ => new(power,0,0,0,false)
        };
    }

    public static bool CanExplore(Animal a) => a.Following && a.Adult && !a.Waiting &&
        a.Fullness>=20 && a.Energy>=5 && a.Role!=MineRole.StayClose && a.Playing==null;
    public static int Stride(string id) => id is "cheetah" or "tiger" or "leopard" or "lynx" ? 2 : 1;
}
