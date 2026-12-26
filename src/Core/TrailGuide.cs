namespace Wildlands.Core;

// Local, transient feedback. Selecting an animal never implicitly enables tracking.
public sealed class TrailGuide
{
    private int target;
    private long end;

    public void Clear() => target=0;

    public void Begin(Animal animal,string location,int seconds,long now)
    {
        Clear();
        if (animal.Id<=0 || animal.Settled || animal.Waiting || animal.Map!=location || seconds<=0) return;
        target=animal.Id;
        end=now+Math.Min(60,seconds)*1000L;
    }

    public bool Active(Animal? animal,string location,long now) =>
        target!=0 && animal!=null && animal.Id==target && !animal.Settled && !animal.Waiting &&
        animal.Map==location && now<end;
}
