import numpy as np
from scipy.io import wavfile
from jet import engine, directivity, FIGHTER_IDLE, FIGHTER_FULL, SR
FIGHTER_CRUISE={"lss_hz":220,"fss_hz":850,"roar_swing_db":1.0,"crackle_rate":0,"n1_hz":120,"fan_blades":22,"buzzsaw":0.5,"hpc_hz":8600,
                "L":{"roar":-3,"hiss":-6,"rumble":-12,"crackle":-80,"fan":-11,"buzzsaw":-17,"whine":-16}}
def loop(P,secs=6,xf=0.5,theta=60,seed=3):
    comp=engine(P,secs+xf,seed); g=directivity(theta,P); y=sum(comp[k]*10**(g[k]/20) for k in comp)
    n=int(secs*SR); m=int(xf*SR); a=np.linspace(0,1,m); out=y[:n].copy()
    out[:m]=y[:m]*np.sqrt(a)+y[n:n+m]*np.sqrt(1-a)      # the tail crossfaded into the head: seamless when repeated
    return out/np.abs(out).max()*0.89
for name,P in (("01_jet_engine_idle",FIGHTER_IDLE),("02_jet_engine_cruise",FIGHTER_CRUISE),("03_jet_engine_full_power",FIGHTER_FULL)):
    y=loop(P); wavfile.write(f"{name}_loop.wav",SR,(y*32767).astype(np.int16))
    wavfile.write(f"{name}_loop_x3.wav",SR,(np.tile(y,3)*32767).astype(np.int16))   # three repeats, to hear the seam
