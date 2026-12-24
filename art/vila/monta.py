# Monta a cena como o jogo faria, para conferir
import cv2,numpy as np,re,sys
k=sys.argv[1]; A="../"; B={m[1]:tuple(map(int,m[2].split(","))) for m in re.finditer(r'\["(\w+)"\] = \(([^)]*)\)',open("../../Vila.cs").read())}
o=cv2.imread(A+f"v_base_{k}.webp")
def put(im,x,y):
    global o; h,w=im.shape[:2]; X0,Y0,X1,Y1=max(x,0),max(y,0),min(x+w,1920),min(y+h,1080); s=im[Y0-y:Y1-y,X0-x:X1-x]; a=s[...,3:].astype(np.float32)/255; o[Y0:Y1,X0:X1]=(o[Y0:Y1,X0:X1]*(1-a)+s[...,:3]*a).astype(np.uint8)
Y=dict(grow_wall=100,decks=332,shop=345,kitchen=345,forge=372,train=372,grow_tower=400,grow_banners=488,deco_tent=508,deco_torch=520,fire=610,deco_fountain=628,deco_statue=640,alchemy=665,garden3=672,deco_flowers=748,gate=905,deco_flags=905,board=912,merchant=922,wagon=935,grow_tents=950,front=2000)
T=[(y,n) for n,y in Y.items()]+[(y,(x,y)) for x,y in ((806,612),(862,540),(1112,612),(1056,540),(1096,696),(838,706))]
v=cv2.imread(A+"camp_visitor.png",-1); v=cv2.resize(v,(78,85),interpolation=cv2.INTER_AREA)
for y,n in sorted(T,key=lambda t:t[0]):
    if isinstance(n,tuple): put(v,n[0]-39,n[1]-85); continue
    im=cv2.imread(A+f"v_{n}_{k}.webp",-1); put(im,B[n][0],B[n][1])
    if n=="deco_torch": put(im,B[n][0]+450,B[n][1])
    if n=="fire":
        for i in range(3): f=cv2.resize(cv2.imread(A+f"flame{i}.png",-1),(80,104),interpolation=cv2.INTER_AREA); put(f,920,518)
N=dict(forge="Ferreiro",shop="Loja",decks="Mesa de Decks",kitchen="Cozinha",train="Campo de Treino",garden3="Horta",alchemy="Casa de Alquimia",wagon="Expedicoes",board="Quadro de Avisos",merchant="Mercador Viajante",fire="Fogueira")
X=dict(forge=330,shop=632,decks=960,kitchen=1290,train=1600,garden3=262,alchemy=1662,wagon=335,board=690,merchant=1252,fire=960)
for n,t in N.items():
    b=B[n]; w=max(112,len(t)*9+14); y=b[5]+b[7]+3; x=X[n]-w//2; cv2.rectangle(o,(x,y),(x+w,y+30),(38,30,26),-1); cv2.putText(o,t,(x+8,y+21),0,.5,(200,225,240),1,cv2.LINE_AA)
cv2.rectangle(o,(1504,958),(1876,1044),(110,100,40),-1); cv2.putText(o,"Iniciar partida",(1560,1012),0,1.1,(90,200,240),2,cv2.LINE_AA)
cv2.imwrite("r/monta_"+k+".png",o)
