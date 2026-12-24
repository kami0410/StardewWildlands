using StardewModdingAPI;

namespace StardewWildlands;

public sealed class ModConfig
{
    public SButton Atlas { get; set; } = SButton.O;
    public SButton Status { get; set; } = SButton.V;
    public SButton Feed { get; set; } = SButton.K;
    public SButton Home { get; set; } = SButton.H;
    public SButton Follow { get; set; } = SButton.F;
    public SButton Next { get; set; } = SButton.N;
    public SButton Pet { get; set; } = SButton.G;
    public SButton Improve { get; set; } = SButton.U;
    public SButton Breed { get; set; } = SButton.I;
    public SButton Hunt { get; set; } = SButton.Y;
    public bool Guard { get; set; } = true;
}
