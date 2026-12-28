"""Compile original indexed pixel frames. Requires Pillow only to regenerate art."""
from PIL import Image, ImageDraw
from pathlib import Path

palette = dict(zip("#brouywcgG", ("30202e","613336","ab4930","e67b31","ffae42",
                              "ffda7a","fff4d5","d99c72","538649","a7c853")))
sheet = Image.new("RGBA", (960,2720))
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
cell=Image.new("RGBA",(40,32))
draw=ImageDraw.Draw(cell)
for box,k in [((3,13,37,28),'#'),((4,14,36,27),'b'),((5,14,35,25),'o'),
              ((7,15,33,23),'r'),((9,16,31,22),'b')]:
    oval(box,k)
for x,y in [(6,18),(11,16),(16,15),(22,15),(27,16),(32,18),
            (6,23),(10,25),(15,26),(20,26),(25,25),(30,24)]:
    stroke([(x-2,y-1),(x+1,y),(x+3,y-2)],'y')
for x in [4,30]:
    stamp(x,11,"..#..#..\n.#G##G#..\n.#gGGg#..\n..#gg#..\n...##...")
stamp(17,16,".#..#.\n#w##w#\n.#ww#.\n#w##w#\n.#..#.")
sheet.paste(cell,(40*5,0))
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


# Retain the original object grid. Render the animals directly at 80x64.
from animals import frame
sheet=sheet.resize((1920,5440), Image.Resampling.NEAREST)
expanded=Image.new("RGBA",(3840,6464))
expanded.paste(sheet,(0,0))
sheet=expanded
# Small field props on unused columns of the existing object strip.
def prop(i,pattern):
    colors=dict(k='372432',b='874733',g='428348',l='a7ce56',w='fff8dc',y='ffc454',
                o='df8336',r='cb4552',p='fc8b78',a='55bfcf',d='345c89',s='795b8b')
    rows=pattern.split('/')
    tile=Image.new('RGBA',(40,32))
    pen=ImageDraw.Draw(tile)
    pen.ellipse((13,24,27,27),fill=(52,31,39,88))
    for y,row in enumerate(rows):
        for x,c in enumerate(row):
            if c!='.':
                pen.point((x+20-len(rows[0])//2,y+26-len(rows)),fill='#'+colors[c])
    sheet.paste(tile.resize((80,64),0),((17+i)*80,60*64))
prop(0,'.......kkk/.....kkwwk/....kyywwk/...koywyk../..kbywyk.../..kywykk.../.kowykk..../.kwkk....../kk........')
prop(1,'.....kkkk/..kkkllgk/.klllwggk/kllgwggk./kggwggk../.kwggk.../kkk......')
prop(2,'k......kkkk../kk...kkwaaak./kakkkwawaaakk/.kdawaaaddkwk/.kdaaddddaaak/kakkkddddkk../kk...kkkk....')
prop(3,'.....kk..kk.../...kklgkkllk../..kllggggkk.../...kkkgkkk..../.kkk.kbkkk..../kpprkkppprk.../kwprkrwprrbk../krrbkkrrrbk.../.kbkpprkbk..../..kwprrbk...../..krrrbk....../...kkkk.......')
prop(4,'........kk......../..kk...kok....kk../..kbk.kok..kkkyok./...kokbokkkoybbk../....koyyoybbkkk.../...kyobbkkkk....../.kkobkk.........../kybbk............./.kkk..............')
prop(5,'....kk.../...kok.../..kkbkk../.koyoyok./.kbyoby k./koyboyobk/kbyoyobok/.kboyobk./..kbbbk../...kkk...'.replace(' ',''))
prop(6,'.......k......./......kwk....../.......k......./....aaaaaaa..../..adwwwwwwdaa../.awwadddaawwa../aaddaaaaadddaa./.addwwwwwwdda../...adddddda..../.....aaaa......')
prop(7,'..kk........./.kyyk......../..kkkkkk...../..kwrrppkkk../..kwyyrrpppk./..kwryyrkkk../..kwkkkk...../..kbk......../..kbk......../..kbk......../.koyok......./kbbbbbk......')
prop(8,'......y...y...../..kg.klkkgk..g../.kllggllllgklgk./klgyyyyyyyyyglgk/kgyywwwwwwwwygkk/.kgyyyyyyyylgk../..kkgglllggkk.../....kkkkkkk.....')
prop(9,'.....k...../....kwk..../....kyk..../...kyyyk.../.kkyywyykk./kwyywwwyywk/.kkyywyykk./...kyyyk.../....kyk..../....kwk..../.....k.....')
prop(10,'.kkk..kkk./kpppkkpppk/kpwpppprrk/kpppprrrrk/.kprrrrrk../..krrrrk.../...krrk..../....kk.....')

prop(11,'.....kk..../....kok..../.kkkkbkkkk./kboobobbobk/kbbbbbbbbbk/.kyyyooobk./.kwyyooobk./..kyyoobk../...koobk.../....kkk....')
for row in range(101):
    if row==60:
        continue
    mane=56<=row<60
    index=row if row<60 else row-5
    species=3 if mane else index//8
    cub=not mane and index%8>=4
    for pose in range(48):
        if pose!=5:
            animal=frame(species,index%4,cub,mane,pose)
            x0,y0,x1,y1=animal.getbbox()
            if not (0<x0<x1<80 and 0<y0<y1<64):
                raise ValueError(f"Clipped animal at row {row}, pose {pose}")
            sheet.paste(animal,(pose*80,row*64))

root=Path(__file__).resolve().parents[1]
sheet.save(root/'content/assets/cats.png')
preview=Image.new("RGB",(480,256),"#f8e5bd")
for i,row in enumerate([0,8,16,56,32,40,48,61,69,77,85,93]):
    for j,r in enumerate([row,8*i+4+(5 if i>=7 else 0)]):
        sample=sheet.crop((0,r*64,80,r*64+64))
        preview.paste(sample,(i%6*80,(i//6*2+j)*64),sample)
preview.resize((1440,768),0).save(root/'docs/cats.png')
