namespace StardewWildlands;

public sealed class ModConfig
{
    public bool AutoPickup { get; set; } = true;
    public bool Tracks { get; set; } = true;
    public float GuideScale { get; set; } = 1.75f;
    public bool Guard { get; set; } = true;
    public bool DirectInteraction { get; set; } = true;
    public int PawX { get; set; } = 16;
    public int PawY { get; set; } = 144;
}
