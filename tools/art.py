"""Compile original indexed pixel frames. Requires Pillow only to regenerate art."""
from PIL import Image, ImageDraw
from pathlib import Path

palette = dict(zip("#brouywcgG", ("30202e","613336","ab4930","e67b31","ffae42",
                              "ffda7a","fff4d5","d99c72","538649","a7c853")))
sheet = Image.new("RGBA", (400,288))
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
    sheet.paste(cell,(40*x,256))
sheet.save(Path(__file__).resolve().parents[1]/'content/assets/tiger.png')
