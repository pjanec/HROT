# SOUND-TEXTURE model for engines (after McDermott & Simoncelli 2011, simplified):
#   per 1/3-octave band: power, and its LOG-ENVELOPE as   periodic pulse (16 points per cycle, at the measured rhythm)
#                                                       + a shared swing (loading per band) + an own swing, each with a measured
#                                                         modulation spectrum (16 log-spaced rates 0.25..250 Hz)
#   + steady tones (narrow spectral peaks: frequency, level, width).  Carrier fluctuation of plain band noise is subtracted (the renderer makes it anyway).
import sys, json, numpy as np
sys.path.insert(0,"..")
from scipy.signal import butter, sosfiltfilt, sosfilt, hilbert, welch, medfilt
from lib import load
SR=48000; ER=1000; F=[25*2**(i/3) for i in range(30)]
MB=np.geomspace(0.25,250,17)                   # modulation-rate bin edges
MB0=MB
def set_mb(lo=0.25):
    """the slowest modulation rate (Hz): 0.25 for engines; wind gusts need ~0.03 (a model stores a non-default one as "mb_lo")"""
    global MB, BASE
    nb=np.geomspace(lo,250,17)
    if not np.allclose(nb,MB): MB=nb; BASE.clear()
def bsos(f): return butter(3,[f*2**(-1/6),min(f*2**(1/6),SR/2*.95)],btype="band",fs=SR,output="sos")
def logenv(y):
    e=np.abs(hilbert(y)); e=sosfiltfilt(butter(4,300,fs=SR,output="sos"),e)[::SR//ER]; return 20*np.log10(np.maximum(e,1e-9))
def modspec(l):
    f,P=welch(l-l.mean(),ER,nperseg=min(len(l),ER*4)); return np.array([P[(f>=a)&(f<b)].mean()*(b-a) if ((f>=a)&(f<b)).any() else 0 for a,b in zip(MB[:-1],MB[1:])])
BASE={}
def base(i):
    if i not in BASE:
        z=sosfilt(bsos(F[i]),np.random.default_rng(i).standard_normal(SR*12))[SR:]; BASE[i]=modspec(logenv(z))
    return BASE[i]
def tones_of(x):
    n=min(len(x),SR*20); nf=2**22; m=np.abs(np.fft.rfft(x[:n]*np.hanning(n),nf)); d=20*np.log10(m+1e-9); fr=np.arange(len(d))*SR/nf
    pk=d-medfilt(d,int(10/(SR/nf))|1); out=[]
    idx=np.where((fr>20)&(fr<16000)&(pk>10))[0]
    if len(idx):
        for g in np.split(idx,np.where(np.diff(idx)>int(3/(SR/nf)))[0]+1):
            j=g[np.argmax(pk[g])]; w=max(0.5,len(g)*SR/nf); f0=fr[j]
            y=sosfiltfilt(butter(2,[max(5,f0-w),f0+w],btype="band",fs=SR,output="sos"),x[:n])
            out.append([round(float(f0),2),round(10*np.log10(np.mean(y**2)+1e-16),2),round(float(w),2),round(float(pk[j]),1)])
    return sorted(out,key=lambda t:-t[3])[:12]
def analyse(path,secs=20,mb_lo=0.25,x=None,rhythm=True):   # rhythm=False: no periodic pulse (a fire, the wind - not an engine)
    set_mb(mb_lo)
    if x is None:
        x,sr=load(path); assert sr==SR
    x=x[:int(secs*SR)]; x=x/np.sqrt(np.mean(x**2))*0.1
    T=tones_of(x); res=x.copy()
    for f0,L,w,_ in T: res-=sosfiltfilt(butter(2,[max(5,f0-w),f0+w],btype="band",fs=SR,output="sos"),x)
    Ls=[]; LE=[]
    for f in F:
        y=sosfiltfilt(bsos(f),res); Ls.append(10*np.log10(np.mean(y**2)+1e-16)); LE.append(logenv(y))
    LE=np.array(LE); LE-=LE.mean(1,keepdims=True)
    # the rhythm: the strongest common modulation peak 3..120 Hz
    f,P=welch(LE.sum(0),ER,nperseg=ER*8); k=(f>3)&(f<120); Pd=10*np.log10(P+1e-12); prom=Pd-medfilt(Pd,41); j=np.argmax(np.where(k,prom,-99)); fm=float(f[j]); pr=float(prom[j])
    per=None
    if pr>8 and rhythm:
        # prefer the lowest subharmonic that is also a clear peak (blade slap at 10 Hz rather than its 20 Hz multiple)
        for d in (4,3,2):
            jj=np.argmin(np.abs(f-fm/d))
            if fm/d>3 and prom[max(0,jj-2):jj+3].max()>max(6,pr-8): fm=float(f[max(0,jj-2)+np.argmax(prom[max(0,jj-2):jj+3])]); break
        s=LE.sum(0); s=sosfiltfilt(butter(2,[fm*0.85,fm*1.15],btype="band",fs=ER,output="sos"),s); ph=np.unwrap(np.angle(hilbert(s)))
        rate=np.gradient(ph)*ER/(2*np.pi); rr=rate[ER:-ER]; wander=float(np.std(sosfiltfilt(butter(2,2,fs=ER,output="sos"),rr))/np.mean(rr)); fm=float(np.mean(rr))
        bins=(np.mod(ph,2*np.pi)/(2*np.pi)*32).astype(int)%32
        shape=np.array([[LE[b][bins==q].mean() for q in range(32)] for b in range(30)])
        LE=LE-shape[:,bins]
        per={"f":round(fm,3),"prom_db":round(pr,1),"wander":round(wander,4),"shape":np.round(shape,2).tolist()}
    U,s,Vt=np.linalg.svd(LE[:,ER:-ER],full_matrices=False); c=Vt[0]/Vt[0].std(); ld=LE[:,ER:-ER]@c/len(c)
    if ld.mean()<0: ld,c=-ld,-c
    R=LE[:,ER:-ER]-np.outer(ld,c)
    cm=modspec(c); cm=cm/cm.sum()                                     # the shared swing's spectrum (unit variance)
    ind=[np.maximum(modspec(R[b])-base(b),0) for b in range(30)]      # own swing, carrier fluctuation removed
    return {"src":path.split("/")[-1],**({"mb_lo":mb_lo} if mb_lo!=0.25 else {}),"L":np.round(Ls,2).tolist(),"tones":T,"periodic":per,"load":np.round(ld,2).tolist(),
            "common_spec":np.round(cm,5).tolist(),"own_spec":[np.round(v,4).tolist() for v in ind]}
def gp(spec,n,rng):     # a zero-mean signal at ER whose modulation power per bin = spec
    w=np.fft.rfft(rng.standard_normal(n)); fr=np.fft.rfftfreq(n,1/ER); g=np.zeros_like(fr)
    for (a,b),p in zip(zip(MB[:-1],MB[1:]),spec):
        k=(fr>=a)&(fr<b)
        if k.any(): g[k]=np.sqrt(p/(b-a))
    y=np.fft.irfft(w*g,n); tot=float(np.sum(spec))
    return y/(y.std()+1e-12)*np.sqrt(tot) if tot>0 else np.zeros(n)
def render(M,secs,seed=1):
    set_mb(M.get("mb_lo",0.25))
    rng=np.random.default_rng(seed); n=int(secs*SR); ne=int(secs*ER)+2; te=np.arange(n)/SR*ER
    c=gp(M["common_spec"],ne,rng); c/=c.std()+1e-12; out=np.zeros(n)
    P=M["periodic"]
    if P:
        drift=sosfilt(butter(1,1.0,fs=ER,output="sos"),rng.standard_normal(ne)); drift/=drift.std()+1e-12
        ph=np.cumsum(2*np.pi*P["f"]*(1+P["wander"]*drift)/ER); sh=np.array(P["shape"]); sh=np.concatenate([sh,sh[:,:1]],1)
    for b in range(30):
        l=M["load"][b]*c+gp(M["own_spec"][b],ne,rng)
        if P: l=l+np.interp(np.mod(ph,2*np.pi)/(2*np.pi)*32,np.arange(33),sh[b])
        z=sosfilt(bsos(F[b]),rng.standard_normal(n)); y=z*10**(np.interp(te,np.arange(ne),l)/20)
        out+=y/np.sqrt(np.mean(y**2)+1e-30)*10**(M["L"][b]/20)
    for f0,L,w,_ in M["tones"]:
        z=sosfilt(butter(2,[max(5,f0-w/2),f0+w/2],btype="band",fs=SR,output="sos"),rng.standard_normal(n)); out+=z/np.sqrt(np.mean(z**2))*10**(L/20)
    return out
if __name__=="__main__":
    from scipy.io import wavfile
    C="D:/Work/Unreal/sounds/"
    Lst={"car_idle":"hrot_cut/veh/car_idle.wav","car_run":"hrot_cut/veh/car_run.wav","truck_idle":"military_cut/veh/truck_idle.wav","truck_run":"military_cut/veh/truck_run.wav",
       "tank_idle":"military_cut/veh/tracked_idle.wav","tank_run":"military_cut/veh/tracked_run.wav","heli_idle":"military_cut/veh/heli_idle.wav","heli_run":"military_cut/veh/heli.wav",
       "jet_idle":"military_cut/veh/jet_idle.wav"}
    for nm in (sys.argv[1:] or Lst):
        M=analyse(C+Lst[nm]); json.dump(M,open(f"t_{nm}.json","w")); s=render(M,6.0); x,sr=load(C+Lst[nm]); x=x[:6*sr]
        s=s/np.sqrt(np.mean(s**2))*np.sqrt(np.mean(x**2)); pk=max(np.abs(s).max(),np.abs(x).max()); a,b=x/pk*0.89,s/pk*0.89
        beep=0.2*np.sin(2*np.pi*1000*np.arange(int(.12*sr))/sr); gap=np.zeros(int(.6*sr))
        wavfile.write(f"tpair_{nm}.wav",sr,(np.concatenate([a,gap,beep,gap,b])*32767).astype(np.int16))
        P=M["periodic"]; nn=30+len(M["tones"])*3+30+16+30*16+(16*30+2 if P else 0)
        print(f"{nm:11s} rhythm {P['f'] if P else '-':>7} Hz (prominence {P['prom_db'] if P else '-'} dB, wander {P['wander']*100 if P else 0:.1f}%) tones {[t[0] for t in M['tones']][:6]} ~{nn} numbers")
