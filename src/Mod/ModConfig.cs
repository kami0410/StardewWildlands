using StardewModdingAPI;

namespace StardewWildlands;

public sealed class ModConfig
{
    public SButton Status { get; set; } = SButton.V;
    public SButton Feed { get; set; } = SButton.K;
    public SButton Home { get; set; } = SButton.H;
    public SButton Follow { get; set; } = SButton.F;
}
