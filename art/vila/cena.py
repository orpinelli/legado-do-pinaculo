import sys, json, time, numpy as np, cv2, os
from kit import *; import kit; from lugares import *
OUT="r"; os.makedirs(OUT,exist_ok=True)
sc=bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
# posicao na tela do ponto em que cada lugar toca o chao (meio da frente)
POS=dict(forge=(330,372),shop=(632,345),decks=(960,332),kitchen=(1290,345),train=(1600,372),garden=(262,672),alchemy=(1662,665),wagon=(335,935),board=(690,912),merchant=(1252,922),gate=(1640,905),fire=(960,610))
DECO=dict(deco_flowers=[(960,748)],deco_flags=[(1428,908)],deco_torch=[(735,520),(1185,520)],deco_tent=[(142,508)],deco_statue=[(1330,640)],deco_fountain=[(570,628)])
GROW=dict(grow_banners=(960,610),grow_tents=(990,950),grow_wall=(960,128),grow_tower=(1835,400))
build=dict(forge=forge,shop=shop,decks=decks,kitchen=kitchen,train=train,garden0=lambda:garden(0),garden2=lambda:garden(2),garden3=lambda:garden(3),alchemy=alchemy,wagon=wagon,merchant=merchant,board=board,gate=gate,fire=fire,
  deco_flowers=d_flowers,deco_flags=d_flags,deco_torch=d_torch,deco_tent=d_tent,deco_statue=d_statue,deco_fountain=d_fountain,grow_tents=g_tents,grow_tower=g_tower,
  grow_banners=lambda:g_banners([(-4.6,2.6),(-1.9,3.6),(1.9,3.6),(4.6,2.6)]),grow_wall=lambda:g_wall([(-19.5,-.4),(-9,.55),(0,.75),(9,.55),(19.5,-.4)],"grow_wall"))
def where(n):
    q=n.rstrip("0123456789"); return POS.get(q) or GROW.get(n) or DECO[n][0]
# ---------- chao ----------
def mask():
    m=np.zeros((1080,1920),np.uint8); L=lambda pts,w:cv2.polylines(m,[np.array(pts,np.int32)],False,255,w,cv2.LINE_AA)
    cv2.ellipse(m,(960,610),(248,172),0,0,360,255,-1,cv2.LINE_AA)
    L([(330,395),(420,425),(632,420),(960,425),(1290,420),(1500,430),(1600,400)],44)
    for x,y in ((632,350),(960,340),(1290,350)): L([(x,y),(x,425)],50)
    L([(330,380),(345,410)],56); L([(1600,360),(1590,420)],60); L([(960,425),(960,500)],64)
    L([(262,680),(300,715),(480,700),(620,665),(740,630)],46); L([(1662,670),(1640,712),(1450,700),(1300,672),(1180,630)],46)
    L([(335,945),(420,965),(690,935),(820,870),(905,760)],50); L([(1010,760),(1100,870),(1252,955),(1450,968),(1640,925)],66); L([(1640,900),(1640,980),(1700,1100)],92); L([(1640,900),(1640,800),(1600,740)],40)
    return m
def ground_plane(catcher):
    bpy.ops.mesh.primitive_plane_add(size=80); o=bpy.context.object; o.name="chao"
    if catcher: o.is_shadow_catcher=True; return o
    m=bpy.data.materials.new("chao"); m.use_nodes=True; N,L=m.node_tree.nodes,m.node_tree.links; b=N["Principled BSDF"]; b.inputs["Roughness"].default_value=1; b.inputs["Specular IOR Level"].default_value=0
    k=cv2.GaussianBlur(mask(),(0,0),7); cv2.imwrite(OUT+"/mask.png",k); img=bpy.data.images.load(OUT+"/mask.png"); img.colorspace_settings.name="Non-Color"
    tc=N.new("ShaderNodeTexCoord"); im=N.new("ShaderNodeTexImage"); im.image=img; im.extension='EXTEND'; L.new(tc.outputs["Window"],im.inputs[0])
    def noise(s,d=4): n=N.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value=s; n.inputs["Detail"].default_value=d; L.new(tc.outputs["Object"],n.inputs["Vector"]); return n.outputs[0]
    def ramp(f,*st):
        r=N.new("ShaderNodeValToRGB"); L.new(f,r.inputs[0]); e=r.color_ramp.elements
        while len(e)<len(st): e.new(.5)
        for q,(p,c) in zip(e,st): q.position=p; q.color=srgb(c)
        return r.outputs[0]
    def mt(op,x,y,cl=False):
        n=N.new("ShaderNodeMath"); n.operation=op; n.use_clamp=cl
        for i,v in enumerate((x,y)):
            if hasattr(v,'node'): L.new(v,n.inputs[i])
            else: n.inputs[i].default_value=v
        return n.outputs[0]
    def mix(f,x,y):
        n=N.new("ShaderNodeMix"); n.data_type='RGBA'; L.new(f,n.inputs[0]); L.new(x,n.inputs[6]); L.new(y,n.inputs[7]); return n.outputs[2]
    grass=ramp(noise(.55),(.3,"#38604a"),(.5,"#4f7f4c"),(.7,"#7a9f52")); g2=ramp(noise(9,2),(.35,"#43734a"),(.65,"#6c9750")); n=N.new("ShaderNodeMix"); n.data_type='RGBA'; n.inputs[0].default_value=.4; L.new(grass,n.inputs[6]); L.new(g2,n.inputs[7]); grass=n.outputs[2]
    dirt=ramp(noise(1.6),(.3,"#9c7450"),(.5,"#b98f62"),(.7,"#cfa874"))
    f=mt('MULTIPLY',mt('SUBTRACT',mt('ADD',im.outputs[0],mt('MULTIPLY',mt('SUBTRACT',noise(1.8,5),.5),.9)),.5),14,False); edge=N.new("ShaderNodeClamp"); L.new(f,edge.inputs[0])
    rim=mt('ADD',f,2.2); rc=N.new("ShaderNodeClamp"); L.new(rim,rc.inputs[0]); dk=ramp(noise(3),(.3,"#4a5c34"),(.7,"#6b6a3c"))
    L.new(mix(edge.outputs[0],mix(rc.outputs[0],grass,dk),dirt),b.inputs["Base Color"]); o.data.materials.append(m); return o
# ---------- natureza ----------
def leafy(name,cols,r,h,kind,seed):
    b=B(name,seed); q=b.r
    b.cyl(0,0,0,.17,h*.6,M("wood2"),.1,n=8)
    if kind=="pine":
        for j in range(8):
            k=1-j/8.; rr=r*k+.08; z=h*(.16+.84*j/8)
            n=int(13*k)+5
            for i in range(n):
                a=2*pi*(i+(j%2)*.5)/n+q.uniform(-.1,.1); s=rr*q.uniform(.85,1.12); w=2*pi*rr/n*1.25
                b.at(0,0,z,rz=a).raw([(0,0,h*.16),(s,-w/2,-h*.03),(s*1.08,0,-h*.075),(s,w/2,-h*.03)],[(0,1,2,3)],M(cols),t=min(1,max(0,.25+.5*j/8+q.uniform(-.25,.25))))
    else:
        blobs=[(0,0,h*.72,r)]+[(r*.55*math.cos(a),r*.5*math.sin(a),h*q.uniform(.5,.68),r*q.uniform(.55,.72)) for a in [2*pi*i/6+q.uniform(-.3,.3) for i in range(6)]]
        for x,y,z,s in blobs:
            b.ball(x,y,z,s*.82,M(cols),n=10,t=.0)
            for i in range(int(150*s*s)+50):
                u=q.uniform(-.35,1); a=q.uniform(0,2*pi); c=math.sqrt(1-min(1,u*u)); v=Vector((c*math.cos(a),c*math.sin(a),u)); p=Vector((x,y,z))+v*s*q.uniform(.86,1.05)
                l=.19*q.uniform(.7,1.3); T=v.to_track_quat('Z','Y').to_matrix().to_4x4(); M0=b.M; b.M=Matrix.Translation(p)@T@Matrix.Rotation(q.uniform(0,6.3),4,'Z')@Matrix.Rotation(.45,4,'X')
                b.raw([(-l*.55,0,0),(0,-l,0),(l*.55,0,0),(0,l,0)],[(0,1,2,3)],M(cols),t=min(1,max(0,.18+.62*(u*.5+.5)*(p.z/h)**.6+q.uniform(-.16,.2)))); b.M=M0
    return b
def nature():
    DEFS.update(leaf1=("#5f9444",dict(var=.42)),leaf2=("#3f7a4e",dict(var=.42)),leaf3=("#c98a3c",dict(var=.35)),pine1=("#2f6656",dict(var=.42)),pine2=("#3c7a5c",dict(var=.42)),blade=("#6a9c46",dict(var=.35)))
    c=back=bpy.data.collections.new("natureza"); sc.collection.children.link(c); front=bpy.data.collections.new("frente"); sc.collection.children.link(front); R=random.Random(5); src=[]
    for i,(cols,r,h,k) in enumerate((("leaf1",1.15,2.6,"b"),("leaf2",1.25,2.9,"b"),("leaf1",1.0,2.2,"b"),("leaf3",1.05,2.4,"b"),("pine1",1.05,3.6,"pine"),("pine2",.95,3.1,"pine"),("pine1",1.2,4.1,"pine"))):
        cc=leafy(f"arv{i}",cols,r,h,k,50+i).done(960,540,0,c); o=c.objects[-1]; o.location=(0,0,-100); src.append(o)
    def put(o,sx,sy,k): 
        c=front if sy>985 else back
        n=bpy.data.objects.new("arvore",o.data); gx,gy=ground(sx,sy); n.location=(gx,gy,0); n.scale=(k,)*3; n.rotation_euler=(0,0,R.uniform(0,6.3)); c.objects.link(n)
    # moldura de floresta, aberta na saida do portao
    pts=[]
    for _ in range(9000):
        x,y=R.uniform(-60,1980),R.uniform(-40,1230)
        top=y<92+26*math.sin(x/170)+14*math.sin(x/61); left=x<62+24*math.sin(y/120) ; right=x>1872+22*math.sin(y/140+1); bot=y>1072+16*math.sin(x/140) and not 1500<x<1880
        if not(top or left or right or bot): continue
        if 1500<x<1990 and y>880: continue
        if all((x-a)**2+((y-b)*1.35)**2>46**2 for a,b in pts): pts.append((x,y)); w=R.random(); put(src[R.choice([4,5,6]) if w<.5 else R.choice([0,1,2]) if w<.95 else src.index(src[3])],x,y,R.uniform(.8,1.15))
    for x,y,i,k in ((480,480,2,.75),(1445,520,5,.75),(1790,560,1,.8),(1810,740,2,.75),(120,800,5,.85),(520,1010,0,.0001),(1050,1040,5,.0001),(805,265,5,.7),(1120,262,2,.7),(470,255,2,.7),(1448,262,5,.75),(130,350,6,.8),(1420,800,0,.72),(1790,250,4,.8)):
        if k>.01: put(src[i],x,y,k)
    # tufos, flores e pedrinhas
    m=cv2.GaussianBlur(mask(),(0,0),7); b=B("tufos",8); boxes=[(v[0]-150,v[1]-120,v[0]+150,v[1]+12) for k,v in POS.items() if k!="fire"]
    def free(x,y): return 0<=x<1920 and 0<=y<1080 and m[int(y),int(x)]<40 and not any(a<x<c_ and d<y<e for a,d,c_,e in boxes)
    n=0
    while n<1500:
        x,y=R.uniform(40,1890),R.uniform(90,1079)
        if not free(x,y): continue
        n+=1; gx,gy=ground(x,y); w=R.random(); q=b.at(gx,gy,0)
        if w<.8:
            t=R.random()
            for i in range(R.randint(3,6)): q.box(R.uniform(-.09,.09),R.uniform(-.05,.05),0,.055,.02,R.uniform(.12,.3),M("blade"),rx=R.uniform(-.5,.5),ry=R.uniform(-.5,.5),taper=.1,t=t)
        elif w<.93:
            co=R.choice(["white","yellow","pink","purple"])
            for i in range(R.randint(2,5)): xx,yy=R.uniform(-.25,.25),R.uniform(-.2,.2); q.box(xx,yy,0,.03,.03,.14,M("blade")); q.ball(xx,yy,.17,.055,M(co),n=6,sq=.6)
        else: q.ball(0,0,.04,R.uniform(.08,.2),M("stone"),sq=.65,n=7,jit=.12)
    for _ in range(420): # pedras nas bordas dos caminhos
        x,y=R.uniform(60,1860),R.uniform(120,1079); v=m[int(y),int(x)]
        if 70<v<170: gx,gy=ground(x,y); b.ball(gx,gy,.03,R.uniform(.07,.15),M("cobble"),sq=.6,n=7,jit=.12)
        elif v>230: gx,gy=ground(x,y); b.cyl(gx,gy,0,R.uniform(.08,.2),R.uniform(.012,.04),M("cobble"),n=7,t=R.uniform(.5,1))
    # calcamento irregular em volta da fogueira
    for ring in range(4):
        rr=2.35+ring*.42; n=int(2*math.pi*rr/.52)
        for i in range(n):
            if R.random()<.12+ring*.13: continue
            a=2*math.pi*(i+R.uniform(-.18,.18))/n; gx,gy=ground(960,590); x,y=gx+rr*math.cos(a)*1.12,gy+rr*math.sin(a)*1.0
            b.at(x,y,0,rz=a).box(0,0,-.05,R.uniform(.28,.38),R.uniform(.36,.46),.05+R.uniform(.02,.045),M("cobble"),jit=.035,taper=.93)
    for _ in range(26): # arbustos junto a floresta
        x,y=R.choice([R.uniform(75,130),R.uniform(1800,1860)]),R.uniform(200,860); 
        if free(x,y) and not (x>1700 and y>800): gx,gy=ground(x,y); [b.ball(gx+R.uniform(-.3,.3),gy+R.uniform(-.2,.2),.18,R.uniform(.2,.34),M(R.choice(["leaf1","leaf2"])),n=8,jit=.12) for _ in range(4)]
    b.done(960,540,.0,c); return back,front
# ---------- camera, luz, render ----------
cam=bpy.data.cameras.new("c"); cam.type='ORTHO'; cam.ortho_scale=1920/K; co=bpy.data.objects.new("c",cam); sc.collection.objects.link(co); sc.camera=co
co.rotation_euler=(math.pi/2-P,0,0); co.location=(0,-60*C,60*S); cam.clip_end=300
sun=bpy.data.lights.new("s",'SUN'); so=bpy.data.objects.new("s",sun); sc.collection.objects.link(so); so.rotation_euler=(math.radians(42),math.radians(-30),0)
w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; bg=w.node_tree.nodes["Background"]
sc.render.engine='CYCLES'; cy=sc.cycles; cy.device='CPU'; cy.use_denoising=True; cy.denoiser='OPENIMAGEDENOISE'; cy.max_bounces=3; cy.diffuse_bounces=2; cy.transparent_max_bounces=40; cy.use_adaptive_sampling=True; cy.adaptive_threshold=.03; cy.sample_clamp_indirect=3
sc.view_settings.view_transform='Standard'; sc.view_settings.look='None'; sc.render.resolution_x,sc.render.resolution_y=1920,1080; sc.render.image_settings.file_format='PNG'; sc.render.use_persistent_data=True
def light(night):
    sun.energy=.95 if night else 3.6; sun.color=srgb("#7f9cff")[:3] if night else srgb("#ffeccc")[:3]; sun.angle=.06; bg.inputs[0].default_value=srgb("#5a6ae0") if night else srgb("#a9c0ea"); bg.inputs[1].default_value=.5 if night else .85
    for m in bpy.data.materials:
        if "day" in m: m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value=m["night" if night else "day"]
    for l in bpy.data.lights:
        if l.type=='POINT':
            if "e" not in l: l["e"]=l.energy
            l.energy=l["e"]*(1.5 if night else .12)
def shot(name,samples,box=None,alpha=False):
    r=sc.render; cy.samples=samples; r.film_transparent=alpha; r.image_settings.color_mode='RGBA' if alpha else 'RGB'; r.use_border=r.use_crop_to_border=bool(box)
    if box: x0,y0,x1,y1=box; r.border_min_x,r.border_max_x,r.border_min_y,r.border_max_y=x0/1920,x1/1920,1-y1/1080,1-y0/1080
    r.filepath=f"{OUT}/{name}.png"; t=time.time(); bpy.ops.render.render(write_still=True); print("##",name,round(time.time()-t,1),"s",flush=True)
