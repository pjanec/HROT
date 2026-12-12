# the DRIVE stage: soft saturation y = tanh(k x)/tanh(k), k chosen so the first 0.5 s after the onset has the original's crest factor
import numpy as np
from v2 import onset
def crest(y,sr):
    o=onset(np.concatenate([np.zeros(int(.05*sr)),y]),sr)-int(.05*sr); s=y[max(0,o):max(0,o)+int(.5*sr)]
    return 20*np.log10(np.abs(s).max()/np.sqrt(np.mean(s**2)+1e-12))
def drive(y,sr,target_db):
    y=y/np.abs(y).max(); lo,hi=0.01,60.0
    for _ in range(30):
        k=np.sqrt(lo*hi); z=np.tanh(k*y)/np.tanh(k)
        if crest(z,sr)>target_db: lo=k
        else: hi=k
    z=np.tanh(k*y)/np.tanh(k); return z*0.89, k
