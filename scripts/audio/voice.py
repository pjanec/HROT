# VOICE model for animal calls (source-filter, an LPC vocoder with a parametric source):
#   per 10 ms frame: level, pitch f0, voicing (0 = noise, 1 = clean pulses), the vocal-tract filter as LPC -> line spectral frequencies
#   source: glottal pulses at f0 with jitter / shimmer + aspiration noise by voicing;  filter: all-pole, interpolated between frames
import sys, json, numpy as np
from scipy.signal import lfilter, resample_poly, butter, sosfiltfilt
from scipy.io import wavfile
FS=16000; HOP=160; WIN=480; ORD=18
def lpc(x,order):
    r=np.correlate(x,x,"full")[len(x)-1:len(x)+order]; r[0]*=1.0001; a=np.zeros(order+1); a[0]=1; e=r[0]
    for i in range(1,order+1):
        k=-(r[i]+np.dot(a[1:i],r[i-1:0:-1]))/e; a[1:i+1]=a[1:i+1]+k*a[i-1::-1][:i]; a[i]=k; e*=1-k*k
    return a
def a2lsf(a):
    p=np.append(a,0)+np.append(0,a[::-1]); q=np.append(a,0)-np.append(0,a[::-1])
    w=np.sort(np.concatenate([np.angle(np.roots(p)),np.angle(np.roots(q))])); w=w[(w>1e-6)&(w<np.pi-1e-6)]; return w
def lsf2a(w):
    w=np.sort(w); P=np.array([1.0]); Q=np.array([1.0])
    for i,x in enumerate(w):
        c=np.array([1,-2*np.cos(x),1])
        if i%2==0: P=np.convolve(P,c)
        else: Q=np.convolve(Q,c)
    P=np.convolve(P,[1,1]); Q=np.convolve(Q,[1,-1]); return ((P+Q)/2)[:len(w)+1]
def f0_frame(x,fmin,fmax):
    x=x-x.mean(); n=len(x); d=np.array([np.sum((x[:n-t]-x[t:])**2) for t in range(int(FS/fmax),int(FS/fmin)+1)]) if n>FS/fmin+10 else None
    if d is None: return 0,0
    taus=np.arange(int(FS/fmax),int(FS/fmin)+1); cm=d/(np.cumsum(d)/np.arange(1,len(d)+1)+1e-12); j=int(np.argmin(cm))
    for i in range(len(cm)):
        if cm[i]<0.25: j=i+int(np.argmin(cm[i:i+int(len(cm)*0.1)+2])); break
    return FS/taus[j], float(np.clip(1-cm[j],0,1))
def calls(x,sr,mind,maxd,gap=0.08,top=-28):
    h=int(.01*sr); n=len(x)//h; e=10*np.log10(np.mean(x[:n*h].reshape(n,h)**2,1)+1e-12); on=e>e.max()+top; out=[]; i=0
    while i<n:
        if on[i]:
            j=i
            while j<n and (on[j] or (j+int(gap*100)<n and on[j:j+int(gap*100)].any())): j+=1
            if mind<= (j-i)/100 <=maxd: out.append((i*h,j*h,float(e[i:j].max())))
            i=j
        else: i+=1
    return sorted(out,key=lambda c:-c[2])
def analyse_call(x,fmin,fmax):
    x=x/np.abs(x).max(); pre=lfilter([1,-0.9],1,x); fr=[]
    for s in range(0,len(x)-WIN,HOP):
        seg=x[s:s+WIN]; w=pre[s:s+WIN]*np.hanning(WIN); L=10*np.log10(np.mean(seg**2)+1e-12)
        f0,v=f0_frame(seg,fmin,fmax); a=lpc(w,ORD); lsf=a2lsf(a)
        if len(lsf)!=ORD: lsf=fr[-1]["lsf"] if fr else list(np.linspace(0.1,3.0,ORD))
        fr.append({"L":round(L,2),"f0":round(f0,1),"v":round(v,2),"lsf":[round(float(q),4) for q in lsf]})
    # voicing relative to the call's own clearest frames (species differ a lot in raw clarity)
    v=np.array([f['v'] for f in fr]); top=np.percentile(v,90) if len(v) else 1
    for f in fr: f['v']=round(float(np.clip(f['v']/max(top,0.05),0,1)),2)
    return fr
def render_call(fr,seed=1,jitter=0.01,shimmer=0.08,pitch=1.0,rough=0.0):
    rng=np.random.default_rng(seed); n=len(fr)*HOP+WIN; t_f=np.arange(len(fr))*HOP+WIN/2
    L=np.interp(np.arange(n),t_f,[f["L"] for f in fr]); v=np.interp(np.arange(n),t_f,[f["v"] for f in fr])
    f0s=np.array([f["f0"] for f in fr],float); good=f0s>0
    f0=np.interp(np.arange(n),t_f[good],f0s[good]) if good.any() else np.full(n,200.0); f0*=pitch
    # glottal pulses: one per period, the period jittered; each pulse a short derivative-of-raised-cosine
    src=np.zeros(n); ph=0.0; i=0; plen=lambda T: max(4,int(T*0.45))
    while i<n:
        T=FS/f0[i]*(1+jitter*rng.standard_normal()); T=max(T,4)
        if rough>0 and rng.random()<rough: T*=rng.choice([0.5,1.5,2.0])     # period doubling / chaos (harsh barks, caws)
        p=plen(T); k=np.arange(p); pulse=-np.sin(2*np.pi*k/p)*(0.5-0.5*np.cos(2*np.pi*k/p))
        a=1+shimmer*rng.standard_normal(); e=min(n,i+p); src[i:e]+=a*pulse[:e-i]; i+=int(T)
    src/= (np.sqrt(np.mean(src**2))+1e-9); noise=rng.standard_normal(n)
    vv=np.clip(v,0,1)**1.5; exc=np.sqrt(vv)*src+np.sqrt(1-vv)*noise
    # time-varying all-pole filter, coefficients interpolated in LSF per HOP
    out=np.zeros(n); zi=np.zeros(ORD); lsfs=np.array([f["lsf"] for f in fr])
    for s in range(0,n-HOP+1,HOP):
        c=(s+HOP/2-WIN/2)/HOP; j=int(np.clip(np.floor(c),0,len(fr)-1)); j2=min(j+1,len(fr)-1); w=np.clip(c-j,0,1)
        a=lsf2a((1-w)*lsfs[j]+w*lsfs[j2]); y,zi=lfilter([1],a,exc[s:s+HOP],zi=zi); out[s:s+HOP]=y
    out=lfilter([1],[1,-0.9],out)    # undo the pre-emphasis
    # level: match each frame's measured level
    h=HOP; m=len(out)//h; cur=10*np.log10(np.mean(out[:m*h].reshape(m,h)**2,1)+1e-12); tgt=np.interp(np.arange(m)*h+h/2,t_f,[f["L"] for f in fr])
    g=np.convolve(tgt-cur,np.ones(3)/3,"same"); out=out[:m*h]*10**(np.interp(np.arange(m*h),np.arange(m)*h+h/2,g)/20)
    k=int(.005*FS); out[:k]*=np.linspace(0,1,k); out[-k:]*=np.linspace(1,0,k)
    return out
def to48(y): return resample_poly(y,3,1)

EQF=[50*2**(i/3) for i in range(22)]          # 50 Hz .. 6.4 kHz, 1/3 octave
def band_levels(y):
    Y=np.abs(np.fft.rfft(y))**2; f=np.fft.rfftfreq(len(y),1/FS)
    return np.array([10*np.log10(Y[(f>=c*2**(-1/6))&(f<c*2**(1/6))].sum()+1e-12) for c in EQF])
def eq_measure(orig,syn):
    d=band_levels(orig)-band_levels(syn); d-=np.median(d); return [round(float(q),2) for q in np.clip(d,-48,48)]
def eq_apply(y,eq):
    Y=np.fft.rfft(y); f=np.fft.rfftfreq(len(y),1/FS); g=np.interp(np.log2(np.maximum(f,1)),np.log2(EQF),eq); return np.fft.irfft(Y*10**(g/20),len(y))
