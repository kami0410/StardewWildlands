using StardewModdingAPI;

namespace StardewWildlands;

// Optional proxy. No assembly from Generic Mod Config Menu is bundled.
public interface IWildlandsSettings
{
    void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly=false);
    void AddSectionTitle(IManifest mod, Func<string> text, Func<string>? tooltip=null);
    void AddBoolOption(IManifest mod,Func<bool> getValue,Action<bool> setValue,Func<string> name,
        Func<string>? tooltip=null,string? fieldId=null);
    void AddKeybind(IManifest mod,Func<SButton> getValue,Action<SButton> setValue,Func<string> name,
        Func<string>? tooltip=null,string? fieldId=null);
    void AddNumberOption(IManifest mod,Func<int> getValue,Action<int> setValue,Func<string> name,
        Func<string>? tooltip=null,int? min=null,int? max=null,int? interval=null,
        Func<int,string>? formatValue=null,string? fieldId=null);
    void AddNumberOption(IManifest mod,Func<float> getValue,Action<float> setValue,Func<string> name,
        Func<string>? tooltip=null,float? min=null,float? max=null,float? interval=null,
        Func<float,string>? formatValue=null,string? fieldId=null);
}

public sealed partial class ModEntry
{
    private void RegisterSettings()
    {
        const string id="spacechase0.GenericModConfigMenu";
        if (!Helper.ModRegistry.IsLoaded(id)) return;
        var api=Helper.ModRegistry.GetApi<IWildlandsSettings>(id);
        if (api==null) return;
        var m=ModManifest;
        api.Register(m,()=> { config=new(); trail.Clear(); },()=>
        {
            config.Normalize();
            trail.Clear();
            Helper.WriteConfig(config);
        });
        Func<string> Text(string key) => ()=>Tr("settings."+key);
        void Toggle(string key,Func<bool> get,Action<bool> set) =>
            api.AddBoolOption(m,get,set,Text(key),Text(key+".help"),key);
        api.AddSectionTitle(m,Text("access"));
        api.AddKeybind(m,()=>config.GuideButton,v=>config.GuideButton=v,
            Text("guide"),Text("guide.help"),"guide");
        Toggle("paw",()=>config.ShowPaw,v=>config.ShowPaw=v);
        Toggle("direct",()=>config.DirectInteraction,v=>config.DirectInteraction=v);
        Toggle("quick",()=>config.QuickCare,v=>config.QuickCare=v);
        api.AddNumberOption(m,()=>config.GuideScale,v=>config.GuideScale=v,Text("scale"),
            null,.75f,2.5f,.05f,v=>v.ToString("0.00")+"×","scale");
        api.AddSectionTitle(m,Text("tracking"));
        Toggle("alerts",()=>config.DiscoveryAlerts,v=>config.DiscoveryAlerts=v);
        Toggle("auto",()=>config.AutoTrackOnDiscovery,v=>config.AutoTrackOnDiscovery=v);
        api.AddNumberOption(m,()=>config.TrackSeconds,v=>config.TrackSeconds=v,Text("seconds"),
            Text("seconds.help"),0,60,5,null,"seconds");
        api.AddSectionTitle(m,Text("voice"));
        api.AddNumberOption(m,()=>config.CallVolume,v=>config.CallVolume=v,Text("volume"),
            Text("volume.help"),0,100,5,v=>v+"%","volume");
        api.AddNumberOption(m,()=>config.CallInterval,v=>config.CallInterval=v,Text("interval"),
            Text("interval.help"),20,180,5,null,"interval");
        api.AddSectionTitle(m,Text("position"));
        api.AddNumberOption(m,()=>config.PawX,v=>config.PawX=v,Text("x"),null,0,3840,1,null,"x");
        api.AddNumberOption(m,()=>config.PawY,v=>config.PawY=v,Text("y"),null,0,2160,1,null,"y");
        api.AddSectionTitle(m,Text("team"));
        Toggle("guard",()=>config.Guard,v=>config.Guard=v);
        Toggle("pickup",()=>config.AutoPickup,v=>config.AutoPickup=v);
    }
}
