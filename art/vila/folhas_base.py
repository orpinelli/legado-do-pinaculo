import cv2,numpy as np
from acab import paint
A="../"
def spr(f):
    p=paint(cv2.imread(f,-1),2.2).astype(np.float32); al=np.clip((p[...,3]-14)*255/241,0,255); h,w=al.shape
    d=np.minimum(np.minimum(np.arange(w)[None],np.arange(w)[None][:,::-1]),np.minimum(np.arange(h)[:,None],np.arange(h)[:,None][::-1])); soft=p[...,3]<200
    al=np.where(soft,al*np.clip(d/16.,0,1),al); p[...,3]=al; return p.astype(np.uint8)
def save(n,im,q=88): cv2.imwrite(A+n,im,[cv2.IMWRITE_WEBP_QUALITY,q])
