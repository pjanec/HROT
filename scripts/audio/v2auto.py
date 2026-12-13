# model v2 for AUTOMATIC fire, ONE take: the average round per 1/3-octave band in 1 ms steps, the take's own tail after its last round
# (10 ms steps), the round spacing and its jitter, a roughness per band. Render n rounds, then the tail.
import sys, json, numpy as np
from scipy.io import wavfile
from scipy.signal import sosfilt, sosfiltfilt
from lib import load
from v2 import sos, env_ms, smooth, baseline_flicker, F, SR
def onsets(x,sr,gap=0.05):
    # the PERIOD from the autocorrelation of the 1 ms level (40..400 ms), then ONE crack per period: the strongest 2-16 kHz rise near where the
    # next round is due (0.75..1.25 periods after the last), its start = the steepest rise before that crack
    from scipy.signal import butter
    ms=int(.001*sr); e=env_ms(x,sr); e=np.maximum(e-e.max(),-60)
    act=np.nonzero(e>-25)[0]; a0,a1=act[0],act[-1]; v=e[a0:a1]-e[a0:a1].mean()
    ac=np.correlate(v,v,"full")[len(v)-1:]; lo,hi=40,min(400,len(ac)-1); per=lo+int(np.argmax(ac[lo:hi]))
    for k in (2,3):   # prefer the fundamental: a strong peak at per/k means per was a multiple
        q=per//k
        if q>=lo and ac[q]>0.8*ac[per]: per=q
    h=sosfiltfilt(butter(4,2000,btype="high",fs=sr,output="sos"),x); eh=env_ms(h,sr); eh-=eh.max(); rise=np.diff(eh,prepend=eh[0])
    first=a0+int(np.argmax(rise[a0:a0+per])); out=[first]
    while True:
        a=out[-1]+int(per*0.75); b=out[-1]+int(per*1.25)
        if b>=a1: break
        k=a+int(np.argmax(rise[a:b]))
        if eh[k:k+5].max()<-30: break
        out.append(k)
    return [o*ms for o in out]
def measure(path, tail_s=1.2, pre=5):
    x,sr=load(path); x=np.concatenate([np.zeros(int(.05*sr)),x/np.abs(x).max()]); on=onsets(x,sr); ms=int(.001*sr)
    d=np.diff(on)/sr; sp=float(np.median(d)); W=int(sp*1000)
    m={"src":path.replace('\\','/').split('/')[-1],"spacing":sp,"jitter":float(np.std(d[(d>sp*.7)&(d<sp*1.3)])),"pre_ms":pre,"round":[],"tail":[],"rough":[],"tail_step_ms":10}
    for f in F:
        y=sosfiltfilt(sos(f,sr),x); e=env_ms(y,sr)
        segs=np.array([e[o//ms-pre:o//ms-pre+W] for o in on[1:-1] if o//ms-pre+W<=len(e)])
        r=10*np.log10(np.mean(10**(segs/10),0)); m["round"].append(r)
        tl=e[on[-1]//ms-pre:on[-1]//ms-pre+int(tail_s*1000)]; c=smooth(tl,10); m["tail"].append(np.concatenate([tl[:W],c[W::10]]))
        rr=float(np.mean([np.std(sg-smooth(sg,10)) for sg in segs])) if len(segs) else 0   # each round's flicker about ITS OWN 10 ms envelope
        m["rough"].append(round(float(np.sqrt(max(rr**2-baseline_flicker(f,sr)**2,0))),2))
    top=max(max(r.max() for r in m["round"]),max(t.max() for t in m["tail"]))
    m["round"]=[[round(float(v-top),1) for v in r] for r in m["round"]]; m["tail"]=[[round(float(max(v-top,-90)),1) for v in t] for t in m["tail"]]
    m["W"]=W; return m
def render(m,n,seed=1,gain_jit=0.7):
    rng=np.random.default_rng(seed); W=m["W"]; pre=m["pre_ms"]
    on=[0]
    for k in range(1,n): on.append(on[-1]+int(round(m["spacing"]*1000+rng.normal(0,m["jitter"]*1000))))
    tl_ms=W+(len(m["tail"][0])-W)*10; L=int((on[-1]+tl_ms)/1000*SR)+SR//10; out=np.zeros(L); t=np.arange(L)/SR*1000
    for bi,f in enumerate(F):
        g=np.full(L,-140.0); rnd=np.array(m["round"][bi]); tl=np.array(m["tail"][bi]); ttl=np.concatenate([np.arange(W),W+np.arange(len(tl)-W)*10])+0.5
        for k,o in enumerate(on):
            last=k==n-1; dur=tl_ms if last else W+40   # a round runs on into the next (its decay continues under it)
            tt=np.arange(int(dur/1000*SR))/SR*1000; v=np.interp(tt,ttl,tl) if last else np.interp(tt,np.arange(W)+0.5,rnd,right=rnd[-1])-np.maximum(tt-W,0)*0.5
            if last and n>1: v=np.where(tt<W,np.interp(tt,np.arange(W)+0.5,rnd),v)
            v=v+rng.normal(0,gain_jit); a=int(o/1000*SR); b=min(L,a+len(v))
            g[a:b]=10*np.log10(10**(g[a:b]/10)+10**(v[:b-a]/10))
        r=min(m["rough"][bi],4.0)
        if r>0.2:
            k=rng.standard_normal(L//48+2); k=np.convolve(k,np.ones(3)/3,"same"); k/=k.std()+1e-9; g=g+np.interp(np.arange(L),np.arange(len(k))*48,k)*r
        z=sosfilt(sos(f,SR),rng.standard_normal(L+4096))[4096:]; z/=np.sqrt(np.mean(z**2)); out+=z*10**(g/20)
    k=np.nonzero(np.abs(out)>np.abs(out).max()*1e-3)[0]; out=out[:k[-1]+1]; return out/np.abs(out).max()*0.89
if __name__=="__main__":
    path,out=sys.argv[1],sys.argv[2]; m=measure(path); json.dump(m,open(out+".json","w"))
    parts=[]
    for i,n in enumerate((1,3,8,20)): parts+=[render(m,n,i+1),np.zeros(int(.7*SR))]
    wavfile.write(out+".wav",SR,(np.concatenate(parts)*32767).astype(np.int16))
    print(m["src"][:50],f"spacing {m['spacing']*1000:.0f} ms ({60/m['spacing']:.0f}/min) jitter {m['jitter']*1000:.1f} ms, numbers {sum(map(len,m['round']))+sum(map(len,m['tail']))}")
