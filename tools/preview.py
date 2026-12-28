"""Optional illustrated field guide. Pass a local CJK font to render the labels."""
from pathlib import Path
import sys
import re
from PIL import Image, ImageDraw, ImageFont
from animals import frame

def guide(font):
    names = ['老虎','花豹','雪豹','狮子','美洲豹','猎豹','美洲狮','灰狼','棕熊','赤狐','猞猁','兔狲']
    title = ImageFont.truetype(font, 23)
    captions = ['伸懒腰','磨爪','卷尾小憩','打哈欠','探爪','举目巡视','伏低潜行','仰头长嗥','刨土觅食','侧耳扑猎','竖耳听风','伏地探头']
    small = ImageFont.truetype(font, 18)
    # Use the same exposure times as the in-game field guide.
    gait=(Path(__file__).resolve().parents[1]/'src/Core/Gait.cs').read_text(encoding='utf8')
    timings={name:[int(t.strip()) for t in track.split(',')]
             for name,track in re.findall(r'\["(\w+)"\]\s*= new\[\] \{ ([0-9, ]+) \}',gait)}
    ids='tiger leopard snow lion jaguar cheetah cougar wolf bear fox lynx manul'.split()
    pages = []
    # 125 ms per sample, with the juvenile imitating the adult a beat later.
    for n in range(34):
        page = Image.new("RGB", (1440, 760), "#f7ecd2")
        draw = ImageDraw.Draw(page)
        for k, name in enumerate(names):
            x, y = k%6*240, k//6*380
            if (k+k//6)%2:
                draw.rectangle((x,y,x+239,y+379), "#efe2c4")
            draw.line((x,y+379,x+239,y+379), "#ccae81", 2)
            draw.text((x+120,y+325),name,font=title,anchor="mm",fill="#493447")
            draw.text((x+120,y+354),captions[k],font=small,anchor="mm",fill="#784830")
            for sign in (-1,1):
                u=x+120+sign*63
                draw.polygon([(u-4,y+326),(u,y+322),(u+4,y+326),(u,y+330)],"#b38950")
            for cub in (False,True):
                t=(n-3*cub-k%3)%34
                if t<16:
                    half=t//8
                    beats=timings[ids[k]][3*half:3*half+3]
                    pose=24+4*half+sum(125*(t%8)>=beat for beat in beats)
                else:
                    pose=32+t-20 if 20<=t<28 else 3 if t==30 else 0
                animal=frame(k,0,cub,k==3 and not cub,pose)
                scale = 2 if cub else 3
                sprite = animal.resize((80*scale,64*scale), Image.Resampling.NEAREST)
                page.paste(sprite,(x+120-40*scale,y+(186 if cub else 4)),sprite)
        pages.append(page)
    path = Path(__file__).resolve().parents[1]/'docs'/'wildlands.gif'
    pages[0].save(path,save_all=True,append_images=pages[1:],loop=0,
                  duration=[120,130]*17,disposal=1)

if __name__ == "__main__":
    guide(sys.argv[1])
