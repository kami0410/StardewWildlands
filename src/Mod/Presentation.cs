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
        foreach (var a in state.Animals.Where(a => a.Map == Here).OrderBy(a => a.Position.Y))
        {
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
            Sprite(frame,Row(a),pos,a.Adult ? 3.5f : 2.5f,a.FacingLeft && frame < 6);
            if (journal && a == Current) Sprite(3,60,pos-new Vector2(0,a.Adult ? 88 : 64),2);
        }
    }

    private string NameOf(Animal a) => string.IsNullOrEmpty(a.Nickname)
        ? Tr("name." + (1 + (a.Id-1)%Reserve.Limit)) : a.Nickname;

    private string MapLabel(Animal a) => Helper.Translation.Get("map." + a.Map).Default(Tr("map.Mine"));

    private void Journal(object? sender, RenderedHudEventArgs e)
    {
        if ((!journal && !sightings) || !Context.IsWorldReady || Game1.eventUp || Game1.activeClickableMenu != null) return;
        var sb = e.SpriteBatch;
        var font = Game1.smallFont;
        var ink = new Color(65,40,33);
        var cream = new Color(255,236,191);
        float scale = Math.Min(1f, Math.Min((Game1.uiViewport.Width-24)/440f,(Game1.uiViewport.Height-64)/426f));
        if (scale < .2f) return;
        Rectangle Box(int x,int y,int w,int h) => new(12+(int)(x*scale),48+(int)(y*scale),(int)(w*scale),(int)(h*scale));
        void Paint(int x,int y,int w,int h,Color c) => sb.Draw(Game1.staminaRect,Box(x,y,w,h),c);
        void Line(string text,int x,int y,Color color,int width=390)
        {
            var size = font.MeasureString(text);
            float zoom = scale*Math.Min(.95f,Math.Min(width/Math.Max(1f,size.X),28f/size.Y));
            sb.DrawString(font,text,new Vector2(12+x*scale,48+y*scale),color,0,Vector2.Zero,zoom,SpriteEffects.None,0);
        }
        void Meter(int y,string key,int value,Color color)
        {
            Line(Tr(key),24,y,ink,122);
            Paint(156,y+6,200,13, new Color(202,163,112));
            if (value > 0) Paint(156,y+6,2*value,13,color);
            Line(value.ToString(),365,y,ink,55);
        }
        int height = !sightings && Current == null ? 120 : 420;
        Paint(0,0,440,height,ink);
        Paint(4,4,432,height-8,new Color(207,129,58));
        Paint(9,9,422,height-18,cream);
        Paint(9,9,422,42,new Color(37,78,63));
        if (sightings)
        {
            Line($"{Tr("atlas")}    {config.Atlas}  ×",24,17,cream);
            var sheet = Helper.GameContent.Load<Texture2D>(Texture);
            int y = 56;
            foreach (var species in Species.All)
            {
                int count = state.Animals.Count(t => t.SpeciesId == species.Id);
                int start = species.Start / 100, end = species.End / 100;
                if (species == Species.Encounter(Here,Game1.timeOfDay)) Paint(12,y,416,48,new Color(243,204,134));
                sb.Draw(sheet,Box(15,y-1,64,50),Frame(0,species.ArtRow(true,false,Coat.Amber)),Color.White);
                Line($"{Tr("species."+species.Id)}  {count}    {Tr("map."+species.Habitat)}    {start:00}:00–{end:00}:00",84,y,ink,330);
                Line(Tr("special."+species.Id),84,y+23,new Color(104,71,43),330);
                y += 50;
            }
            return;
        }
        Line($"{Tr("guide")}   {(Current == null ? "" : NameOf(Current))}     {config.Next}  {Tr("next")}     {config.Status}  ×",24,17,cream);
        if (Current is not Animal a) { Line($"{config.Atlas}  {Tr("search")}",22,67,ink); return; }
        sb.Draw(Helper.GameContent.Load<Texture2D>(Texture),Box(16,55,120,96),Frame(0,Row(a)),Color.White);
        Line($"#{a.Id}  {Tr("species."+a.SpeciesId)}  {Tr(a.Female ? "female":"male")}   {Tr(a.Fur.ToString())}   {a.Age} {Tr("days")}",145,58,ink,270);
        Line($"{MapLabel(a)}  ({a.Position.X}, {a.Position.Y})  {Tr("ai."+a.Action)}",145,89,ink,270);
        Line($"{Tr("parents")} {a.Mother}/{a.Father}   W{a.White} G{a.Gold}   Lv.{a.Rank}  {Tr("trait."+a.Nature)}",145,120,ink,270);
        Meter(156,"trust",a.Trust,new Color(206,88,80));
        Meter(187,"full",a.Fullness,new Color(219,136,35));
        Meter(218,"energy",a.Energy,new Color(59,142,106));
        Line(a.Settled ? $"{Tr(a.Enclosed ? "pen":"den")} ({a.Anchor.X}, {a.Anchor.Y})   {a.Area}/25    {Tr("post")} {(a.Post?"+":"-")}    {Tr("bed")} {(a.Bedding?"+":"-")}" : Tr("wild"),24,252,ink);
        Line(a.Due > 0 ? $"{Tr("due")} {a.Due-a.Day}" :
            a.RestUntil > a.Day ? $"{Tr("rest")} {a.RestUntil-a.Day}" :
            a.LastFed == a.Day ? Tr("fedToday") : Tr("meal"),24,284,ink);
        Paint(22,319,396,2,new Color(195,134,73));
        Line($"{config.Feed} {Tr("feedKey")}    {config.Pet} {Tr("petKey")}    {config.Home} {Tr("den")}    {config.Follow} {Tr("followKey")}",24,332,ink);
        Line($"{config.Improve} {Tr("upgrade")}    {config.Breed} {Tr("pair")}    {config.Hunt} {Tr("huntKey")}",24,367,ink);
    }
}
