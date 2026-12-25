"""Compile original indexed pixel frames. Requires Pillow only to regenerate art."""
from PIL import Image, ImageDraw
from pathlib import Path

palette = dict(zip("#brouywcgG", ("30202e","613336","ab4930","e67b31","ffae42",
                              "ffda7a","fff4d5","d99c72","538649","a7c853")))
sheet = Image.new("RGBA", (960,2720))
head = """
..###.........###..
.#bbb##..####obb#..
.#bwbro##oouobwb#..
.#brooou##uoooob#..
..#o#uuu##uuuuo#...
..#oo#uu##uuu#o#...
.#u#ouuwuuuwuo#u#..
.#uoo##uuuuu##ou#..
.#ruw##wuuuw##wu#..
#o#ow##wuuuW##wo##.
.#uwwwwwwbbwwwww#..
#o#wwwcwbbbwcwwwu#.
.#rwwwwwc#cwwwww#..
..##cwwbwwwbwc##...
....##cwwwww##.....
......######.......
""".replace('W','w')
body = """
....################...
..##uu#uu##uu#uu##uu##.
.#ouu##uu##uu##uu#uuuo#
.#ouu#uuu#uouu#uuuuooo#
#o#ouuuuuouuuuuuoo#ooo#
#ou##ouoouo##ouoo##oor#
#oouuouuouuo#uoooooorb#
#r#ooooooorooooor#oorb#
.#o##oorccwwwwcroooor#.
.#rooorccwwwwwwcroor#..
..#rorb#########brr#...
...###...........##....
"""
paw = """
#ooo#
#r#o#
.#oo#
.#oww#
.#www#
..###.
"""
def stamp(x,y,grid):
    for j,row in enumerate(grid.strip().splitlines()):
        for i,key in enumerate(row):
            if key != '.':
                draw.point((x+i,y+j),fill='#'+palette[key])
def stroke(points,k,width=1):
    draw.line(points,fill='#'+palette[k],width=width,joint='curve')
def oval(box,k):
    draw.ellipse(box,fill='#'+palette[k])
original = palette.copy()
for row in range(8):
  palette = original.copy()
  colors = ["613336 ab4930 e67b31 ffae42 ffda7a d99c72",
            "555476 8886a0 bcc6d2 e7ebeb fffbfa b5b6cb",
            "915022 c77529 efa735 ffcb57 ffee9b e6b784",
            "91516b c28b95 edbac0 ffe3d3 fffbf5 edc5ae"][row%4]
  palette.update(zip("brouyc",colors.split()))
  cub = row >= 4
  for frame in range(10):
    cell=Image.new('RGBA',(40,32))
    draw=ImageDraw.Draw(cell)
    draw.ellipse((6,24,36,28),fill=(46,22,42,90))
    if frame>=6:
        front=frame<8
        delta=1 if frame%2 else -1
        for x,dy in [(13,delta),(21,-delta)]:
            stamp(x,21+dy,paw)
        oval((10,9,29,24),'#')
        oval((11,10,28,23),'o')
        for y in range(12,22,4):
            stroke([(11,y),(15,y+1)],'#',2)
            stroke([(28,y),(24,y+1)],'#',2)
        if front:
            stamp(11,6+int(cub),head)
        else:
            stamp(11,5,"..###.........###..\n.#bbb#########bbb#.\n.#bwbouu##uuobwb#.\n.#broouu##uuoorb#.")
            oval((11,7,28,18),'#')
            oval((12,8,27,17),'u')
            for x in [16,20,24]: stroke([(x,8),(x,11)],'#',2)
            stroke([(19,20),(19+delta*3,24),(20+delta*6,19)],'#',5)
            stroke([(19,20),(19+delta*3,24),(20+delta*5,21)],'o',3)
    elif frame==5:
        for box,k in [((3,13,37,28),'#'),((4,14,36,27),'b'),((5,14,35,25),'o'),
                      ((7,15,33,23),'r'),((9,16,31,22),'b')]:
            oval(box,k)
        for x,y in [(6,18),(11,16),(16,15),(22,15),(27,16),(32,18),
                    (6,23),(10,25),(15,26),(20,26),(25,25),(30,24)]:
            stroke([(x-2,y-1),(x+1,y),(x+3,y-2)],'y')
        for x in [4,30]:
            stamp(x,11,"..#..#..\n.#G##G#..\n.#gGGg#..\n..#gg#..\n...##...")
        stamp(17,16,".#..#.\n#w##w#\n.#ww#.\n#w##w#\n.#..#.")
    else:
        asleep=frame==4
        step={1:-1,2:1}.get(frame,0)
        offset=4 if asleep else int(frame==2)
        tail=[(11,17+offset),(6,18+offset),(3,16+offset),(2,11+step+offset),(4,9+step+offset)]
        for k,w in [('#',5),('o',3)]:
            stroke(tail,k,w)
        oval((2,7+step+offset,6,11+step+offset),'#')
        stroke([(1,13+offset),(3,13+offset)],'#',2)
        stroke([(4,16+offset),(5,18+offset)],'#',2)
        if not asleep:
            for x in [13+step*2,26-step*2]:
                stamp(x,21,paw.replace('o','r').replace('w','c'))
        if cub:
            stamp(8,13+offset,body)
        else:
            stamp(7,11+offset,body)
        if not asleep:
            for x in [8-step*2,22+step*2]: stamp(x,22,paw)
        else:
            oval((23,23,35,27),'#')
            oval((24,24,34,26),'w')
        hx,hy=18 if cub else 20,(11 if asleep else 5+offset+int(frame==3)*2+int(cub)*2)
        stamp(hx,hy,head)
        for x in [hx+5,hx+12]:
            if frame in (3,4):
                stamp(x-1,hy+7,"ouuo\nwwww\n####\nwwww")
            else:
                stroke([(x,hy+8),(x,hy+8)],'w')
                stroke([(x+1,hy+9),(x+1,hy+9)],'y')
    sheet.paste(cell,(40*frame,32*row))
# Leopard, snow leopard, lioness, jaguar, cheetah, cougar and maned lion.
# Each species has its own silhouette, facial markings and tail construction.
coats = {
    1:"613629 a75521 d88728 f7b93c ffda78",
    2:"414052 72788b 9daac1 c9d6e0 e6f2f6",
    3:"6c3726 a75427 c97630 e7a340 ffd277",
    4:"603229 994920 c57626 ec9b35 ffc452",
    5:"713927 a66130 d58c3a f0bb60 ffdc86",
    6:"63392e 904830 b76a3f d98d5b f4ba87"
}
face = """
..###.......###..
.#bub#######bub#.
.#bcbouuyuoubcb#.
..#ouuyyyyyuuo#..
..#uyyyyyyyyyu#..
.#uyuwyyyyywuyu#.
.#ou##uyyyu##uo#.
.#ow##wuyuw##wo#.
#uowwwwwbwwwwwo u#
.#owwwc###cwwwo#.
..#wwwww#wwwww#..
...#wcw#c#wcw#...
....##cwwwc##....
......#####......
""".replace(" ","")
def pattern(x,y,k):
    if k in (1,2,4):
        stamp(x,y,".#.\n#o#\n.#." if k!=4 else ".##.\n#ur#\n.##.")
    elif k==5:
        stamp(x,y,"#.\n.#")
def skull(x,y,k,close,mane):
    if mane:
        stamp(x-3,y-2,"""
...###.#######.#####...
..#oobbrrrrrroobrrr#...
.#roorrrroorrrooorrr#..
#roorrrrroorrrooorrrr#.
#oorrorrorrorrorrorro#.
.#rorrorrorrorrorrorr#.
#orrorrorrorrorrorror#.
#orrorrorrorrorrorror#.
#rorbrrbrrbrrbrrbrror#.
.#rorbrrbrrbrrbrrbro#..
#rrbrbrrbrrbrrbrrbrbr#.
#rbbrbrrbrrbrrbrrbbrb#.
.#brbbrbbrbbrbbrbbrb#..
.#bbbrbbrbbrbbrbbrbb#..
..#bbbrbbrbbrbbrbb##...
...##bbbrbbrbbrbb#.....
.....##bbbrbbrbb#......
.......##bbbb##........
.........####..........
""")
    stamp(x,y,face)
    if k in (1,2,4,5):
        for i,j in [(5,3),(8,4),(11,3),(3,5),(13,5),(2,8),(14,8)]:
            draw.point((x+i,y+j),fill="#"+palette["b"])
    if k==2:
        for dx in (0,13): stamp(x+dx,y+8,"cwcc\n.cww\n..cw")
    if k==5:
        for side in (-1,1):
            stroke([(x+8+3*side,y+7),(x+8+5*side,y+10)],"#")
    if k==6:
        for dx in (2,11): stamp(x+dx,y+4,"oob")
    for i in (4,11):
        stamp(x+i-1,y+6,"uuu\n###\nwww" if close else "u##\nw#w")
def cat(k,cub,mane,f):
    bob=int(f==2)
    stride={1:-1,2:1}.get(f,0)
    if f>=6:
        d=1 if f%2 else -1
        for x,dy in [(13,d),(21,-d)]: stamp(x,21+dy,paw)
        oval((11,9,28,24),'#')
        oval((12,10,27,23),'u')
        for x in (12,23): pattern(x,18,k)
        if f<8:
            skull(12,6+int(cub),k,False,mane)
        else:
            if mane:
                oval((9,3,30,21),'#')
                oval((10,4,29,20),'b')
                oval((12,4,27,17),'r')
            oval((12,6,27,17),'#')
            oval((13,7,26,16),'u')
            for x in (12,23): stamp(x,5,".###.\n#bwb#\n#bbb#")
            pattern(18,9,k)
            tail=[(19,20),(19+d*4,24),(20+d*6,18)]
            stroke(tail,"#",6 if k==2 else 4)
            stroke(tail,"o",4 if k==2 else 2)
            oval((18+d*6,16,21+d*6,20),"b")
        return
    sleep=f==4
    down=4 if sleep else bob
    slender=k in (1,5,6)
    x=9 if not cub else 11
    y=12+down+int(cub)
    tail=[(x+3,y+4),(6,y+6),(3,y+4),(3,y-2+stride),(6,y-4+stride)]
    if k==2: tail=[(12,y+4),(6,y+6),(3,y+3),(3,y-3),(7,y-6)]
    if k in (3,6): tail=[(13,y+5),(6,y+9),(2,y+7),(2,y+2+stride)]
    if k==5: tail=[(11,y+5),(5,y+3),(2,y-3+stride),(4,y-7+stride)]
    w=6 if k==2 else 3 if k in (3,5) else 4
    stroke(tail,"#",w)
    stroke(tail,"u",w-2)
    tx,ty=tail[-1]
    oval((tx-2,ty-1,tx+2,ty+2),"b" if k!=2 else "w")
    if k in (1,2,4,5):
        for dx,dy in tail[1:4]: stroke([(dx-1,dy),(dx+1,dy)],"#",1)
    if not sleep:
        for px in [x+5+stride*2,25-stride*2]: stamp(px,21,paw.replace("o","r").replace("w","c"))
    bottom=y+(8 if slender else 10)
    oval((x-1,y-1,30,bottom+1),"#")
    oval((x,y,29,bottom),"o")
    oval((x+1,y,28,bottom-2),"u")
    stroke([(x+4,y+1),(24,y+1)],"y")
    stroke([(x+5,bottom-1),(25,bottom-1)],"c",2)
    if not sleep:
        for px in (x-stride*2,22+stride*2):
            stroke([(px+2,bottom-2),(px+2,24)],"#",5)
            stroke([(px+2,bottom-2),(px+2,24)],"o",3)
            stamp(px,22,paw)
    else:
        oval((23,23,35,27),'#')
        oval((24,24,34,26),'w')
    for dx,dy in [(1,2),(6,1),(10,3),(4,5),(13,0)]: pattern(x+dx,y+dy,k)
    if k==2: stroke([(15,bottom),(17,bottom+2),(20,bottom)],"w",2)
    hx=19 if cub or mane else 21
    hy=12 if sleep else 6+int(cub)*2+bob+int(f==3)*2
    skull(hx,hy,k,f in (3,4),mane)

for row in range(8,60):
    mane=row>=56
    k=3 if mane else row//8
    cub=not mane and row%8>=4
    palette=original.copy()
    shades=[coats[k],"5c5365 8a8293 babacc e0e0ea f7f6ee",
            "965322 c37e31 eba940 ffd364 fff1a3",
            "88535e b97479 e4a699 f8d0b5 fce8d0"][row%4]
    palette.update(zip("brouy",shades.split()))
    for f in range(10):
        if f==5: continue
        cell=Image.new("RGBA",(40,32))
        draw=ImageDraw.Draw(cell)
        draw.ellipse((6,24,36,28),fill=(46,22,42,90))
        cat(k,cub,mane,f)
        sheet.paste(cell,(40*f,32*row))

palette=original
for x,grid in enumerate([
    """....######
...#uuuyyy#
...#orrroob#
...#oyyyuub#
...#orrurob#
...#owwwwwb#
...#ouuyyob#
...#owwwwwb#
...#oorruob#
...#oouuuob#
..##rrrrrrb##
.#ggGGgrrrgGg#
..###########""",
    """..#...#..#...#
.#G#.##.#G#.#G#
.#g##Gg#gG##gg#
..#gGGGgGggGg#
...##########""",
    """......##....
.....#uu#...
.##..#w#uy#.
#rw##oww#...
#oooruww#...
.#ruuow#....
..#####.....
...o.o......""",
    """...###...###...
..#yyy###yyy#..
...#ouuuuuo#...
....#ouuuo#....
.....#ouo#.....
......#o#......
.......#......."""]):
    cell=Image.new('RGBA',(40,32))
    draw=ImageDraw.Draw(cell)
    stamp(12,27-len(grid.splitlines()),grid)
    sheet.paste(cell,(40*x,1920))
# Additional indexed sprites for the three fetch toys and paw journal.
palette.update({"v":"b13851","p":"f47873","l":"69cfd1","d":"337892"})
for index,grid in enumerate([
"""....#####......
..##ppppv##....
.#ppwwpppvv#...
.#ppwpvvppv#...
#pppvvppvvpv#..
#ppvppvvppvv#..
#vvppvppvvvv#..
.#vvppvvppv#...
.#vpvvppvvv#...
..##vvvvv##..##
....#####.###..""",
"""..........####.
........##wwl#.
.......#wwlll#.
......#wlllld#.
.....#wlldll#..
....#wllldd#...
....#llld#.....
...#llda#......
...#ldd#.......
..#dd##........
.#o##..........
#o#............""".replace('a','d'),
"""....#######....
..##llwwwll#..#
.#llllllllll##l#
#lw#llldlllllld#
#lllllldlllllld#
.#ddddddddd#ll#
..##dddddd#..##
....######.....""",
""".....##..##....
....#ww##ww#...
....#ww##ww#...
.##.#yy##yy#.##
#ww#....#...#ww#
#ww#..####..#ww#
#yy#.#wwww#.#yy#
.##.#wwwwww#.##.
...#wwwwwwww#...
..#wwwwwwwwww#..
..#wwwwwwwwww#..
..#yyywwwwyyy#..
...###yyyy###...
......####......"""]):
    cell=Image.new("RGBA",(40,32))
    draw=ImageDraw.Draw(cell)
    stamp(12,27-len(grid.splitlines()),grid)
    sheet.paste(cell,((index+4)*40,1920))

# Floating mineral marker in the unused ninth utility cell.
cell=Image.new("RGBA",(40,32))
draw=ImageDraw.Draw(cell)
stamp(12,10,"""
....#...........
...#w#.....#....
....#.....#y#...
....######.#....
...#wwwyll#.....
..#wwlllddl#....
.#wwlllllddd#...
..#lddllldd#....
...#lddldd#.....
....#lddd#......
.....#ld#.......
......##........
....#yyyy#......
.....#uu#.......
......##........
""")
sheet.paste(cell,(320,1920))
# Companion atlas: 10–13 gallop, 14–16 leap, 17–19 roll,
# 20–21 grooming, 22–23 nuzzle. Draw each limb around its shoulder or hip.
coats.update({0:"613336 ab4930 e67b31 ffae42 ffda7a",
              7:"364052 586375 798695 a7b4bc e0e5da",
              8:"41212a 6b3631 87492e ae6639 da9854",
              9:"622535 9f3a24 d95423 f68937 ffb859"})
def forest_head(x,y,k,blink,back=False):
    if k==8:
        for dx in [1,13]:
            oval((x+dx-2,y-2,x+dx+3,y+4),"#")
            oval((x+dx-1,y-1,x+dx+2,y+3),"b")
    else:
        for dx,s in [(1,-1),(13,1)]:
            for key,sz in [("#",4),("r",3),("c",2)]:
                draw.polygon([(x+dx-sz,y+5),(x+dx+sz,y+5),(x+dx+s*(sz-1),y-sz)],fill="#"+palette[key])
    for dx,dy,key in [(0,0,"#"),(1,1,"u")]:
        oval((x+dx,y+dy,x+15-dx,y+13-dy),key)
    if back:
        stroke([(x+4,y+4),(x+8,y+5),(x+12,y+3)],"o",2)
        return
    if k!=8:
        for d in (0,9):
            stamp(x+d,y+7,"wwwww..\n.cwwwww\n..ccww." if not d else "..wwwww\nwwwwwc.\n.wwcc..")
        stamp(x+5,y+2,"..y...\n.ywy..\n.ywy..\n.ywy..\n..w...")
    for d in (3,10):
        stamp(x+d,y+5,"...\n###\n..." if blink else "##.\n#w.\n.b.")
    if k==8:
        oval((x+3,y+7,x+12,y+12),"y")
    stamp(x+5,y+8,".####.\n..##..\n.wbb w.\n..ww..".replace(" ","w"))
def portrait(x,y,k,closed,mane):
    if k==0:
        stamp(x,y,head)
        if closed:
            for dx in (4,11): stamp(x+dx,y+7,"uuuu\nwwww\n####\nwwww")
    elif k>=7: forest_head(x,y,k,closed)
    else: skull(x,y,k,closed,mane)

def action(k,cub,mane,f):
    young=int(cub)
    if f>=6 and f<10:
        d=1 if f%2 else -1
        for x,r in [(13,d),(22,-d)]: stamp(x,21+r,paw)
        oval((10,9,29,24),"#")
        oval((11,10,28,23),"o")
        forest_head(12,7+young,k,False,f>=8)
        if f>=8 and k!=8:
            stroke([(19,17),(20+d*3,22),(20+d*6,22)],"#",8)
            stroke([(19,17),(20+d*3,22),(20+d*6,22)],"u",6)
            oval((18+d*6,20,22+d*6,24),"w")
        return
    roll=17<=f<=19
    run=10<=f<=13
    lick=f in (20,21)
    cuddle=f>=22
    lift={10:1,11:3,12:2,14:-2,15:4,16:2,22:1}.get(f,0)
    step={1:-2,2:2,10:4,11:1,12:-4,13:0,15:5,16:4}.get(f,0)
    y=(17 if roll or f==4 else 13)-lift+young
    x=10+young
    if k==8: x-=3; y-=2
    if k!=8:
        tail=[(x+3,y+4),(6,y+5),(3,y+2),(4,y-3+f%3)]
        if k==7: tail=[(x+3,y+3),(6,y+6),(4,y+8),(3,y+9+f%2)]
        if k==9: tail=[(x+3,y+4),(7,y+3),(4,y),(4,y-5+f%3)]
        if run or f==15: tail=[(x+2,y+4),(6,y+2),(3,y+3),(1,y+1)]
        width=7 if k in (7,9,2) else 4
        stroke(tail,"#",width)
        stroke(tail,"o",width-2)
        tx,ty=tail[-1]
        oval((tx-2,ty-2,tx+2,ty+2),"w" if k in (9,2) else "b")
    if roll:
        for i in (12,18,24,28):
            j=i+(f-18)*3
            stroke([(i,y+2),(j,y-6-i%3)],"#",6)
            stroke([(i,y+2),(j,y-6-i%3)],"c",4)
    elif f!=4:
        for leg,dx in ((x+2,-1),(24,1)):
            for sign in (-1,1):
                end=leg+dx*(step if sign==1 else -step//2)
                bottom=25-max(0,lift) - (3 if f==15 and dx==1 else 0)
                if lick and dx==1 and sign==1: end,bottom=29,19
                mid=(leg-dx*2,y+8)
                for col,w in [("#",6),("o" if sign==1 else "r",4)]:
                    stroke([(leg,y+4),mid,(end,bottom)],col,w)
                oval((end-2,bottom-2,end+4,bottom+2),"#")
                oval((end-1,bottom-1,end+3,bottom+1),"w" if sign==1 else "c")
    deep=11 if k==8 else 9
    oval((x-2,y-2,30,y+deep),"#")
    oval((x-1,y-1,29,y+deep-1),"o")
    oval((x,y,28,y+deep-3),"u")
    for dx,dy in [(0,2),(5,1),(9,2),(4,5)]:
        if k==0: stroke([(x+dx,y),(x+dx+1,y+4)],"#",2)
        else: pattern(x+dx,y+dy,k)
    if k==7:
        stroke([(x,y+2),(x+5,y),(x+10,y+1),(x+13,y-1)],"r",2)
        stamp(x+8,y+2,".wwwwww..\n..wwwww..\n..cwwwc..\n...cwc...\n....w....")
    if k==9: stroke([(x+2,y+6),(x+6,y+7),(x+11,y+7)],"w",2)
    if roll: oval((x+2,y,25,y+6),"w")
    hx=18 if k==0 or mane else 20
    hy=5+young+int(k>=7)
    if f==4 or roll: hy=12
    elif f in (14,16): hy=9
    elif f==15: hy=4
    elif lick: hx-=4; hy=7+f%2
    elif cuddle: hx-=f%2*3; hy=5+f%2*2
    else: hy+=f%2
    portrait(hx,hy,k,roll or cuddle or f in (3,4,21),mane)
    if lick:
        oval((hx+8,hy+12,hx+10,hy+14+f%2),"p")
        stamp(hx+5,20,".###.\n#www#\n#cwc#\n.###.")
    if cuddle:
        stamp(8,3+f%2,".pp.pp.\nppppppp\npwppppp\n.ppppp.\n..ppp..\n...p...")
for row in range(85):
    if row==60: continue
    mane=56<=row<60
    index=row if row<60 else row-5
    k=3 if mane else index//8
    cub=not mane and index%8>=4
    palette=original.copy()
    shades=[coats[k],"5c5365 8a8293 babacc e0e0ea f7f6ee",
            "965322 c37e31 eba940 ffd364 fff1a3","88535e b97479 e4a699 f8d0b5 fce8d0"][index%4]
    palette.update(zip("brouy",shades.split()))
    for f in range(0 if k>=7 else 10,24):
        if f==5: continue
        cell=Image.new("RGBA",(40,32))
        draw=ImageDraw.Draw(cell)
        draw.ellipse((6,24,36,28),fill=(46,22,42,90))
        action(k,cub,mane,f)
        sheet.paste(cell,(40*f,32*row))

# Cedar shelter, climbing platforms, spring, mouse, tracks, stars and warning.
palette=original.copy()
for i in range(10,17):
    cell=Image.new("RGBA",(40,32))
    draw=ImageDraw.Draw(cell)
    def rect(x,y,w,h,c): draw.rectangle((x,y,x+w-1,y+h-1),fill="#"+palette[c])
    if i==10:
        rect(5,11,30,17,"#")
        for x in range(6,34,4):
            rect(x,12,3,14,"o"); rect(x,13,1,13,"u")
        for n in range(13):
            rect(17-n,1+n,6+2*n,3,"#")
        for n in range(13):
            rect(18-n,2+n,4+2*n,1,"G" if n%4 else "g")
            if n%4==3: rect(19-n,2+n,2,1,"y")
        oval((13,15,26,27),"b"); rect(13,20,14,7,"b")
        oval((15,17,24,26),"#"); rect(15,21,10,6,"#")
        rect(4,26,32,2,"b"); rect(5,26,29,1,"y")
        stamp(17,8,".#..#.\n#y##y#\n.#yy#.\n#y##y#\n.#..#.")
    if i==11:
        for x,y in [(12,5),(23,14)]:
            rect(x,y,6,28-y,"#"); rect(x+1,y,4,27-y,"o")
            for j in range(y,26,3): rect(x+1,j,4,1,"y")
            rect(x-4,y-1,16,5,"#");rect(x-3,y,14,2,"G")
        rect(7,26,25,2,"b")
    if i==12:
        for h,c in enumerate(["#","b","c","d","l"]): oval((3+h,12+h,36-h,28-h),c)
        stroke([(10,20),(17,20),(20,18),(23,18)],"w")
        oval((25,18,30,22),"g");stamp(25,16,".w.\nwpw\n.w.")
    if i==13:
        stroke([(11,23),(15,25),(19,22)],"b")
        oval((16,18,27,26),"#");oval((17,19,26,25),"c");oval((19,16,23,20),"b")
        rect(24,21,2,2,"#")
    if i==14:
        for u in range(3): oval((13+u*5,15+abs(1-u)*2,16+u*5,18+abs(1-u)*2),"y")
        oval((16,20,24,26),"y")
    if i==15: stamp(15,13,"....w....\n...wyw...\n...wyw...\n.wwyyyww.\nwyyyyyyyw\n.wwyyyww.\n...wyw...\n...wyw...\n....w....")
    if i==16: stamp(17,12,"#####\n#ppp#\n#pwp#\n#pwp#\n#pwp#\n#ppp#\n.###.\n.....\n.###.\n.#p#.\n.###.")
    sheet.paste(cell,(40*i,1920))
sheet.save(Path(__file__).resolve().parents[1]/'content/assets/cats.png')

# Export the two-row species key used in the repository guide.
preview=Image.new("RGB",(400,64),"#e8d9b8")
for i,row in enumerate([0,8,16,56,32,40,48,61,69,77]):
    for j,r in enumerate([row,8*i+4+(5 if i>=7 else 0)]):
        sample=sheet.crop((0,r*32,40,r*32+32))
        preview.paste(sample,(i*40,j*32),sample)
preview.resize((1600,256),0).save(Path(__file__).resolve().parents[1]/'docs/cats.png')
