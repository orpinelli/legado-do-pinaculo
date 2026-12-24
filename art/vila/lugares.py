from kit import *
pi=math.pi
def forge():
    b=B("forge",3); w,d,h=4.6,2.7,2.6
    walls(b,w,d,h,"stone",M("stone")); gable(b,w,d,h,1.4,M("brown"))
    b0=b; b0.box(-1.15,-.05,0,1.9,.4,2.45,M("stone2")); stones(b0,-1.15,-.27,0,1.9,2.45,M("stone2")); front_gable(b0,-1.15,1.9,1.5,2.45,.95,M("brown"),face="wood",y=-.3); b=b0.at(0,-.27)
    # chamine larga
    for i in range(9): 
        k=1-.03*i; b.box(-1.35,1.7,2.4+i*.27,1.05*k,.95*k,.25,M("stone2"),rz=b.r.uniform(-.03,.03),jit=.02)
    b.box(-1.35,1.7,4.82,1.15,1.05,.14,M("stone")); b.box(-1.35,1.7,4.96,.7,.6,.04,M("ember"))
    # fornalha aberta
    b.cyl(-1.1,.05,.85,.68,.24,M("stone2"),rx=pi/2,n=18); b.box(-1.1,-.07,0,1.36,.24,.85,M("stone2")); b.cyl(-1.1,-.12,.85,.52,.12,M("dark"),rx=pi/2,n=18); b.box(-1.1,-.18,0,1.04,.14,.85,M("dark"))
    for i in range(7): b.cyl(-1.45+i*.12,-.27,.1,.13,b.r.uniform(.5,.95),M("fire"),.01,n=6)
    b.box(-1.1,-.3,0,1.1,.25,.14,M("ember")); b.light(-1.1,-.9,.8,130,"#ff7a22",.3)
    b=b0; door(b,.5,w=.9); window(b,1.6,1.0,.7,.9,box=False)
    # bigorna, tina, armas
    b.cyl(.2,-1.4,0,.27,.42,M("wood2")); b.box(.2,-1.4,.42,.3,.2,.14,M("iron")); b.box(.2,-1.4,.55,.66,.26,.15,M("steel")); b.cyl(.53,-1.4,.62,.09,.32,M("steel"),.01,ry=pi/2,n=8)
    b.box(.25,-1.45,.72,.34,.1,.1,M("iron"),rz=.5); b.cyl(.35,-1.35,.76,.03,.55,M("woodl"),rx=.9,rz=.8,n=6)
    barrel(b,-2.5,-.6); b.cyl(-2.5,-.6,.63,.21,.03,M("water"))
    for i,x in enumerate((1.75,2.0,2.25)): b.box(x,-.5,.1,.09,.04,1.25,M("steel"),rx=-.25,taper=.6); b.box(x,-.44,.3,.28,.07,.06,M("gold"),rx=-.25)
    b.box(2,-.3,.75,.9,.08,.09,M("wood2")); b.box(1.6,-.4,0,.09,.09,.8,M("wood2")); b.box(2.4,-.4,0,.09,.09,.8,M("wood2"))
    lantern(b,1.12,-.2,1.75); return b
def shop():
    b=B("shop",5); w,d,h=4.6,2.7,2.7
    walls(b,w,d,h,"plaster",M("plaster")); gable(b,w,d,h,1.35,M("teal"))
    front_gable(b,1.35,1.5,1.4,3.05,.75,M("teal"),y=.25); b.box(1.35,.45,2.4,1.3,.4,.75,M("plaster")); window(b,1.35,2.62,.5,.5,y=.2,box=False)
    # balcao aberto e toldo listrado
    b.box(-.35,-.08,.75,2.9,.12,1.6,M("dark")); b.box(-.35,-.75,0,3.1,.6,.8,M("wood")); planks(b,-.35,-1.07,0,3.1,.8,M("woodl"),each=.3); b.box(-.35,-.8,.8,3.3,.8,.08,M("woodl"))
    n=10
    for i in range(n):
        x=-.35-1.75+(i+.5)*3.5/n; b.box(x,-.52,2.3,3.5/n,1.1,.06,M("red" if i%2 else "cream"),rx=.5,t=.6); b.cyl(x,-1.0,2.04,3.5/n/2,.05,M("red" if i%2 else "cream"),rx=pi/2,n=10,t=.6)
    for s in (-1,1): b.box(-.35+s*1.68,-.98,0,.11,.11,2.05,M("wood2"))
    cards(b,-1.15,-.85,.88,4,.85); bottle(b,.35,-.8,.88,"purple"); bottle(b,.62,-.72,.88,"teal"); 
    for i in range(9): b.cyl(.95+b.r.uniform(-.14,.14),-.8+b.r.uniform(-.1,.1),.88+i*.025,.08,.03,M("gold"),n=8)
    door(b,1.72,w=.75); b.box(-.35,-.12,1.4,2.6,.14,.07,M("wood2")); cards(b.at(0,-.16,1.72,rx=pi/2-.1),-.35,0,0,5,.9,.5)
    crate(b,-2.35,-.7,.55); crate(b,-2.3,-.72,.38,.55,.3); barrel(b,2.45,-.65)
    lantern(b,-2.2,-.2,1.7); return b
def decks():
    b=B("decks",7); w,d,h=4.8,2.7,2.75
    walls(b,w,d,h,"plaster",M("plaster2")); gable(b,w,d,h,1.6,M("blue"))
    front_gable(b,0,1.9,1.5,2.85,1.15,M("blue"),face="plaster2",y=-.35)
    b.box(0,-.3,0,1.6,.5,2.85,M("plaster2")); b.box(-.8,-.55,0,.14,.14,2.85,M("wood2")); b.box(.8,-.55,0,.14,.14,2.85,M("wood2"))
    door(b,0,1.05,2.0,"wood",y=-.58)
    cards(b.at(0,-.5,2.75,rx=pi/2),0,0,0,3,1.05,.3)
    for x in (-1.62,1.62): window(b,x,.95,.85,1.1)
    # mesa de cartas no patio
    for s in (-1,1): b.box(-1.75+s*.6,-1.45,0,.12,.5,.55,M("wood2"))
    b.box(-1.75,-1.45,.55,1.6,.85,.09,M("woodl")); b.box(-1.75,-1.45,.64,1.3,.62,.015,M("green2"),t=.4); cards(b,-1.75,-1.45,.66,4,.75,.42)
    b.cyl(-2.75,-1.45,0,.2,.35,M("wood")); b.cyl(-.8,-1.55,0,.2,.35,M("wood"))
    banner(b,-.98,-.62,2.6,.0001,.0001,"purple"); banner(b,.98,-.62,2.6,.0001,.0001,"purple")
    lamp_post(b,1.35,-1.15); return b
def kitchen():
    b=B("kitchen",9); w,d,h=4.8,2.7,2.65
    walls(b,w,d,.8,"stone",M("stone")); b.box(0,d/2,.8,w,d,h-.8,M("plaster"))
    for x in (-w/2,-.75,.75,w/2): b.box(x,-.03,.8,.16,.14,h-.8,M("wood2"))
    for z in (.8,h-.15): b.box(0,-.04,z,w+.1,.14,.15,M("wood2"))
    gable(b,w,d,h,1.55,M("orange"))
    for i in range(7): b.box(1.55,1.7,2.8+i*.27,.8,.75,.25,M("stone"),rz=b.r.uniform(-.03,.03),jit=.02)
    b.box(1.55,1.7,4.7,.92,.87,.12,M("stone2"))
    front_gable(b,-1.3,1.45,1.4,3.05,.8,M("orange"),y=.4); b.box(-1.3,.55,2.4,1.25,.3,.7,M("plaster")); window(b,-1.3,2.62,.55,.5,y=.34,box=False)
    door(b,0,1.0,1.95); window(b,-1.55,1.1,.85,.95); window(b,1.5,1.1,.85,.95)
    cauldron(b,1.7,-1.35,1.05); b.light(1.7,-1.75,.35,70,"#ff7a22",.2)
    for i in range(5): b.cyl(1.5+i*.1,-1.75,.02,.09,.3,M("fire"),.01,n=6)
    b.cyl(1.9,-1.3,.7,.035,.8,M("woodl"),rx=-.3,ry=.4,n=6)
    # mesa e bancos
    b.box(-1.5,-1.4,.5,1.5,.6,.09,M("woodl")); 
    for s in (-1,1): b.box(-1.5+s*.55,-1.4,0,.1,.45,.5,M("wood2")); b.box(-1.5,-1.4+s*.55,.28,1.4,.24,.07,M("wood")); b.box(-1.5+s*.5,-1.95,0,.09,.2,.28,M("wood2"))
    for x,m in ((-1.9,"red"),(-1.45,"straw"),(-1.05,"green")): b.cyl(x,-1.4,.59,.17,.05,M("white")); b.ball(x,-1.4,.68,.11,M(m),n=7)
    barrel(b,2.5,-.5); barrel(b,-2.6,-.5,.9); banner(b,.75,-.35,2.0,.0001,.0001,"red",False)
    b.box(.72,-.45,2.4,.1,.7,.07,M("iron")); b.at(.72,-.72,1.95).flat([(-.3,0),(.3,0),(.3,.36),(-.3,.36)],.06,M("woodl")); b.ball(.72,-.78,2.13,.12,M("red"),n=8,sq=.8)
    lantern(b,-.62,-.2,1.5); return b
def train():
    b=B("train",11); w,dd=5.2,3.4
    b.box(0,dd/2,0,w,dd,.04,M("sand"),t=.5)
    fence(b,[(-w/2,0),(-w/2,dd),(w/2,dd),(w/2,0)]); fence(b,[(-w/2,0),(-.8,0)]); fence(b,[(.8,0),(w/2,0)])
    def dummy(x,y,m="woodl"):
        b.cyl(x,y,0,.07,1.7,M("wood2"),n=8); b.cyl(x,y,.62,.22,.72,M(m),.3,n=12); b.box(x,y-.02,1.08,1.25,.11,.11,M("wood2")); b.ball(x,y,1.62,.24,M("cloth"),n=10); b.ball(x,y,1.75,.25,M("iron"),sq=.7,n=10)
        for i,(r,c) in enumerate(((.2,"red"),(.13,"cream"),(.06,"red"))): b.cyl(x,y-.27-.02*i,1.0,r,.03,M(c),rx=pi/2,n=14,t=.6)
    dummy(-1.4,1.7); dummy(.1,2.3,"straw")
    for x in (1.45,2.1):
        for r,c,k in ((.42,"straw",0),(.33,"red",1),(.22,"cream",2),(.1,"red",3)): b.cyl(x,2.75-.03*k,.95,r,.1,M(c),rx=pi/2-.15,n=18,t=.6)
        for s in (-1,1): b.box(x+s*.22,2.85,0,.07,.07,1.1,M("wood2"),ry=-s*.12)
    # suporte de armas
    b.box(1.6,.95,.8,1.5,.1,.1,M("wood2")); 
    for x in (.9,2.3): b.box(x,.95,0,.11,.11,.95,M("wood2"))
    for i,x in enumerate((1.1,1.4,1.7,2.0)): b.box(x,.85,.05,.09,.04,1.3,M("steel"),rx=-.12,taper=.6); b.box(x,.87,.32,.3,.07,.06,M("gold"),rx=-.12)
    for x,m in ((-2.1,"red"),(-2.0,"blue")): pass
    b.at(-2.45,.8,.35,rz=.0).cyl(0,0,0,.36,.07,M("red"),rx=pi/2,n=16); b.ball(-2.45,.7,.35,.09,M("gold"),n=8)
    b.cyl(-.6,.75,0,.3,.35,M("straw"),rx=0); b.cyl(-.75,2.9,.22,.24,.7,M("straw"),ry=pi/2)
    for s in (-1,1): b.box(s*.8,0,0,.2,.2,1.75,M("wood2")); banner(b,s*.8,-.13,1.65,.42,.8,"red")
    lantern(b,-2.6,-.1,.9); return b
def garden(stage):
    b=B(f"garden{stage}",13); w,dd=5.4,3.3
    b.box(0,dd/2,0,w,dd,.03,M("soil"),t=.15)
    fence(b,[(-w/2,0),(-w/2,dd),(w/2,dd),(w/2,0)],.6); fence(b,[(-w/2,0),(-.45,0)],.6); fence(b,[(.45,0),(w/2,0)],.6)
    cols=["red","blue","yellow","orange","purple","pink"]
    for i in range(6):
        x=-1.75+(i%3)*1.55; y=.95+(i//3)*1.4
        b.box(x,y,.03,1.3,1.0,.16,M("soil"),t=.75,taper=.93); 
        for s in (-1,1): b.box(x,y+s*.52,.02,1.36,.08,.2,M("wood")); b.box(x+s*.66,y,.02,.08,1.0,.2,M("wood"))
        for k in range(3): b.box(x,y-.3+k*.3,.18,1.1,.08,.04,M("soil"),t=0)
        if stage==0: continue
        for a in range(4):
            for c in range(2):
                px,py=x-.45+a*.3,y-.22+c*.45; q=b.at(px,py,.2)
                for s in range(5 if stage==3 else 4): q.box(0,0,0,.1,.04,(.42 if stage==3 else .28),M("green"),rx=.55,rz=s*1.4+a,taper=.3)
                if stage==3: q.ball(0,0,.42,.13,M(cols[i]),n=7)
    # espantalho
    x,y=2.15,1.7; b.cyl(x,y,0,.06,1.6,M("wood2"),n=6); b.box(x,y,1.05,1.2,.1,.1,M("wood2")); b.box(x,y-.02,.62,.55,.28,.62,M("red"),taper=.8); b.box(x-.42,y-.02,1.0,.5,.2,.2,M("red")); b.box(x+.42,y-.02,1.0,.5,.2,.2,M("red"))
    b.ball(x,y,1.48,.23,M("cloth"),n=9); b.cyl(x,y,1.6,.42,.05,M("straw"),n=14); b.cyl(x,y,1.64,.24,.32,M("straw"),.05,n=10)
    for s in (-1,1): 
        for k in range(4): b.box(x+s*.72,y,1.05,.03,.03,.24,M("straw"),ry=s*(1.2+k*.25))
    b.cyl(2.2,.6,0,.18,.3,M("teal"),.15); b.cyl(2.35,.6,.12,.04,.35,M("teal"),ry=.9,n=6); crate(b,-2.95,-.1,.45); 
    lamp_post(b,2.95,-.1,1.7); return b
def alchemy():
    b=B("alchemy",15); w,d,h=3.2,2.6,2.45
    walls(b.at(.75),w,d,h,"stone",M("stone2")); gable(b.at(.75),w,d,h,1.35,M("purple"))
    # torre redonda
    q=b.at(-1.35,1.0); r=1.12
    q.cyl(0,0,0,r-.06,3.05,M("dark"),n=20)
    for j in range(10):
        n=16
        for i in range(n):
            a=2*pi*(i+(j%2)*.5)/n; q.box((r-.03)*math.cos(a),(r-.03)*math.sin(a),j*.305,.12,2*pi*r/n*.9,.27,M("stone"),rz=a,jit=.012)
    for j in range(13):
        k=1-j/13; rr=(r+.35)*k+.03; n=max(5,int(20*k)); z=3.0+j*.19
        q.cyl(0,0,z-.03,rr,.2,M("dark"),rr*.85,n=16)
        for i in range(n): a=2*pi*(i+(j%2)*.5)/n; q.box(rr*math.cos(a)*.97,rr*math.sin(a)*.97,z-.04,.3,2*pi*rr/n*.93,.07,M("purple"),rz=a,ry=.92,jit=.01)
    q.cyl(0,0,5.4,.05,.4,M("gold"),n=6); q.ball(0,0,5.85,.14,M("gold"),n=8)
    q.cyl(0,-r-.02,2.05,.42,.1,M("wood2"),rx=pi/2,n=18); q.cyl(0,-r-.1,2.05,.33,.06,M("wgreen"),rx=pi/2,n=18,t=.5); q.box(0,-r-.17,1.72,.05,.04,.66,M("wood2")); q.box(0,-r-.17,2.03,.66,.04,.05,M("wood2"))
    b.light(-1.35,-.9,2,30,"#7dffc0",.2)
    door(b,.35,w=.9,m="purple"); window(b,1.6,1.0,.85,.95,"wgreen"); b.light(1.6,-.7,1,25,"#7dffc0",.2)
    cauldron(b,-1.35,-1.05,1.0,"brew"); b.light(-1.35,-1.2,1.1,45,"#74ffb4",.2)
    for x,y,z,r in ((-1.5,-1.05,.95,.1),(-1.2,-1.1,1.12,.07),(-1.38,-1,1.32,.05)): b.ball(x,y,z,r,M("brew"),n=8)
    b.box(1.85,-.95,.5,1.2,.5,.08,M("woodl")); [b.box(1.85+s*.5,-.95,0,.09,.4,.5,M("wood2")) for s in (-1,1)]
    for x,m in ((1.45,"red"),(1.75,"blue"),(2.05,"gold"),(2.3,"brew")): bottle(b,x,-.95,.58,m,.9)
    lantern(b,.98,-.2,1.5); return b
def wagon():
    b=B("wagon",17)
    # estabulo aberto ao fundo
    for x in (-2.5,0,2.5):
        for y in (1.2,3.1): b.box(x,y,0,.17,.17,1.9,M("wood2"))
    planks(b,0,3.1,0,5,1.8,M("wood")); slope(b,-2.85,2.85,.75,1.85,3.45,2.95,M("brown"),.42)
    for x,y in ((-1.9,2.6),(-1.3,2.7),(-1.6,2.2)): b.cyl(x,y,.3,.3,.75,M("straw"),ry=pi/2,rz=.2)
    for i in range(3): crate(b,1+i*.62,2.6,.55); 
    crate(b,1.3,2.6,.5,.55)
    # carroca coberta
    q=b.at(-.5,-.35)
    q.box(0,.2,.62,2.9,1.25,.12,M("wood")); planks(q,0,-.44,.7,2.9,.42,M("woodl"),each=.36); planks(q,0,.84,.7,2.9,.42,M("woodl"),each=.36); planks(q,-1.45,.2,.7,1.25,.42,M("woodl"),rz=pi/2)
    n=12; rr=.74
    for j in range(7):
        x=-1.4+j*.47
        for i in range(n):
            a=pi*i/n; a2=pi*(i+1)/n; k=rr*(1+.05*(j%2)); q.raw([(x,.2-k*math.cos(a),1.1+k*math.sin(a)*1.1),(x+.48,.2-k*math.cos(a),1.1+k*math.sin(a)*1.1),(x+.48,.2-k*math.cos(a2),1.1+k*math.sin(a2)*1.1),(x,.2-k*math.cos(a2),1.1+k*math.sin(a2)*1.1)],[(0,1,2,3)],M("cloth"),t=.3+.5*(j%2))
    for x in (-1.0,1.0):
        for y in (-.62,1.02):
            w=q.at(x,y,.5,rx=pi/2); m=18
            for i in range(m): a=2*pi*i/m; w.box(.48*math.cos(a),.48*math.sin(a),-.05,.1,.19,.12,M("wood2"),rz=a)
            for i in range(4): w.box(0,0,-.03,.07,.92,.07,M("woodl"),rz=i*pi/4)
            w.cyl(0,0,-.08,.11,.2,M("gold"),n=8)
    q.box(1.95,.2,.55,1.1,.1,.1,M("wood2"),rz=.0,ry=.25)
    # placa de caminhos
    b.box(2.55,-.5,0,.12,.12,2.1,M("wood2")); b.at(2.5,-.62,1.55).flat([(-.45,0),(.45,0),(.68,.17),(.45,.34),(-.45,.34)],.08,M("woodl")); b.at(2.6,-.62,1.08).flat([(.45,0),(-.45,0),(-.68,.17),(-.45,.34),(.45,.34)],.08,M("woodl"))
    barrel(b,1.75,-.6); barrel(b,2.05,-.15,.85); lantern(b,-2.5,1.02,1.35); return b
def merchant():
    b=B("merchant",19)
    b.box(0,.9,.55,3.5,1.9,.16,M("wood")); b.box(0,.9,.7,3.3,1.75,1.55,M("purple"),t=.55)
    planks(b,0,.0,.7,3.3,1.55,M("purple"),each=.27)
    # teto curvo com beiral dourado
    n=9
    for i in range(n):
        a=pi*(.12+.76*i/n); a2=pi*(.12+.76*(i+1)/n); f=lambda a:(.9-1.35*math.cos(a),1.95+.85*math.sin(a)); (y,z),(y2,z2)=f(a),f(a2)
        L=math.hypot(y2-y,z2-z); b.box(0,(y+y2)/2,(z+z2)/2,3.9,L*1.12,.08,M("orange" if i%2 else "red"),rx=math.atan2(z2-z,y2-y),t=.6)
    for i in range(11): b.cyl(-1.85+i*.37,-.38,2.2,.19,.06,M("gold" if i%2 else "cream"),rx=pi/2,n=10,t=.6)
    b.box(-.55,-.1,1.05,1.7,.12,.85,M("dark")); b.box(-.55,-.25,.98,1.95,.5,.08,M("woodl"))
    for x,m in ((-1.2,"red"),(-.9,"teal"),(-.55,"gold"),(-.2,"pink"),(.1,"blue")): bottle(b,x,-.25,1.06,m,.95)
    b.box(1.05,-.1,.7,.75,.12,1.3,M("wood2")); b.box(1.05,-.16,1.4,.4,.06,.42,M("window"),t=.5); b.ball(1.32,-.2,1.2,.05,M("gold"),n=6)
    for i in range(3): b.box(1.05,-.35-i*.27,0,.8,.28,.5-i*.16,M("wood"))
    for x in (-1.15,1.75):
        w=b.at(x-.05,-.2,.52,rx=pi/2); m=18
        for i in range(m): a=2*pi*i/m; w.box(.5*math.cos(a),.5*math.sin(a),-.05,.11,.2,.12,M("gold"),rz=a)
        for i in range(4): w.box(0,0,-.03,.07,.95,.07,M("red"),rz=i*pi/4)
        w.cyl(0,0,-.08,.12,.2,M("gold"),n=8)
    # tapete e mercadorias
    b.box(-.6,-1.35,.01,2,.85,.025,M("red"),t=.4); b.box(-.6,-1.35,.03,1.75,.62,.015,M("gold"),t=.4); b.box(-.6,-1.35,.04,1.6,.48,.015,M("purple"),t=.4)
    crate(b,-1.2,-1.35,.38,.04); b.ball(-1.2,-1.35,.52,.14,M("gold"),n=8); bottle(b,-.65,-1.35,.06,"teal",1.1); b.cyl(-.15,-1.35,.05,.16,.28,M("orange"),.1); b.ball(-.15,-1.35,.38,.13,M("orange"),n=8)
    lantern(b,-1.85,-.35,1.55); lantern(b,1.85,-.35,1.55); return b
def board():
    b=B("board",21)
    for x in (-1.2,1.2): b.box(x,.2,0,.2,.2,2.35,M("wood2")); b.box(x,.2,0,.42,.42,.2,M("stone"))
    planks(b,0,.15,.75,2.5,1.45,M("wood"),each=.36); b.box(0,.1,.68,2.75,.16,.14,M("wood2")); b.box(0,.1,2.15,2.75,.16,.14,M("wood2"))
    slope(b,-1.65,1.65,-.4,2.2,.25,2.72,M("red"),.34); slope(b,-1.65,1.65,.9,2.2,.25,2.72,M("red"),.34)
    for i,(x,z,w,h,m) in enumerate(((-.8,1.45,.55,.55,"paper"),(-.1,1.5,.6,.45,"cream"),(.72,1.35,.62,.68,"paper"),(-.75,.92,.5,.38,"cream"),(0,.9,.52,.5,"paper"),(.7,.9,.45,.34,"cream"))):
        b.box(x,.02,z,w,.03,h,M(m),ry=b.r.uniform(-.07,.07),t=.6); b.ball(x,-.02,z+h-.05,.045,M("red"),n=6)
        for k in range(int(h/.13)-1): b.box(x-.03,0,z+.08+k*.12,w*.65,.02,.025,M("wood2"))
    # banco, vaso e barril
    b.box(2.35,.1,.36,1.2,.4,.09,M("woodl")); [b.box(2.35+s*.45,.1,0,.1,.35,.36,M("wood2")) for s in (-1,1)]
    b.cyl(-1.95,0,0,.22,.34,M("red"),.28); [b.ball(-1.95+.17*math.cos(a),.17*math.sin(a),.48,.13,M(m),n=7) for a,m in ((0,"pink"),(1.6,"yellow"),(3.1,"pink"),(4.7,"green"))]
    lamp_post(b,1.65,-.25,2.0); return b
def gate():
    b=B("gate",23)
    for s in (-1,1):
        q=b.at(s*1.75,.6); q.box(0,0,0,1.1,1.1,2.9,M("dark"))
        for a,(x,y) in ((0,(0,-.55)),(pi/2,(.55,0)),(pi/2,(-.55,0)),(0,(0,.55))): stones(q,x,y,0,1.16,2.95,M("stone"),rz=a,row=.32)
        q.box(0,0,2.9,1.4,1.4,.18,M("stone2"))
        for x in (-.55,0,.55):
            for y in (-.55,.55): q.box(x,y,3.08,.32,.3,.34,M("stone"),jit=.01)
        for y in (0,): 
            for x in (-.55,.55): q.box(x,y,3.08,.3,.32,.34,M("stone"),jit=.01)
        banner(b,s*1.75,-.08,2.35,.62,1.2,"red"); lantern(b,s*1.05,-.05,1.55,60)
        # portas abertas
        planks(b.at(s*1.12,.55,0,rz=s*1.25),s*-.0-.5*s*-1*0,0,0,1.15,2.0,M("wood"),each=.23)
        # palicada dos lados
        for i in range(9): x=s*(2.5+i*.3); b.cyl(x,.65,0,.15,1.5*b.r.uniform(.94,1.06),M("wood"),n=8); b.cyl(x,.65,1.5,.15,.3,M("woodl"),.01,n=8)
        b.box(s*3.7,.5,1.0,2.7,.08,.12,M("wood2"))
    n=11
    for i in range(n):
        a=pi*(i+.5)/n; b.box(1.22*math.cos(a),.6,2.05+.85*math.sin(a),.4,.95,.36,M("stone2"),ry=pi/2-a,jit=.01)
    b.box(0,.6,2.85,2.6,.9,.22,M("stone2")); [b.box(x,.6,3.07,.34,.9,.3,M("stone")) for x in (-.8,0,.8)]
    b.at(0,.08,2.3).flat([(r*math.sin(i*pi/5),r*math.cos(i*pi/5)) for i in range(10) for r in [(.42 if i%2==0 else .18)]],.09,M("gold")); return b
def fire():
    b=B("fire",25)
    for i in range(13): a=2*pi*i/13; b.ball(.78*math.cos(a),.78*math.sin(a),.12,.2,M("stone"),sq=.8,n=8,jit=.08)
    b.cyl(0,0,.01,.68,.05,M("ember"),n=16)
    for i in range(6): a=i*pi/3; b.cyl(.5*math.cos(a),.5*math.sin(a),.08,.08,.75,M("wood2"),ry=-1.0,rz=a,n=7)
    for a in (2.75,.4,-.55,3.7):
        x,y=1.95*math.cos(a),1.75*math.sin(a); q=b.at(x,y,.22,rz=a+pi/2); q.cyl(-.62,0,0,.21,1.24,M("wood"),ry=pi/2,n=12); q.cyl(-.64,0,0,.17,1.28,M("woodl"),ry=pi/2,n=12)
    b.light(0,-.2,1.2,330,"#ff8a30",.5); return b
# ---------- enfeites e crescimento ----------
def tent(b,x,y,m,k=1,rz=0):
    q=b.at(x,y,0,k=k,rz=rz); w,d,h=1.9,2.1,1.6
    for s in (-1,1): q.raw([(s*w/2,0,0),(s*w/2,d,0),(0,d,h),(0,0,h),(s*w/2-.05*s,0,0),(s*w/2-.05*s,d,0),(0,d,h-.07),(0,0,h-.07)],[(0,1,2,3),(7,6,5,4),(0,3,7,4),(1,5,6,2)],M(m),t=.75 if s<0 else .35)
    q.raw([(-w/2,d-.05,0),(w/2,d-.05,0),(0,d-.05,h)],[(0,1,2)],M(m),t=.1); q.raw([(-w/2,.12,0),(-.22,.12,0),(0,.1,h-.05)],[(0,1,2)],M(m),t=.95); q.raw([(w/2,.12,0),(.22,.12,0),(0,.1,h-.05)],[(0,1,2)],M(m),t=.6)
    q.box(0,.45,0,.6,.1,1.0,M("window"),taper=.05); q.cyl(0,.02,0,.05,h+.35,M("wood2"),n=6); q.cyl(0,d,0,.05,h+.2,M("wood2"),n=6); q.light(0,-.3,.4,22)
def d_tent(): b=B("deco_tent",31); tent(b,0,0,"purple",1.15); return b
def g_tents(): b=B("grow_tents",32); tent(b,-1.5,.2,"orange",1,.12); tent(b,1.4,.4,"teal",1,-.15); barrel(b,0,.4,.8); crate(b,.1,-.35,.45,rz=.3); return b
def d_flowers():
    b=B("deco_flowers",33); 
    for i in range(16): a=2*pi*i/16; b.ball(1.25*math.cos(a),.62*math.sin(a),.05,.13,M("stone"),n=7,jit=.1)
    b.cyl(0,0,0,1.0,.08,M("soil"),n=20)
    for i in range(46):
        a,r=b.r.uniform(0,2*pi),b.r.random()**.5; x,y=1.05*r*math.cos(a),.48*r*math.sin(a); h=b.r.uniform(.2,.42); b.box(x,y,.05,.035,.035,h,M("green")); b.ball(x,y,h+.08,.1,M(b.r.choice(["pink","yellow","red","white","purple"])),n=7,sq=.7); b.box(x,y,.05,.2,.04,.13,M("green"),rz=a)
    return b
def d_flags():
    b=B("deco_flags",34)
    for x,m,h in ((-.75,"red",3.0),(.75,"teal",2.7)): b.cyl(x,0,0,.06,h,M("wood2"),n=8); b.ball(x,0,h+.05,.1,M("gold"),n=8); b.box(x,0,0,.3,.3,.18,M("stone")); b.at(x+.05,0,h-.85).flat([(0,0),(.55,.1),(1.05,-.02),(.8,.36),(1.05,.74),(.5,.7),(0,.8)],.04,M(m))
    return b
def d_torch():
    b=B("deco_torch",35); b.cyl(0,0,0,.08,1.35,M("wood2"),n=8); b.cyl(0,0,1.3,.1,.22,M("iron"),.2,n=10); b.box(0,0,0,.3,.3,.14,M("stone")); [b.cyl(x,0,1.45,.1,h,M("fire"),.01,n=7) for x,h in ((-.07,.35),(.06,.42),(0,.58))]; b.light(0,-.35,1.7,75,"#ff8a30"); return b
def d_statue():
    b=B("deco_statue",36); b.box(0,0,0,1.6,1.5,.25,M("stone2")); b.box(0,0,.25,1.25,1.15,.5,M("stone")); b.box(0,0,.75,1.4,1.3,.12,M("stone2"))
    W=M("stone"); [b.box(s*.17,0,.87,.24,.28,.7,W,t=.8) for s in (-1,1)]; b.box(0,0,1.5,.62,.36,.75,W,t=.85); b.ball(0,0,2.45,.23,W,t=.9); b.box(0,.22,1.0,.85,.08,1.25,W,t=.5,taper=.75); b.box(-.4,-.12,1.55,.17,.2,.65,W,t=.8); b.box(.42,-.15,1.9,.17,.5,.17,W,t=.8); b.box(.42,-.4,.9,.13,.07,1.75,M("steel")); b.box(.42,-.4,2.0,.5,.1,.09,M("gold")); b.ball(-.45,-.25,1.6,.32,M("steel"),sq=1.2,n=12)
    return b
def d_fountain():
    b=B("deco_fountain",37); r=1.35
    for i in range(18): a=2*pi*i/18; b.box(r*math.cos(a),r*math.sin(a),0,.3,2*pi*r/18*.94,.5,M("stone"),rz=a,jit=.012)
    b.cyl(0,0,0,r-.1,.34,M("water"),n=24,t=.5); b.cyl(0,0,.3,.2,1.0,M("stone2"),n=12); b.cyl(0,0,1.1,.3,.25,M("stone"),.68,n=16); b.cyl(0,0,1.32,.6,.04,M("water"),n=16,t=.8); b.cyl(0,0,1.3,.1,.42,M("stone2"),n=8); b.ball(0,0,1.82,.17,M("water"),t=.9)
    for i in range(8): a=2*pi*i/8; [b.ball(x*math.cos(a),x*math.sin(a),z,.055,M("white"),n=5) for x,z in ((.68,1.28),(.78,1.1),(.84,.85),(.88,.58))]
    return b
def g_tower():
    b=B("grow_tower",38)
    for sx in (-1,1):
        for sy in (0,1): b.box(sx*.72,sy*1.3,0,.17,.17,3.1,M("wood2"),ry=-sx*.05)
    for z in (.5,1.6): b.box(0,-.05,z+.45,1.8,.09,.11,M("wood"),ry=.6); b.box(0,-.05,z+.45,1.8,.09,.11,M("wood"),ry=-.6); b.box(0,-.05,z,1.5,.1,.12,M("wood"))
    b.box(0,.65,3.1,2,1.9,.14,M("woodl")); fence(b.at(0,0,3.2),[(-.95,-.25),(.95,-.25),(.95,1.55),(-.95,1.55),(-.95,-.25)],.55,each=.38)
    for sx in (-1,1):
        for sy in (-.2,1.5): b.box(sx*.88,sy,3.2,.11,.11,1.25,M("wood2"))
    slope(b,-1.3,1.3,-.6,4.35,.65,5.2,M("red"),.36); slope(b,-1.3,1.3,1.9,4.35,.65,5.2,M("red"),.36); lantern(b,0,-.28,3.75,90); return b
def g_wall(pts,name):
    b=B(name,39)
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        L=math.hypot(x1-x0,y1-y0); n=int(L/.29)
        for i in range(n): t=(i+.5)/n; x,y=x0+(x1-x0)*t,y0+(y1-y0)*t; h=1.35*b.r.uniform(.93,1.08); b.cyl(x,y,0,.15,h,M("wood"),n=7); b.cyl(x,y,h,.15,.28,M("woodl"),.01,n=7)
        a=math.atan2(y1-y0,x1-x0); b.box((x0+x1)/2+.15*math.sin(a),(y0+y1)/2-.15*math.cos(a),.95,L,.08,.13,M("wood2"),rz=a)
        for q in range(0 if (x0,y0)==pts[0] else 1,int(L/3)+1): x,y=x0+(x1-x0)*q*3/L,y0+(y1-y0)*q*3/L; b.box(x,y,0,.42,.42,1.75,M("wood2"),taper=.9); b.box(x,y,1.75,.5,.5,.14,M("stone2"))
    return b
def g_banners(pts):
    b=B("grow_banners",40); H=2.5
    for x,y in pts: b.cyl(x,y,0,.07,H,M("wood2"),n=8); b.ball(x,y,H+.05,.1,M("gold"),n=6); b.box(x,y,0,.26,.26,.14,M("stone"))
    cs=["red","cream","teal","gold","purple"]
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        L=math.hypot(x1-x0,y1-y0); n=int(L/.42); a=math.atan2(y1-y0,x1-x0)
        for i in range(n):
            t=(i+.5)/n; z=H-.1-.55*4*t*(1-t); x,y=x0+(x1-x0)*t,y0+(y1-y0)*t; t2=(i+1)/n; t1=i/n
            sl=math.atan2((-.55*4*(t2*(1-t2)-t1*(1-t1))),L/n); b.box(x,y,z,L/n*1.08,.03,.03,M("dark"),rz=a,ry=-sl); b.at(x,y,z,rz=a).flat([(-.15,0),(.15,0),(0,-.36)],.025,M(cs[i%5]),t=.6)
    return b
