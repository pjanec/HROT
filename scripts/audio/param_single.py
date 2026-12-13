# DISTIL a single-sound v2 model into PARAMETERS per 1/3-octave band: the level at 14 fixed log-spaced knots (fitted, not sampled) + one echo bump
# + the roughness; the sound keeps its one DRIVE (crest). The renderer interpolates the knots in dB.
import sys, json, numpy as np
from scipy.optimize import least_squares
from scipy.io import wavfile
from v2 import render, SR
from drive import drive
KN=[0,4,6,8,12,20,35,60,100,170,300,520,900,1600,2800,4500,7000,10000,14000]   # ms after the window start (the onset is at pre=5 ms); the last three only for long sounds (thunder) - a model stores its own knots
def table_times(m):
    pre=m["pre_ms"]; A=pre+m["att_ms"]
    return np.concatenate([np.arange(A)+0.5, A+np.arange(len(m["env"][0]))*m["step_ms"]])
def env_of(p,t,kn):
    lv=p[:len(kn)]; base=np.interp(t,kn,lv); pw=10**(base/10)
    for j in range(len(kn),len(p),3):   # echo bumps: time, level, half-width
        tb,Lb,wb=p[j:j+3]; pw=pw+10**((Lb-((t-tb)/max(wb,3))**2*6)/10)
    return 10*np.log10(pw)
def distil(m):
    t=table_times(m); T=t[-1]; kn=[k for k in KN if k<T]+[T]
    P={"src":m["src"],"pre_ms":m["pre_ms"],"knots_ms":kn,"bands":[],"rough":m["rough"],"crest_db":m.get("crest_db"),"err":[]}
    for a,e in zip(m["att"],m["env"]):
        v=np.maximum(np.array(a+e,float),-90); p0=list(np.interp(kn,t,v))+[200.0,-60.0,30.0,600.0,-60.0,30.0]
        r0=least_squares(lambda p: np.interp(t,kn,p)-v,p0[:len(kn)],loss="soft_l1",f_scale=3); res=v-np.interp(t,kn,r0.x)
        for j,(a_,b_) in enumerate(((40,T*0.4),(T*0.4,T))):   # seed each bump at the biggest residual peak of its half
            k=(t>a_)&(t<b_)
            if k.any(): i=np.argmax(np.where(k,res,-1e9)); p0[len(kn)+3*j]=float(t[i]); p0[len(kn)+3*j+1]=float(v[i])
        p0[:len(kn)]=list(r0.x)
        lo=[-100]*len(kn)+[10,-100,3,10,-100,3]; hi=[5]*len(kn)+[T,5,500,T,5,500]
        r=least_squares(lambda p: env_of(p,t,kn)-v,np.clip(p0,np.array(lo)+1e-3,np.array(hi)-1e-3),bounds=(lo,hi),loss="soft_l1",f_scale=3)
        P["bands"].append([round(float(x),2) for x in r.x]); P["err"].append(round(float(np.sqrt(np.mean(r.fun**2))),1))
    return P
def to_v2(P,m):
    t=table_times(m); kn=P["knots_ms"]; mm=dict(m); A=m["pre_ms"]+m["att_ms"]
    envs=[env_of(np.array(p),t,kn) for p in P["bands"]]
    mm["att"]=[e[:A].tolist() for e in envs]; mm["env"]=[e[A:].tolist() for e in envs]; return mm
if __name__=="__main__":
    for n in sys.argv[1:]:
        m=json.load(open(f"v2_{n}.json")); P=distil(m); json.dump(P,open(f"ps_{n}.json","w")); mm=to_v2(P,m)
        parts=[]
        for s in (1,2,3): z,_=drive(render(mm,s),SR,m["crest_db"]); parts+=[z,np.zeros(int(.6*SR))]
        wavfile.write(f"ps_{n}.wav",SR,(np.concatenate(parts)*32767).astype(np.int16))
        nn=sum(len(b) for b in P["bands"])+len(P["rough"])+1
        print(f"{n}: {nn} numbers (v2 {sum(map(len,m['att']))+sum(map(len,m['env']))}), fit {np.mean(P['err']):.1f} dB rms per band")
