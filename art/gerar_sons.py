# Sons de ambiente sintetizados (22050 Hz, mono, 16 bits, sem cabecalho)
import numpy as np
SR=22050; r=np.random.default_rng(4)
def low(x,a):
    # filtro passa-baixa via FFT
    f=np.fft.rfft(x); k=np.fft.rfftfreq(len(x),1/SR); return np.fft.irfft(f*(1/(1+(k/a)**4)),len(x))
def band(x,a,b): return low(x,b)-low(x,a)
def save(n,x,peak): x=x/np.abs(x).max()*peak; (x*32767).astype("<i2").tofile(n+".pcm")
def fire(s=8):
    n=SR*s; x=band(r.normal(size=n),60,420)*.5; x/=np.abs(x).max(); x*=.35*(1+.4*np.sin(2*np.pi*np.arange(n)/n*3))
    for _ in range(85):
        i=r.integers(0,n); L=r.integers(60,900); c=r.normal(size=L)*np.exp(-np.arange(L)/(L*.18))*r.uniform(.1,.9)**2; x[np.arange(i,i+L)%n]+=c
    return low(x,6500)
def wind(s=10):
    n=SR*s; t=np.arange(n)/n; a=band(r.normal(size=n),150,520); b=band(r.normal(size=n),420,900)
    return a*(.55+.45*np.sin(2*np.pi*t*2+1))+.5*b*(.5+.5*np.sin(2*np.pi*t*3))**2
def rain(s=6):
    n=SR*s; x=band(r.normal(size=n),900,7000)*.5
    for _ in range(420):
        i=r.integers(0,n); L=r.integers(30,160); x[np.arange(i,i+L)%n]+=r.normal(size=L)*np.exp(-np.arange(L)/(L*.25))*r.uniform(.1,.6)
    return x
def anvil():
    n=int(SR*1.5); t=np.arange(n)/SR; x=sum(a*np.sin(2*np.pi*f*t)*np.exp(-t*d) for f,a,d in((1180,.8,5),(1890,.6,6),(2760,.5,8),(4120,.35,11),(5630,.2,16)))
    x[:300]+=r.normal(size=300)*np.exp(-np.arange(300)/50)*.8; e=int(SR*.09); y=x.copy(); y[e:]+=.35*x[:-e]; return low(y,5000)*np.minimum(1,(n-np.arange(n))/2000)
save("som_fogo",fire(),.55); save("som_vento",wind(),.5); save("som_chuva",rain(),.4); save("som_bigorna",anvil(),.5)
