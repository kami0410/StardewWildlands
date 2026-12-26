"""Optional illustrated field guide. Pass a local CJK font to render the labels."""
from pathlib import Path
import sys
from PIL import Image, ImageDraw, ImageFont
from animals import frame

def guide(font):
    names = ['老虎','花豹','雪豹','狮子','美洲豹','猎豹','美洲狮','灰狼','棕熊','赤狐']
    title = ImageFont.truetype(font, 23)
    pages = []
    # Long holds let the eye compare coat patterns. Stagger the blinks and paws.
    for n in range(16):
        page = Image.new("RGB", (1200, 720), "#f7ecd2")
        draw = ImageDraw.Draw(page)
        for k, name in enumerate(names):
            x, y = k%5*240, k//5*360
            if k%2:
                draw.rectangle((x,y,x+239,y+359), "#efe2c4")
            draw.line((x,y+359,x+239,y+359), "#ccae81", 2)
            draw.text((x+120,y+325),name,font=title,anchor="mm",fill="#493447")
            for sign in (-1,1):
                u=x+120+sign*63
                draw.polygon([(u-4,y+326),(u,y+322),(u+4,y+326),(u,y+330)],"#b38950")
            for cub in (False,True):
                pose=3 if n==((k+3*cub)%6)+1 else 0
                if n>=8:
                    pose=[0,1,0,2][(n+k+2*cub)%4]
                animal=frame(k,0,cub,k==3 and not cub,pose)
                scale = 2 if cub else 3
                sprite = animal.resize((80*scale,64*scale), Image.Resampling.NEAREST)
                page.paste(sprite,(x+120-40*scale,y+(186 if cub else 4)),sprite)
        pages.append(page)
    path = Path(__file__).resolve().parents[1]/'docs'/'wildlands.gif'
    pages[0].save(path,save_all=True,append_images=pages[1:],loop=0,
                  duration=[900]+[140]*6+[520]+[175]*8,disposal=1)

if __name__ == "__main__":
    guide(sys.argv[1])
