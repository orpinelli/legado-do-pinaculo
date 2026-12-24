# Excursoes: aventureiros caminhando, um inimigo e um cenario (faixa que se repete) por excursao, e o bau
import aventureiros as A, sys, math, random, bpy
from aventureiros import *
def olhos(q,x,y,z,c="#1a1016",r=.05,g=0): [q.ball(s*x,y,z,r,C_(c,emit=g),n=8) for s in(-1,1)]
def bicho(n,k=1): b=B(n,5); return b,b.at(0,0,0,rz=d2r(-58),k=k)
def gosma():
    b,q=bicho("gosma"); m=C_("#7ac94a",emit=.12); q.ball(0,0,.42,.6,m,sq=.78,n=18); q.cyl(0,0,0,.66,.16,m,.58,n=18); q.ball(.2,.1,.86,.16,m,n=10); q.ball(-.28,-.3,.7,.09,M("white"),n=8)
    for s in(-1,1): q.ball(s*.2,-.52,.5,.12,M("white"),n=10); q.ball(s*.2,-.62,.49,.06,M("dark"),n=8)
    q.box(0,-.6,.26,.22,.06,.07,M("dark")); return b
def aranha():
    b,q=bicho("aranha"); m=C_("#4a3a5c"); l=C_("#2e2440"); q.ball(0,.5,.62,.52,m,sq=.85,n=16); q.ball(0,-.1,.5,.32,l,n=14)
    for i in range(3): q.box(0,.42+i*.17,1.0-i*.05,.26-.05*i,.09,.06,C_("#d0508a"))
    for s in(-1,1):
        for i in range(4):
            w=q.at(s*.2,-.1+i*.14,.5,rz=s*(-.7+i*.45)); w.at(ry=-s*.6).box(s*.32,0,-.04,.62,.08,.08,l); w.at(s*.52,0,.36,ry=s*1.05).box(s*.42,0,-.04,.86,.065,.065,l)
        for x,z in((.09,.58),(.2,.52),(.08,.44)): q.ball(s*x,-.4,z,.05,C_("#ff5a4a",emit=1),n=7)
        q.box(s*.08,-.42,.26,.05,.05,.14,M("cream"),taper=.3)
    return b
def golem():
    b,q=bicho("golem"); S=M("stone"); D=M("stone2"); g=C_("#7de0ff",emit=1.4)
    for s in(-1,1):
        q.box(s*.26,0,0,.32,.36,.42,D,jit=.03); q.box(s*.68,-.05,.75,.36,.4,.42,S,jit=.04); q.box(s*.74,-.16,.2,.38,.42,.56,D,jit=.04); q.box(s*.12,-.42,1.36,.1,.05,.07,g)
    q.box(0,0,.4,.86,.56,.76,S,taper=1.12,jit=.04); q.box(0,-.06,1.18,.52,.5,.4,D,jit=.03); q.ball(0,-.32,.8,.13,g,n=8)
    for x,y,h in((.2,.2,.5),(-.18,.24,.36),(.34,.1,.26)): q.cyl(x,y,1.1,.09,h,g,.01,n=5,ry=x*.8)
    return b
def sapo():
    b,q=bicho("sapo"); m=C_("#5c9a4a"); c=C_("#d8dc9a"); q.ball(0,.05,.5,.62,m,sq=.76,n=18); q.ball(0,-.18,.42,.52,c,sq=.7,n=16); q.box(0,-.6,.52,.62,.1,.05,M("dark"))
    for s in(-1,1):
        q.ball(s*.3,-.22,.95,.2,m,n=12); q.ball(s*.32,-.36,.98,.14,C_("#ffd24a"),n=10); q.box(s*.32,-.5,.93,.05,.04,.12,M("dark")); q.ball(s*.55,.15,.28,.28,m,n=10); q.box(s*.42,-.48,0,.28,.34,.1,m); q.box(s*.62,-.05,0,.3,.4,.1,m)
    for x,y,z in((.1,.4,.9),(-.25,.35,.88),(.35,.38,.74),(-.05,.15,1.0)): q.ball(x,y,z,.08,C_("#a04a8a"),n=7)
    return b
def esqueleto():
    b,q=bicho("esqueleto"); o=C_("#e8e0c8"); 
    for s in(-1,1): q.box(s*.12,0,0,.1,.1,.5,o); q.box(s*.12,-.05,0,.14,.24,.07,o)
    q.box(0,0,.46,.34,.2,.1,o); q.box(0,.02,.5,.08,.08,.5,o)
    for i in range(4): q.box(0,-.02,.62+i*.11,.44-.03*i,.3,.055,o)
    q.ball(0,-.02,1.36,.3,o,n=16); q.box(0,-.12,1.03,.3,.3,.14,o); q.cyl(0,0,1.44,.32,.09,C_("#7a5a34"),n=14)
    for s in(-1,1): q.ball(s*.11,-.27,1.36,.085,M("dark"),n=8); q.ball(s*.11,-.34,1.36,.03,C_("#ff7a3a",emit=2),n=6)
    r=q.at(-.3,0,.98,rx=d2r(-70)); r.box(0,0,-.5,.09,.09,.5,o); w=r.at(0,0,-.5,rx=d2r(-60)); w.box(0,0,-.9,.12,.04,.8,C_("#9a8a72")); w.box(0,0,-.14,.32,.07,.07,M("brown"))
    l=q.at(.3,0,.98,rx=d2r(-55)); l.box(0,0,-.5,.09,.09,.5,o); z=q.at(.34,-.5,.72,rx=pi/2); z.cyl(0,0,0,.34,.07,M("wood"),n=16); z.ball(0,0,.09,.09,M("iron"),n=8); return b
def fantasma():
    b,q=bicho("fantasma"); m=C_("#bfe6f2",emit=.45,var=.03); d=C_("#8fc4dc",emit=.35,var=.03)
    q.cyl(0,0,.4,.46,.7,m,.34,n=16); q.ball(0,0,1.12,.38,m,n=16)
    for i in range(8): a=i*pi/4; q.cyl(.36*math.cos(a),.36*math.sin(a),.42,.13,.3+.1*(i%2),d,.01,n=6,rx=pi)
    for s in(-1,1): q.ball(s*.14,-.31,1.16,.1,M("dark"),n=10,sq=1.4); q.at(s*.36,-.05,.95,rx=d2r(-75),rz=s*.2).cyl(0,0,-.55,.06,.55,m,.12,n=8)
    q.ball(0,-.36,.95,.09,M("dark"),n=10,sq=1.5); return b
def escorpiao():
    b,q=bicho("escorpiao"); m=C_("#b8622e"); d=C_("#7a3a20"); q.ball(0,0,.36,.42,m,sq=.6,n=14); q.ball(0,.42,.38,.36,d,sq=.6,n=12)
    for i,(y,z,r) in enumerate(((.78,.5,.24),(1.0,.78,.21),(1.04,1.1,.19),(.88,1.4,.17),(.62,1.58,.15))): q.ball(0,y,z,r,m if i%2 else d,n=10)
    q.cyl(0,.5,1.56,.12,.42,C_("#ffd24a"),.01,n=8,rx=d2r(115))
    for s in(-1,1):
        for i in range(3): q.at(s*.3,-.1+i*.24,.36,rz=s*(-.4+i*.35),ry=s*.55).box(s*.36,0,-.03,.74,.08,.08,d)
        q.at(s*.32,-.3,.36,rz=s*.95).box(s*.26,0,-.05,.56,.12,.12,m); q.ball(s*.6,-.85,.38,.2,m,n=10); q.at(s*.6,-.95,.38,rx=pi/2,rz=s*.2).cyl(-.09,0,0,.09,.4,d,.02,n=7); q.at(s*.6,-.95,.38,rx=pi/2,rz=-s*.2).cyl(.09,0,0,.09,.4,d,.02,n=7)
    olhos(q,.12,-.4,.48,r=.06); return b
def yeti():
    b,q=bicho("yeti"); m=C_("#eef2f8",grain=6); f=C_("#7fb0d8"); q.ball(0,.05,.86,.62,m,n=14,jit=.05,sq=1.05); q.ball(0,-.12,1.5,.42,m,n=14,jit=.05); q.ball(0,-.36,1.46,.27,f,n=12,sq=.9)
    for s in(-1,1):
        q.box(s*.26,0,0,.34,.42,.4,m,jit=.03); a=q.at(s*.58,-.05,1.2,rx=d2r(-30),ry=-s*.25); a.box(0,0,-.72,.32,.34,.76,m,jit=.03); a.ball(0,0,-.8,.19,f,n=10); q.cyl(s*.3,-.02,1.76,.09,.34,M("cream"),.01,n=8,ry=s*.5); q.box(s*.1,-.62,1.5,.07,.05,.08,M("dark")); q.box(s*.12,-.6,1.62,.2,.08,.06,m,ry=s*.3); q.box(s*.1,-.6,1.24,.05,.05,.1,M("white"),taper=.3)
    q.box(0,-.6,1.32,.28,.05,.05,M("dark")); return b
def fogo():
    b,q=bicho("fogo"); o=C_("#ff7a22",emit=1.6); y=C_("#ffd24a",emit=2.2); r=C_("#c23a1c",emit=.8); k=C_("#3a2a30")
    for i in range(9): a=i*.7; R=.3; q.cyl(R*math.cos(a),R*math.sin(a),.1,.26,.9+.35*(i%3),r if i%2 else o,.01,n=7,rx=-.16*math.sin(a),ry=.16*math.cos(a))
    q.cyl(0,-.12,.2,.36,1.5,o,.02,n=9); q.ball(0,-.2,.72,.36,y,n=12,sq=1.2)
    for s in(-1,1): q.ball(s*.72,-.2,.72,.2,k,n=7,jit=.12); q.ball(s*.72,-.2,.92,.12,o,n=8); q.box(s*.14,-.54,.86,.16,.06,.09,k,ry=s*.45); q.box(s*.3,0,0,.3,.34,.2,k,jit=.04)
    q.box(0,-.56,.56,.22,.06,.09,k); return b
def dragao():
    b,q=bicho("dragao",1.08); m=C_("#b03a34"); d=C_("#7c2430"); c=C_("#ecc27a"); q.ball(0,.15,.72,.6,m,n=16,sq=.95); q.ball(0,-.1,.66,.48,c,n=14,sq=.95)
    for i,(y,z,r) in enumerate(((-.2,1.18,.3),(-.32,1.42,.26),(-.42,1.62,.24))): q.ball(0,y,z,r,m,n=12)
    q.ball(0,-.5,1.86,.33,m,n=14); q.box(0,-.86,1.68,.36,.46,.24,m,taper=.85); q.box(0,-.84,1.6,.3,.4,.08,c)
    for s in(-1,1):
        q.cyl(s*.17,-.34,2.06,.075,.44,M("cream"),.01,n=7,rx=-.7,ry=s*.25); q.ball(s*.2,-.74,1.96,.08,C_("#ffe45a",emit=1.2),n=8); q.box(s*.21,-.8,1.95,.03,.05,.12,M("dark")); q.ball(s*.09,-1.09,1.86,.03,M("dark"),n=6); q.box(s*.12,-1.04,1.56,.05,.05,.1,M("white"),taper=.2)
        q.ball(s*.42,.1,.36,.3,m,n=12); q.box(s*.42,-.2,0,.3,.5,.16,d); [q.cyl(s*.42+j*.1,-.5,.05,.04,.14,M("cream"),.01,n=5,rx=pi/2) for j in(-1,0,1)]; q.at(s*.38,-.36,.9,rx=d2r(-50)).box(0,0,-.34,.13,.13,.34,m)
        w=q.at(s*.34,.35,1.1,rz=s*.45,ry=-s*.1); P_=[(0,0),(s*.4,.85),(s*1.25,1.05),(s*1.1,.45),(s*.85,.5),(s*.75,.05),(s*.45,.18),(s*.3,-.2)]; w.flat(P_ if s<0 else P_[::-1],.05,C_("#d8703a")); w.at(0,-.03,0,ry=s*.44).box(0,0,0,.09,.09,.95,d)
    for i in range(6): a=i/5; q.ball(.0+.5*a*a,.62+.75*a,.5-.3*a+.35*a*a,.3*(1-a*.75),m,n=10)
    for i in range(6): q.cyl(0,.02+.16*i,1.38-.13*i if i>1 else 1.5-.12*i,.09,.2,c,.01,n=5,rx=-.4)
    return b
def bau(aberto):
    b=B("bau",3); q=b.at(0,0,0,rz=d2r(-20)); W=M("wood"); G=M("gold"); q.box(0,0,0,.8,.52,.42,W); [q.box(x,0,0,.09,.56,.44,G) for x in(-.3,.3)]; q.box(0,-.28,.26,.16,.05,.18,G)
    t=q.at(0,.26,.43,rx=d2r(-100) if aberto else 0).at(0,-.26,0); t.cyl(-.4,0,0,.27,.8,W,ry=pi/2,n=14); [t.cyl(x-.045,0,0,.29,.09,G,ry=pi/2,n=14) for x in(-.3,.3)]
    if aberto: [q.ball(q.r.uniform(-.3,.3),q.r.uniform(-.18,.18),.42+q.r.uniform(0,.12),.09,C_("#ffd24a",emit=.5),n=8) for _ in range(26)]
    return b
BICHOS=dict(gosma=gosma,aranha=aranha,golem=golem,sapo=sapo,esqueleto=esqueleto,fantasma=fantasma,escorpiao=escorpiao,yeti=yeti,fogo=fogo,dragao=dragao)
# ---------- cenarios ----------
T=12.0; U=random.uniform
def arvore(b,x,y,h,c,tr="#6b4230",r=.7): b.cyl(x,y,0,.17,h,C_(tr),.12,n=8); [b.ball(x+b.r.uniform(-.4,.4)*r,y+b.r.uniform(-.2,.3),h+b.r.uniform(-.1,.5)*r,r*b.r.uniform(.6,.85),C_(c),n=10,jit=.06) for _ in range(5)]
def pinheiro(b,x,y,h,c,snow=None):
    b.cyl(x,y,0,.13,.6,C_("#5a3a2c"),n=7)
    for i in range(4): k=1-i*.21; b.cyl(x,y,.4+i*h*.2,.75*k,h*.36,C_(c),.04,n=9); snow and b.cyl(x,y,.4+i*h*.2+h*.17,.42*k,h*.2,C_(snow),.03,n=9)
def pedra(b,x,y,r,c): b.ball(x,y,r*.35,r,C_(c),sq=.75,n=7,jit=.14)
def seca(b,x,y,h,c="#4a3a38"):
    b.cyl(x,y,0,.16,h,C_(c),.07,n=7)
    for i in range(4): s=-1 if i%2 else 1; b.at(x,y,h*(.5+.14*i),ry=s*(.9-.1*i)).cyl(0,0,0,.06,h*.42,C_(c),.015,n=6)
def tufos(b,n,cs,h=(.12,.35),y=(-1.3,2.5)): [b.cyl(b.r.uniform(0,T),b.r.choice([b.r.uniform(-1.4,-.85),b.r.uniform(.95,y[1]),b.r.uniform(.95,y[1])]),0,.05,b.r.uniform(*h),C_(b.r.choice(cs)),0,n=4,rx=b.r.uniform(-.3,.3)) for _ in range(n)]
def coluna(b,x,y,h,c="#cdbf9c",cap=True): b.box(x,y,0,.7,.7,.16,C_(c)); b.cyl(x,y,.16,.25,h,C_(c),.23,n=12); cap and b.box(x,y,h+.16,.62,.62,.16,C_(c))
def cristal(b,x,y,h,c,g=.9): [b.cyl(x+dx,y,0,.13*k,h*k,C_(c,emit=g),.02,n=5,ry=dx*1.4) for dx,k in((0,1),(.18,.65),(-.17,.55))]
def lapide(b,x,y,h=.8): b.box(x,y,0,.5,.14,h,C_("#7c7f98")); b.cyl(x,y+.12,h,.27,.24,C_("#7c7f98"),n=14,rx=pi/2); b.box(x,y-.13,h*.62,.26,.04,.06,C_("#565a74")); b.box(x,y-.13,h*.42,.18,.04,.05,C_("#565a74"))
def c1(b):
    tufos(b,120,["#5c9a3e","#86b852","#4d8238"]); [arvore(b,x,2.3+b.r.uniform(-.2,.2),1.3,c,r=.85) for x,c in((1.2,"#5f9a44"),(4.6,"#6fa84a"),(8.6,"#4f8a40"),(10.9,"#77ad50"))]
    for x in(2.6,3.2,3.8,6.3,6.9,7.5): b.box(x,1.9,0,.12,.12,.8,M("wood"))
    for x,w in((3.2,1.5),(6.9,1.5)): [b.box(x,1.88,z,w,.07,.1,M("woodl")) for z in(.3,.58)]
    for i in range(40): x,y=b.r.uniform(0,T),b.r.choice([b.r.uniform(1.2,2.4),b.r.uniform(-1.4,-1.1)]); b.ball(x,y,.2,.07,C_(b.r.choice(["#f2f0e8","#f0c84a","#e0708c"])),n=6)
    pedra(b,5.7,1.5,.35,"#9a96a2"); pedra(b,9.8,1.4,.25,"#9a96a2")
def c2(b):
    tufos(b,90,["#33604a","#3f7050","#2a5040"]); [pinheiro(b,x,2.2+.35*(i%2),3.4+.5*(i%3),c) for i,(x,c) in enumerate(((.7,"#2f5e4a"),(2.3,"#376a50"),(3.7,"#2a5444"),(5.4,"#3a6e52"),(7.2,"#2f5e4a"),(8.7,"#376a50"),(10.6,"#2a5444")))]
    for x,y,k in((1.6,1.4,1),(6.3,1.6,1.3),(9.6,1.3,.8),(4.6,-1.2,.6)): b.cyl(x,y,0,.08*k,.3*k,M("cream"),n=8); b.ball(x,y,.3*k,.24*k,C_("#c0508c"),sq=.6,n=12); b.ball(x-.05,y-.18*k,.36*k,.04,M("white"),n=6)
    b.cyl(7.6,1.5,.2,.22,1.3,C_("#5a4034"),ry=pi/2,n=10); pedra(b,3.1,1.6,.4,"#62707a"); pedra(b,11.4,1.5,.3,"#62707a")
def c3(b):
    for i in range(14): pedra(b,i*T/14+.3,2.7+.2*(i%2),.75+.25*(i%3),"#6e6478")
    for x in(1.5,5.5,9.5): [b.box(x+s*.85,1.9,0,.2,.2,2.3,M("wood")) for s in(-1,1)]; b.box(x,1.9,2.25,2.2,.24,.22,M("wood2")); b.box(x,1.78,1.75,.16,.16,.26,M("lamp")); b.box(x,1.78,1.98,.05,.05,.3,M("iron"))
    for i in range(24): b.box(i*.5,1.05,0,.16,.9,.05,M("wood2"))
    for y in(.8,1.3): b.box(T/2,y,.05,T,.06,.07,M("iron"))
    cristal(b,3.6,1.9,.9,"#7de0ff"); cristal(b,7.7,1.9,.7,"#c08aff"); pedra(b,11.6,-1.2,.3,"#7a7084"); b.box(7.4,1.05,.18,1,.7,.5,M("iron"),taper=1.12); [b.ball(7.1+.2*i,1.05,.7,.17,C_("#ffd24a",emit=.3),n=7,jit=.1) for i in range(4)]
def c4(b):
    for x,y,r in((2.2,1.5,1.0),(6.8,1.7,1.3),(10.4,1.4,.8),(4.6,-1.3,.7)): b.at(x,y,.012).cyl(0,0,0,r,.012,C_("#4f7f78",rough=.1),n=18)
    [seca(b,x,2.3,h) for x,h in((.9,2.4),(4.4,2.8),(8.6,2.3))]; tufos(b,110,["#6a8a3a","#7f9a48","#4f7038"])
    for x in(1.6,3.3,5.9,7.9,9.6,11.3): [b.cyl(x+b.r.uniform(-.2,.2),1.9+b.r.uniform(-.2,.2),0,.025,.9,C_("#7f9a48"),n=5) or b.cyl(x+j*.14,1.9+.1*j,.7+.12*(j%2),.05,.26,M("brown"),n=7) for j in(-1,0,1)]
    for x,y in((2.0,1.4),(2.5,1.7),(6.5,1.5),(7.2,1.8)): b.cyl(x,y,.03,.17,.02,C_("#6fae4a"),n=12)
    pedra(b,5.4,1.4,.32,"#6d7a66")
def c5(b):
    [coluna(b,x,2.2,h,cap=c) for x,h,c in((.8,2.2,1),(2.4,1.2,0),(5.6,2.2,1),(7.2,2.2,1),(10.2,.8,0))]; b.box(6.4,2.2,2.5,2.5,.6,.3,C_("#cdbf9c"))
    b.at(3.8,1.6,.24,ry=pi/2,rz=.3).cyl(0,0,-.7,.23,1.4,C_("#cdbf9c"),n=12); [b.box(x,y,0,w,.5,h,C_("#bfae8a"),rz=x,jit=.03) for x,y,w,h in((8.7,1.7,.7,.45),(9.2,2.1,.5,.7),(11.4,1.6,.6,.35),(1.7,1.5,.4,.3))]
    tufos(b,60,["#8a9a4a","#a0a85a"])
    for x in(.8,5.6): [b.ball(x+.2*math.sin(i*1.3),2.0,.4+i*.28,.12,C_("#6a9a4a"),n=6) for i in range(6)]
def c6(b):
    [lapide(b,x,y,h) for x,y,h in((1.0,1.7,.8),(2.3,1.9,.65),(4.9,1.6,.9),(7.4,1.9,.7),(8.5,1.6,.8),(11.2,1.8,.7))]; seca(b,3.6,2.3,2.6,"#38344a"); seca(b,10.0,2.4,2.3,"#38344a")
    for i in range(24): b.box(i*.5,2.75,0,.06,.06,1.3,M("iron")); b.cyl(i*.5,2.75,1.3,.06,.16,M("iron"),0,n=4)
    [b.box(T/2,2.75,z,T,.05,.07,M("iron")) for z in(.25,1.05)]
    b.box(6.2,2.3,0,1.3,.8,1.6,C_("#6a6e8c")); b.box(6.2,1.88,0,.6,.06,1.1,M("dark")); b.cyl(6.2,2.3,1.6,1.05,.7,C_("#4c5072"),.05,n=4,rz=pi/4)
    for x,y in((1.35,1.5),(5.3,1.4),(5.65,1.7),(6.75,1.7),(8.9,1.4)): b.cyl(x,y,0,.06,.22,M("cream"),n=8); b.ball(x,y,.3,.06,C_("#8affc8",emit=3),n=7,sq=1.5)
    tufos(b,50,["#4a5a68","#56687a"])
def c7(b):
    def cacto(x,y,h): m=C_("#5a9a54"); b.cyl(x,y,0,.2,h,m,.18,n=10); b.ball(x,y,h,.18,m,n=10); [ (b.box(x+s*.32,y,h*z,.4,.16,.16,m), b.cyl(x+s*.5,y,h*z,.11,.55,m,n=8), b.ball(x+s*.5,y,h*z+.55,.11,m,n=8)) for s,z in((-1,.45),(1,.6))]; b.ball(x,y-.05,h+.18,.08,C_("#f07a9a"),n=7)
    cacto(1.6,2.1,1.7); cacto(6.6,2.3,2.0); cacto(10.4,1.9,1.4)
    for x,r in((3.4,.9),(4.3,.6),(8.4,1.0),(9.2,.55),(11.7,.6)): pedra(b,x,2.4,r,"#c47e4a")
    for i in range(5): b.at(5.0+i*.26,1.5,0).cyl(0,0,0,.05,.6-.06*i,M("cream"),.02,n=6,rx=.5)
    b.ball(4.6,1.4,.2,.24,M("cream"),n=10); [b.ball(4.6+s*.09,1.2,.22,.06,M("dark"),n=6) for s in(-1,1)]
    tufos(b,24,["#b08a48","#c49a52"],(.15,.3)); [b.at(b.r.uniform(0,T),b.r.uniform(-1.3,1.5),-.06,rz=b.r.uniform(-.2,.2)).ball(0,0,0,.5,M("sand"),sq=.18,n=12) for _ in range(9)]
def c8(b):
    [pinheiro(b,x,2.3,h,"#3f6e78","#f2f6fb") for x,h in((.9,3.2),(3.0,3.8),(7.6,3.4),(10.3,3.0))]; [cristal(b,x,y,h,"#9adcf6",.35) for x,y,h in((4.9,2.1,1.5),(5.8,2.4,1.0),(9.0,1.8,.8),(11.6,2.1,1.2),(1.9,1.6,.6))]
    [b.at(b.r.uniform(0,T),b.r.uniform(1.3,2.6),-.05).ball(0,0,0,b.r.uniform(.5,.9),C_("#f4f7fc"),sq=.35,n=14) for _ in range(12)]; pedra(b,6.8,1.7,.4,"#8a94ae"); b.ball(6.8,1.7,.4,.3,C_("#f4f7fc"),sq=.4,n=10)
def c9(b):
    lava=C_("#ff6a1c",emit=2.0)
    for i in range(16): x=b.r.uniform(0,T); y=b.r.choice([b.r.uniform(1.0,2.4),b.r.uniform(-1.4,-.9)]); b.box(x,y,.012,b.r.uniform(.5,1.4),.09,.014,lava,rz=b.r.uniform(-.7,.7))
    b.at(5.2,1.8,.014).cyl(0,0,0,.8,.014,lava,n=16); b.at(10.6,1.7,.014).cyl(0,0,0,.6,.014,lava,n=16)
    [b.cyl(x,2.5+.2*(i%2),0,.6,h,C_("#4a3038"),.08,n=6,ry=b.r.uniform(-.15,.15)) for i,(x,h) in enumerate(((.6,2.2),(1.8,1.5),(3.3,2.6),(4.3,1.4),(6.6,2.3),(7.8,1.6),(8.9,2.7),(11.6,1.7)))]
    [pedra(b,x,1.5,.32,"#54363c") for x in(2.6,7.1,9.6)]; [b.ball(b.r.uniform(0,T),b.r.uniform(1.4,2.6),b.r.uniform(.6,2.6),.035,C_("#ffb040",emit=3),n=5) for _ in range(26)]
def c10(b):
    G=C_("#ffce45",emit=.25)
    for x,y,r in((2.4,2.0,1.0),(6.0,2.3,1.4),(9.6,2.0,1.1)): b.ball(x,y,0,r,G,sq=.55,n=16,jit=.03); [b.cyl(x+b.r.uniform(-r,r),y-b.r.uniform(.1,.9)*r,.02+b.r.uniform(0,.2),.1,.03,G,n=10,rx=b.r.uniform(-.5,.5)) for _ in range(30)]
    [b.ball(x,y,z,.11,C_(c,emit=.7),n=6) for x,y,z,c in((2.2,1.5,.5,"#e0405a"),(5.6,1.6,.62,"#4ad08a"),(6.5,1.7,.6,"#58a8ff"),(9.4,1.5,.5,"#c070ff"))]; b.cyl(6.2,2.2,.7,.16,.3,M("gold"),.24,n=10); b.box(9.9,1.8,.45,.09,.04,1.1,M("steel"),ry=.3)
    [b.cyl(x,2.7,0,.5,h,C_("#4a3a5a"),.06,n=7) for x,h in((.5,2.4),(3.9,2.0),(4.6,1.2),(7.8,2.6),(8.4,1.3),(11.2,2.2))]; cristal(b,.9,1.9,.8,"#c08aff"); cristal(b,7.4,1.9,.7,"#8affc8")
    for i in range(4): b.at(11.0+.24*i,1.5,0).cyl(0,0,0,.05,.7-.08*i,M("cream"),.02,n=6,rx=.5)
CHAO=["#7ab04c","#456a4e","#6f6268","#66804a","#cdbb8e","#5c6080","#e2b26a","#e8eef7","#4e3438","#5a4a68"]
CAMINHO=["#d0ad72","#6f6a50","#857678","#8a8258","#e0d3ae","#757a9a","#eec684","#d3e0f0","#63434a","#70607e"]
def faixa(i):
    b=B("faixa",i); b.box(0,.45,-.06,40,4.5,.06,C_(CHAO[i-1],grain=5,var=.06),t=.5); b.box(0,.05,-.05,40,1.5,.058,C_(CAMINHO[i-1],grain=6,var=.06),t=.5)
    for dx in(-2*T,-T,0,T):
        q=b.at(dx+.0); q.r=random.Random(40+i); globals()["c%d"%i](q)
        for _ in range(46): q.cyl(q.r.uniform(0,T),q.r.uniform(-.75,.85),0,q.r.uniform(.03,.09),.02,C_(CHAO[i-1]),n=7)
    return b
if __name__=="__main__":
    a=sys.argv[1]; spp=int(sys.argv[2]) if len(sys.argv)>2 else 24; so=sys.argv[3:]
    if a=="bichos":
        for n,f in BICHOS.items():
            if not so or n in so: tiro(f(),"b_"+n,520,440,260,380,spp)
    if a=="bau": tiro(bau(0),"bau0",220,200,110,160,spp); tiro(bau(1),"bau1",220,200,110,160,spp)
    if a=="faixas":
        A.chao.hide_render=True
        for i in range(1,11):
            if not so or str(i) in so: tiro(faixa(i),f"faixa{i}",1720,420,860,330,spp)
    if a=="andar":
        for k in PAL:
            for v in range(3):
                for w in range(4): tiro(pessoa(k,v,0,w),f"w_{k}{v}_{w}",360,300,130,270,spp)
    if a=="prova":
        for k in PAL: tiro(pessoa(k,0,0,0),f"wp_{k}_0",360,300,130,270,6); tiro(pessoa(k,0,0,1),f"wp_{k}_1",360,300,130,270,6)
