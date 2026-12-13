# model v2 - ONE take: per 1/3-octave band, the level in 10 ms steps (dB, plus a 1 ms-resolved attack for the first 20 ms) and a ROUGHNESS
# (how much the level flickers faster than 10 ms, beyond what steady noise does). Render: noise per band x envelope x random flicker.
import sys, json, numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, sosfiltfilt
from lib import load
SR=48000; F=[25*2**(k/3) for k in range(30)]; STEP=10; ATT=20
def sos(f,sr): return butter(3,[f*2**(-1/6),min(f*2**(1/6),sr/2*.95)],btype="band",fs=sr,output="sos")
def env_ms(y,sr):
    ms=int(.001*sr); n=len(y)//ms; return 10*np.log10(np.mean(y[:n*ms].reshape(n,ms)**2,1)+1e-16)
def onset(x,sr):
    ms=int(.001*sr); e=env_ms(x,sr); e-=e.max(); i=int(np.argmax(e>-10)); a=max(0,(i-10)*ms); w=np.abs(x[a:a+20*ms]); return a+int(np.argmax(w>0.25*w.max()))
def smooth(v,k):
    k=max(1,k); c=np.convolve(v,np.ones(k)/k,mode="same"); return c
BASE={}
def baseline_flicker(f,sr):   # the 1 ms level flicker of STEADY noise in this band (the part a noise source makes by itself)
    if f not in BASE:
        z=sosfilt(sos(f,sr),np.random.default_rng(0).standard_normal(sr*2))[sr//2:]; e=env_ms(z,sr); BASE[f]=float(np.std(e-smooth(e,STEP)))
    return BASE[f]
def measure(path, seconds, pre=5):
    x,sr=load(path); x=np.concatenate([np.zeros(int(.05*sr)),x/np.abs(x).max()]); o=onset(x,sr)
    seg=x[o-int(pre/1000*sr):o+int(seconds*sr)]
    m={"src":path.replace('\\','/').split('/')[-1],"pre_ms":pre,"step_ms":STEP,"att_ms":ATT,"f":F,"att":[],"env":[],"rough":[]}
    for f in F:
        y=sosfiltfilt(sos(f,sr),seg); e=env_ms(y,sr)
        m["att"].append([round(float(v),1) for v in e[:pre+ATT]])
        c=smooth(e,STEP); m["env"].append([round(float(v),1) for v in c[pre+ATT::STEP]])
        r=np.std((e-c)[pre:])   # flicker beyond the 10 ms envelope
        m["rough"].append(round(float(max(0.0,np.sqrt(max(r**2-baseline_flicker(f,sr)**2,0)))),2))
    top=max(max(max(a) for a in m["att"]),max(max(e) for e in m["env"]))
    m["att"]=[[round(v-top,1) for v in a] for a in m["att"]]; m["env"]=[[round(max(v-top,-90),1) for v in e] for e in m["env"]]
    return m
def render(m, seed=1, gain_jit=0.7):
    rng=np.random.default_rng(seed); pre=m["pre_ms"]; ATTn=pre+m["att_ms"]
    n_ms=ATTn+len(m["env"][0])*m["step_ms"]; L=int(n_ms/1000*SR); out=np.zeros(L); t=np.arange(L)/SR*1000
    for f,a,e,r in zip(m["f"],m["att"],m["env"],m["rough"]):
        tt=np.concatenate([np.arange(len(a))+0.5, ATTn+np.arange(len(e))*m["step_ms"]]); vv=np.array(a+e,float)
        g=np.interp(t,tt,vv)+rng.normal(0,gain_jit)
        if r>0.2:   # the flicker: low-passed random level at ~1/(2 ms), scaled to the measured roughness
            k=rng.standard_normal(L//48+2); k=np.convolve(k,np.ones(3)/3,"same"); k/=k.std()+1e-9
            g=g+np.interp(np.arange(L),np.arange(len(k))*48,k)*r
        z=sosfilt(sos(f,SR),rng.standard_normal(L+4096))[4096:]; z/=np.sqrt(np.mean(z**2))
        out+=z*10**(g/20)
    k=np.nonzero(np.abs(out)>np.abs(out).max()*1e-3)[0]; out=out[:k[-1]+1]
    return out/np.abs(out).max()*0.89
if __name__=="__main__":
    path,secs,out=sys.argv[1],float(sys.argv[2]),sys.argv[3]
    m=measure(path,secs); json.dump(m,open(out+".json","w"))
    parts=[]
    for s in (1,2,3): parts+=[render(m,s),np.zeros(int(.6*SR))]
    wavfile.write(out+".wav",SR,(np.concatenate(parts)*32767).astype(np.int16))
    n=sum(len(a) for a in m["att"])+sum(len(e) for e in m["env"])+len(m["rough"])
    print(m["src"][:50],"numbers:",n,"roughness:",m["rough"])
