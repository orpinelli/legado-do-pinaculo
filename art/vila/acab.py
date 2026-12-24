import cv2, numpy as np, subprocess
def lut(night=False):
    x=np.arange(256)/255.; c=np.stack([x]*3,1)
    s=x*x*(3-2*x); y=x*.55+s*.45
    k=(1.0,.97,.90) if not night else (.95,.97,1.06)
    lift=((.030,.018,.050) if not night else (.012,.012,.05))
    return np.clip(np.stack([(y*k[i]*(1-lift[i])+lift[i])*255 for i in (2,1,0)],1),0,255).astype(np.uint8).reshape(1,256,3)
def paint(img,R=4,night=False,sat=.86):
    if img.shape[2]==3: img=np.dstack([img,np.full(img.shape[:2],255,np.uint8)])
    h,w=img.shape[:2]; a=img[...,3]
    p=np.frombuffer(subprocess.run(["./kuw",str(w),str(h),str(R),"0.12"],input=img.tobytes(),stdout=subprocess.PIPE,check=True).stdout,np.uint8).reshape(h,w,4)
    b=cv2.addWeighted(p[...,:3],.8,img[...,:3],.2,0)
    hsv=cv2.cvtColor(b,cv2.COLOR_BGR2HSV); hsv[...,1]=cv2.convertScaleAbs(hsv[...,1],alpha=sat); b=cv2.cvtColor(hsv,cv2.COLOR_HSV2BGR)
    b=cv2.LUT(b,lut(night)); return np.dstack([b,a])
