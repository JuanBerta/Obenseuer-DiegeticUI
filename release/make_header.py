import random
from PIL import Image, ImageDraw, ImageFilter, ImageFont
W,H=1300,372
FD="/usr/share/fonts/truetype/dejavu/"
def F(n,s): return ImageFont.truetype(FD+n,s)
mono=lambda s:F("DejaVuSansMono.ttf",s); monob=lambda s:F("DejaVuSansMono-Bold.ttf",s); sans=lambda s:F("DejaVuSans.ttf",s); sansb=lambda s:F("DejaVuSans-Bold.ttf",s)
random.seed(7)
# dark blurred "game scene" background
bg=Image.new("RGB",(W,H),(18,16,14)); d=ImageDraw.Draw(bg)
for _ in range(40):
    x=random.randint(-100,W);y=random.randint(-50,H);w=random.randint(60,260);h=random.randint(40,200);c=random.randint(20,44)
    d.rectangle([x,y,x+w,y+h],fill=(c,c-2,c-5))
for x in range(700,W,90): d.rectangle([x,0,x+14,H],fill=(30,28,25))
bg=bg.filter(ImageFilter.GaussianBlur(26))
ov=Image.new("RGBA",(W,H),(0,0,0,0)); od=ImageDraw.Draw(ov)
for x in range(W): od.line([(x,0),(x,H)],fill=(10,9,8,int(max(0,200-x*0.16))))
bg=Image.alpha_composite(bg.convert("RGBA"),ov)
img=bg; d=ImageDraw.Draw(img)
OCH=(214,168,72); CREAM=(240,232,214); MUTE=(160,152,134)
# left text
d.text((48,52),"O B E N S E U E R",font=monob(17),fill=OCH)
d.text((46,84),"POCKET HUD",font=monob(66),fill=CREAM)
d.line([(48,170),(430,170)],fill=OCH,width=3)
d.text((48,188),"A clean HUD for your needs, the clock",font=sansb(20),fill=CREAM)
d.text((48,216),"and money, expectations and addictions.",font=sansb(20),fill=CREAM)
x=48
for t in ["NEEDS LIST","CLOCK + MONEY","PLAIN MENUS"]:
    w=d.textlength(t,font=monob(14))+24
    d.rounded_rectangle([x,256,x+w,286],radius=4,outline=(120,104,70),width=2,fill=(30,27,22))
    d.text((x+12,263),t,font=monob(14),fill=(226,208,160)); x+=w+10
d.text((48,326),"BepInEx 6 mod  ·  formerly Diegetic UI  ·  v1.3.0",font=sans(14),fill=MUTE)
# right: plain HUD mock
def panel(box,a=190):
    p=Image.new("RGBA",(box[2]-box[0],box[3]-box[1]),(14,13,12,a)); img.alpha_composite(p,(box[0],box[1]))
    ImageDraw.Draw(img).rectangle(box,outline=(70,64,54),width=1)
# clock + money top right
d.text((1285,18),"Monday  00:17",font=monob(22),fill=CREAM,anchor="ra")
d.text((1285,48),"11 805 OC   4 704 RM",font=mono(18),fill=(226,208,160),anchor="ra")
# needs list
panel((1010,86,1290,350))
rows=[("Health",94,(190,60,50)),("Mental wellbeing",40,(80,130,200)),("Satiety",87,(130,170,70)),("Hydration",61,(70,150,190)),("Rest",84,(130,170,70)),("Toilet reserve",80,(150,130,90)),("Cleanliness",87,(130,170,70))]
y=100
for n,v,c in rows:
    d.text((1024,y),n,font=sans(14),fill=CREAM)
    d.text((1276,y),str(v),font=sansb(14),fill=CREAM,anchor="ra")
    d.rectangle([1024,y+22,1276,y+28],fill=(44,40,34)); d.rectangle([1024,y+22,1024+int(252*v/100),y+28],fill=c)
    y+=34
# expectations/addictions
panel((700,86,990,236))
d.text((714,98),"Expectations",font=sansb(14),fill=OCH)
d.text((976,98),"High  72",font=sansb(14),fill=CREAM,anchor="ra")
d.rectangle([714,124,976,132],fill=(44,40,34)); d.rectangle([714,124,714+int(262*.72),132],fill=(214,168,72)); d.line([(845,120),(845,136)],fill=CREAM,width=1)
d.text((714,150),"Addictions",font=sansb(14),fill=OCH)
for i,(n,t) in enumerate([("Alcohol","craves 34"),("Smoking","craves 61"),("Mushrooms","craves 8")]):
    d.text((714,174+i*20),n,font=sans(13),fill=CREAM); d.text((976,174+i*20),t,font=sans(13),fill=MUTE,anchor="ra")
# notification box
panel((700,252,990,300),a=215)
d.text((714,262),"Picked up",font=sansb(13),fill=OCH); d.text((714,280),"Master Lock Pick Set  × 1",font=sans(14),fill=CREAM)
# equipped item
panel((700,312,860,352),a=215); d.text((712,322),"Flashlight  100%",font=sans(14),fill=CREAM)
img=img.convert("RGB")
d=ImageDraw.Draw(img); d.rectangle([0,0,W-1,H-1],outline=(55,50,42),width=2)
img.save("header.png"); img.convert("RGB").save("header.jpg",quality=90)
