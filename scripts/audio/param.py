# DISTIL a v2 automatic model into PARAMETERS per 1/3-octave band (no envelope tables):
#  round (dB over t ms):  rise to a peak  ->  fast decay slope  ->  knee  ->  slow decay slope,  plus one bump (the second click)
#  tail after the last round: from the round's end level, a decay slope, plus one bump (the echo)
import sys, json, numpy as np
from scipy.optimize import least_squares
from scipy.io import wavfile
def round_env(p,t):
    pre,tp,Lp,s1,tk,s2,tb,Lb,wb=p
    up=Lp-60*np.clip((tp-t)/max(tp-pre+1e-3,0.3),0,1)**1.0   # linear rise in dB from -60 at pre to Lp at tp
    dn=np.where(t<tk,Lp-s1*(t-tp),Lp-s1*(tk-tp)-s2*(t-tk))
    base=np.where(t<tp,up,dn)
    bump=Lb-((t-tb)/max(wb,0.5))**2*6   # a bump: Lb at tb, -6 dB at +-wb
    return 10*np.log10(10**(base/10)+10**(bump/10))
def fit_round(v,pre):
    t=np.arange(len(v))+0.5; v=np.maximum(np.array(v),-80)
    tp0=float(np.argmax(v[:30]))+0.5; Lp0=float(v.max())
    p0=[pre-1,tp0,Lp0,0.8,15,0.15,40,Lp0-15,5]
    lo=[0,pre,-80,0,pre+2,0,pre+5,-90,1]; hi=[pre+3,pre+30,5,10,len(v),3,len(v),5,40]
    p0=np.clip(p0,np.array(lo)+1e-3,np.array(hi)-1e-3)
    r=least_squares(lambda p: round_env(p,t)-v,p0,bounds=(lo,hi),loss="soft_l1",f_scale=3)
    return r.x, float(np.sqrt(np.mean(r.fun**2)))
def tail_env(q,t):   # t in ms after the round window ends
    L0,s,tb,Lb,wb=q; base=L0-s*t; bump=Lb-((t-tb)/max(wb,5))**2*6
    return 10*np.log10(10**(base/10)+10**(bump/10))
def fit_tail(v,W):
    v=np.array(v[W:]); t=np.arange(len(v))*10.0+5
    q0=[v[0],60/1000*1,200,v[0]-20,60]; lo=[-90,0,0,-100,5]; hi=[5,1.0,len(v)*10,5,400]
    q0=np.clip(q0,np.array(lo)+1e-3,np.array(hi)-1e-3)
    r=least_squares(lambda q: tail_env(q,t)-np.maximum(v,-90),q0,bounds=(lo,hi),loss="soft_l1",f_scale=3)
    return r.x, float(np.sqrt(np.mean(r.fun**2)))
def distil(m):
    P={"src":m["src"],"spacing":m["spacing"],"jitter":m["jitter"],"pre_ms":m["pre_ms"],"W":m["W"],"f":None,"round":[],"tail":[],"rough":m["rough"],"err":[]}
    for r,tl in zip(m["round"],m["tail"]):
        p,e1=fit_round(r,m["pre_ms"]); q,e2=fit_tail(tl,m["W"])
        P["round"].append([round(float(v),3) for v in p]); P["tail"].append([round(float(v),4) for v in q]); P["err"].append([round(e1,1),round(e2,1)])
    return P
def to_tables(P,ntail):   # parameters back to the envelope tables the v2 renderer plays
    W=P["W"]; t=np.arange(W)+0.5; tt=np.arange(ntail)*10.0+5
    rounds=[round_env(np.array(p),t).tolist() for p in P["round"]]
    tails=[np.concatenate([rr,tail_env(np.array(q),tt)]).tolist() for rr,q in zip(rounds,P["tail"])]
    return rounds,tails
if __name__=="__main__":
    import v2auto
    from v2 import SR
    for name in sys.argv[1:]:
        m=json.load(open(f"v2a_{name}.json")); P=distil(m); json.dump(P,open(f"p_{name}.json","w"))
        rounds,tails=to_tables(P,len(m["tail"][0])-m["W"])
        mm=dict(m); mm["round"]=rounds; mm["tail"]=tails
        parts=[]
        for i,n in enumerate((1,3,8,20)): parts+=[v2auto.render(mm,n,i+1),np.zeros(int(.7*SR))]
        wavfile.write(f"p_{name}.wav",SR,(np.concatenate(parts)*32767).astype(np.int16))
        e=np.array(P["err"]); n=sum(len(p) for p in P["round"])+sum(len(q) for q in P["tail"])+len(P["rough"])+3
        print(f"{name}: {n} numbers (v2 had {sum(map(len,m['round']))+sum(map(len,m['tail']))}); fit error round {e[:,0].mean():.1f} dB, tail {e[:,1].mean():.1f} dB (rms per band)")
