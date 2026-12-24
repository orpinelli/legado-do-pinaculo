from cena import *
from mathutils import Vector
only=sys.argv[1:]
g=ground_plane(False); c=ground_plane(True); back,front=nature()
cs={n:build[n]().done(*where(n)) for n in build}
STATIC=[n for n in cs if n in POS or n=="garden0"]; STATIC=[n for n in STATIC if n!="merchant"]
d=so.rotation_euler.to_matrix()@Vector((0,0,-1))
def pr(v): return 960+K*v.x, 540-K*(v.y*S+v.z*C)
def box(col):
    xs,ys=[],[]
    for o in col.objects:
        if o.type!='MESH': continue
        mw=Matrix.Translation(o.location)@o.rotation_euler.to_matrix().to_4x4()@Matrix.Diagonal((*o.scale,1))
        if col is front and o.location.z<-50: continue
        for v in o.data.vertices:
            p=mw@v.co
            for q in (p,p+d*(max(p.z,0)/-d.z)): x,y=pr(q); xs.append(x); ys.append(y)
    f=lambda v,h:int(min(max(v,0),h)); return f(min(xs)-14,1920),f(min(ys)-14,1080),f(max(xs)+15,1920),f(max(ys)+15,1080)
def show(names,meshes,lights):
    """meshes: o que aparece; luzes fixas ficam sempre acesas."""
    for n,col in cs.items():
        for o in col.objects: o.hide_render=not(n in meshes if o.type=='MESH' else n in lights)
    for col,n in ((back,"back"),(front,"front")):
        for o in col.objects: o.hide_render=n not in names
    g.hide_render="g" not in names; c.hide_render="c" not in names
T={}
import json
for n in list(cs)+["front"]: T[n]=box(front if n=="front" else cs[n])
json.dump(T,open(OUT+"/caixas.json","w"))
for night in (False,True):
    light(night); s="_n" if night else "_d"
    if not only or "base" in only: show(["g","back"],[],STATIC); shot("base"+s,48)
    for n in list(cs)+["front"]:
        if only and n not in only: continue
        if n=="front": show(["front","c"],[],STATIC)
        else: show(["c"],[n],STATIC+[n] if n not in STATIC and not n.startswith("garden") else STATIC)
        shot(n+s,56,T[n],True)
print("FIM",flush=True)
