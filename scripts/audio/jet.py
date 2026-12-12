# JET from aeroacoustics, every part a parameter:
#  mixing noise: LARGE-scale turbulence (aft roar: narrow hump) + FINE-scale (sideline hiss: broad hump)  -- Tam's two-source picture
#  CRACKLE: shock-steepened events (sharp rise, fast decay), rate following the roar
#  FAN: blade-passing tone + harmonics; BUZZ-SAW: shaft-order tones (forward arc, high power); COMPRESSOR whine (high)
#  FLY-PAST: retarded time -> Doppler, 1/r, air absorption per band, directivity per component, ground reflection (second path)
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.io import wavfile
SR=48000; C=343.0
def shaped(n,rng,fpk,lo_db_dec,hi_db_dec):
    w=np.fft.rfft(rng.standard_normal(n)); f=np.fft.rfftfreq(n,1/SR); x=np.maximum(f,1)/fpk
    db=np.where(x<1,lo_db_dec*np.log10(x),-hi_db_dec*np.log10(x)); db=np.where(f<15,-60,db)
    y=np.fft.irfft(w*10**(db/20),n); return y/y.std()
def tones(n,rng,freqs,amps,wander=0.003,flutter_db=1.5):
    t=np.arange(n)/SR; out=np.zeros(n)
    sl=sosfilt(butter(1,0.7,fs=SR,output="sos"),rng.standard_normal(n)); sl/=sl.std()+1e-12
    for f,a in zip(freqs,amps):
        fl=sosfilt(butter(1,4,fs=SR,output="sos"),rng.standard_normal(n)); fl/=fl.std()+1e-12
        ph=np.cumsum(2*np.pi*f*(1+wander*sl)/SR)+rng.uniform(0,2*np.pi); out+=a*np.sin(ph)*10**(flutter_db*fl/20)
    return out
def crackle(n,rng,rate,env,rise_ms=0.08,decay_ms=0.6,spread_db=6):
    p=np.clip(rate*env/SR,0,1); hits=rng.random(n)<p; imp=np.zeros(n); k=np.count_nonzero(hits)
    imp[hits]=10**(rng.normal(0,spread_db,k)/20)*np.sign(rng.random(k)-0.15)   # mostly positive: skewed, like real crackle
    kt=np.arange(int(4*decay_ms/1000*SR))/SR*1000; ker=(1-np.exp(-kt/rise_ms))*np.exp(-kt/decay_ms)
    y=fftconvolve(imp,ker)[:n]; y=sosfilt(butter(2,300,btype="high",fs=SR,output="sos"),y); return y/(y.std()+1e-12)
def engine(P,secs,seed=1):
    """the engine heard from each direction class: returns dict of components (unit rms each) and their levels"""
    rng=np.random.default_rng(seed); n=int(secs*SR)
    slow=sosfilt(butter(1,0.5,fs=SR,output="sos"),rng.standard_normal(n)); slow/=slow.std()+1e-12; env=10**(P["roar_swing_db"]*slow/20)
    comp={}
    comp["roar"]=shaped(n,rng,P["lss_hz"],15,22)*env              # large-scale: narrow hump, aft
    comp["hiss"]=shaped(n,rng,P["fss_hz"],10,13)*env              # fine-scale: broad, sideline
    comp["rumble"]=shaped(n,rng,40,6,25)                          # combustion / core rumble
    comp["crackle"]=crackle(n,rng,P["crackle_rate"],env**2) if P["crackle_rate"]>0 else np.zeros(n)
    N1=P["n1_hz"]; bpf=N1*P["fan_blades"]
    comp["fan"]=tones(n,rng,[bpf,2*bpf,3*bpf],[1,0.5,0.25])
    if P["buzzsaw"]>0:
        orders=np.arange(4,40); a=rng.lognormal(0,0.7,len(orders))/np.sqrt(orders); comp["buzzsaw"]=tones(n,rng,orders*N1,a,0.001,2.5)
    else: comp["buzzsaw"]=np.zeros(n)
    comp["whine"]=tones(n,rng,[P["hpc_hz"],P["hpc_hz"]*1.997],[1,0.3],0.002,2)
    for k,v in comp.items():
        if v.std()>0: comp[k]=v/v.std()
    return comp
def directivity(theta_deg,P):
    """dB per component vs angle from the INLET axis (0 = ahead of the plane, 180 = behind)"""
    th=np.asarray(theta_deg,float)
    g={"roar":P["L"]["roar"]-0.5*((th-150)/28)**2*6/1.0,     # peaks ~150 deg behind, ~ -6 dB at +-28 deg
       "hiss":P["L"]["hiss"]-3*np.abs(np.cos(np.radians(th)))**2,
       "rumble":P["L"]["rumble"]+0*th,
       "crackle":P["L"]["crackle"]-0.5*((th-135)/30)**2*6,
       "fan":P["L"]["fan"]-0.5*((th-40)/35)**2*6,
       "buzzsaw":P["L"]["buzzsaw"]-0.5*((th-35)/30)**2*6,
       "whine":P["L"]["whine"]-0.5*((th-50)/45)**2*6}
    return {k:np.maximum(v,-80) for k,v in g.items()}
ABS=[(0,1000,0.004),(1000,2000,0.009),(2000,4000,0.025),(4000,8000,0.08),(8000,24000,0.25)]   # dB per metre (about 20 C, 60 % humidity)
def absorb(y,r):
    out=np.zeros_like(y)
    for lo,hi,a in ABS:
        sos=butter(3,[max(lo,20),hi] if lo>0 else hi,btype="band" if lo>0 else "low",fs=SR,output="sos") if hi<SR/2 else butter(3,lo,btype="high",fs=SR,output="sos")
        out+=sosfilt(sos,y)*10**(-a*r/20)
    return out
def static(P,theta,dist,secs,seed=1):
    comp=engine(P,secs,seed); g=directivity(theta,P); y=sum(comp[k]*10**(g[k]/20) for k in comp)
    y=absorb(y,dist)*(50.0/max(dist,1)); return y
def flypast(P,secs,speed,height,offset,seed=1,h_l=1.7,refl=0.7):
    n=int(secs*SR); comp=engine(P,secs+20,seed); tL=np.arange(n)/SR; tc=secs/2
    def path(hs):     # emission time for each listener sample (iterate t = ts + r(ts)/c), the geometry at emission
        ts=tL.copy()
        for _ in range(6):
            x=speed*(ts-tc); r=np.sqrt(x**2+offset**2+(height-hs)**2); ts=tL-r/C
        x=speed*(ts-tc); r=np.sqrt(x**2+offset**2+(height-hs)**2); th=np.degrees(np.arccos(np.clip(-x/r,-1,1)))   # angle from the nose direction
        return ts,r,th
    out=np.zeros(n)
    for hs,gain in ((h_l,1.0),(-h_l,refl)):         # direct path, then the ground image
        ts,r,th=path(hs); g=directivity(th,P); idx=(ts+18.0)*SR
        y=np.zeros(n)
        for k,v in comp.items(): y+=np.interp(idx,np.arange(len(v)),v)*10**(g[k]/20)
        # absorption: per band with the time-varying distance
        z=np.zeros(n)
        for lo,hi,a in ABS:
            sos=butter(3,[max(lo,20),hi] if lo>0 else hi,btype="band" if lo>0 else "low",fs=SR,output="sos") if hi<SR/2 else butter(3,lo,btype="high",fs=SR,output="sos")
            z+=sosfilt(sos,y)*10**(-a*r/20)
        out+=gain*z*(50.0/r)
    return out
FIGHTER_FULL={"lss_hz":130,"fss_hz":550,"roar_swing_db":1.5,"crackle_rate":900,"n1_hz":160,"fan_blades":22,"buzzsaw":1,"hpc_hz":9200,
              "L":{"roar":0,"hiss":-6,"rumble":-10,"crackle":-9,"fan":-14,"buzzsaw":-13,"whine":-24}}
FIGHTER_IDLE={"lss_hz":420,"fss_hz":1500,"roar_swing_db":0.8,"crackle_rate":0,"n1_hz":55,"fan_blades":22,"buzzsaw":0,"hpc_hz":7400,
              "L":{"roar":-14,"hiss":-12,"rumble":-14,"crackle":-80,"fan":-9,"buzzsaw":-80,"whine":-6}}
def norm(y,peak=0.89): return y/np.abs(y).max()*peak
if __name__=="__main__":
    out={}
    out["01_jet_ground_idle_side"]=static(FIGHTER_IDLE,90,30,6)
    out["02_jet_ground_full_power_behind"]=static(FIGHTER_FULL,140,60,6)
    out["03_jet_ground_full_power_front"]=static(FIGHTER_FULL,30,60,6)
    out["04_jet_distant_cruise"]=static(FIGHTER_FULL,120,3000,8)*60
    out["05_jet_flypast_low"]=flypast(FIGHTER_FULL,14,220,120,40)
    for k,y in out.items():
        fade=np.ones(len(y)); m=int(.05*SR); fade[:m]=np.linspace(0,1,m); fade[-m:]=np.linspace(1,0,m)
        wavfile.write(f"{k}.wav",SR,(norm(y*fade)*32767).astype(np.int16)); print(k,len(y)/SR)
