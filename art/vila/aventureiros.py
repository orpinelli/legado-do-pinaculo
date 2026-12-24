# Aventureiros em 3D: 5 classes, 3 aparencias, 6 quadros de treino. Tambem o patio e o boneco.
import kit, math, sys, os, bpy
from mathutils import Vector
P=math.radians(27); kit.K=K=130; kit.P=P; kit.S,kit.C=math.sin(P),math.cos(P); kit.ground=lambda sx,sy:((sx-960)/K,(540-sy)/(K*math.sin(P)))
from kit import *
from lugares import *
pi=math.pi; d2r=math.radians
PAL=dict( # pele, cabelo, roupa, detalhe
 guerreiro=[("#e0a878","#8a4a22","#a9b4c0","#c2503c"),("#a86a42","#2a1c18","#a9b4c0","#3f6fb0"),("#f0c49c","#d0a850","#b9a98c","#5c8c4e")],
 assassino=[("#e0a878","#2a1c18","#3b3158","#8a2f3c"),("#f0c49c","#2a1c18","#5a2630","#2c2a3a"),("#a86a42","#2a1c18","#28483c","#b08a3a")],
 arqueiro=[("#e0a878","#d08a3a","#4d7a45","#c2503c"),("#a86a42","#3a2320","#3a648c","#f0d080"),("#f0c49c","#b84a2c","#8c4c34","#5c8c4e")],
 mago=[("#e6b58c","#e8e6ee","#3c4f9c","#8fe3ff"),("#e0a878","#7a4a2a","#6d3f94","#e08fff"),("#a86a42","#3a3a44","#9c3a3a","#ffb070")],
 batedor=[("#c98d62","#3a2320","#9a6a3c","#3f8a8c"),("#f0c49c","#b84a2c","#5c6a4a","#c2503c"),("#e0a878","#d0a050","#6a5a7a","#c99a3b")])
def C_(h,**k): return mat("cor"+h,h,**({"var":.05} | k))
# quadro: (braco direito, arma, braco esquerdo, inclinacao, passo)
POSE=dict(
 guerreiro=[(-35,-75,-55,0,0),(-110,-60,-45,-6,0),(-178,-35,-35,-12,-.05),(-100,-8,-60,14,.16),(-50,0,-65,18,.18),(-38,-45,-55,6,.08)],
 batedor=[(-40,-80,-30,0,0),(-115,-60,-60,-6,0),(-180,-40,-100,-12,-.05),(-100,-12,-80,14,.14),(-52,-4,-50,18,.16),(-40,-50,-35,6,.06)],
 assassino=[(-50,-45,-50,6,0),(-15,-70,-70,-4,-.06),(-92,-4,-30,16,.26),(-35,-50,-94,16,.24),(-92,-4,-40,18,.28),(-45,-45,-50,8,.08)],
 arqueiro=[(-30,0,-62,0,0),(-80,0,-88,0,0),(-92,.15,-90,-2,0),(-92,.34,-90,-5,0),(-92,0,-90,3,0),(-55,0,-75,0,0)],
 mago=[(-48,-132,-20,0,0),(-80,-100,-45,-5,0),(-135,-45,-100,-9,-.04),(-98,-60,-100,12,.12),(-90,-68,-80,10,.12),(-60,-120,-35,3,.04)])
def pessoa(kind,v,f,walk=None):
    skin,hair,c1,c2=[C_(h) for h in PAL[kind][v]]; ar,wp,al,lean,step=POSE[kind][f]; b=B(kind,7)
    sw=0 if walk is None else (1,0,-1,0)[walk]; bob=0 if walk is None else (0,.045,0,.045)[walk]
    if walk is not None: ar+=sw*(9 if kind in('mago','arqueiro') else 16); al-=sw*18; lean+=4
    q=b.at(0,0,0,rz=d2r(62)); dark=C_("#2a2026"); boot=C_("#4a3024"); steel=M("steel"); iron=M("iron"); gold=M("gold"); leather=C_("#6a4130")
    robe=kind=="mago"
    for s in (-1,1):
        y=-step if s<0 else step*.5; zz=0
        if walk is not None: y=s*sw*.2; zz=.1 if (walk,s) in((1,1),(3,-1)) else 0
        q.box(s*.13,y,zz,.2,.3,.13,boot); 
        if not robe: q.box(s*.13,y*.6,.1+zz*.6,.17,.19,.34,dark if kind!="guerreiro" else iron)
    t=q.at(0,-step*.35,.4+bob,rx=d2r(lean)) # tronco
    if robe: q.cyl(0,-step*.2,.05,.4,.75,c1,.25,n=14); t.cyl(0,0,.05,.29,.5,c1,.22,n=14); t.cyl(0,0,.12,.3,.08,gold,n=14)
    else:
        t.box(0,0,0,.5,.34,.56,c1,taper=.86); t.box(0,0,.02,.53,.37,.1,leather); t.box(0,-.19,.03,.1,.03,.09,gold)
    if kind=="guerreiro": t.box(0,-.17,-.18,.2,.05,.62,c2); [t.ball(s*.3,0,.5,.17,steel,sq=.8,n=10) for s in(-1,1)]; t.cyl(0,0,.5,.2,.08,steel,.16,n=12)
    if kind=="assassino": t.box(0,.2,-.32,.5,.07,.86,c1,rx=d2r(-10),taper=.8); t.box(0,-.17,.36,.42,.06,.09,c2); t.box(.05,-.18,.02,.08,.04,.5,leather,ry=.6)
    if kind=="arqueiro": t.box(0,-.18,.0,.09,.04,.62,leather,ry=-.65); t.cyl(.14,.24,.05,.1,.62,leather,n=10,ry=.3); [t.cyl(.32+i*.05,.24,.58,.015,.2,M("cream"),n=5,ry=.3) for i in(-1,0,1)]; t.box(0,0,-.1,.52,.36,.14,c1,taper=.95)
    if kind=="batedor": t.box(0,.3,.02,.5,.32,.55,leather,taper=.9); t.cyl(-.3,.3,.6,.1,.6,M("cloth"),ry=pi/2,n=10); t.cyl(0,0,.47,.21,.13,c2,.18,n=12); t.box(.12,-.19,.2,.12,.05,.3,c2)
    h=t.at(0,-.02,.82) # cabeca
    h.ball(0,0,0,.3,skin,n=16); h.ball(0,-.3,-.03,.05,skin,n=8)
    for s in(-1,1): h.box(s*.11,-.285,.0,.06,.03,.09,dark); h.box(s*.11,-.29,.11,.11,.03,.03,hair,ry=s*.18); h.ball(s*.3,0,-.02,.06,skin,n=8)
    if kind=="guerreiro":
        h.ball(0,.02,.06,.335,steel,n=16); h.box(0,-.2,-.16,.4,.26,.26,skin); h.box(0,-.33,-.02,.07,.05,.2,steel)
        for s in(-1,1): h.box(s*.11,-.34,.0,.06,.03,.09,dark)
        h.ball(0,-.17,-.17,.22,hair,n=10,sq=.95); h.box(0,-.38,-.08,.16,.03,.03,dark); h.box(0,.08,.34,.08,.44,.2,c2,rx=-.15); h.cyl(0,.02,.04,.345,.07,gold,n=18)
    if kind=="assassino":
        h.ball(0,.07,.04,.36,c1,n=16); h.box(0,-.12,-.2,.44,.34,.42,skin,taper=.95); h.box(0,-.17,-.24,.48,.3,.22,c2)
        for s in(-1,1): h.box(s*.11,-.31,.03,.09,.03,.06,C_("#d8f36a",emit=.6))
        h.cyl(0,.0,-.34,.3,.14,c1,.36,n=14); h.cyl(0,.24,.2,.17,.3,c1,.02,n=10,rx=-1.0)
    if kind=="arqueiro":
        h.ball(0,.05,.03,.325,hair,n=14); h.box(0,-.14,-.2,.44,.3,.36,skin,taper=.95)
        for s in(-1,1): h.box(s*.11,-.3,.0,.06,.03,.09,dark); h.box(s*.27,-.02,-.3,.1,.2,.34,hair)
        h.cyl(0,0,.17,.44,.05,c1,.4,n=16); h.cyl(0,.02,.2,.3,.2,c1,.2,n=14); h.box(.2,.1,.26,.05,.34,.12,c2,rx=.5,rz=.3)
    if kind=="mago":
        h.cyl(0,-.2,-.62,.05,.52,hair,.2,n=10); h.ball(0,-.2,-.1,.19,hair,n=10,sq=.6); h.ball(0,-.33,-.02,.05,skin,n=8)
        h.cyl(0,0,.12,.48,.05,c1,.44,n=18); h.cyl(0,0,.16,.31,.12,gold,.3,n=16); h.cyl(0,.01,.26,.29,.4,c1,.13,n=14); h.cyl(0,.04,.63,.13,.3,c1,.01,n=10,rx=-.6)
    if kind=="batedor":
        h.ball(0,.06,.06,.32,hair,n=14,jit=.05); h.box(0,-.14,-.2,.44,.3,.34,skin,taper=.95)
        for s in(-1,1): h.box(s*.11,-.3,-.02,.06,.03,.09,dark); h.cyl(s*.13,-.3,.18,.1,.08,gold,rx=pi/2,n=12); h.cyl(s*.13,-.36,.18,.07,.04,M("water"),rx=pi/2,n=12)
        h.cyl(0,0,.13,.34,.09,leather,n=16)
    def arm(s,a,m,rz=0): r=t.at(s*.31,0,.48,rx=d2r(a),rz=rz); r.box(0,0,-.42,.15,.16,.42,m); r.ball(0,0,-.45,.095,leather if kind in("assassino","batedor","arqueiro") else skin,n=8); return r.at(0,0,-.45)
    sleeve=c1 if kind!="guerreiro" else C_("#7c8794")
    if kind=="arqueiro":
        draw=wp; L=arm(1,al,sleeve); w=L.at(0,0,0,rx=pi/2); n=10
        for i in range(n):
            a0=-1.15+2.3*i/n; a1=-1.15+2.3*(i+1)/n; R=.62; p=lambda a:(-R*math.cos(a)+R*.95,R*math.sin(a)); (u0,z0),(u1,z1)=p(a0),p(a1)
            w.at(0,-(u0+u1)/2*-1,(z0+z1)/2,rx=-math.atan2(u1-u0,z1-z0)).box(0,0,-.075,.05,.06,.15,M("wood"))
        tip=.62*math.sin(1.15); back=.62*.95-.62*math.cos(1.15)
        for s in(-1,1): a=math.atan2(draw,tip); w.at(0,back,s*tip,rx=(a if s>0 else -a)).box(0,0,-tip/math.cos(a) if s>0 else 0,.012,.012,tip/math.cos(a),M("white"))
        if f in(1,2,3): w.cyl(0,back+draw,0,.014,.75,M("woodl"),rx=pi/2,n=6); w.cyl(0,back+draw-.75,0,.035,.1,steel,.005,rx=pi/2,n=6)
        arm(-1,ar+draw*70,sleeve,rz=d2r(-22))
    else:
        R=arm(-1,ar,sleeve); w=R.at(0,0,0,rx=d2r(wp)); L=arm(1,al,sleeve)
        if kind=="guerreiro":
            w.box(0,0,-1.0,.13,.04,.88,steel); w.cyl(0,0,-1.12,.012,.13,steel,.07,n=4); w.box(0,0,-.16,.34,.08,.07,gold); w.cyl(0,0,-.1,.035,.22,leather,n=8); w.ball(0,0,.13,.05,gold,n=8)
            z=L.at(.09,0,.12,ry=pi/2); z.cyl(0,0,0,.33,.07,c2,n=18); z.cyl(0,0,-.01,.36,.05,steel,n=18); z.ball(0,0,.07,.09,gold,n=8)
        if kind=="batedor": w.cyl(0,0,-.85,.035,1.05,M("woodl"),n=8); w.box(0,0,-.86,.12,.16,.14,iron); w.cyl(0,.05,-.79,.065,.42,steel,.012,rx=pi/2-.28,n=6); w.cyl(0,-.05,-.79,.065,.42,steel,.012,rx=-pi/2+.28,n=6)
        if kind=="assassino":
            for x in(w,L.at(0,0,0,rx=d2r(wp))): x.box(0,0,-.5,.08,.03,.4,steel); x.cyl(0,0,-.58,.008,.09,steel,.04,n=4); x.box(0,0,-.12,.2,.06,.05,gold); x.cyl(0,0,-.08,.03,.16,leather,n=6)
        if kind=="mago":
            w.cyl(0,0,-.95,.035,1.6,M("wood"),n=8); g=[.5,.8,2.2,3,1.2,.6][f]; w.ball(0,0,-1.06,.13+.02*(f in(2,3)),mat(f"orbe{v}{f}",PAL[kind][v][3],var=.02,emit=g),n=12); [w.box(s*.09,0,-1.0,.04,.05,.2,gold,ry=s*.5) for s in(-1,1)]
    return b
def boneco():
    b=B("boneco",9); W=M("wood2"); b.box(0,0,0,.7,.14,.1,W); b.box(0,0,0,.14,.6,.1,W); b.cyl(0,0,0,.07,1.5,W,n=8); b.cyl(0,0,.5,.24,.66,M("woodl"),.31,n=14)
    for z in(.62,.98): b.cyl(0,0,z,.315,.05,M("wood2"),n=14)
    b.box(0,0,.95,1.15,.11,.11,W,rz=.5); b.ball(0,0,1.42,.26,M("cloth"),n=14); b.ball(0,0,1.53,.28,M("iron"),sq=.7,n=14); q=b.at(0,0,0,rz=d2r(-42))
    for i,(r,c) in enumerate(((.2,"red"),(.13,"cream"),(.06,"red"))): q.cyl(0,-.27-.02*i,.84,r,.04,M(c),rx=pi/2,n=16,t=.6)
    for s in(-1,1): q.box(s*.1,-.26,1.42,.1,.03,.03,M("dark"),ry=.8); q.box(s*.1,-.26,1.42,.1,.03,.03,M("dark"),ry=-.8)
    return b
def patio():
    b=B("patio",11); b.box(0,.2,-.05,12,6.4,.06,M("sand"),t=.5); b.box(0,8,-.06,30,10,.06,C_("#6f9a4a"),t=.5)
    fence(b,[(-4.6,2.9),(4.6,2.9)],1.05,each=.55); r=b.r
    for x in (2.6,3.45):
        for rr,c,k in((.5,"straw",0),(.4,"red",1),(.27,"cream",2),(.12,"red",3)): b.cyl(x,2.45-.03*k,1.0,rr,.1,M(c),rx=pi/2-.1,n=20,t=.6)
        for s in(-1,1): b.box(x+s*.26,2.6,0,.08,.08,1.2,M("wood2"),ry=-s*.12)
    b.box(-2.9,2.35,.95,1.7,.1,.1,M("wood2")); [b.box(x,2.35,0,.12,.12,1.1,M("wood2")) for x in(-3.7,-2.1)]
    for x in(-3.45,-3.1,-2.75,-2.4): b.box(x,2.22,.05,.1,.04,1.35,M("steel"),rx=-.12,taper=.6); b.box(x,2.24,.36,.32,.07,.06,M("gold"),rx=-.12)
    crate(b,-1.2,2.4,.6); crate(b,-.75,2.5,.45); barrel(b,.9,2.45,1.1); b.cyl(1.7,2.5,.25,.27,.8,M("straw"),ry=pi/2)
    for i in range(50): x,y=r.uniform(-4.4,4.4),r.uniform(-.9,2.7); b.cyl(x,y,0,r.uniform(.03,.1),r.uniform(.012,.03),M("cobble"),n=7)
    for s in(-1,1): b.box(s*4.35,2.5,0,.2,.2,2.2,M("wood2")); banner(b,s*4.35,2.35,2.1,.6,1.1,"red")
    for i in range(90): x,y=r.uniform(-5,5),r.uniform(3.2,6); b.cyl(x,y,0,.05,r.uniform(.15,.4),C_(r.choice(["#5c8c3e","#7fae52","#4d7a38"])),0,n=4,rx=r.uniform(-.3,.3))
    for i in range(9): x=-4.6+i*1.15+r.uniform(-.2,.2); b.ball(x,4.6+r.uniform(0,.6),.25,r.uniform(.45,.7),C_(r.choice(["#4f8040","#5f9148"])),n=9,sq=.8,jit=.06)
    return b
sc=bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
cam=bpy.data.cameras.new("c"); cam.type='ORTHO'; co=bpy.data.objects.new("c",cam); sc.collection.objects.link(co); sc.camera=co; co.rotation_euler=(pi/2-P,0,0); cam.clip_end=300
sun=bpy.data.lights.new("s",'SUN'); so=bpy.data.objects.new("s",sun); sc.collection.objects.link(so); so.rotation_euler=(d2r(34),d2r(-20),0); sun.energy=3.4; sun.color=srgb("#ffeccc")[:3]; sun.angle=.08
w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; bg=w.node_tree.nodes["Background"]; bg.inputs[0].default_value=srgb("#a9c0ea"); bg.inputs[1].default_value=.9
r=sc.render; r.engine='CYCLES'; cy=sc.cycles; cy.device='CPU'; cy.use_denoising=True; cy.max_bounces=3; cy.diffuse_bounces=2; cy.transparent_max_bounces=40; cy.use_adaptive_sampling=True; cy.adaptive_threshold=.04
sc.view_settings.view_transform='Standard'; r.image_settings.file_format='PNG'; r.image_settings.color_mode='RGBA'
bpy.ops.mesh.primitive_plane_add(size=80); chao=bpy.context.object
OUT="t"; os.makedirs(OUT,exist_ok=True)
def tiro(b,name,W,H,fx,fy,spp,alpha=True):
    """fx,fy: ponto da imagem onde fica a origem (pes)."""
    chao.is_shadow_catcher=alpha; chao.location.z=0 if alpha else -.1; r.film_transparent=alpha
    c=b.done(960,540,.022)
    for m in bpy.data.materials:
        if "day" in m: m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value=m["day"]
    cam.ortho_scale=max(W,H)/K; dx,dz=(W/2-fx)/K,(fy-H/2)/K
    up=Vector((0,math.sin(P),math.cos(P))); bk=Vector((0,-math.cos(P),math.sin(P))); co.location=Vector((dx,0,0))+up*dz+bk*60
    r.resolution_x,r.resolution_y=W,H; cy.samples=spp; r.filepath=f"{OUT}/{name}.png"; bpy.ops.render.render(write_still=True)
    for o in list(c.objects): bpy.data.objects.remove(o)
    bpy.data.collections.remove(c); print("##",name,flush=True)
if __name__=="__main__":
    a=sys.argv[1]
    if a=="prova":
        for k in PAL: tiro(pessoa(k,0,0),f"p_{k}_0",300,300,130,270,16); tiro(pessoa(k,1,3),f"p_{k}_3",300,300,130,270,16)
        tiro(boneco(),"boneco",300,300,150,270,24); 
    elif a=="fundo":
        tiro(boneco(),"boneco",300,300,150,270,40); tiro(patio(),"patio",800,380,400,300,64,False)
    else:
        for k in PAL:
            for v in range(3):
                for f in range(6): tiro(pessoa(k,v,f),f"{k}{v}_{f}",360,300,130,270,24)
