"""Procedural brass emblems, textures and the glass badges used by the WPF client."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter,ImageColor,ImageChops
from math import pi,cos,sin
import random
random.seed(386)
D=Path(__file__).resolve().parents[1]/'desktop'/'Style'
D.mkdir(exist_ok=True)
S=5
def sheet():
 global im,draw
 im=Image.new('RGBA',(100*S,100*S))
 draw=ImageDraw.Draw(im)
def p(a):return [round(v*S) for v in a]
def oval(box,col,line=None,w=1):draw.ellipse(p(box),fill=col,outline=line,width=round(w*S))
def pill(box,r,col,line=None,w=1):draw.rounded_rectangle(p(box),round(r*S),fill=col,outline=line,width=round(w*S))
def poly(pts,col,line=None,w=1):
 pts=[tuple(p(pt)) for pt in pts];draw.polygon(pts,fill=col)
 if line:draw.line([*pts,pts[0]],line,width=round(w*S),joint='curve')
def line(pts,col,w=1):draw.line([tuple(p(pt)) for pt in pts],col,width=round(w*S),joint='curve')
def file(name,size=144):
 out=im.resize((size,size),Image.Resampling.LANCZOS);out.save(D/(name+'.png'));return out
def circle(r,col,y=50):oval((50-r,y-r,50+r,y+r),col)
def ring():
 for r,c in [(49,'#211019'),(46,'#713815'),(44,'#fbda85'),(42,'#a9531a'),(39,'#622512'),(37,'#fff1a8'),(36,'#552411')]:circle(r,c)
 for a in range(0,360,30):
  x=50+40*cos(a*pi/180);y=50+40*sin(a*pi/180);oval((x-1,y-1,x+1,y+1),'#ffea94')
def star(x,y,r,col,b=None,n=5,inner=.56):
 poly([(x+r*(inner if i%2 else 1)*sin(pi*i/n),y-r*(inner if i%2 else 1)*cos(pi*i/n)) for i in range(2*n)],col,b,2)
sheet()
ring()
for r in range(36,0,-1):circle(r,(24,125-r*2,135-r*2,255))
star(50,49,34,'#125b63',None,12,.52)
a='#321517'
gold='#d78722'
cream='#fff5c1'
pill((60,32,91,68),10,'#b85814',a,4);pill((64,38,85,62),7,'#133740','#ffe195',3)
pill((21,28,72,85),6,'#914423',a,4)
for x in [26,40,54]:
 pill((x,33,x+12,80),4,'#e59526','#6b2d19',1)
 line([(x+3,38),(x+3,76)],'#ffca54',2)
for y in [40,71]:
 pill((20,y,74,y+10),3,'#b97024',a,2)
 pill((22,y+1,71,y+5),2,'#ffdc73')
 for x in [26,64]:oval((x,y+3,x+4,y+7),a)
poly([(46,45),(60,60),(46,76),(32,60)],'#45f2e6',a,4)
poly([(46,48),(46,71),(36,60)],'#13748d')
poly([(46,49),(56,60),(46,60)],'#c2fff5')
for offset,color in [(3,a),(0,cream)]:
 for x,y,r in [(24,32,10),(34,22,12),(48,21,15),(64,26,13),(72,33,8),(56,33,8),(42,35,9),(34,40,6),(34,48,5)]:
  oval((x-r-offset,y-r-offset,x+r+offset,y+r+offset),color)
for x,y in [(30,21),(45,14),(61,22),(23,29)]:oval((x-4,y-4,x+5,y+2),'#ffffff')
star(80,16,10,'#ffef98',a,4,.32)
icon=file('mug',256);icon.save(D/'mug.ico',sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
sheet()
ring()
for r in range(36,0,-1):circle(r,(255,217-r*2,58-r,255))
star(50,50,27,'#f4a716','#ae5513',6,.62)
star(50,47,21,'#ffe687')
file('coin')
sheet()
star(50,52,49,'#623427','#25101a',8,.72)
star(50,50,44,'#e89718','#ffe8a8',8,.74)
circle(30,'#7f340e');circle(28,'#d4740e');circle(24,'#9d450e')
file('attack')
sheet()
poly([(50,4),(63,23),(87,55),(88,71),(79,87),(61,96),(41,96),(22,88),(12,71),(14,54),(36,23)],'#b81f25','#240e19',5)
oval((18,36,82,92),'#e43938')
oval((24,37,69,81),'#bd192a')
line([(18,72),(20,54),(46,16)],'#ff9867',4)
oval((26,40,37,51),'#ffe8af')
file('life')
sheet()
for r,c in [(47,'#241223'),(44,'#fff2b3'),(40,'#8f5528'),(37,'#532069'),(33,'#a947d2')]:
 poly([(50+r*sin(i*pi/3),50-r*cos(i*pi/3)) for i in range(6)],c)
poly([(50,17),(76,35),(50,78),(23,34)],'#693093')
poly([(50,17),(76,35),(23,34)],'#e297ff')
poly([(23,34),(50,48),(50,78)],'#461957')
star(49,47,23,'#fff3c6','#52243d',5)
file('tier')
sheet()
for r,c in [(46,'#1b0e16'),(43,'#ffe9a7'),(39,'#773927'),(36,'#61245f')]:
 poly([(50+r*sin(i*pi/3),50-r*cos(i*pi/3)) for i in range(6)],c)
poly([(50,16),(79,33),(20,33)],'#b15cce')
poly([(50,83),(78,67),(21,67)],'#9c48c0')
file('crystal')
sheet()
for r,c in [(47,'#151320'),(44,'#effeff'),(39,'#3b4c63'),(35,'#637e9b')]:
 poly([(50,50-r),(50+r*.86,50-r*.72),(50+r*.72,50+r*.45),(50,50+r),(50-r*.72,50+r*.45),(50-r*.86,50-r*.72)],c)
poly([(50,15),(50,84),(75,65),(79,25)],'#384760')
file('armor')
sheet()
for r,c in [(45,a),(42,'#ffde9b'),(39,'#854528'),(36,'#2d7371'),(32,'#174b55')]:circle(r,c)
star(50,50,32,'#d99748','#feebaf',4,.37)
star(50,50,18,'#f1bf64',None,4,.45)
circle(8,a);circle(6,'#6ae6dd')
file('compass')
sheet()
ring();circle(35,'#1d101b')
for i in range(5):
 poly([(22+7*i,38+3*i),(39+7*i,20+3*i),(48+7*i,27+3*i),(30+7*i,47+3*i)],'#a16d3a')
star(50,50,24,'#d9af6d',a,6)
file('back')
# Subtle old paper with fibers and foxing. No text baked into any raster.
w,h=700,1150
paper=Image.new('RGB',(w,h))
for y in range(h):
 for x in range(w):
  t=abs(x/w-.48)*2;u=abs(y/h-.48)*2
  k=16*t*t+7*u*u+27*(max(t,u)**12)+random.gauss(0,3)+1.4*sin(x/16+y/27)
  paper.putpixel((x,y),(int(250-k*.66),int(226-k),int(181-k*1.18)))
draw=ImageDraw.Draw(paper,'RGBA')
for i in range(6500):
 x=random.randrange(w);y=random.randrange(h)
 draw.line((x,y,x+random.randint(-2,2),y+random.randint(1,5)),fill=(124,62,19,random.randint(5,27)))
paper.save(D/'vellum.jpg',quality=85,optimize=True)
