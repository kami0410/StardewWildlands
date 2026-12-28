using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using Wildlands.Core;

namespace StardewWildlands;

public sealed partial class ModEntry
{
    // Only the visible guide owns these controls. Hit boxes and drawing use the same UI scale.
    private sealed class GuideMenu : IClickableMenu
    {
        private readonly ModEntry mod;
        private readonly List<(Rectangle Bounds, Action Click)> targets = new();
        private const int Rows = 6;
        private int page, atlasPage, tab, focus = -1;
        private const int AtlasRows=4;
        private static int AtlasPages => (Species.All.Count+AtlasRows-1)/AtlasRows;
        private void TurnAtlas(int delta) => atlasPage=(atlasPage+delta+AtlasPages)%AtlasPages;
        private bool closed;
        private float scale;
        private int left, top;
        private static readonly Color Ink = new(67,39,33), Forest = new(36,78,62),
            Cream = new(255,239,199), Gold = new(247,185,88), Paper = new(241,210,157);
        private List<Animal> Animals => mod.state.Animals;
        private string T(string code) => mod.Tr(code);
        private Rectangle Box(int x,int y,int w,int h) =>
            new(left+(int)(x*scale),top+(int)(y*scale),(int)(w*scale),(int)(h*scale));

        public GuideMenu(ModEntry mod)
        {
            this.mod = mod;
            if (mod.Current is Animal first) Select(first);
            else tab = 1;
        }

        private void Select(Animal a)
        {
            mod.SelectTarget(a.Id);
            page = Animals.IndexOf(a) / Rows;
            tab = 0;
        }

        private void ChangePage(int delta)
        {
            int pages = Math.Max(1,(Animals.Count+Rows-1)/Rows);
            page = (page + delta + pages) % pages;
        }

        private void Close()
        {
            if (closed) return;
            closed = true;
            exitThisMenu(false);
        }

        private void ChangeRole(Animal a)
        {
            if (a.Following && a.ManagedBy(LocalOwner)) mod.Execute(Command.Role,a.Id);
        }

        private string Duty(Animal a)
        {
            if (a.Waiting) return T("ai.Waiting");
            if (!a.Adult) return T("cub");
            if (a.Role == MineRole.StayClose || (a.Role == MineRole.Guard && !mod.config.Guard))
                return T("job.StayClose");
            if (a.Fullness < 20) return T("hungry");
            if (a.Energy < (a.Role == MineRole.Guard ? a.WorkCost : 5)) return T("tired");
            if (a.Role == MineRole.Guard && a.Cooldown > 0) return T("cooldown");
            return T("job."+a.Role);
        }

        private void Run(Command action, int id)
        {
            if (closed || Game1.activeClickableMenu != this) return;
            Close();
            mod.Execute(action,id);
        }

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            if (closed) return;
            foreach (var hit in targets)
                if (hit.Bounds.Contains(x,y)) { hit.Click(); return; }
        }

        public override void receiveRightClick(int x, int y, bool playSound = true) => Close();
        public override void receiveScrollWheelAction(int direction)
        {
            if (tab == 0) ChangePage(direction < 0 ? 1 : -1);
            if (tab == 1) TurnAtlas(direction<0 ? 1 : -1);
        }

        public override void receiveGamePadButton(Buttons button)
        {
            if (button == Buttons.B) { Close(); return; }
            if (targets.Count == 0) return;
            if (button is Buttons.DPadDown or Buttons.DPadRight)
                focus = (focus+1)%targets.Count;
            else if (button is Buttons.DPadUp or Buttons.DPadLeft)
                focus = (Math.Max(0,focus)+targets.Count-1)%targets.Count;
            else if (button == Buttons.A && focus >= 0 && focus < targets.Count)
                targets[focus].Click();
        }

        public override void draw(SpriteBatch b)
        {
            if (closed || !Context.IsWorldReady) return;
            targets.Clear();
            int w = Game1.uiViewport.Width, h = Game1.uiViewport.Height;
            scale = Math.Min(Math.Clamp(mod.config.GuideScale,.75f,2.5f), Math.Min((w-16)/856f,(h-16)/600f));
            if (scale <= 0) return;
            left = (w-(int)(856*scale))/2;
            top = (h-(int)(600*scale))/2;
            var sheet = mod.Helper.GameContent.Load<Texture2D>(Texture);
            var mouse = Game1.getMousePosition(true);
            var font = Game1.smallFont;
            string? hint = null;
            void Fill(int x,int y,int width,int height,Color color) =>
                b.Draw(Game1.staminaRect,Box(x,y,width,height),color);
            void Label(string text,int x,int y,int width,Color color,bool center=false,int height=30)
            {
                Vector2 size = font.MeasureString(text);
                float factor = Math.Min(1f, Math.Min(width/Math.Max(1f,size.X),height/Math.Max(1f,size.Y)));
                var pos = new Vector2(left+(x+(center ? (width-size.X*factor)/2 : 0))*scale,
                    top+(y+(height-size.Y*factor)/2)*scale);
                b.DrawString(font,text,pos,color,0,Vector2.Zero,factor*scale,SpriteEffects.None,0);
            }
            void Button(int x,int y,int width,int height,string label,Action action,
                        bool active=false,string? help=null)
            {
                Rectangle bounds = Box(x,y,width,height);
                bool over = bounds.Contains(mouse) || targets.Count == focus;
                targets.Add((bounds,action));
                Fill(x,y,width,height,Ink);
                Fill(x+2,y+2,width-4,height-5,over ? Gold : active ? Forest : Paper);
                Label(label,x+8,y+1,width-16,active && !over ? Cream : Ink,true,height-5);
                if (over && help != null) hint = help;
            }
            void Meter(string key,int value,int y,Color color)
            {
                Label(T(key),478,y,104,Ink);
                Fill(586,y+9,158,12,Paper);
                Fill(586,y+9,158*value/100,12,color);
                Label(value.ToString(),754,y,56,Ink,true);
            }

            b.Draw(Game1.staminaRect,new Rectangle(0,0,w,h),Color.Black*.46f);
            Fill(0,0,856,600,Ink);
            Fill(4,4,848,592,new Color(185,104,51));
            Fill(10,10,836,580,Cream);
            Fill(10,10,836,72,Forest);
            b.Draw(sheet,Box(22,21,48,48),PawIcon,Color.White);
            Label(T("guide"),76,30,132,Cream);
            string[] tabs = { "roster", "atlasTab", "outing", "journal" };
            for (int i=0; i<tabs.Length; i++)
            {
                int index = i;
                Button(214+143*i,22,137,48,T(tabs[i]),() => { tab=index; focus=-1; },tab==i);
            }
            Button(790,22,42,48,"×",Close);
            if (tab == 1)
            {
                int y = 94;
                foreach (var s in Species.All.Skip(AtlasRows*atlasPage).Take(AtlasRows))
                {
                    var group = Animals.Where(a => a.SpeciesId == s.Id).ToList();
                    bool local = s == Species.Encounter(Here,Game1.timeOfDay);
                    Fill(24,y,808,96,local ? Gold : Paper);
                    double preview=(Now+170*s.Sheet)%3200;
                    int pose=Gait.HabitFrame(s.Id,2-(int)(preview/1000),preview%1000);
                    b.Draw(sheet,Box(26,y+9,96,77),Frame(pose,s.ArtRow(true,false,Coat.Amber)),Color.White);
                    Label(T("species."+s.Id),126,y+10,94,Ink);
                    Label(T("habit."+s.Id),222,y+10,113,Forest);
                    Label($"{T("map."+s.Habitat)}   {s.Start/100:00}:00–{s.End/100:00}:00",342,y+10,323,Ink);
                    Label(T("meet."+s.Id),126,y+47,545,Forest);
                    if (group.Count > 0) Button(682,y+23,141,46,$"{T("roster")}  {group.Count}",()=> Select(group[0]));
                    else Label(T("unseen"),682,y+30,141,Ink,true);
                    y+=102;
                }
                Button(24,508,68,40,"<",()=>TurnAtlas(-1));
                Label($"{atlasPage+1} / {AtlasPages}",100,514,84,Ink,true);
                Button(192,508,68,40,">",()=>TurnAtlas(1));
                Label(T(mod.config.TrackSeconds>0 ? "tracksHelp" : "tracksDisabled"),282,514,532,Forest);
                Label(T("atlasHelp"),32,552,790,Forest);
            }
            else if (tab == 2)
            {
                var team = Animals.Where(a => a.Following && a.Owner==LocalOwner).ToList();
                bool mining = OnExpedition;
                Label(mining ? T("mineTeam") : $"{T("destination")}   {T("map."+Reserve.Outing(Today))}",32,99,780,Forest);
                for (int i=0;i<Reserve.TeamSize;i++)
                {
                    int x=28+i*270;
                    Fill(x,148,260,220,Paper);
                    if (i >= team.Count)
                    {
                        Label(T("emptySlot"),x+10,204,240,Ink,true);
                        Button(x+26,288,208,52,T("roster"),()=>tab=0);
                        continue;
                    }
                    var member = team[i];
                    b.Draw(sheet,Box(x+4,154,108,86),Frame(0,Row(member)),Color.White);
                    if (!mining)
                        b.Draw(sheet,Box(x+64,183,62,50),Frame(4+(int)(member.Playing ?? (Toy)((Today+i)%3)),60),Color.White);
                    Label($"{T("energy")}  {member.Energy}",x+117,157,134,Ink);
                    Label($"{T("full")}  {member.Fullness}",x+117,183,134,Ink);
                    Label(mining ? Duty(member) : $"{T("bond")}  {member.Bond}/12",x+117,209,134,Forest);
                    var role = !mod.config.Guard && member.Role == MineRole.Guard ? MineRole.StayClose : member.Role;
                    var label = $"{T("duty")}  {T("job."+role)}";
                    Button(x+12,244,236,48,label,()=>ChangeRole(member),true,T("cycleHelp"));
                    Button(x+12,302,236,52,$"#{member.Id}  {mod.NameOf(member)}",()=>Select(member));
                }
                Label(T(mining?"mineHelp":"playHelp"),32,384,792,Ink);
                Label(T(mining?"oreHelp":"bonusHelp"),32,420,792,Forest);
                if (team.Count > 0)
                {
                    Button(36,476,385,66,T(mining?"rally":"play"),()=>Run(mining?Command.Rally:Command.Play,team[0].Id),true);
                    Button(436,476,385,66,T("recall"),()=>Run(Command.Recall,team[0].Id));
                }
                Label(hint ?? T(team.Count==0?"teamHelp":"cycleHelp"),32,550,792,Ink);
            }
            else if (tab == 3)
            {
                var buddy=mod.Current;
                Fill(24,98,808,153,Paper);
                if (buddy!=null)
                {
                    b.Draw(sheet,Box(30,106,134,107),Frame(22+(int)(Now/450)%2,Row(buddy)),Color.White);
                    Label(mod.NameOf(buddy)+(buddy.Star ? "  "+T("star") : ""),28,211,141,Ink,true);
                    Label(T("mood."+buddy.Feeling())+"    "+T("love")+" "+buddy.Affection+"/100    "+
                        T("meet.visits")+" "+(buddy.Memory(LocalOwner)?.Visits??0)+"    "+
                        T("meet.care")+" "+(buddy.Memory(LocalOwner)?.Care??0),178,109,629,Forest);
                    Label(T("skill."+buddy.SpeciesId)+"   "+T("special."+buddy.SpeciesId),178,142,638,Ink);
                    var owned=new[]{buddy.Lodge,buddy.Tower,buddy.Pool};
                    for (int i=0;i<3;i++)
                    {
                        var part=(Command)((int)Command.Lodge+i);
                        var text=T("build"+part);
                        b.Draw(sheet,Box(175+216*i,177,58,47),Frame(10+i,60),Color.White);
                        if (owned[i] || !buddy.ManagedBy(LocalOwner))
                            Label(owned[i] ? T("done")+text : text,231+216*i,188,145,Forest);
                        else Button(230+216*i,179,147,48,text,()=>Run(part,buddy.Id),false,T("cost"+part));
                    }
                }
                else Label(T("search"),44,153,758,Forest,true);
                bool replay=buddy!=null && buddy.CanRevisit && (buddy.ManagedBy(LocalOwner) || buddy.Visit!=null);
                if (replay && buddy!=null)
                {
                    if (buddy.Visit?.Party.Contains(LocalOwner)==true)
                    {
                        Button(587,253,113,41,T("meet.respond"),()=>Run(Command.Respond,buddy.Id),true);
                        Button(706,253,125,41,T("meet.leave"),()=>Run(Command.StopVisit,buddy.Id));
                    }
                    else Button(587,253,244,41,T(buddy.Visit==null ? "meet.again" : "meet.join"),
                        ()=>Run(Command.Meet,buddy.Id),true,mod.VisitLabel(buddy));
                }
                Label(hint ?? (buddy==null ? T("habitatHelp") : buddy.Visit!=null ? mod.VisitLabel(buddy) :
                    T("home."+buddy.SpeciesId)),30,256,replay ? 543 : 795,Ink);
                var earned=mod.state.Badges;
                Label(T("achievements")+"   "+earned.Count+" / 8",30,296,795,Forest);
                foreach (var badge in Enum.GetValues<Badge>())
                {
                    int n=(int)badge, x=26+n%2*407,y=334+n/2*49;
                    bool unlocked=earned.Contains(badge);
                    Fill(x,y,397,43,unlocked ? Forest : Paper);
                    b.Draw(sheet,Box(x+2,y-4,55,45),Frame(unlocked ? 15 : 14,60),Color.White*(unlocked ? 1f : .62f));
                    Label(T("badge."+badge),x+54,y+6,333,unlocked ? Cream : Ink);
                }
                Label(T(mod.state.StarFriend==0 ? "secret" : "memory"),30,540,794,Forest);
            }
            else if (mod.Current is Animal a)
            {
                int i=0;
                foreach (var member in Animals.Skip(page*Rows).Take(Rows))
                {
                    int y = 98 + i++*69;
                    bool current = a == member;
                    Button(24,y,266,64,"",()=>Select(member),current);
                    b.Draw(sheet,Box(28,y+3,72,57),Frame(0,Row(member)),Color.White);
                    var color = current && !Box(24,y,266,64).Contains(mouse) ? Cream : Ink;
                    Label($"#{member.Id}  {mod.NameOf(member)}",106,y+2,170,color);
                    Label(T(member.Offered ? "available" : member.ManagedBy(LocalOwner) ? (member.Following ? "inTeam" : "minePet") : "species."+member.SpeciesId),106,y+30,170,color);
                }
                Button(24,520,66,48,"<",()=>ChangePage(-1));
                Label($"{page+1} / {(Animals.Count+Rows-1)/Rows}",95,530,126,Ink,true);
                Button(224,520,66,48,">",()=>ChangePage(1));
                Fill(306,99,2,466,Paper);
                b.Draw(sheet,Box(331,a.CanOffer() ? 173 : 135,a.CanOffer() ? 108 : 134,a.CanOffer() ? 72 : 105),Frame(mod.StationaryFrame(a),Row(a)),Color.White);
                Label($"{mod.NameOf(a)}   {T("species."+a.SpeciesId)}   {T(a.Female?"female":"male")}   {a.Age} {T("days")}",326,94,485,Ink);
                Meter("trust",a.Welcoming ? 100 : a.Trust,135,new Color(209,90,68));
                Meter("full",a.Fullness,170,new Color(217,137,29));
                Meter("energy",a.Energy,205,new Color(59,142,106));
                Label($"{mod.MapLabel(a)}  ({a.Position.X}, {a.Position.Y})   {T(a.Performing ? "habit."+a.SpeciesId : "ai."+a.Action)}   {T("trait."+a.Nature)}",326,244,495,Forest);
                Label($"{T(a.CoatLabel())}   W{a.White} G{a.Gold}   {T("parents")} {a.Mother}/{a.Father}   Lv.{a.Rank}   {T("bond")} {a.Bond}/12",326,276,495,Ink);
                Label(!a.Tame ? mod.VisitLabel(a) : a.Settled ? $"{T(a.Enclosed?"pen":"den")} ({a.Anchor.X},{a.Anchor.Y})  {a.Area}/25   {T("post")} {(a.Post?"+":"-")}    {T("bed")} {(a.Bedding?"+":"-")}" : T(a.Tame?"readyHome":"wild"),326,308,495,Ink);
                Label(!a.Tame ? T("meet.visits")+" "+(a.Memory(LocalOwner)?.Visits??0)+"    "+T("meet.care")+" "+(a.Memory(LocalOwner)?.Care??0) : a.Due>0 ? $"{T("due")} {a.Due-a.Day}" : a.RestUntil>a.Day ? $"{T("rest")} {a.RestUntil-a.Day}" :
                    T(a.LastFed==a.Day?"fedToday":"meal"),326,340,495,Forest);
                void Do(Command c,int col,int row,string label,string help) =>
                    Button(326+126*col,384+64*row,119,56,T(label),()=>Run(c,a.Id),c==Command.Follow && a.Following,T(help));
                if (a.Tame)
                {
                    Do(Command.Pet,0,0,"petKey","noPet");
                    Do(Command.Feed,1,0,"feedKey","meal");
                }
                else
                {
                    bool participating=a.Visit?.Party.Contains(LocalOwner)==true;
                    var action=a.Welcoming ? Command.Accept : participating ? Command.Respond : Command.Meet;
                    string key=a.Welcoming ? "meet.accept" : participating ? "meet.respond" :
                        a.Visit==null ? "meet.start" : "meet.join";
                    Button(326,384,245,56,T(key),()=>Run(action,a.Id),true,mod.VisitLabel(a));
                    if (a.Welcoming && !a.Shared && a.Favorite()==LocalOwner)
                        Button(326,448,245,56,T("meet.pass"),()=>Run(Command.Pass,a.Id),false,T("meet.passHelp"));
                    else if (participating)
                        Button(326,448,245,56,T("meet.cancel"),()=>Run(Command.StopVisit,a.Id));
                    else if (!a.Welcoming && a.Visit==null)
                        Button(326,448,245,56,T("feedKey"),()=>Run(Command.Feed,a.Id),false,T("meal"));
                }
                if (!a.Settled && a.Map==Here && !a.Waiting && mod.config.TrackSeconds>0)
                {
                    bool tracking=mod.trail.Active(a,Here,Environment.TickCount64);
                    Button(578,384,245,56,T(tracking?"stopTracking":"startTracking"),()=>
                    {
                        if (tracking) mod.trail.Clear();
                        else mod.trail.Begin(a,Here,mod.config.TrackSeconds,Environment.TickCount64);
                        Close();
                    },tracking,T("trackingHelp"));
                }
                if (a.ManagedBy(LocalOwner) && !a.Offered)
                {
                    if (a.Settled)
                    {
                        Do(Command.Follow,2,0,a.Following?"leave":"join","teamHelp");
                        Do(Command.Name,3,0,"rename","nameError");
                        Do(Command.Improve,1,1,"upgrade","materials");
                        Do(Command.Breed,2,1,"pair","pairHelp");
                        Do(Command.Hunt,3,1,"huntKey","noHunt");
                    }
                    else Do(Command.Name,1,1,"rename","nameError");
                    Do(Command.Home,0,1,a.Settled?"move":"den","homeHelp");
                }
                Label(!a.Tame ? T("home."+a.SpeciesId) : T("mood."+a.Feeling())+"   "+T("love")+" "+a.Affection+"   "+T("skill."+a.SpeciesId)+(a.Star ? "   "+T("star") : ""),326,514,495,Forest);
                if (a.CanOffer() && (a.ManagedBy(LocalOwner) || a.Offered))
                {
                    var transfer=a.Owner!=LocalOwner ? Command.Adopt : a.Offered ? Command.Cancel : Command.Offer;
                    Button(323,133,147,40,T("give."+transfer),()=>Run(transfer,a.Id),a.Offered,T("giveHelp"));
                }
                var owner=a.Owner==0 ? Game1.MasterPlayer : Game1.getOnlineFarmers().FirstOrDefault(p=>p.UniqueMultiplayerID==a.Owner);
                string help=!a.Tame ? T(a.Welcoming ? "meet.priority" : "rosterHelp") : a.Offered ? T("offered") :
                    a.ManagedBy(LocalOwner) ? T("myPet") : T("belongs")+(owner?.Name ?? T("offline"));
                Label(hint ?? help,326,549,496,Ink);
            }
            else Label(T("search"),30,260,796,Ink,true);
            drawMouse(b);
        }
    }
}
