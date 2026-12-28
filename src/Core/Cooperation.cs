namespace Wildlands.Core;

public sealed partial class Animal
{
    // Zero always means the host for tame animals, including pre-v7 pets.
    // Keeper is the last caretaker and never grants control.
    public long Owner { get; set; }
    public bool Offered { get; set; }

    public bool OwnershipValid() => (Tame || Owner==0) && (!Offered || CanOffer());
    public bool CanOffer() => Visit==null && Tame && Settled && !Following && Due==0;
    public bool ManagedBy(long farmer) => Tame && Owner==farmer;

    public bool Offer(long farmer,bool offer)
    {
        if (!ManagedBy(farmer) || Offered==offer || !CanOffer()) return false;
        Offered=offer;
        return true;
    }

    public bool Adopt(long farmer)
    {
        if (!Offered || !CanOffer() || Owner==farmer) return false;
        Owner=farmer;
        Offered=false;
        return true;
    }
}

public sealed partial class Reserve
{
    public static Reserve FromV6(Reserve old)
    {
        if (old.Schema!=6 || old.Animals.Any(a=>a.Owner!=0 || a.Offered))
            throw new InvalidDataException("Unsupported v6 save");
        old.Schema=8;
        if (!old.Valid()) throw new InvalidDataException("Invalid v6 reserve");
        return old;
    }

    public void RecallTeam(long owner)
    {
        foreach (var a in Animals.Where(a=>a.Following && a.Owner==owner))
        {
            if (Hunter==a.Id) EndHunt();
            a.Recall();
        }
    }
}
