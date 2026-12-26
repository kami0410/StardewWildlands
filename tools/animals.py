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
]
RARE = [
    "383249 675f80 9a95b4 cecde0 eceff3 fffef4",
    "602f2c 904022 c56a23 fba833 ffda5b fff3b6",
    "623650 965264 c98082 efafb0 ffdbca fff6e2"
]

def frame(k, coat, cub, mane, pose):
    ink,mark,shade,base,light,rim=['#'+c for c in (RARE[coat-1] if coat else COATS[k]).split()]
    image=Image.new('RGBA',(80,64))
    d=ImageDraw.Draw(image)
    fox,wolf,bear=k==9,k==7,k==8
    cat=k<7
    pale='#fff4d6' if k not in (2,7) else '#fffbed'
    buff='#e9ba85' if k not in (2,7) else '#bebed0'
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
        if bear:
            oval(x-1,y-3,4,4,mark)
            oval(x-2,y-4,3,2,base)
            return
        if fox or wolf:
            # Brush trails behind the pelvis and flexes at the root.
            tip=(20 if not cub else 23)+turn if fox else 39+turn
            poly(mark,(x+2,y-2),(13,tip-4),(6,tip-4),(2,tip-10),(2,tip+1),(4,tip+9),
                 (11,tip+13),(x,y+4))
            poly(base,(x+1,y),(14,tip-3),(7,tip-2),(3,tip-6),(4,tip+4),(10,tip+9),(x, y+3))
            if fox:
                poly(pale,(2,tip-9),(6,tip-4),(11,tip-4),(9,tip),(12,tip+3),(8,tip+3),
                     (8,tip+8),(4,tip+6),(2,tip+2))
                line(light,2,(13,tip-3),(17,tip-1),(21,y))
            else:
                poly(shade,(2,tip+2),(6,tip-3),(12,tip-4),(10,tip+2),(8,tip+6),(5,tip+8))
                poly(mark,(2,tip+1),(5,tip+5),(9,tip+7),(6,tip+8),(11,tip+12),(5,tip+10))
            return
        height=[16,11,16,12,9,14,7][k]
        t=y-height+turn
        w=[5,4,7,3,5,4,5][k]
        path=[(x+1,y),(14,y+3),(10,y+2),(7,y-2),(6,t+3),(9,t),(12,t+1)]
        if k==2:
            path=[(x+1,y),(13,y+4),(8,y+2),(6,y-4),(7,t+4),(11,t),(14,t+2)]
        if k in (5,6):
            path=[(x+1,y-2),(14,y+3),(10,y+6),(6,y+4),(6,y-1),(7,t+6),(10,t+5)]
        line(ink,w+2,*path)
        line(shade,w,*path)
        line(light,w-2,*[(a,b-1) for a,b in path])
        if k in (0,1,2,4,5):
            if k!=5:line(mark,2,(6-w//2,t+4),(6+w//2,t+5))
            line(mark,2,(10,y),(8,y+4))
            if k!=5: line(mark,2,(12,y+1),(13,y+5))
        oval(*path[-1],3 if k in (2,3) else 2,3 if k==3 else 2,mark)
        if k==3:
            poly(mark,(10,t-1),(15,t-3),(13,t+3),(10,t+3))
            line(shade,1,(10,t),(13,t-1))

    def foot(x,y,dx,back,far,low,raise_by=0):
        width=5 if bear else 3 if k in (5,9) or cub else 4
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
        if k==0:line(mark,2,(knee-width+1,h-5),(knee+1,h-4))

    def coat_marks(x,y,length,height):
        if k==0:
            for a in (0,8,16):
                poly(mark,(x+a,y+1),(x+a+4,y),(x+a+6,y+3),(x+a+4,y+2),
                     (x+a+4,y+8),(x+a+1,y+12),(x+a+1,y+5))
            line(mark,2,(x-2,y+9),(x+1,y+12),(x,y+15))
            line(mark,2,(x+11,y+12),(x+14,y+14),(x+15,y+17))
        elif k in (1,2,4,5):
            for i in range(3):
                for j in range(4):
                    u=x+7*j+3*(i%2)
                    v=y+3+6*i+((j*3+i*2)%4)-1
                    if v>=y+height-2 or u>x+length-3:continue
                    if k==5:oval(u,v,1,1,mark)
                    elif k==2 and (i+j)%2==0:
                        line(mark,2,(u-2,v),(u-1,v-2),(u+2,v-1),(u+2,v+1))
                        spot(u,v+2,shade)
                    elif (i+j)%3==1:line(mark,2,(u,v),(u+1,v+1))
                    else:
                        oval(u,v,3 if k==4 else 2,2,mark)
                        oval(u,v,2 if k==4 else 1,1,shade if k==4 else base)
                        spot(u+2,v,base)
                        if k==4:spot(u,v,ink)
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
        dx=0 if front else (3 if cub or bear else 5)
        w=15 if k in (0,2,4,8) or cub else 13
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
            if fox or wolf:
                top=v-(12 if fox else 11)
                poly(ink,(u-side*7,v),(u+side*4,top),(u+side*6,top+1),
                     (u+side*5,v+6),(u-side*4,v+7))
                poly(shade,(u-side*5,v),(u+side*4,top+2),(u+side*4,v+6),(u-side*4,v+6))
                poly('#da8477' if not back else light,(u-side*3,v),(u+side*3,top+5),
                     (u+side*3,v+2),(u-side*3,v+2))
                line(light,2,(u-side*6,v),(u+side*2,top+2))
            else:
                r=6 if bear or k==6 else 5
                oval(u,v,r,r,ink)
                oval(u,v,r-1,r-1,mark)
                oval(u,v+1,r-2,r-2,base if back or bear else '#ec957d')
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
                oval(x+a,y+b,1,1,mark)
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
            if wolf:
                poly(shade,(x,y-10),(x+side*9,y-9),(ex+side*3,y-1),
                     (ex,y+4),(mx,y-1))
            if k==5: line(mark,2,(ex-side,y+1),(ex,y+6),(ex+side*1,y+8))
            if fox:line(shade,2,(ex+side*3,y-2),(ex-side,y+3))
            ey=y+(1 if cub else 0)
            if k not in (8,5,3):
                line(pale,2,(ex-2,ey-5),(ex+1,ey-5))
            if k==8:line(light,1,(ex-2,ey-5),(ex+1,ey-5))
            if closed:
                line(eye,2,(ex-2,ey+1),(ex,ey),(ex+2,ey+1))
            else:
                oval(ex,ey,2,3 if not cub else 4,eye)
                if not cub and not bear:
                    line(eye,1,(ex,ey-2),(ex+side*3,ey-3))
                if k==5:line(mark,1,(ex-1,ey+2),(ex+side,ey+6))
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
        oval(mx,sy+2,7 if bear else 6,5,buff)
        for i in (-1,1):oval(mx+2*i,sy+1,4,3,pale if not bear else '#ffcf87')
        poly(eye,(mx-3,sy-2),(mx+2,sy-2),(mx+2,sy),(mx,sy+2),(mx-2,sy))
        line('#ea8e82' if cat else '#927079',1,(mx-1,sy-2),(mx+1,sy-2))
        line(mark,1,(mx-3,sy+3),(mx-1,sy+3),(mx,sy+2),(mx+1,sy+3),(mx+3,sy+3))
        if pose==21:oval(mx,sy+4,1,2,'#f0757e')
        if bear:
            line(eye,2,(mx-2,sy-1),(mx+2,sy-1))
        if cat and not cub:
            for i in (-1,1):
                spot(mx+4*i,sy+1,shade)
                line(buff,1,(mx+6*i,sy+1),(mx+10*i,sy))

    sleeping=pose==4
    rolling=17<=pose<=19
    groom=pose in (20,21)
    front=pose in (6,7,8,9)
    back=pose in (8,9)
    low={10:1,11:4,12:1,13:2,15:6,16:2}.get(pose,0)
    dy={1:1,2:-1,3:1,4:8,10:1,11:-3,12:0,13:2,14:3,15:-5,16:2,
        17:5,18:4,19:5,20:3,21:2,22:-1,23:1}.get(pose,0)
    swing={1:-5,2:5,10:-8,11:-10,12:5,13:7,14:6,15:-11,16:-4}.get(pose,0)
    turn={1:-2,2:2,3:1,4:3,10:1,11:-3,12:-1,13:2,14:4,15:-3,
          16:1,17:-4,18:1,19:3,20:3,21:1,22:-1,23:2}.get(pose,0)
    if front:
        phase=1 if pose%2 else -1
        for side in (-1,1):
            foot(40+side*7,36,0,False,False,0,2+phase*side*2)
        oval(40,33,15,15,ink)
        oval(40,32,14,15,shade)
        oval(40,32,12,14,base)
        if not back:
            poly(buff,(29,28),(51,28),(49,41),(43,46),(36,45),(32,40))
            poly(pale,(31,33),(48,30),(46,39),(44,38),(41,43),(37,40),(36,42))
        head(40,25+phase,False,True,back)
        if back:
            oval(40,40,12,8,base)
            if not bear:
                path=[(40,40),(40,46),(40+phase*7,49),(40+phase*13,45),(40+phase*14,39)]
                line(ink,10 if fox or wolf else 7,*path)
                line(light,8 if fox or wolf else 5,*path)
                oval(*path[-1],4,4,pale if fox else mark)
            else:oval(40,40,4,4,mark)
    else:
        h=(14 if bear else 8 if k in (5,9) else 10)+int(not cub and k in (0,2,4))
        hip=27 if cub else 24
        shoulder=46 if cub else 48
        y=33+dy+2*int(cub)-2*int(k==5)-int(bear)
        tail(hip-5,y,turn)
        if not sleeping and not rolling:
            for side in (-1,1):
                foot(hip+6 if side<0 else shoulder+4,y,-swing*3//4 if side<0 else swing*3//4,
                     side<0,True,low,2 if swing*side>0 else 0)
        # Broad shoulders, shallow dip at the loin, raised belly.
        for r,c in [(1,ink),(0,shade)]:
            oval(hip,y,10+r,h+r,c)
            oval(shoulder-1,y-1,11+r,h+1+r,c)
            d.rectangle((hip,y-h-r+1,shoulder,y+h+r-2),fill=c)
        oval(hip,y-1,10,h-1,base)
        oval(shoulder-1,y-3,11,h,base)
        d.rectangle((hip,y-h+2,shoulder,y+h-4),fill=base)
        line(light,3,(hip-6,y-h+3),(hip,y-h+1),(hip+11,y-h+3),(shoulder-4,y-h))
        line(rim,1,(hip-5,y-h+2),(hip-2,y-h+1),(hip+2,y-h+1))
        if not bear:
            poly(buff,(hip+3,y+h-4),(shoulder,y+h-7),(shoulder+4,y+h-2),
                 (shoulder-7,y+h-2),(hip+6,y+h))
            if k!=6:line(pale,2,(hip+6,y+h-4),(shoulder-3,y+h-5))
        if not sleeping and not rolling:
            foot(hip-3,y+2,swing,True,False,low,3 if swing<0 else 0)
            oval(hip-2,y+2,6,h-2,base)
            line(light,2,(hip-5,y-3),(hip-7,y+2),(hip-5,y+5))
            foot(shoulder-3,y+1,-swing,False,False,low,3 if swing>0 else 0)
            oval(shoulder-3,y,6,h-2,base)
        else:
            for a in [hip+1,shoulder-3,shoulder+6]:
                oval(a,y+9,7,4,ink)
                oval(a,y+8,6,4,base if bear else pale)
        coat_marks(hip-3,y-h+1,shoulder-hip+3,2*h)
        if bear:
            poly(shade,(39,y-11),(48,y-17),(54,y-13),(59,y+3),(52,y+10),(43,y+7))
            line(light,2,(19,y-6),(22,y-10),(26,y-11))
            for a,b in ((26,1),(32,-6),(35,5),(22,6),(41,-9)):
                line(shade,1,(a,y+b),(a+2,y+b+1))
            poly('#f0bb6a',(47,y+1),(51,y+3),(57,y),(53,y+6),(49,y+5))
        if wolf or fox or k in (0,2,6):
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
        head(hx,hy,pose in (3,4,18,20,23))
        if groom:
            line(ink,8,(47,47),(54,hy+11))
            line(base,6,(47,47),(54,hy+11))
            oval(54,hy+11,4,3,pale)
        if rolling:
            angle=(pose-18)*15
            image=image.rotate(angle,resample=Image.Resampling.NEAREST,center=(40,37),
                               translate=(5 if angle>0 and fox else -2 if mane else 0,
                                          -5 if angle>0 and wolf else 5 if angle<0 and fox else 0))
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
