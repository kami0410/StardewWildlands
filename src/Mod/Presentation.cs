using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry
{
    private readonly Dictionary<int,(Tile From,double Time)> motion = new();

    private void Animate(Animal a, string map, Tile from)
    {
        if (map != a.Map || from.Distance(a.Position) > 2) motion.Remove(a.Id);
        else if (from != a.Position) motion[a.Id] = (from, Now);
    }

    private static int Row(Animal a) => a.Kind().ArtRow(a.Adult,a.Female,a.Fur);
    private static Rectangle Frame(int column, int row) => new(column*80,row*64,80,64);
    private static Rectangle PawIcon => new(7*80+22,60*64+20,36,36);
    // Store IDs rather than Animal references: a network snapshot can replace the objects between frames.
    private readonly record struct HitSprite(int Id,bool Den,Vector2 Position,float Scale,bool Flip,Rectangle Frame,float Depth);
    private readonly List<HitSprite> visible=new();
    private readonly Dictionary<Rectangle,byte[]> masks=new();
    private Texture2D? maskSheet;

    private void Draw(object? sender, RenderedStepEventArgs e)
    {
        if (e.Step!=StardewValley.Mods.RenderSteps.World_Sorted) return;
        visible.Clear();
        if (!Context.IsWorldReady || locked || Game1.eventUp || state.Animals.Count==0) return;
        var sheet = Helper.GameContent.Load<Texture2D>(Texture);
        if (!ReferenceEquals(maskSheet,sheet)) { masks.Clear(); maskSheet=sheet; }
        void Sprite(int column, int row, Vector2 pos, float size, bool flip = false, float? ground = null,
            float opacity = 1f, int target=0, bool den=false)
        {
            Vector2 screen=Game1.GlobalToLocal(Game1.viewport,pos);
            if (screen.X < -160 || screen.X > Game1.viewport.Width+160 || screen.Y < -160 || screen.Y>Game1.viewport.Height+160) return;
            if (target!=0 && config.DirectInteraction)
                visible.Add(new(target,den,pos,size*.5f,flip,Frame(column,row),ground??pos.Y));
            e.SpriteBatch.Draw(sheet, screen, Frame(column,row),
                Color.White*opacity, 0, new Vector2(40, 54), size*.5f,
                flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, Math.Clamp(((ground??pos.Y)+20)/10000f,0.001f,0.999f));
        }
        if (Here == "Farm")
        {
            foreach (var den in state.Animals.Where(a => a.Settled).DistinctBy(a => a.Anchor))
            {
                Vector2 center = Center(den.Anchor);
                if (den.Lodge) Sprite(10,60,center,3.5f,target:den.Id,den:true);
                else Sprite(5,0,center,3,target:den.Id,den:true);
                if (den.Tower) Sprite(11,60,center+new Vector2(-56,-2),2.5f,target:den.Id,den:true);
                if (den.Pool) Sprite(12,60,center+new Vector2(54,9),2.5f,ground:center.Y-2,target:den.Id,den:true);
                if (den.Post) Sprite(0, 60, center+new Vector2(-35,9), 2.3f);
                if (den.Bedding) Sprite(1, 60, center+new Vector2(6,10), 2);
            }
        }
        if (resource is Tile find) Sprite(15,60,Center(find)-new Vector2(0,22),3,ground:Center(find).Y+46);
        if (danger is Tile alert) Sprite(16,60,Center(alert)-new Vector2(0,52),3,ground:Center(alert).Y+45);
        var selectedAnimal=Current;
        if (config.TrackSeconds>0 && selectedAnimal is Animal track && HudAvailable() &&
            trail.Active(track,Here,Environment.TickCount64))
        {
            for (int i=0;i<track.Trail.Count;i++)
                Sprite(14,60,Center(track.Trail[i]),1.6f,opacity:.22f+.1f*i);
            int steps=Player.Distance(track.Position);
            if (steps>4)
                for (int i=1;i<Math.Min(steps,6);i++)
                    Sprite(14,60,Vector2.Lerp(Center(Player),Center(track.Position),(float)i/steps),1.25f,opacity:.75f);
        }
        if (Here == "Forest" && state.Quarry is Tile t) Sprite(2,60,Center(t),3);
        foreach (var a in state.Animals.Where(a => !a.Waiting && a.Map == Here).OrderBy(a => a.Position.Y))
        {
            if (a.OreMark is Tile ore && Dungeon(Game1.currentLocation) &&
                Game1.currentLocation.objects.TryGetValue(new Vector2(ore.X,ore.Y),out var rock) &&
                Expedition.OrePriority(rock.QualifiedItemId) > 0)
                Sprite(8,60,Center(ore)-new Vector2(0,35+(float)Math.Sin(Now/250)*4),2,ground:Center(ore).Y+36);
            if (a.ChaseTime>0 && a.Action==Activity.Chase) Sprite(13,60,Center(a.Mouse),2);
            var pos = Center(a.Position);
            int beat=(int)(Now/175)+a.Id*3;
            int frame=a.Action switch
            {
                Activity.Sleep=>4,
                Activity.Groom or Activity.Eat=>20+beat%2,
                Activity.Cuddle or Activity.Social=>22+beat%2,
                Activity.Roll or Activity.Splash=>17+beat%3,
                Activity.Pounce=>14+beat%3,
                _=>(beat%24==0 ? 3 : 0)
            };
            if (motion.TryGetValue(a.Id,out var move))
            {
                float progress = Math.Clamp((float)(Now-move.Time)/700,0,1);
                if (progress < 1)
                {
                    // Follow each leg of a two-step turn instead of cutting through the corner.
                    if (a.LastStepFrom is Tile via && move.From!=via &&
                        move.From.Distance(via)==1 && via.Distance(a.Position)==1)
                        pos=progress<.5f ? Vector2.Lerp(Center(move.From),Center(via),progress*2)
                            : Vector2.Lerp(Center(via),pos,progress*2-1);
                    else pos = Vector2.Lerp(Center(move.From), pos, progress);
                    int dy = a.Position.Y - move.From.Y;
                    frame = a.Action switch
                    {
                        Activity.Pounce=>14+(int)(progress*3),
                        Activity.Chase or Activity.Guard or Activity.Hunt or Activity.Fetch or Activity.Retreat=>10+(int)(progress*4),
                        _ when move.From.Distance(a.Position)>1 =>10+(int)(progress*4),
                        _ when dy==0 => (int)(progress*4) switch { 0=>1, 2=>2, _=>0 },
                        _=>(dy > 0 ? 6 : 8) + (int)(progress*4)%2
                    };
                }
            }
            float ground=pos.Y;
            if (a.Action==Activity.Climb) pos=Center(a.Anchor)+new Vector2(-55,-51);
            if (a.Action==Activity.Splash) pos=Center(a.Anchor)+new Vector2(54,3);
            if (a.Action is Activity.Climb or Activity.Splash) ground=Center(a.Anchor).Y+14;
            float scale=Dungeon(Game1.currentLocation) ? (a.Adult ? 2.5f : 2f) : (a.Adult ? 4f : 2.65f);
            if (a.SpeciesId=="fox") scale*=.8f;
            if (a.SpeciesId=="bear") scale*=1.08f;
            Sprite(frame,Row(a),pos,scale,a.FacingLeft && (frame<6 || frame>=10),ground+1,target:a.Id);
            if (a.Star)
            {
                float glow=(float)Math.Sin(Now/300+a.Id);
                Sprite(15,60,pos+new Vector2(21,-scale*19-glow*5),1.7f,ground:ground+4);
                Sprite(15,60,pos+new Vector2(-10,-scale*10),.95f,ground:ground+3,opacity:.65f+.32f*glow);
            }
            if (effects.TryGetValue(a.Id,out var effect) && effect.End>Now)
            {
                var point=Game1.GlobalToLocal(Game1.viewport,pos)-new Vector2(36,scale*26+12);
                e.SpriteBatch.DrawString(Game1.smallFont,Tr(effect.Key),point+Vector2.One*2,Color.Black,0,Vector2.Zero,.85f,SpriteEffects.None,.998f);
                e.SpriteBatch.DrawString(Game1.smallFont,Tr(effect.Key),point,Color.Gold,0,Vector2.Zero,.85f,SpriteEffects.None,.999f);
            }
            if (a.Playing is Toy toy)
            {
                var toyPos = a.Carrying ? pos + new Vector2(a.FacingLeft ? -21 : 21,-16) : Center(a.Toss);
                Sprite(4+(int)toy,60,toyPos,2,ground:a.Carrying ? ground+3 : toyPos.Y);
            }
            if (a == selectedAnimal && Game1.activeClickableMenu is GuideMenu) Sprite(3,60,pos-new Vector2(0,a.Adult ? 88 : 64),2);
        }
    }

    private string NameOf(Animal a) => string.IsNullOrEmpty(a.Nickname)
        ? Tr("name." + (1 + (a.Id-1)%Reserve.Limit)) : a.Nickname;

    private string MapLabel(Animal a) => Helper.Translation.Get("map." + a.Map).Default(Tr("map.Mine"));

    private void DrawPaw(object? sender, RenderedHudEventArgs e)
    {
        if (!config.ShowPaw || !HudAvailable()) return;
        var b = e.SpriteBatch;
        var r = Paw;
        bool hover = r.Contains(Game1.getMousePosition(true));
        b.Draw(Game1.staminaRect,r,new Color(70,40,31));
        r.Inflate(-3,-3);
        b.Draw(Game1.staminaRect,r,hover ? new Color(234,161,66) : new Color(39,82,64));
        b.Draw(Helper.GameContent.Load<Texture2D>(Texture),r,PawIcon,Color.White);
        if (hover) StardewValley.Menus.IClickableMenu.drawHoverText(b, Tr("guide"),Game1.smallFont);
    }
}
