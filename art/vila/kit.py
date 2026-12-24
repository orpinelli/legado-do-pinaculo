# Pecas basicas: um construtor de malha que junta milhares de tabuas, pedras e telhas em um so objeto
import bpy, math, random
from mathutils import Matrix, Vector, Euler
K=50; P=math.radians(45); S,C=math.sin(P),math.cos(P)
def ground(sx,sy): return ((sx-960)/K, (540-sy)/(K*S))
def srgb(h):
    h=h.lstrip('#'); f=lambda c:(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4)
    return tuple(f(int(h[i:i+2],16)/255) for i in (0,2,4))+(1,)
MATS={}
NIGHT=False
def mat(name,color=None,var=.16,rough=.85,grain=0,emit=0,emit_night=None,metal=0):
    if name in MATS: return MATS[name]
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; N,L=nt.nodes,nt.links; b=N["Principled BSDF"]
    at=N.new("ShaderNodeAttribute"); at.attribute_name="tint"
    no=N.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value=1.7; no.inputs["Detail"].default_value=3
    tc=N.new("ShaderNodeTexCoord"); L.new(tc.outputs["Object"],no.inputs["Vector"])
    hs=N.new("ShaderNodeHueSaturation"); hs.inputs["Color"].default_value=srgb(color)
    def math_(op,a,b_,c=None):
        n=N.new("ShaderNodeMath"); n.operation=op
        for i,v in enumerate((a,b_,c)):
            if v is None: continue
            if hasattr(v,'node'): L.new(v,n.inputs[i])
            else: n.inputs[i].default_value=v
        return n.outputs[0]
    val=math_('MULTIPLY_ADD',at.outputs["Fac"],2*var,1-var)
    val=math_('ADD',val,math_('MULTIPLY_ADD',no.outputs[0],.5,-.25))
    if grain:
        g=N.new("ShaderNodeTexNoise"); g.inputs["Scale"].default_value=grain; g.inputs["Detail"].default_value=2; L.new(tc.outputs["Object"],g.inputs["Vector"])
        val=math_('ADD',val,math_('MULTIPLY_ADD',g.outputs[0],.6,-.3))
    L.new(val,hs.inputs["Value"]); L.new(math_('MULTIPLY_ADD',at.outputs["Fac"],.03,.485),hs.inputs["Hue"])
    L.new(hs.outputs[0],b.inputs["Base Color"]); b.inputs["Roughness"].default_value=rough; b.inputs["Metallic"].default_value=metal; b.inputs["Specular IOR Level"].default_value=.25
    if emit or emit_night:
        b.inputs["Emission Color"].default_value=srgb(color); m["day"]=emit; m["night"]=emit if emit_night is None else emit_night
    MATS[name]=m; return m
def outline():
    if "outline" in MATS: return MATS["outline"]
    m=bpy.data.materials.new("outline"); m.use_nodes=True; nt=m.node_tree; N,L=nt.nodes,nt.links; N.clear()
    o=N.new("ShaderNodeOutputMaterial"); mx=N.new("ShaderNodeMixShader"); t=N.new("ShaderNodeBsdfTransparent"); e=N.new("ShaderNodeEmission"); e.inputs[0].default_value=srgb("#1c1220")
    g=N.new("ShaderNodeNewGeometry"); lp=N.new("ShaderNodeLightPath"); a=N.new("ShaderNodeMath"); a.operation='SUBTRACT'; a.use_clamp=True
    L.new(lp.outputs["Is Camera Ray"],a.inputs[0]); L.new(g.outputs["Backfacing"],a.inputs[1]); L.new(a.outputs[0],mx.inputs[0]); L.new(t.outputs[0],mx.inputs[1]); L.new(e.outputs[0],mx.inputs[2]); L.new(mx.outputs[0],o.inputs[0])
    MATS["outline"]=m; return m

class B:
    """Construtor: origem no meio da frente do lugar; x direita, y para o fundo, z para cima."""
    def __init__(s,name,seed=1): s.n=name; s.v=[]; s.f=[]; s.m=[]; s.t=[]; s.slots=[]; s.r=random.Random(seed); s.M=Matrix(); s.lights=[]
    def slot(s,m):
        if m not in s.slots: s.slots.append(m)
        return s.slots.index(m)
    def at(s,x=0,y=0,z=0,rx=0,ry=0,rz=0,k=1): 
        c=B.__new__(B); c.__dict__=dict(s.__dict__); c.M=s.M@Matrix.Translation((x,y,z))@Euler((rx,ry,rz)).to_matrix().to_4x4()@Matrix.Scale(k,4); return c
    def raw(s,verts,faces,m,t=None):
        i=len(s.v); s.v+=[tuple(s.M@Vector(v)) for v in verts]; t=s.r.random() if t is None else t; k=s.slot(m)
        for f in faces: s.f.append([i+a for a in f]); s.m.append(k); s.t.append(t)
    def box(s,x,y,z,w,d,h,m,rx=0,ry=0,rz=0,t=None,taper=1,jit=0):
        # (x,y,z) = centro da base
        j=lambda:s.r.uniform(-jit,jit)
        q=[(-w/2,-d/2,0),(w/2,-d/2,0),(w/2,d/2,0),(-w/2,d/2,0)]; v=q+[(a*taper,b*taper,h) for a,b,_ in q]; v=[(a+j(),b+j(),c+j()) for a,b,c in v]
        s.at(x,y,z,rx,ry,rz).raw(v,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m,t)
    def cyl(s,x,y,z,r,h,m,r2=None,n=12,rx=0,ry=0,rz=0,t=None):
        r2=r if r2 is None else r2; a=[2*math.pi*i/n for i in range(n)]
        v=[(r*math.cos(q),r*math.sin(q),0) for q in a]+[(r2*math.cos(q),r2*math.sin(q),h) for q in a]
        s.at(x,y,z,rx,ry,rz).raw(v,[tuple(range(n))[::-1],tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],m,t)
    def ball(s,x,y,z,r,m,sq=1,n=10,t=None,jit=0):
        v=[];f=[]; h=n//2
        for i in range(h+1):
            for j in range(n):
                a,b=math.pi*i/h,2*math.pi*j/n; k=1+s.r.uniform(-jit,jit); v.append((r*k*math.sin(a)*math.cos(b),r*k*math.sin(a)*math.sin(b),r*k*sq*math.cos(a)))
        for i in range(h):
            for j in range(n): f.append((i*n+j,(i+1)*n+j,(i+1)*n+(j+1)%n,i*n+(j+1)%n))
        s.at(x,y,z).raw(v,f,m,t)
    def flat(s,pts,th,m,t=None):
        """Poligono no plano xz (de frente para a camera), com espessura."""
        n=len(pts); v=[(a,0,b) for a,b in pts]+[(a,th,b) for a,b in pts]
        s.raw(v,[tuple(range(n)),tuple(range(n,2*n))[::-1]]+[(i,n+i,n+(i+1)%n,(i+1)%n) for i in range(n)],m,t)
    def light(s,x,y,z,e=60,c="#ffa040",r=.15): s.lights.append((tuple(s.M@Vector((x,y,z))),e,c,r))
    def done(s,sx,sy,line=.03,coll=None):
        me=bpy.data.meshes.new(s.n); me.from_pydata(s.v,[],s.f); 
        for m in s.slots: me.materials.append(m)
        me.materials.append(outline()); me.polygons.foreach_set("material_index",s.m)
        a=me.attributes.new("tint",'FLOAT','FACE'); a.data.foreach_set("value",s.t); me.update()
        o=bpy.data.objects.new(s.n,me); c=coll or bpy.data.collections.new(s.n)
        if not coll: bpy.context.scene.collection.children.link(c)
        c.objects.link(o); gx,gy=ground(sx,sy); o.location=(gx,gy,0)
        if line:
            q=o.modifiers.new("l",'SOLIDIFY'); q.thickness=line; q.offset=1; q.use_flip_normals=True; q.material_offset=99; q.use_rim=False
        for p,e,col,r in s.lights:
            l=bpy.data.lights.new(s.n,'POINT'); l.energy=e; l.color=srgb(col)[:3]; l.shadow_soft_size=r; lo=bpy.data.objects.new(s.n+"_luz",l); lo.location=(gx+p[0],gy+p[1],p[2]); c.objects.link(lo)
        return c

# ---------- materiais ----------
def M(n): return MATS.get(n) or mat(n,*DEFS[n][:1],**(DEFS[n][1] if len(DEFS[n])>1 else {}))
DEFS={k:(v if isinstance(v,tuple) else (v,)) for k,v in {
 "wood":("#8a5a38",dict(var=.2,grain=9)),"wood2":("#6b4230",dict(var=.2,grain=9)),"woodl":("#b98a55",dict(var=.18,grain=9)),"dark":("#33222a",),
 "stone":("#8d889c",dict(var=.22,grain=6)),"stone2":("#6a6579",dict(var=.22,grain=6)),"cobble":("#a59a94",dict(var=.2,grain=5)),"plaster":("#e2cfa8",dict(var=.05,grain=4)),"plaster2":("#a9b9c9",dict(var=.05,grain=4)),
 "red":("#b8503c",dict(var=.2)),"teal":("#2c7478",dict(var=.2)),"purple":("#6d4694",dict(var=.2)),"orange":("#c07a38",dict(var=.18)),"blue":("#3b5488",dict(var=.2)),"brown":("#7c4a34",dict(var=.22)),"straw":("#d3a852",dict(var=.2,grain=14)),
 "cream":("#efe0ba",dict(var=.06)),"cloth":("#d9c496",dict(var=.06)),"gold":("#e0a93a",dict(var=.1,rough=.4)),"iron":("#57606e",dict(var=.12,rough=.45)),"steel":("#c3ccd6",dict(var=.08,rough=.35)),"paper":("#f4e8c8",dict(var=.05)),
 "green":("#5d8f3c",dict(var=.25)),"green2":("#3f7040",dict(var=.25)),"soil":("#6a4433",dict(var=.15,grain=8)),"sand":("#cdaa74",dict(var=.05,grain=6)),"water":("#4fa9d0",dict(var=.05,rough=.1)),
 "pink":("#e06a8c",dict(var=.2)),"yellow":("#f5cc4a",dict(var=.12)),"white":("#f1ece4",dict(var=.05)),"skin":("#dcae7c",),
 "window":("#ffc766",dict(var=.05,emit=.15,emit_night=1.7)),"wgreen":("#7dffc0",dict(var=.05,emit=.4,emit_night=1.3)),"lamp":("#ffcf70",dict(var=.02,emit=1.0,emit_night=3.5)),"fire":("#ff7a22",dict(var=.2,emit=2.2,emit_night=2.6)),"brew":("#74ffb4",dict(var=.05,emit=.5,emit_night=1.3)),"ember":("#ff5a1a",dict(var=.4,emit=1.4,emit_night=2))}.items()}

# ---------- pecas ----------
def planks(b,x,y,z,w,h,m,th=.08,each=.24,rz=0):
    n=max(1,round(w/each)); q=b.at(x,y,z,rz=rz)
    for i in range(n): q.box(-w/2+(i+.5)*w/n,0,0,w/n*.93,th*b.r.uniform(.8,1.3),h*b.r.uniform(.985,1.01),m)
def stones(b,x,y,z,w,h,m,rz=0,th=.12,row=.3):
    q=b.at(x,y,z,rz=rz); n=max(1,round(h/row)); rh=h/n
    for j in range(n):
        p=-w/2-(.2 if j%2 else 0)
        while p<w/2-.02:
            l=b.r.uniform(.34,.6); a,e=max(p,-w/2),min(p+l,w/2)
            if e-a>.05: q.box((a+e)/2,0,j*rh+.012,e-a-.035,th*b.r.uniform(.75,1.25),rh-.035,m,jit=.012)
            p+=l
def walls(b,w,d,h,style,m,z=0):
    core=M("dark") if style!="plaster" else m
    b.box(0,d/2,z,w-.06,d-.06,h,core)
    f=planks if style=="planks" else stones
    if style!="plaster":
        f(b,0,0,z,w,h,m); f(b,-w/2,d/2,z,d,h,m,rz=math.pi/2); f(b,w/2,d/2,z,d,h,m,rz=math.pi/2)
    if style=="plaster":
        W=M("wood2")
        for x in (-w/2,-w/6,w/6,w/2): b.box(x,-.03,z,.17,.14,h,W)
        for q in (0,h*.52,h-.16): b.box(0,-.04,z+q,w+.1,.14,.16,W)
        for s in (-1,1):
            for y in (0,d/2,d): b.box(s*w/2,y,z,.14,.17,h,W)
            b.box(s*w/2,d/2,z+h*.52,.14,d,.16,W); b.box(s*w/3,-.05,z+.1,.13,.1,h*.62,W,ry=s*.62)
def slope(b,x0,x1,y0,z0,y1,z1,m,tile=.36,th=.07,lift=.02):
    """Agua de telhado com fileiras de telhas; (y0,z0) beiral, (y1,z1) cumeeira."""
    L=math.hypot(y1-y0,z1-z0); a=math.atan2(z1-z0,abs(y1-y0)); s=1 if y1>y0 else -1; n=max(2,round(L/(tile*.8))); st=L/n
    b.box((x0+x1)/2,(y0+y1)/2,(z0+z1)/2-.06,x1-x0,L,.05,M("dark"),rx=a*s)
    for j in range(n):
        c=(j+.5)*st; y=y0+s*c*math.cos(a); z=z0+c*math.sin(a); p=x0-(tile/2 if j%2 else 0)
        while p<x1-.03:
            u,v=max(p,x0),min(p+tile,x1)
            if v-u>.06: b.box((u+v)/2,y,z+lift,v-u-.025,st*1.3,th,m,rx=(a-.11)*s,rz=b.r.uniform(-.03,.03),jit=.01)
            p+=tile
def gable(b,w,d,h,rh,m,over=.35,ends="wood"):
    """Cumeeira na horizontal: a agua da frente aparece inteira."""
    y0,y1,c=-over,d+over,d/2; k=rh/(d/2); z0=h-over*k
    slope(b,-w/2-over,w/2+over,y0,z0,c,h+rh,m); slope(b,-w/2-over,w/2+over,y1,z0,c,h+rh,m)
    n=math.ceil((w+2*over)/.42)
    for i in range(n): b.box(-w/2-over+(i+.5)*(w+2*over)/n,c,h+rh-.02,.4,.34,.13,m)
    for s in (-1,1):
        x=s*(w/2-.02); b.raw([(x,0,h),(x,d,h),(x,c,h+rh)],[(0,1,2)],M(ends)); 
        L=math.hypot(c-y0,h+rh-z0); a=math.atan2(h+rh-z0,c-y0)
        for q,yy in ((1,(y0+c)/2),(-1,(y1+c)/2)): b.box(s*(w/2+over),yy,(z0+h+rh)/2-.06,.1,L,.2,M("wood2"),rx=a*q)
def front_gable(b,x,w,d,h,rh,m,over=.25,face="plaster",y=0):
    """Empena voltada para a camera."""
    q=b.at(x,y,0,rz=math.pi/2); 
    slope(q,-over,d,-(-w/2-over) if 0 else -w/2-over,h-over*rh/(w/2),0,h+rh,m); slope(q,-over,d,w/2+over,h-over*rh/(w/2),0,h+rh,m)
    c=b.at(x,y,0); c.flat([(-w/2,h),(w/2,h),(0,h+rh)],.1,M(face))
    L=math.hypot(w/2+over,rh*(1+over/(w/2))); a=math.atan2(rh,w/2)
    for s in (-1,1): c.box(s*(w/4+over/2),-over,h+rh/2-over*rh/w-.08,L,.12,.18,M("wood2"),ry=s*a)
def window(b,x,z,w=.62,h=.7,m="window",y=-.05,box=True):
    b.box(x,y,z,w,.08,h,M(m),t=.5); W=M("wood2")
    b.box(x,y-.04,z-.1,w+.24,.18,.1,W); b.box(x,y-.03,z+h,w+.2,.14,.1,W)
    for s in (-1,1): b.box(x+s*(w/2+.05),y-.03,z,.1,.12,h,W)
    b.box(x,y-.05,z,.05,.04,h,W); b.box(x,y-.05,z+h/2-.02,w,.04,.05,W)
    b.light(x,y-.55,z+h*.4,11,'#ffb860' if m=='window' else '#7dffc0',.2)
    if box:
        b.box(x,y-.16,z-.24,w+.1,.2,.16,M("wood"))
        for i in range(6): b.ball(x-w/2+i*w/5,y-.2,z-.06,.09,M(b.r.choice(["pink","yellow","red","green","green"])),n=6)
def door(b,x,w=.95,h=1.95,m="wood",y=-.06):
    b.box(x,y,0,w+.26,.14,h+.14,M("wood2")); planks(b,x,y-.07,0,w,h,M(m),each=.2,th=.06)
    for z in (.3,h-.4): b.box(x,y-.12,z,w,.04,.09,M("iron"))
    b.ball(x+w*.32,y-.17,h*.5,.06,M("gold"),n=6); b.box(x,y-.35,0,w+.5,.5,.1,M("stone"))
def lantern(b,x,y,z,e=45):
    b.box(x,y,z,.2,.2,.05,M("iron")); b.box(x,y,z+.05,.15,.15,.22,M("lamp")); b.box(x,y,z+.27,.26,.26,.1,M("iron"),taper=.3); b.light(x,y-.25,z+.2,e)
def lamp_post(b,x,y,h=2.1): 
    b.cyl(x,y,0,.07,h,M("wood2"),n=8); b.box(x,y,0,.26,.26,.16,M("stone")); b.box(x+.16,y,h-.12,.42,.07,.07,M("wood2")); lantern(b,x+.32,y,h-.44)
def barrel(b,x,y,s=1,m="wood"): 
    b.cyl(x,y,0,.24*s,.32*s,M(m),.29*s); b.cyl(x,y,.32*s,.29*s,.32*s,M(m),.24*s)
    for z in (.1,.5): b.cyl(x,y,z*s,.282*s,.06*s,M("iron"))
    b.cyl(x,y,.62*s,.2*s,.03,M("wood2"))
def crate(b,x,y,s=.5,z=0,rz=0):
    q=b.at(x,y,z,rz=rz); q.box(0,0,0,s,s,s,M("woodl")); 
    for u in (-1,1):
        q.box(u*s*.43,-s*.5,0,s*.14,.04,s,M("wood")); q.box(0,-s*.5,(.86 if u>0 else 0)*s,s,.05,s*.14,M("wood")); q.box(u*s*.43,0,s,s*.14,s,.03,M("wood"))
def fence(b,pts,h=.75,m="wood",each=.5):
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        L=math.hypot(x1-x0,y1-y0); a=math.atan2(y1-y0,x1-x0); n=max(1,round(L/each))
        for i in range(n+1): b.box(x0+(x1-x0)*i/n,y0+(y1-y0)*i/n,0,.12,.12,h*b.r.uniform(.95,1.1),M(m),taper=.7,rz=b.r.uniform(-.2,.2))
        for z in (h*.35,h*.72): b.box((x0+x1)/2,(y0+y1)/2,z,L,.06,.1,M(m),rz=a)
def cards(b,x,y,z,n=4,k=1,gap=.42):
    for i in range(n):
        q=b.at(x+(i-(n-1)/2)*gap*k,y,z,rz=b.r.uniform(-.2,.2)); q.box(0,0,0,.32*k,.46*k,.02,M("paper")); q.box(0,.05*k,.02,.23*k,.22*k,.012,M(["red","teal","gold","purple","blue"][i%5]),t=.7)
def banner(b,x,y,z,w,h,m,star=True):
    b.at(x,y,z).flat([(-w/2,0),(w/2,0),(w/2,-h),(0,-h*.78),(-w/2,-h)],.05,M(m)); b.box(x,y,z-.02,w+.2,.08,.07,M("wood2"))
    if star: b.at(x,y-.04,z-h*.42).flat([(r*math.sin(i*math.pi/5),r*math.cos(i*math.pi/5)) for i in range(10) for r in [(w*.3 if i%2==0 else w*.13)]],.04,M("gold"))
def bottle(b,x,y,z,m,k=1): b.ball(x,y,z+.13*k,.14*k,M(m),n=8); b.cyl(x,y,z+.22*k,.05*k,.14*k,M(m),n=6); b.cyl(x,y,z+.35*k,.055*k,.05*k,M("woodl"),n=6)
def cauldron(b,x,y,k=1,liquid="orange"):
    b.ball(x,y,.42*k,.46*k,M("iron"),sq=.8,n=14); b.cyl(x,y,.66*k,.42*k,.1*k,M("iron"),.46*k,n=14); b.cyl(x,y,.75*k,.38*k,.02,M(liquid),n=14)
    for a in range(5): b.box(x+.4*k*math.cos(a*1.26),y+.4*k*math.sin(a*1.26),0,.1*k,.42*k,.1*k,M("wood2"),rz=a*1.26+1.57)
