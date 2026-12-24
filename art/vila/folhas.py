import cv2,numpy as np
from acab import paint
A="../"
def spr(f):
    p=paint(cv2.imread(f,-1),2.2).astype(np.float32); al=np.clip((p[...,3]-14)*255/241,0,255); h,w=al.shape
    d=np.minimum(np.minimum(np.arange(w)[None],np.arange(w)[None][:,::-1]),np.minimum(np.arange(h)[:,None],np.arange(h)[:,None][::-1])); soft=p[...,3]<200
    al=np.where(soft,al*np.clip(d/16.,0,1),al); p[...,3]=al; return p.astype(np.uint8)
def save(n,im,q=88): cv2.imwrite(A+n,im,[cv2.IMWRITE_WEBP_QUALITY,q])
S={}
for k in "guerreiro assassino arqueiro mago batedor".split():
    for v in range(3): S[k,v]=np.hstack([spr(f"t/{k}{v}_{f}.png") for f in range(6)]); save(f"treino_{k}{v}.webp",S[k,v])
b=spr("t/boneco.png"); save("treino_boneco.webp",b); bg=paint(cv2.imread("t/patio.png",-1),2.2)[...,:3]; save("treino_patio.webp",bg)
def put(o,p,x,y):
    H,W=o.shape[:2]; h,w=p.shape[:2]; x0,y0=max(0,x),max(0,y); x1,y1=min(W,x+w),min(H,y+h); q=p[y0-y:y1-y,x0-x:x1-x]; a=q[...,3:]/255.; o[y0:y1,x0:x1]=(o[y0:y1,x0:x1]*(1-a)+q[...,:3]*a).astype(np.uint8)
rows=[]
for k,v,f in (("guerreiro",0,2),("guerreiro",1,3),("assassino",2,2),("batedor",1,3),("arqueiro",0,3),("mago",1,3)):
    o=bg.copy(); far=k in("arqueiro","mago"); hx=170 if far else 290 if k=="assassino" else 262; dx=590 if far else 440
    put(o,b,dx-150,26); put(o,S[k,v][:,f*360:f*360+360],hx-130,26); rows.append(o)
cv2.imwrite("t/sheet.png",np.vstack([np.hstack(rows[i:i+2]) for i in(0,2,4)]))
