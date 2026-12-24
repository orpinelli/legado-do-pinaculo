# Ceu e silhuetas distantes de cada excursao, em faixa que se repete (1560 x 420)
import cv2,numpy as np,cairocffi as cr,math,random
W,H=1560,420
hx=lambda h:[int(h[i:i+2],16)/255 for i in(1,3,5)]
CEU=[("#8fcdf0","#e8f4da","#a9cfa8","#7fb383"),("#4d7a86","#a9c4a8","#527f78","#3a6460"),("#1e1a2a","#463c52","#2c2638","#362e44"),("#7f9a7c","#d2d6a0","#8a9f74","#64805e"),("#e8b878","#f6e2b4","#d2a878","#b58f68"),
     ("#1c1f42","#4c5486","#2f3560","#262a50"),("#f2b45e","#fbe3a6","#e2a058","#c98448"),("#9cc8ea","#eef6fc","#b4d0e8","#8fb2d4"),("#3a1420","#b8482c","#5a1e24","#431820"),("#170f24","#3e2a52","#241834","#302044")]
def faz(i):
    a,b,c1,c2=CEU[i-1]; s=cr.ImageSurface(cr.FORMAT_ARGB32,W,H); c=cr.Context(s); g=cr.LinearGradient(0,0,0,300); g.add_color_stop_rgb(0,*hx(a)); g.add_color_stop_rgb(1,*hx(b)); c.set_source(g); c.paint(); r=random.Random(i)
    def rep(f):
        for d in(-W,0,W): c.save(); c.translate(d,0); f(); c.restore()
    if i in(1,4,5,8):
        for _ in range(6):
            x,y,k=r.uniform(0,W),r.uniform(30,110),r.uniform(.6,1.3); 
            rep(lambda:[(c.arc(x+dx*k,y+dy*k,q*k,0,7),c.set_source_rgb(*[.35*v+.65 for v in hx(b)]),c.fill()) for dx,dy,q in((0,0,26),(28,-10,32),(62,0,24),(30,8,28))])
    if i==6: rep(lambda:(c.arc(1100,70,34,0,7),c.set_source_rgb(.93,.92,1),c.fill()))
    if i in(6,): [ (c.arc(r.uniform(0,W),r.uniform(0,170),r.uniform(.8,2),0,7),c.set_source_rgba(1,1,1,.7),c.fill()) for _ in range(70)]
    if i==7: rep(lambda:(c.arc(420,80,44,0,7),c.set_source_rgb(1,.97,.8),c.fill()))
    for col,base,amp,kind in((c1,165,55,0),(c2,205,42,1)):
        n=[9,14,12,11,10,12,7,8,9,12][i-1]+kind*3; pts=[]
        for j in range(n): pts.append((j*W/n,base+r.uniform(-amp,amp*.4),r.uniform(.3,.7)))
        c.set_source_rgb(*hx(col)); sharp=i in(3,6,8,9,10); c.move_to(-W,H); 
        for d in(-W,0,W):
            for j,(x,y,f) in enumerate(pts):
                x2,y2,_=pts[(j+1)%n]; x2=x2+(W if j==n-1 else 0); m=(x+x2)/2; low=max(y,y2)+amp*.7
                if sharp: c.line_to(d+x,y); c.line_to(d+x+(x2-x)*f,low)
                else: 
                    if j==0 and d==-W: c.line_to(d+x,y)
                    c.curve_to(d+m,y,d+m,y2,d+x2,y2)
        c.line_to(2*W,H); c.close_path(); c.fill()
    if i in(3,10): # teto da caverna
        c.set_source_rgb(*hx(CEU[i-1][2])); c.move_to(0,0)
        n=22
        for j in range(n): x=j*W/n; c.line_to(x+W/n*.5,r.uniform(25,95)); c.line_to(x+W/n,14)
        c.line_to(W,0); c.close_path(); c.fill()
    return np.frombuffer(s.get_data(),np.uint8).reshape(H,W,4)[...,:3].copy()
