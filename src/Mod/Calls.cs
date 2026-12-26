using Microsoft.Xna.Framework.Audio;
using StardewModdingAPI;
using StardewValley;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry
{
    private CallGate calls=new();
    private readonly Dictionary<string,SoundEffect> voices=new();
    private readonly HashSet<string> unavailable=new();
    private SoundEffectInstance? playingCall;
    private bool CanHear => Context.IsWorldReady && config.CallVolume>0 &&
        Game1.options.soundVolumeLevel>0 && Game1.activeClickableMenu==null && !Game1.eventUp &&
        !Game1.fadeToBlack && Game1.shouldTimePass() && Game1.timeOfDay<2100;

    private void StopCall()
    {
        playingCall?.Dispose();
        playingCall=null;
    }

    private void ClearCalls()
    {
        StopCall();
        foreach (var sound in voices.Values) sound.Dispose();
        voices.Clear();
        unavailable.Clear();
        calls=new();
    }

    private void CheckCall(Animal animal,int frame)
    {
        string species=animal.SpeciesId;
        if (frame!=CallGate.Cue(species))
        {
            calls.Begin(animal.Id,species,frame,animationMs,0,config.CallInterval,false);
            return;
        }
        var screen=Game1.GlobalToLocal(Game1.viewport,Center(animal.Position));
        var listener=Player;
        int distance=listener.Distance(animal.Position);
        bool audible=animal.Performing && CanHear && !unavailable.Contains(species) &&
            screen.X>=0 && screen.Y>=0 && screen.X<Game1.viewport.Width && screen.Y<Game1.viewport.Height;
        if (!calls.Begin(animal.Id,species,frame,animationMs,distance,config.CallInterval,audible)) return;
        try
        {
            if (!voices.TryGetValue(species,out var sound))
            {
                using var input=File.OpenRead(Path.Combine(Helper.DirectoryPath,"assets","calls",species+".wav"));
                voices[species]=sound=SoundEffect.FromStream(input);
            }
            StopCall();
            playingCall=sound.CreateInstance();
            playingCall.Volume=CallGate.Gain(distance,config.CallVolume,Game1.options.soundVolumeLevel);
            playingCall.Pan=Math.Clamp((animal.Position.X-listener.X)*.06f,-.45f,.45f);
            playingCall.Pitch=animal.Adult ? 0 : .14f;
            playingCall.Play();
        }
        catch (Exception ex)
        {
            unavailable.Add(species);
            StopCall();
            Monitor.Log($"Unable to play {species} call. {ex.Message}",LogLevel.Warn);
        }
    }
}
