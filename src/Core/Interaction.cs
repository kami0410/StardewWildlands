namespace Wildlands.Core;

public enum Interaction { None, Guide, Feed, Pet, Meet, Respond, Accept }

public static class CompanionClick
{
    // Inverse of the 80 x 64 draw transform, with the feet at (40,54).
    public static int Pixel(float dx,float dy,float scale,bool flipped)
    {
        if (scale<=0) return -1;
        int x=(int)MathF.Floor(dx/scale+40), y=(int)MathF.Floor(dy/scale+54);
        if (x<0 || x>=80 || y<0 || y>=64) return -1;
        return y*80+(flipped ? 79-x : x);
    }

    public static Interaction Resolve(Animal a,string map,Tile farmer,bool den,bool quick,bool fish,
        bool emptyOrTool,int day)
    {
        if (den)
            return a.Settled && map=="Farm" && a.Anchor.Distance(farmer)<=2
                ? Interaction.Guide : Interaction.None;
        if (a.Waiting || a.Map!=map) return Interaction.None;
        int distance=a.Position.Distance(farmer);
        if (quick && a.Visit!=null && distance<=5) return Interaction.Respond;
        if (quick && !a.Tame && distance<=5)
        {
            if (a.Welcoming) return distance<=4 ? Interaction.Accept : Interaction.Guide;
            if (emptyOrTool) return Interaction.Meet;
        }
        if (quick && fish && distance<=3)
            return a.LastFed==day ? Interaction.Guide : Interaction.Feed;
        if (distance>2) return Interaction.None;
        if (quick && !fish && emptyOrTool && a.Tame && a.PetDay!=day) return Interaction.Pet;
        return Interaction.Guide;
    }
}
