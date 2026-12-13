# TEXTURE: the slow level swings the knot curve smooths away, as parameters:
#   one COMMON swing c(t) (the first principal component across bands; every band follows it by its loading, in dB),
#   plus an INDEPENDENT swing per band (its std in dB, after removing what the renderer's own noise already produces),
#   both random, low-passed with the measured correlation time tau.
import json, numpy as np
from scipy.signal import sosfiltfilt
from lib import load
from v2 import sos, onset, F, SR
def levels(p,pre_ms,A,n):     # EXACTLY v2.measure's grid: 1 ms dB levels, a 10 ms moving average, sampled every 10 ms from A ms
    from v2 import env_ms, smooth
    x,sr=load(p); x=np.concatenate([np.zeros(int(.05*sr)),x/np.abs(x).max()]); o=onset(x,sr); seg=x[o-int(pre_ms/1000*sr):]
    out=[]
    for f in F:
        e=smooth(env_ms(sosfiltfilt(sos(f,sr),seg),sr),10)[A::10][:n]; out.append(np.pad(e,(0,n-len(e)),constant_values=e[-1] if len(e) else -160))
    return np.array(out)
def tau_of(c):
    c=c-c.mean(); ac=np.correlate(c,c,"full")[len(c)-1:]; ac/=ac[0]; k=np.argmax(ac<np.exp(-1)); return float(max(1,k))*10.0
def measure(orig,synth,m,P,knot_env):
    # the ORIGINAL's slow swings = v2's own tables minus the knot curve; the RENDERER's own = v2.measure run on the render, minus the same curve
    import v2
    secs=(m["att_ms"]+len(m["env"][0])*m["step_ms"])/1000.0
    ms=v2.measure(synth,secs,m["pre_ms"]); n=min(len(m["env"][0]),len(ms["env"][0]))
    K=np.array(knot_env)[:,:n]; To=np.array(m["env"])[:,:n]; Ts=np.array(ms["env"])[:,:n]
    Do=To-K; Ds=Ts-K; top=K.max(1,keepdims=True); act=(K>top-35).all(0); act[:3]=False; act[-3:]=False
    Do=Do[:,act]; Ds=Ds[:,act]; Do-=Do.mean(1,keepdims=True); Ds-=Ds.mean(1,keepdims=True)
    U,s,Vt=np.linalg.svd(Do,full_matrices=False); c=Vt[0]/Vt[0].std(); load_=Do@c/len(c)
    if load_.mean()<0: load_,c=-load_,-c
    r=Do-np.outer(load_,c)
    # the render already makes some swing of its own: take it off the independent part first, then off the common part if still too much
    ind=np.sqrt(np.maximum(0,r.var(1)-Ds.var(1)))
    print("   orig swing", np.round(Do.std(1)[[6,14,22,26]],1), "render swing", np.round(Ds.std(1)[[6,14,22,26]],1))
    return {"tau_ms":tau_of(c),"load_db":[round(float(v),2) for v in load_],"ind_db":[round(float(v),2) for v in ind],"ind_tau_ms":float(np.median([tau_of(v) for v in r]))}
def apply(env,T,seed):        # env: bands x n (10 ms), adds the swings
    rng=np.random.default_rng(seed+313); n=env.shape[1]
    def lp(tau,shape):
        a=np.exp(-10.0/max(tau,10)); w=rng.standard_normal(shape); y=np.zeros(shape); acc=np.zeros(shape[:-1])
        for i in range(shape[-1]): acc=a*acc+w[...,i]; y[...,i]=acc
        return y/y.std(-1,keepdims=True)
    c=lp(T["tau_ms"],(n,)); ind=lp(T["ind_tau_ms"],env.shape)
    return env+np.array(T["load_db"])[:,None]*c[None,:]+np.array(T["ind_db"])[:,None]*ind
