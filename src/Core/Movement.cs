namespace Wildlands.Core;

// Only used between complete snapshots. Reject gaps and invalid changes atomically.
public sealed class Movement
{
    public long Revision { get; set; }
    public List<Animal> Changed { get; set; } = new();
    public bool TryApply(Reserve old,out Reserve next)
    {
        next=old;
        if (Revision!=old.Revision+1 || Changed==null || Changed.Count>old.Animals.Count) return false;
        var animals=old.Animals.ToList();
        var ids=new HashSet<int>();
        foreach (var a in Changed)
        {
            if (a==null || !ids.Add(a.Id)) return false;
            int i=animals.FindIndex(t=>t.Id==a.Id);
            if (i<0 || a.SpeciesId!=animals[i].SpeciesId) return false;
            animals[i]=a;
        }
        var candidate=old.WithMovement(Revision,animals);
        if (!candidate.Valid()) return false;
        next=candidate;
        return true;
    }
}
public sealed partial class Reserve
{
    internal Reserve WithMovement(long revision,List<Animal> animals)
    {
        var copy=(Reserve)MemberwiseClone();
        copy.Animals=animals;
        copy.Revision=revision;
        return copy;
    }
}
