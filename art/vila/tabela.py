# Aplica o acabamento, salva em webp e gera a tabela Vila.cs
import json,cv2,numpy as np,glob,os
from acab import paint
T=json.load(open("r/caixas.json")); A="../"; L=[]; tot=0
for n,(x0,y0,x1,y1) in list(T.items()): # o Blender arredonda o recorte em 1 pixel
    im=cv2.imread(f"r/{n}_d.png",-1); h,w=im.shape[:2]
    if h<y1-y0: y0+=y1-y0-h
    if w>x1-x0: x0-=w-(x1-x0)
    T[n]=(x0,y0,x0+w,y0+h)
FIXAS="forge shop decks kitchen train garden0 garden2 garden3 alchemy wagon board gate fire".split() # sempre na vila: a sombra vai para o chao, sem cair no telhado do vizinho
def limpa(im):
    """Tira o veu quase transparente que a sombra deixa no recorte inteiro."""
    a=im[...,3].astype(np.float32); m=cv2.dilate((a>236).astype(np.uint8),np.ones((3,3),np.uint8))==0
    e=np.concatenate([a[:6].ravel(),a[-6:].ravel(),a[:,:6].ravel(),a[:,-6:].ravel()]); e=e[e<200]; o=min(60.,float(np.percentile(e,80))+5) if len(e) else 5
    h,w=a.shape; d=np.minimum(np.minimum(np.arange(w)[None],np.arange(w)[None][:,::-1]),np.minimum(np.arange(h)[:,None],np.arange(h)[:,None][::-1])); fade=np.clip(d/12.,0,1)
    b=np.clip((a-o)*255/(255-o),0,255)*fade; im=im.copy(); im[...,3]=np.where(m,b,a).astype(np.uint8); return im
def separa(im):
    """Divide a peca em parte solida e sombra (preta, translucida)."""
    m=cv2.dilate((im[...,3]>236).astype(np.uint8),np.ones((3,3),np.uint8)); sol=im.copy(); sol[m==0]=0; sh=im[...,3].astype(np.float32)/255*(m==0); return sol,sh
CHAO={}
for k in "dn":
    if not os.path.exists(f"r/base_{k}.png"): continue
    b=cv2.imread(f"r/base_{k}.png").astype(np.float32); s=np.zeros((1080,1920),np.float32)
    for n in FIXAS:
        if n in("garden2","garden3") or not os.path.exists(f"r/{n}_{k}.png"): continue
        x0,y0,x1,y1=T[n]; sol,sh=separa(limpa(cv2.imread(f"r/{n}_{k}.png",-1))); 
        full=np.where((sol[...,3]>0),cv2.dilate(sh,np.ones((5,5))),sh); s[y0:y1,x0:x1]=np.maximum(s[y0:y1,x0:x1],full)
    CHAO[k]=(b*(1-s[...,None])).astype(np.uint8)
T["base"]=(0,0,1920,1080)
for n,(x0,y0,x1,y1) in T.items():
    solid=(0,0,x1-x0,y1-y0)
    for k in "dn":
        f=f"r/{n}_{k}.png"
        if not os.path.exists(f): print("falta",f); continue
        im=CHAO[k] if n=='base' else limpa(cv2.imread(f,cv2.IMREAD_UNCHANGED))
        if n in FIXAS: im=separa(im)[0]
        p=paint(im,2.8,k=="n")
        if im.shape[2]==4:
            a=im[...,3]
            if k=="d":
                m=((a>200)&(im[...,:3].max(2)>30)).astype(np.uint8); m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((3,3),np.uint8)); ys,xs=np.where(m); solid=(int(xs.min()),int(ys.min()),int(np.ptp(xs))+1,int(np.ptp(ys))+1)
        else: p=p[...,:3]
        out=f"{A}v_{n}_{k}.webp"; cv2.imwrite(out,p,[cv2.IMWRITE_WEBP_QUALITY,93]); tot+=os.path.getsize(out)
    L.append(f'        ["{n}"] = ({x0}, {y0}, {x1-x0}, {y1-y0}, {x0+solid[0]}, {y0+solid[1]}, {solid[2]}, {solid[3]}),')
open("../../Vila.cs","w").write('''using System.Collections.Generic;

namespace SpireLegacy;

/// <summary>Gerado por art/vila/tabela.py: retangulo de cada peca na cena de 1920x1080 e, em seguida, a parte solida (sem a sombra).</summary>
internal static class Vila
{
    public static readonly Dictionary<string, (int x, int y, int w, int h, int sx, int sy, int sw, int sh)> Box = new()
    {
'''+"\n".join(L)+"\n    };\n}\n"); print(len(T),"pecas",tot//1024,"KB")
