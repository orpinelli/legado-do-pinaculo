import cv2,numpy as np,sys
from acab import paint
from folhas_base import spr,save
from ceus import faz
def faixa(i):
    im=cv2.imread(f"t/faixa{i}.png",-1); pad=80; p=paint(im,2.2).astype(np.float32) # 1720 -> 1560, emenda suave
    ov=1720-1560; o=p[:,:1560].copy(); w=np.linspace(0,1,ov)[None,:,None]; w=w*w*(3-2*w); A,B=p[:,1560:],p[:,:ov]; aa=A[...,3:]*(1-w); ab=B[...,3:]*w; al=aa+ab
    o[:,:ov,:3]=np.where(al>1,(A[...,:3]*aa+B[...,:3]*ab)/np.maximum(al,1),0); o[:,:ov,3:]=al; return np.clip(o,0,255).astype(np.uint8)
def over(bg,p,x,y):
    H,W=bg.shape[:2]; h,w=p.shape[:2]; x0,y0,x1,y1=max(0,x),max(0,y),min(W,x+w),min(H,y+h); q=p[y0-y:y1-y,x0-x:x1-x]; a=q[...,3:]/255.; bg[y0:y1,x0:x1]=(bg[y0:y1,x0:x1]*(1-a)+q[...,:3]*a).astype(np.uint8)
