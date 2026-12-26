using StardewModdingAPI;

namespace StardewWildlands;

public sealed class ModConfig
{
    public bool AutoPickup { get; set; } = true;
    public SButton GuideButton { get; set; } = SButton.F5;
    public bool ShowPaw { get; set; }
    public bool DiscoveryAlerts { get; set; }
    // The old Tracks flag was true even in untouched installs. Never turn it into an opt-in.
    public bool AutoTrackOnDiscovery { get; set; }
    public int TrackSeconds { get; set; } = 20;
    public float GuideScale { get; set; } = 1.75f;
    public bool Guard { get; set; } = true;
    public bool DirectInteraction { get; set; } = true;
    public bool QuickCare { get; set; } = true;
    public int CallVolume { get; set; } = 35;
    public int CallInterval { get; set; } = 45;
    public int PawX { get; set; } = 16;
    public int PawY { get; set; } = 144;

    public void Normalize()
    {
        CallVolume=Math.Clamp(CallVolume,0,100);
        CallInterval=Math.Clamp(CallInterval,20,180);
        TrackSeconds=Math.Clamp(TrackSeconds,0,60);
        GuideScale=float.IsFinite(GuideScale) ? Math.Clamp(GuideScale,.75f,2.5f) : 1.75f;
        if (!Enum.IsDefined(GuideButton) || GuideButton is SButton.MouseLeft or SButton.MouseRight ||
            GuideButton==SButton.None && !ShowPaw)
            GuideButton=SButton.F5;
    }
}
