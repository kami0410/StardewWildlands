"""Wildlands character rig. Pixel coordinates are relative to the feet at (40,54).
Each coat has ink, dark pigment, occlusion, base, sunlight and rim colors.
"""
from PIL import Image, ImageDraw, ImageFilter
from math import sin, cos, pi

COATS = [
    "392135 542532 b14a26 e87a24 ffab36 ffda77",  # tiger
    "362234 60332d b16730 de9230 fbc453 ffe799",  # leopard
    "302e49 515578 8893b4 b1c5d6 d9ebea fffaf0",  # snow
    "442236 76312a b15329 dd8536 f6b853 ffdb85",  # lion
    "321932 4c232a 9f4925 cd6d21 ea9d32 fecd65",  # jaguar
    "3d2534 633632 b8753a e4a348 f7ca6b ffedaa",  # cheetah
    "412433 743d34 a45d42 c98251 eaa769 facd8e",  # puma
    "24223e 3c3956 595c7d 838ba6 adb8c5 d9e1d9",  # wolf
    "351e31 532932 743a2e 965033 b76937 e39856",  # bear
    "402036 682737 ad3925 eb591e ff8b28 ffba55",  # fox
    "252436 45455b 767f97 abb7c9 dbe5ed f9fcff",  # silver lynx
    "302535 4a3a43 716267 988985 cbbca9 f6ead3",  # Pallas's cat
]
RARE = [
    "383249 675f80 9a95b4 cecde0 eceff3 fffef4",
    "602f2c 904022 c56a23 fba833 ffda5b fff3b6",
    "623650 965264 c98082 efafb0 ffdbca fff6e2"
]

# At rest each animal moves through anticipation, extension and recovery.
# Offsets are relative to the weight-bearing feet, before coat and age details.
# Each track holds eight keys: torso, head, reach, head tilt, tail flex.
TRACKS = [
    # Tiger: forelegs out, shoulders down, hindquarters high.
    ((0,1,2,3,3,3,2,0),(2,6,11,15,15,14,8,3),(2,6,12,18,19,18,10,3),(0,)*8,(0,-2,-4,-5,-6,-4,-2,0)),
    # Leopard: reach up and rake twice.
    ((0,-1,-2,0,1,-2,0,0),(-1,-3,-4,-2,1,-4,-1,0),(3,12,19,16,9,18,12,4),(3,9,12,8,3,12,5,1),(1,3,4,1,-2,3,0,-1)),
    # Snow leopard: settle into the plume.
    ((1,3,5,7,8,8,6,2),(1,4,9,12,13,14,10,3),(2,6,13,20,23,24,15,5),(0,)*8,(3,5,8,11,12,12,9,4)),
    # Lion: the jaw opens slowly and closes fast.
    ((1,2,1,0,-1,-1,0,1),(2,3,1,0,0,0,1,2),(0,1,3,5,6,6,3,0),(0,)*8,(0,2,1,0,-2,-3,-2,0)),
    # Jaguar: inspect, then test the surface with a forepaw.
    ((0,1,2,2,3,3,2,0),(3,7,10,11,12,11,7,2),(2,6,12,16,20,17,9,3),(0,)*8,(0,-2,-3,-2,1,-2,-1,0)),
    # Cheetah: straighten neck and scan back across the field.
    ((-1,-2,-2,-2,-1,-2,-2,-1),(-2,-4,-5,-5,-4,-5,-4,-2),(0,1,3,6,7,5,2,0),(0,)*8,(0,2,4,3,0,-3,-4,-2)),
    # Cougar: fold the hocks, flatten the neck, flick the tail tip.
    ((1,3,5,6,6,6,4,1),(2,6,9,11,12,11,7,3),(0,1,3,5,6,5,2,0),(0,)*8,(1,4,8,5,9,4,6,1)),
    # Wolf: tip the muzzle skyward and sustain the call.
    ((1,0,-1,-2,-2,-2,-1,0),(1,0,-1,-1,-1,-1,0,1),(0,1,2,3,4,3,2,0),(2,12,24,36,42,39,25,9),(0,1,2,3,4,3,2,0)),
    # Bear: nose down, alternate front paws.
    ((0,1,2,3,2,3,2,0),(2,6,10,13,10,14,9,3),(1,5,10,5,12,5,9,2),(0,)*8,(0,)*8),
    # Fox: cock ears, compress, spring, nose-first landing.
    ((0,0,4,6,-4,-8,5,2),(0,0,4,6,-3,-6,11,5),(0,0,1,2,7,11,5,1),(-8,13,4,0,0,0,-12,-5),(0,2,5,7,4,2,-6,-2)),
    # Lynx: turn the ear brushes independently and lift a forepaw to listen.
    ((0,-1,-2,-3,-3,-2,-1,0),(0,-1,-2,-2,-2,-1,0,0),(0,3,6,9,8,7,4,1),(0,)*8,(1,-1,-2,-1,1,2,0,-1)),
    # Manul: sink into cover, peek above the grass and settle back down.
    ((1,3,4,4,2,0,-1,0),(2,5,7,7,1,-4,-3,-1),(0,1,2,3,5,4,2,0),(0,)*8,(-1,0,1,0,-2,-3,-2,0))
]

def frame(k, coat, cub, mane, pose):
    ink,mark,shade,base,light,rim=['#'+c for c in (RARE[coat-1] if coat else COATS[k]).split()]
    image=Image.new('RGBA',(80,64))
    d=ImageDraw.Draw(image)
    fox,wolf,bear=k==9,k==7,k==8
    lynx,manul=k==10,k==11
    cat=k<7 or lynx or manul
    pale='#fff4d6' if k not in (2,7) else '#fffbed'
    buff='#e9ba85' if k not in (2,7) else '#bebed0'
    if lynx and coat==0:
        pale,buff='#fbfcff','#c4cfdf'
    eye='#25172b'
    iris='#79c6b2' if k in (2,6,7) else '#ffb149'
    def poly(color,*p):
        d.polygon(p,fill=color)
    def oval(x,y,rx,ry,color):
        d.ellipse((x-rx,y-ry,x+rx,y+ry),fill=color)
    def line(color,width,*p):
        d.line(p,fill=color,width=width,joint='curve')
    def spot(x,y,color):
        d.point((x,y),fill=color)

    def tail(x,y,turn):
        if lynx:
            # A dark blunt bob, not the long arch used by the other cats.
            u,v=x-8,y+3+turn
            line(ink,9,(x+4,y-3),(x-2,y-1),(u,v))
            line(base,7,(x+4,y-3),(x-2,y-1),(u,v))
            line(light,2,(x+1,y-5),(x-4,v-4))
            oval(u,v,4,4,eye)
            line(mark,2,(u-2,v-2),(u,v-3))
            return
        if manul:
            t=min(52,y+10+turn)
            path=[(x+5,y),(14,t-3),(9,t-4),(8,t-10),(11,t-15)]
            for width,col in [(11,ink),(9,shade),(7,base)]:
                line(col,width,*path)
            for u,v in [(14,t-3),(9,t-4),(8,t-10)]:oval(u,v,4,4,base)
            line(light,2,(6,t-6),(9,t-7),(15,t-6))
            line(mark,3,(5,t-10),(12,t-9))
            line(mark,3,(6,t-2),(12,t-6))
            line(mark,3,(13,t-6),(15,t+1))
            oval(11,t-15,4,4,ink)
            return
        if bear:
            oval(x-1,y-3,4,4,mark)
            oval(x-2,y-4,3,2,base)
            return
        if fox or wolf:
            # The fox sweeps its plume up, the wolf carries a heavy brush low.
            t=(20 if not cub else 23)+turn
            if fox:
                poly(mark,(x+3,y-2),(15,t+1),(9,t-1),(2,t-8),(2,t+3),(5,t+10),
                     (9,t+13),(9,t+11),(14,t+16),(x+3,y+6))
                poly(base,(x+2,y-1),(15,t+2),(6,t),(5,t+6),(12,t+12),(12,t+10),(x,y+4))
                poly(light,(x,y-1),(15,t+2),(9,t+1),(11,t+5),(14,t+4),(14,t+6))
                poly(buff,(2,t-8),(8,t-2),(13,t+1),(10,t+3),(13,t+6),(9,t+6),(10,t+10),(5,t+9),(2,t+3))
                poly(pale,(2,t-8),(7,t-2),(11,t),(8,t+2),(11,t+4),(7,t+4),(8,t+8),(4,t+5),(2,t))
            else:
                t=y+14+turn//2
                poly(mark,(x+1,y-4),(10,y-2),(5,y+3),(2,t),(6,t-1),(4,t+2),(12,t-1),(x+4,y+3))
                poly(shade,(x,y-3),(10,y-1),(5,t-7),(5,t-3),(9,t-5),(8,t-2),(15,t-6),(x+3,y+1))
                poly(base,(x,y-3),(11,y),(6,t-7),(10,t-9),(10,t-6),(x+1,y+1))
                line(light,1,(x,y-3),(12,y-1),(9,y+2))
            return
        # Flex the tail around the hock. Pigment bands follow the local tangent.
        t=y-[16,19,22,13,6,8,16][k]+turn
        t=max(t,9 if k==2 else 7)
        w=[5,4,9,3,5,4,5][k]
        path=[(x+1,y),(14,y+3),(9,y+2),(6,y-3),(6,t+4),(9,t),(13,t+1)]
        if k==1:path=[(x,y),(11,y+1),(6,y-4),(5,t+6),(8,t+1),(13,t),(16,t+3)]
        if k==2:path=[(x,y+1),(12,y+3),(9,y),(8,y-7),(9,t+6),(12,t+1),(18,t),(23,t+3)]
        if k==4:path=[(x,y),(14,y+4),(10,y+4),(7,y+1),(7,t+2),(10,t)]
        if k==5:path=[(x,y),(13,y+6),(8,y+7),(6,y+4),(6,t+3),(7,t),(10,t+1)]
        if k==6:path=[(x,y),(14,y+4),(9,y+4),(6,y+1),(5,t+5),(8,t+1),(12,t)]
        for color,r,offset in [(ink,w+2,0),(shade,w,0),(base,w-1,-1),(light,max(1,w-3),-1)]:
            points=[(u,v+offset) for u,v in path]
            line(color,r,*points)
            for a,b in points[1:]:oval(a,b,(r-1)//2,(r-1)//2,color)
        if k not in (3,6):
            for i in ([2,3,4,5] if k==2 else [2,3,4] if k!=4 else [2,4]):
                a,b=path[i-1];u,v=path[i];e,f=path[i+1]
                ratio=(w-1)*.5/max(1,((e-a)**2+(f-b)**2)**.5)
                dx,dy=round((b-f)*ratio),round((e-a)*ratio)
                line(mark if k==2 else ink,2,(u-dx,v-dy),(u+dx,v+dy))
                if k==2:line(shade,1,(u,v),(u+dx,v+dy))
        u,v=path[-1]
        if k==3:
            poly(mark,(u-4,v),(u-1,v-4),(u+4,v-4),(u+3,v-2),(u+5,v+2),(u,v+3),(u-3,v+2))
            line(shade,2,(u-2,v),(u,v-2),(u+2,v-2))
        else:
            if k in (1,2,5):oval(u-2,v-1,2,2,pale)
            oval(u,v,4 if k==2 else 2,4 if k==2 else 2,mark if k==2 else ink)
            if k==2:line(shade,2,(u-2,v-2),(u+1,v-2),(u+2,v))

    def foot(x,y,dx,back,far,low,raise_by=0):
        width=5 if bear or lynx else 3 if k in (5,9) or cub else 4
        bottom=53-int(far)*2-low-raise_by
        ankle=x+dx
        h=bottom-4
        knee=x+(-2 if back else 0)+dx//2
        color=shade if far else base
        toe=mark if k in (8,9) else buff if far else pale
        line(ink,2*width+2,(x,y),(knee,h-4),(ankle,h))
        line(mark,width*2,(x,y),(knee,h-4),(ankle,h))
        line(color,width+1,(x+1,y),(knee+1,h-4),(ankle+1,h))
        if not far: line(light,2,(x+2,y),(knee+2,h-4),(ankle+2,h-1))
        u=ankle
        poly(ink,(u-width,h-2),(u+width-1,h-2),(u+width+2,h+1),(u+width+2,h+4),(u-width,h+4))
        poly(toe,(u-width+1,h+1),(u+1,h-1),(u+width+1,h+1),(u+width+1,h+3),(u-width+1,h+3))
        line(shade if not far else mark,1,(u-width+1,h+4),(u+width,h+4))
        if not far:
            line(buff if k not in (8,9) else shade,1,(ankle+2,h+3),(ankle+2,h+4))
        if k==0:
            line(ink,2,(knee-width+1,h-5),(knee+1,h-4))
            line(mark,1,(ankle-3,h-2),(ankle,h-1))
        if k in (1,2,4,5,10):
            for a,b in [(-1,-6),(1,-3),(-1,-1)]:
                line(mark,1,(knee+a,h+b),(knee+a+1,h+b))
        if fox:
            line(ink,4,(knee,h-5),(ankle,h+1))
            line(mark,2,(knee+1,h-5),(ankle+1,h+1))
        if bear:
            for a in (1,3,5):spot(ankle+a,h+3,rim)

    def coat_marks(x,y,length):
        if lynx:
            for a,b in [(-4,6),(0,3),(1,11),(5,6),(9,2),(8,12),(13,9),(17,4),(18,13),(22,8)]:
                oval(x+a,y+b,1,1,mark)
                spot(x+a+1,y+b+1,ink)
            for u in [x,x+5,x+17]:
                line(shade,1,(u,y+7),(u+2,y+8))
            return
        if manul:
            for a in (-3,2,9,16):
                u=x+a
                poly(shade,(u,y+2),(u+3,y+3),(u+1,y+7),(u+3,y+11),(u,y+9),(u-1,y+5))
                line(light,1,(u+4,y+4),(u+3,y+7))
            for a in (-4,1,6,11,16,20):
                u=x+a
                poly(base,(u,y+12),(u+5,y+18),(u+3,y+17),(u+3,y+22),(u-1,y+19))
                line(light,1,(u,y+15),(u+2,y+17))
            return
        if k==0:
            for a,b in [(0,1),(8,0),(17,1)]:
                u=x+a;v=y+b
                poly(ink,(u-2,v),(u+3,v),(u+2,v+3),(u+4,v+6),(u+3,v+10),
                     (u,v+14),(u+1,v+9),(u,v+5))
                if a==8:poly(ink,(u+1,v+8),(u+5,v+4),(u+6,v+2),(u+5,v+7))
            poly(ink,(x-4,y+5),(x-1,y+9),(x-1,y+11),(x-5,y+8))
            poly(mark,(x+5,y+17),(x+5,y+13),(x+7,y+10),(x+8,y+15))
            poly(ink,(x+13,y+17),(x+11,y+14),(x+14,y+10),(x+13,y+14),(x+16,y+17))
        elif k==4:
            # Wide rosettes with their own dark central spots.
            for a,b in [(1,5),(11,6),(4,15),(15,15),(21,4)]:
                if a>length-4:continue
                u=x+a;v=y+b
                oval(u,v,4,4,ink)
                oval(u,v,3,2,base)
                line(shade,1,(u-2,v-2),(u+1,v-2))
                line(ink,2,(u-1,v),(u,v))
                spot(u+3,v+1,ink)
                spot(u-3,v-1,ink)
                spot(u+1,v+4,base)
            for a,b in [(5,1),(16,2),(-4,10),(9,12),(10,18),(18,9)]:
                oval(x+a,y+b,1,1,ink)
        elif k in (1,2):
            # Small broken rings on leopard, larger smoky markings on snow.
            color=ink if k==1 else mark
            for i,(a,b) in enumerate([(1,4),(8,5),(16,4),(22,6),(-2,11),(5,12),(13,11),(20,13)]):
                if a>length-4:continue
                u=x+a;v=y+b
                r=3 if k==2 or i in (1,5) else 2
                oval(u,v,r,2,color)
                oval(u,v,r-1,1,base if k==1 else light)
                line(color,1,(u-r,v),(u-r+1,v+1))
                if i%3!=0:spot(u+r,v,base)
                spot(u+1,v-2,color)
            for a,b in [(-4,7),(4,8),(12,2),(10,14),(1,16),(16,15),(16,8)]:
                line(color,1,(x+a,y+b),(x+a+1,y+b+1))
        elif k==5:
            for a,b in [(0,3),(5,2),(10,4),(16,3),(22,3),(-4,6),(3,7),(8,8),
                        (14,7),(19,6),(24,8),(-1,11),(5,11),(18,10),(23,12)]:
                if a<length-2:
                    d.rectangle((x+a,y+b,x+a+1,y+b+1),ink)
                    if a%2:spot(x+a+2,y+b,ink)
        elif k in (3,6) and cub:
            for a,b in [(0,4),(6,3),(11,5),(15,3),(2,10),(9,9),(14,11),(18,8)]:
                oval(x+a,y+b,1,1,shade)
        elif k==7:
            poly(shade,(x-3,y+2),(x+6,y),(x+19,y+1),(x+24,y-3),(x+23,y+10),
                 (x+18,y+7),(x+16,y+10),(x+12,y+6),(x+11,y+8),(x+5,y+4))
            line(mark,2,(x,y+2),(x+7,y+1),(x+12,y+3),(x+20,y+1))
        elif k in (3,6,8,9):
            line(light,2,(x,y+2),(x+5,y+1),(x+15,y+2))
            line(rim,1,(x+3,y+1),(x+8,y+1))
            line(light,1,(x+8,y+4),(x+11,y+4))

    def head(x,y,closed=False,front=False,back=False):
        # Layer near and far ears, cheek tufts, mask and raised muzzle.
        dx=0 if front else (2 if manul else 3 if cub or bear else 5)
        w=max(14 if cub else 0,[15,13,15,13,16,12,13,14,16,12,14,18][k])
        if mane:
            for m in range(15):
                a=2*pi*m/15
                u=x+round(15*cos(a));v=y+round(14*sin(a))
                oval(u,v,6,7,mark)
                oval(u,v-2,5,5,shade)
                poly(mark,(u-4,v+1),(u+2,v+9),(u+4,v))
                if v<y:line(base,2,(u-2,v-3),(u+1,v-4))
            oval(x,y,17,16,mark)
            for side in [-1,1]:
                for i in range(3):
                    u=x+side*(15+i)
                    v=y-10+8*i
                    poly(mark,(u-side*6,v+6),(u,v-3),(u+side*6,v+6),(u+side*2,v+5),(u+side*3,v+10))
                    poly(shade,(u-side*2,v-3),(u+side*5,v+5),(u,v+3),(u+side*1,v+6),(u-side*3,v+4))
                    line(base,1,(u,v),(u+side*2,v+2))
                poly(shade,(x+side*13,y+6),(x+side*4,y+10),(x+side*7,y+19))
            poly(shade,(x-8,y-14),(x-5,y-20),(x-3,y-19),(x+2,y-22),(x+8,y-19),(x+5,y-14))
            poly(base,(x-6,y-14),(x,y-19),(x-1,y-16),(x+4,y-18),(x+2,y-13))
            poly(shade,(x-4,y+9),(x+4,y+9),(x+2,y+16),(x,y+19))
        for side in (-1,1):
            u=x+side*(w-4)
            v=y-9
            if bear:v-=2
            if pose==47 and side==-1:v+=2;u-=2
            if lynx:
                flick=([0,3,5,2,-1,-2,1,0] if side<0 else [1,0,-1,1,4,5,2,0])[key] if habit else 0
                u+=side
                tip=u+side*(2+flick)
                top=v-7+abs(flick)//2
                poly(ink,(u-side*7,v+1),(tip,top-1),(u+side*4,v-3),(u+side*4,v+6),(u-side*4,v+5))
                inner='#cf8e91' if coat==0 else '#c57460'
                poly(inner if not back else mark,(u-side*4,v),(tip,top+2),(u+side*2,v+3))
                tuft=4 if cub else 6
                line(eye,2,(tip,top+1),(tip+side,top-2))
                line(eye,1,(tip+side,top-2),(tip+side*2,top-tuft))
                line(ink,1,(tip+side,top),(tip+side*4,top-tuft+2))
                if back:oval(u,v-2,2,1,pale)
            elif manul:
                u+=side*3;v+=4
                oval(u,v,5,5,ink)
                oval(u,v,4,4,shade)
                oval(u,v+1,3,3,'#c88779' if not back else light)
                line(mark,1,(u+side*3,v-2),(u+side*3,v+2))
                line(light,1,(u-2,v-3),(u+1,v-4))
            elif fox or wolf:
                top=v-(12 if fox else 11)
                poly(ink,(u-side*7,v),(u+side*4,top),(u+side*6,top+1),
                     (u+side*5,v+6),(u-side*4,v+7))
                poly(shade,(u-side*5,v),(u+side*4,top+2),(u+side*4,v+6),(u-side*4,v+6))
                poly('#da8477' if not back else light,(u-side*3,v),(u+side*3,top+5),
                     (u+side*3,v+2),(u-side*3,v+2))
                line(light,2,(u-side*6,v),(u+side*2,top+2))
                if fox:poly(ink,(u+side,top+4),(u+side*5,top),(u+side*5,top+6))
            else:
                r=6 if bear or k==6 else 4 if k in (2,5) else 5
                oval(u,v,r,r,ink)
                oval(u,v,r-1,r-1,mark)
                oval(u,v+1,r-2,r-2,shade if back or bear else '#ec957d')
                if back and k in (0,1,2,4):oval(u,v-1,2,1,pale)
                if k==6:line(ink,2,(u-3,v-4),(u+2,v-5))
                line(light,1,(u-2,v-r+2),(u+1,v-r+1))
        oval(x,y,w,12,ink)
        oval(x,y,w-1,11,shade)
        oval(x,y-2,w-2,10,base)
        oval(x-1,y-4,w-4,7,light if not bear else base)
        line(rim,1,(x-7,y-9),(x-3,y-11),(x+3,y-11))
        for side in (-1,1):
            u=x+side*w
            if k in (0,2,7,9):
                poly(base,(u-side*4,y-6),(u+side*2,y-1),(u,y-1),
                     (u+side*3,y+5),(u-side*1,y+4),(u+side*1,y+7),(u-side*6,y+9))
                line(light,2,(u-side*3,y-5),(u+side,y-2))
        if k==0:
            if not front:
                poly(mark,(x-12,y-7),(x-8,y-8),(x-7,y-4),(x-5,y-1),(x-9,y-3))
                line(ink,2,(x-14,y-2),(x-9,y),(x-6,y+1))
            for i in (-1,1):
                poly(mark,(x+dx+i*7,y-10),(x+dx+i*3,y-11),
                     (x+dx+i*2,y-7),(x+dx+i*5,y-8))
            poly(mark,(x+dx-2,y-12),(x+dx+2,y-12),(x+dx+1,y-6),(x+dx,y-4))
        if k in (1,2,4,5):
            for a,b in [(-6,-8),(-2,-6),(1,-9),(5,-7),(8,-6),(-9,-4)]:
                oval(x+a,y+b,1,1,mark if k==2 else ink)
            for side in [-1,1]:
                u=x+side*(w-3)
                if k==4:
                    oval(u,y-3,2,2,ink)
                    spot(u,y-3,base)
                    line(ink,2,(u,y+2),(u-side*2,y+3))
                    oval(u-side*3,y+6,1,1,ink)
                elif k in (1,2):
                    line(mark,2,(u,y-3),(u-side,y-1))
                    oval(u-side,y+3,1,1,mark)
                    spot(u-side*3,y+5,mark)
        if wolf:
            for s in (-1,1):
                poly(shade,(x,y-11),(x+s*9,y-8),(x+s*6,y-4),(x+s*3,y-6),(x,y-1))
                line(mark,1,(x,y-9),(x+s*3,y-8),(x+s*4,y-6))
        if k==0:
            line(ink,1,(x+dx-4,y-8),(x+dx+4,y-8))
            line(ink,1,(x+dx-3,y-5),(x+dx+3,y-5))
        if manul:
            for side in (-1,1):
                u=x+side*11
                oval(u,y+5,10,8,shade)
                oval(u,y+4,9,8,light)
                if not back:
                    oval(u,y+6,8,6,pale)
                    line(buff,2,(u+side*5,y+10),(u+side*2,y+12))
        if lynx or manul:
            for side in (-1,1):
                u=x+side*w
                poly(shade,(u-side*4,y-5),(u+side*3,y+1),(u+side,y+1),
                     (u+side*4,y+7),(u+side,y+6),(u+side*2,y+11),(u-side*8,y+9))
                poly(light,(u-side*5,y-5),(u+side*2,y),(u-side,y),(u+side*2,y+5),
                     (u-side*2,y+3),(u+side,y+9),(u-side*8,y+7))
                if not back:
                    poly(pale,(u-side*7,y),(u+side,y+5),(u-side*3,y+4),(u-side,y+9),
                         (u-side*5,y+7),(u-side*5,y+10),(x,y+11))
                    if lynx:
                        line(mark,2,(u-side*6,y-4),(u-side*3,y-2),(u-side,y+1))
                        line(ink,2,(u-side*3,y+6),(u,y+10))
                        line(mark,1,(u-side*6,y+7),(u-side*3,y+11))
                    else:
                        line(ink,3,(u-side*9,y-2),(u-side*5,y),(u+side,y+1))
                        line(ink,2,(u-side*9,y+2),(u-side*5,y+4),(u,y+7))
            if back:
                for side in (-1,1):
                    line(base,1,(x+side*6,y-7),(x+side*8,y-3),(x+side*8,y))
                return
            for a,b in [(-7,-7),(-3,-9),(0,-6),(4,-9),(7,-7)]:
                line(mark,2,(x+a,y+b),(x+a,y+b+(2 if lynx else 1)))
        if back:return
        mx=x+dx
        for side in (-1,1):
            u=x+side*w
            ex=mx+side*(6 if not cub else 7) - (0 if front else 1)
            if k in (0,2,7,9):
                poly(buff,(u-side*4,y),(u+side*2,y+3),(u-side*1,y+3),(u+side,y+6),
                     (mx,y+12),(mx,y+5))
                poly(pale,(u-side*5,y),(u+side*1,y+2),(u-side*3,y+3),
                     (u-side*1,y+5),(mx,y+10),(mx,y+6))
            if k==0:
                line(mark,2,(u,y-4),(ex+side*4,y-2))
                line(mark,2,(u,y),(ex+side*4,y+2))
                line(ink,2,(u-side*2,y+4),(u-side*6,y+5))
            if wolf:
                poly(shade,(x,y-10),(x+side*9,y-9),(ex+side*3,y-1),
                     (ex,y+4),(mx,y-1))
            if fox:line(shade,2,(ex+side*3,y-2),(ex-side,y+3))
            ey=y+(1 if cub else 0)
            if k not in (8,5,3):
                line(pale,2,(ex-2,ey-5),(ex+1,ey-5))
            if k==8:line(light,1,(ex-2,ey-5),(ex+1,ey-5))
            if manul and not closed:
                oval(ex,ey,4,4,ink)
                oval(ex,ey,3,3,'#e9b756' if not cub else '#b1d7b2')
                oval(ex,ey,2,2,eye)
                line(ink,2,(ex-side*3,ey-2),(ex+side*4,ey-4))
                if not cub:line(shade,2,(ex-side*3,ey-4),(ex+side*4,ey-6))
                spot(ex-1,ey-1,'white')
            elif closed:
                line(eye,2,(ex-2,ey+1),(ex,ey),(ex+2,ey+1))
            else:
                oval(ex,ey,2,3 if not cub else 4,eye)
                if not cub and not bear:
                    line(eye,1,(ex,ey-2),(ex+side*3,ey-3))
                line(iris,1,(ex-1,ey+2),(ex+1,ey+2))
                spot(ex-1,ey-2,'white');spot(ex,ey-2,'white');spot(ex-1,ey-1,'white')
                if cub:spot(ex-1,ey,'white')
            if cub or fox:
                line('#eb8a6c',1,(ex-2,ey+4),(ex+1,ey+4))
        if wolf:
            poly(light,(mx-3,y+3),(mx,y-5),(mx+2,y+3))
        if fox:
            poly(rim,(mx-2,y+3),(mx,y-5),(mx+2,y+3))
        if bear:
            oval(mx,y+6,8,7,'#df9759')
        sy=y+(6 if bear or wolf else 5)
        if wolf or fox:
            if not front:
                poly(buff,(mx-6,y+3),(mx+6,y+2),(mx+13,y+4),(mx+11,y+8),(mx+1,y+11))
                poly(pale,(mx-4,y+3),(mx+6,y+2),(mx+12,y+4),(mx+9,y+7),(mx+2,y+9))
                mx+=6 if wolf else 5
            else:
                sy+=1
        if k==6:
            for side in (-1,1):oval(mx+side*5,sy+1,3,3,ink)
        oval(mx,sy+2,7 if bear else 6,5,buff)
        for i in (-1,1):oval(mx+2*i,sy+1,4,3,pale if not bear else '#ffcf87')
        if k==5:
            # Tear tracks stay dark on top of the white muzzle, even mid-blink.
            for side in (-1,1):
                ex=mx+side*(7 if cub else 6)-(0 if front else 1)
                line(ink,2,(ex-side,y+1),(ex-side,y+4),(ex+side,y+7),(ex+side*2,y+7))
        if k==6:
            for i in (-1,1):line(ink,2,(mx+3*i,sy-1),(mx+5*i,sy),(mx+6*i,sy+2))
        poly(eye,(mx-3,sy-2),(mx+2,sy-2),(mx+2,sy),(mx,sy+2),(mx-2,sy))
        line('#ea8e82' if cat else '#927079',1,(mx-1,sy-2),(mx+1,sy-2))
        line(mark,1,(mx-3,sy+3),(mx-1,sy+3),(mx,sy+2),(mx+1,sy+3),(mx+3,sy+3))
        if habit and k in (3,7) and reach:
            r=5 if k==3 else 3
            oval(mx,sy+3+reach//2,r,reach//2+1,eye)
            if reach>=3:
                oval(mx,sy+reach+2,r-2,1,'#ec7974')
                if k==3:
                    for sign in (-1,1):
                        u=mx+sign*3
                        poly(pale,(u-1,sy+2),(u+1,sy+2),(u,sy+5))
        if habit and (lynx and 2<=key<=5 or manul and 4<=key<=7):
            gape=([0,0,2,3,2,1,0,0] if lynx else [0,0,0,0,2,3,2,1])[key]
            oval(mx,sy+2+gape,2 if gape<3 else 3,gape,eye)
            if gape>1:line('#f18572',1,(mx-1,sy+1+2*gape),(mx+1,sy+1+2*gape))
        if pose==21:oval(mx,sy+4,1,2,'#f0757e')
        if bear:
            line(eye,2,(mx-2,sy-1),(mx+2,sy-1))
        if bear:
            oval(mx,sy-1,4,2,eye)
            line('#a88178',1,(mx-2,sy-2),(mx,sy-2))
        if cat and not cub:
            for i in (-1,1):
                spot(mx+4*i,sy+1,shade)
                line(buff,1,(mx+6*i,sy+1),(mx+10*i,sy))

    habit=24<=pose<32
    walking=32<=pose<40
    key=pose-24 if habit else 0
    sleeping=pose in (4,46)
    rolling=17<=pose<=19
    groom=pose in (20,21)
    front=pose in (6,7,8,9,40,41,42,43)
    back=pose in (8,9,42,43)
    low={10:1,11:4,12:1,13:2,15:6,16:2}.get(pose,0)
    dy={1:1,2:-1,3:1,4:8,10:1,11:-3,12:0,13:2,14:3,15:-5,16:2,
        17:5,18:4,19:5,20:3,21:2,22:-1,23:1}.get(pose,0)
    swing={1:-5,2:5,10:-8,11:-10,12:5,13:7,14:6,15:-11,16:-4}.get(pose,0)
    turn={1:-2,2:2,3:1,4:3,10:1,11:-3,12:-1,13:2,14:4,15:-3,
          16:1,17:-4,18:1,19:3,20:3,21:1,22:-1,23:2}.get(pose,0)
    if habit:
        dy,head_dy,reach,tilt,turn=(curve[key] for curve in TRACKS[k])
        if fox and key in (4,5):low=reach
    if walking:
        cycle=pose-32
        dy=[0,1,0,-1,0,1,0,-1][cycle]
        turn=[0,1,2,1,0,-1,-2,-1][cycle]
    if pose>=44:
        dy=[-1,0,7,0][pose-44]
        turn=[-2,3,2,-1][pose-44]
    if front:
        phase=1 if pose%2 else -1
        if pose>=40:phase=0
        for side in (-1,1):
            foot(40+side*7,36,0,False,False,0,2+phase*side*2 if phase else int(side==(-1 if pose%2 else 1)))
        height=12 if manul else 15
        oval(40,33,15,height,ink)
        oval(40,32,14,height,shade)
        oval(40,32,12,height-1,base)
        if not back:
            poly(buff,(29,28),(51,28),(49,41),(43,46),(36,45),(32,40))
            poly(pale,(31,33),(48,30),(46,39),(44,38),(41,43),(37,40),(36,42))
        head(40,(33 if manul else 25 if lynx else 24)+abs(phase),False,True,back)
        if back:
            oval(40,40,12,8,base)
            if k==0:
                for side in (-1,1):
                    for sy in (34,39,44):
                        line(ink,2,(40+side*11,sy),(40+side*6,sy+1))
            elif k in (1,2,4,5):
                for side in (-1,1):
                    for u,v in [(7,35),(10,40),(5,43)]:
                        r=3 if k==4 else 1 if k==5 else 2
                        oval(40+side*u,v,r,r,mark if k==2 else ink)
                        if r>1:oval(40+side*u,v,r-1,r-1,base)
                        if k==4:spot(40+side*u,v,ink)
            elif wolf:
                poly(shade,(30,32),(50,32),(47,38),(46,36),(40,42),(35,37),(34,39))
            if lynx:
                for side in (-1,1):
                    for a,b in [(9,37),(6,40),(10,42),(7,45)]:
                        oval(40+side*a,b,1,1,mark)
                u=40+phase*2
                line(ink,10,(40,37),(u,44))
                line(shade,8,(40,37),(u,44))
                line(base,6,(40,36),(u,42))
                line(light,2,(38,36),(u-2,40))
                oval(u,45,4,4,eye)
                line(mark,1,(u-2,44),(u,42))
            elif manul:
                # Keep the low, ringed tail on the same side through a stride.
                for side in (-1,1):
                    line(shade,2,(40+side*8,35),(40+side*11,40),(40+side*10,43))
                    line(light,1,(40+side*6,33),(40+side*9,39))
                end=57+phase
                path=[(40,39),(41,44),(47,48),(53,47),(end,41-phase*2)]
                for width,col in [(12,ink),(10,shade),(8,base)]:
                    line(col,width,*path)
                line(light,2,(40,38),(42,42),(48,45),(52,44))
                for a,b in [((35,43),(44,40)),((39,49),(46,43)),((49,52),(48,44)),((56,49),(52,43))]:
                    line(mark,2,a,b)
                oval(*path[-1],5,5,ink)
                oval(end-1,39-phase*2,2,1,mark)
            elif not bear:
                if not phase:phase=.5 if pose%2 else -.5
                path=[(40,40),(40,46),(40+phase*7,49),(40+phase*13,45),(40+phase*14,39)]
                path=[(round(a),b) for a,b in path]
                width=10 if fox or wolf or k==2 else 4 if k==3 else 6
                line(ink,width+2,*path)
                line(base,width,*path)
                line(light,max(1,width-3),*path)
                if k in (0,1,2,4,5):
                    line(mark,2,(40+phase*4,46),(40+phase*3,50))
                    line(mark,2,(40+phase*8,46),(40+phase*10,50))
                tip=5 if fox or wolf or k==2 else 4 if k==3 else 2
                oval(*path[-1],tip,tip,pale if fox else mark)
            else:oval(40,40,4,4,mark)
    else:
        h=[11,9,11,10,12,8,10,10,14,8,9,13][k]
        hip=27 if cub else 22 if k in (1,5,6,7) else 26 if k==4 else 24
        shoulder=46 if cub else 48
        y=33+dy+2*int(cub)-5*int(k==5)-int(bear)-2*int(wolf)
        if lynx:y-=4
        if manul:
            y=min(41,y+5)
            hip+=2
        if habit and k==2 and reach>=6:
            # Lower the tail behind the hindquarters before folding it across the paws.
            bend=min(1,reach/13)
            curve=[(hip-4,y),(11,y+2),(8,y+3),(10,round(y+8*bend)),(16,49)]
            line(ink,10,*curve)
            line(base,8,*curve)
        else:tail(hip-5,y,turn)
        def stride(back,far):
            if not walking:
                dx=swing if back else -swing
                return (-dx*3//4 if far else dx), (2 if far else 3) if dx<0 else 0
            # Four-beat lateral walk. Feet travel backwards during support,
            # then arc forward while unloaded, offset by a quarter cycle.
            phase=(cycle+4*far+2*back)%8
            length=[6,6,5,6,5,7,6,7,4,5,7,4][k]
            dx=round(length*[1,.6,.2,-.2,-.6,-1,-.45,.55][phase])
            lift=[0,0,0,0,0,1,4,3][phase]
            return dx,lift
        if not sleeping and not rolling:
            for side in (-1,1):
                dx,lift=stride(side<0,True)
                if habit and side>0:
                    if k==0:dx=reach-3
                    if bear:dx,lift=8-reach,reach//3
                    if fox:dx=-reach//2
                foot(hip+6 if side<0 else shoulder+4,y,dx,side<0,True,low,lift)
        # Broad shoulders, shallow dip at the loin, raised belly.
        for r,c in [(1,ink),(0,shade)]:
            oval(hip,y,10+r,h+r,c)
            oval(shoulder-1,y+1 if manul else y-1,11+r,h-1+r if manul else h+1+r,c)
            d.rectangle((hip,y-h-r+1,shoulder,y+h+r-2),fill=c)
        oval(hip,y-1,10,h-1,base)
        oval(shoulder-1,y if manul else y-3,11,h-1 if manul else h,base)
        d.rectangle((hip,y-h+2,shoulder,y+h-4),fill=base)
        line(light,3,(hip-6,y-h+3),(hip,y-h+1),(hip+11,y-h+3),(shoulder-4,y-h))
        line(rim,1,(hip-5,y-h+2),(hip-2,y-h+1),(hip+2,y-h+1))
        if k==5:
            # Cut a high tuck behind the ribcage, leaving the far legs intact.
            poly((0,0,0,0),(hip+6,y+5),(hip+10,y+3),(hip+14,y+4),(shoulder-7,y+8),
                 (shoulder-7,y+10),(hip+6,y+10))
            line(ink,1,(hip+5,y+6),(hip+10,y+3),(hip+14,y+4),(shoulder-7,y+8))
            line(pale,2,(hip+5,y+4),(hip+10,y+2),(hip+15,y+3),(shoulder-6,y+7))
        elif not bear:
            poly(buff,(hip+3,y+h-4),(shoulder,y+h-7),(shoulder+4,y+h-2),
                 (shoulder-7,y+h-2),(hip+6,y+h))
            if k!=6:line(pale,2,(hip+6,y+h-4),(shoulder-3,y+h-5))
        if not sleeping and not rolling:
            dx,lift=stride(True,False)
            if habit and fox:dx=-reach
            foot(hip-3,y+2,dx,True,False,low,lift)
            oval(hip-2,y+2,6,h-2,base)
            line(light,2,(hip-5,y-3),(hip-7,y+2),(hip-5,y+5))
            dx,lift=stride(False,False)
            if habit:
                if lynx:dx,lift=reach//2,reach
                if k==0:dx=reach
                if k==4:dx,lift=reach,[0,3,5,4,0,3,2,0][key]
                if k==6 or fox:dx=reach
                if bear:dx,lift=reach-4,(12-reach)//3
            foot(shoulder-3,y+1,dx,False,False,low,lift)
            oval(shoulder-3,y,6,h-2,base)
        else:
            for a in [hip+1,shoulder-3,shoulder+6]:
                oval(a,y+9,7,4,ink)
                oval(a,y+8,6,4,base if bear else pale)
        coat_marks(hip-3,y-h+1,shoulder-hip+3)
        if bear:
            oval(41,y-10,10,8,mark)
            oval(41,y-10,9,7,base)
            line(light,2,(33,y-14),(38,y-17),(43,y-17))
            poly(shade,(39,y-11),(48,y-17),(54,y-13),(59,y+3),(52,y+10),(43,y+7))
            line(light,2,(19,y-6),(22,y-10),(26,y-11))
            for a,b in ((26,1),(32,-6),(35,5),(22,6),(41,-9)):
                line(shade,1,(a,y+b),(a+2,y+b+1))
            poly('#f0bb6a',(47,y+1),(51,y+3),(57,y),(53,y+6),(49,y+5))
        if wolf:
            poly(shade,(49,y-14),(41,y-17),(35,y-10),(38,y-10),(34,y-4),(39,y-5),
                 (36,y),(41,y-1),(43,y+5),(51,y+5))
            poly(base,(46,y-14),(40,y-13),(37,y-9),(41,y-10),(38,y-5),(43,y-7),(41,y-2),(50,y+2))
            line(light,2,(44,y-13),(41,y-11))
        if wolf or fox or k in (0,2,6,10):
            x=shoulder
            poly(buff,(x-5,y-9),(x+9,y-6),(x+7,y+8),(x+5,y+6),
                 (x+1,y+11),(x,y+7),(x-3,y+8),(x-3,y+4),(x-6,y+5))
            poly(pale,(x-4,y-3),(x+7,y-6),(x+6,y+4),(x+4,y+2),(x+1,y+7),(x,y+4),(x-2,y+5))
        if rolling:
            for i,x in enumerate([23,31,43,49]):
                px=x+(-1 if i<2 else 1)*(pose-17)*3
                line(shade,8,(x,y-1),(px,y-12))
                oval(px,y-12,4,4,buff)
                oval(px,y-12,2,2,'#c36d61')
        hx=54 if mane else 56 if not cub else 53
        hy=25+dy+(2 if cub else 0)
        if sleeping:hy=37 if mane else 41
        if groom: hx-=4;hy+=6
        if pose in (22,23):hx+=pose-21
        if rolling:hy=(33 if mane else 36)+pose-18
        if pose in (10,11,15):hx+=1
        if wolf or fox or mane:hy=max(hy,25 if mane else 23)
        if mane:hx=min(53,hx)
        if k==5:hy-=3
        if wolf or fox:hx=min(55,hx)
        if habit:
            hy+=head_dy-dy
            if k==0:hx=min(57,hx+reach//8);hy-=reach//6
            if k==5:hx-=reach//2
            if k==2:hx-=reach//4
            if wolf:hx-=reach;hy=max(hy,27 if tilt>15 else 26)
            if mane:hy=max(25,hy)
            if fox:hy=max(26 if tilt else 23,hy)
        if walking:hy-=dy
        if lynx:hy=max(25,hy+1)
        if manul:
            hx=min(hx,54) if not habit else 54-min(2,reach//2)
            hy=min(41,hy+8) if not sleeping and not rolling else hy
            if rolling:hy+=2
        if lynx and habit:
            hx-=reach//3
            hy+=1 if key in (4,6) else 0
        closed=pose in (3,4,18,20,23,46) or habit and (
            k in (0,2,3,7) and 2<=key<=5 or fox and key==6)
        if habit and tilt:
            body=image
            image=Image.new('RGBA',body.size)
            d=ImageDraw.Draw(image)
            head(hx,hy,closed)
            image=image.rotate(tilt,resample=Image.Resampling.NEAREST,center=(hx,hy))
            body.alpha_composite(image)
            image=body
            d=ImageDraw.Draw(image)
        else:head(hx,hy,closed,habit and (k==5 and reach>=5 or lynx and key in (3,4) or manul and key in (4,5,6)))
        if habit and k==0:
            # Keep the stretched forepaw readable below the cheek.
            u=46+reach
            line(ink,6,(u-5,50),(u+3,51))
            line(pale,4,(u-5,50),(u+3,51))
            spot(u+1,52,buff)
        if habit and k==1:
            # Foreleg folds at the wrist. Expose the paw against the cheek.
            u=48+reach;v=49-reach
            for col,width in [(ink,8),(shade,6),(base,4)]:
                line(col,width,(44,38),(49,43),(u,v))
            oval(u,v,4,4,ink)
            oval(u,v-1,3,3,pale)
            for j in (-2,0,2):spot(u+j,v-3,shade)
        if habit and k==2 and reach>=6:
            end=14+round(reach*1.75)
            for col,width,off in [(ink,11,0),(shade,9,0),(base,8,-1),(light,4,-2)]:
                line(col,width,(10,45+off),(17,50+off),(end-5,50+off),(end,48+off))
            for u in range(21,end-2,8):line(mark,3,(u,46),(u+1,53))
            oval(end,48,5,5,mark)
            oval(end,47,3,3,shade)
        if habit and bear and 2<=key<=6:
            for j in range(3):
                u=40-j*4+(key%2)*4
                oval(u,51-(j+key)%3*2,1,1,shade)
        if habit and k==4:
            u=46+reach
            v=50-[0,3,5,4,0,3,2,0][key]
            line(ink,6,(u-5,v-1),(u+3,v))
            line(pale,4,(u-5,v-1),(u+3,v))
            for j in (0,2):spot(u+j,v+1,shade)
        if groom:
            line(ink,8,(47,47),(54,hy+11))
            line(base,6,(47,47),(54,hy+11))
            oval(54,hy+11,4,3,pale)
        if rolling:
            angle=(pose-18)*15
            # Rotate with padding, then keep the whole contour one pixel in
            # from the atlas boundary. Long tails move farther than the body.
            canvas=Image.new("RGBA",(112,96))
            canvas.paste(image,(16,16))
            canvas=canvas.rotate(angle,resample=Image.Resampling.NEAREST,center=(56,53))
            left,top,right,bottom=canvas.getbbox()
            sx=max(right-78,min(16,left-2))
            sy=max(bottom-62,min(16,top-2))
            image=canvas.crop((sx,sy,sx+80,sy+64))
            d=ImageDraw.Draw(image)
        if pose in (22,23):
            x,y=34,12 if pose==22 else 8
            poly('#e03857',(x,y+5),(x-5,y),(x-5,y-3),(x-2,y-4),(x,y-2),(x+2,y-4),(x+5,y-3),(x+5,y))
            line('#ff9694',2,(x-3,y-2),(x-2,y-2))

    # One continuous ink contour. Shadow stays at ground level during a leap.
    out=Image.new('RGBA',image.size)
    radius=18 if low>3 else 25
    ImageDraw.Draw(out).ellipse((40-radius,50,40+radius,57),fill=(48,21,34,75))
    mask=image.getchannel('A').filter(ImageFilter.MaxFilter(3))
    out.paste(ink,(0,0,*image.size),mask)
    out.alpha_composite(image)
    return out
