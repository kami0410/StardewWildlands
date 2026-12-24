"""Compile original indexed pixel frames. Requires Pillow only to regenerate art."""
from PIL import Image, ImageDraw
from pathlib import Path

palette = dict(zip("#brouywcgG", ("30202e","613336","ab4930","e67b31","ffae42",
                              "ffda7a","fff4d5","d99c72","538649","a7c853")))
sheet = Image.new("RGBA", (240,32))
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
for frame in range(6):
    cell=Image.new('RGBA',(40,32))
    draw=ImageDraw.Draw(cell)
    draw.ellipse((6,24,36,28),fill=(46,22,42,90))
    if frame==5:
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
        stamp(7,11+offset,body)
        if not asleep:
            for x in [8-step*2,22+step*2]: stamp(x,22,paw)
        else:
            oval((23,23,35,27),'#')
            oval((24,24,34,26),'w')
        hx,hy=20,(11 if asleep else 5+offset+int(frame==3)*2)
        stamp(hx,hy,head)
        for x in [hx+5,hx+12]:
            if frame in (3,4):
                stamp(x-1,hy+7,"ouuo\nwwww\n####\nwwww")
            else:
                stroke([(x,hy+8),(x,hy+8)],'w')
                stroke([(x+1,hy+9),(x+1,hy+9)],'y')
    sheet.paste(cell,(40*frame,0))
sheet.save(Path(__file__).resolve().parents[1]/'content/assets/tiger.png')
