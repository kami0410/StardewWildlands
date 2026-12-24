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
    private static Rectangle Frame(int column, int row) => new(column*40,row*32,40,32);
    private void Draw(object? sender, RenderedWorldEventArgs e)
    {
        if (!Context.IsWorldReady || locked || Game1.eventUp || state.Animals.Count == 0) return;
        var sheet = Helper.GameContent.Load<Texture2D>(Texture);
        void Sprite(int column, int row, Vector2 pos, float size, bool flip = false)
        {
            e.SpriteBatch.Draw(sheet, Game1.GlobalToLocal(Game1.viewport, pos), Frame(column,row),
                Color.White, 0, new Vector2(20, 27), size,
                flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 1f);
        }
        if (Here == "Farm")
        {
            foreach (var den in state.Animals.Where(a => a.Settled).DistinctBy(a => a.Anchor))
            {
                Vector2 center = Center(den.Anchor);
                Sprite(5, 0, center, 3);
                if (den.Post) Sprite(0, 60, center+new Vector2(-42,-15), 4);
                if (den.Bedding) Sprite(1, 60, center+new Vector2(16,1), 3);
            }
        }
        if (Here == "Forest" && state.Quarry is Tile t) Sprite(2,60,Center(t),3);
        foreach (var a in state.Animals.Where(a => !a.Waiting && a.Map == Here).OrderBy(a => a.Position.Y))
        {
            if (a.OreMark is Tile ore && Dungeon(Game1.currentLocation) &&
                Game1.currentLocation.objects.TryGetValue(new Vector2(ore.X,ore.Y),out var rock) &&
                Expedition.OrePriority(rock.QualifiedItemId) > 0)
                Sprite(8,60,Center(ore)-new Vector2(0,35+(float)Math.Sin(Now/250)*4),2);
            var pos = Center(a.Position);
            int frame = a.Action == Activity.Sleep ? 4 : a.Action == Activity.Eat || Now%4000 < 180 ? 3 : 0;
            if (motion.TryGetValue(a.Id,out var move))
            {
                float progress = Math.Clamp((float)(Now-move.Time)/700,0,1);
                if (progress < 1)
                {
                    pos = Vector2.Lerp(Center(move.From), pos, progress);
                    int dy = a.Position.Y - move.From.Y;
                    frame = (dy == 0 ? 1 : dy > 0 ? 6 : 8) + (int)(progress*4)%2;
                }
            }
            Sprite(frame,Row(a),pos,Dungeon(Game1.currentLocation) ? (a.Adult ? 2.5f : 2f) : (a.Adult ? 3.5f : 2.5f),a.FacingLeft && frame < 6);
            if (a.Playing is Toy toy)
            {
                var toyPos = a.Carrying ? pos + new Vector2(a.FacingLeft ? -21 : 21,-16) : Center(a.Toss);
                Sprite(4+(int)toy,60,toyPos,2);
            }
            if (a == Current && Game1.activeClickableMenu is GuideMenu) Sprite(3,60,pos-new Vector2(0,a.Adult ? 88 : 64),2);
        }
    }

    private string NameOf(Animal a) => string.IsNullOrEmpty(a.Nickname)
        ? Tr("name." + (1 + (a.Id-1)%Reserve.Limit)) : a.Nickname;

    private string MapLabel(Animal a) => Helper.Translation.Get("map." + a.Map).Default(Tr("map.Mine"));

    private void DrawPaw(object? sender, RenderedHudEventArgs e)
    {
        if (!HudAvailable()) return;
        var b = e.SpriteBatch;
        var r = Paw;
        bool hover = r.Contains(Game1.getMousePosition(true));
        b.Draw(Game1.staminaRect,r,new Color(70,40,31));
        r.Inflate(-3,-3);
        b.Draw(Game1.staminaRect,r,hover ? new Color(234,161,66) : new Color(39,82,64));
        b.Draw(Helper.GameContent.Load<Texture2D>(Texture),r,new Rectangle(7*40+11,60*32+10,18,18),Color.White);
        if (hover) StardewValley.Menus.IClickableMenu.drawHoverText(b, Tr("guide"),Game1.smallFont);
    }
}
