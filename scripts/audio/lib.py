# measure an automatic weapon: the average round per octave band (aligned on onsets) and the tail after the last round
import sys, json, numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfiltfilt
BANDS=[(31,63),(63,125),(125,250),(250,500),(500,1000),(1000,2000),(2000,4000),(4000,8000),(8000,16000)]
def load(p):
    sr,x=wavfile.read(p); x=x.astype(np.float64)/(32768 if x.dtype==np.int16 else 2**31 if x.dtype==np.int32 else 1)
    if x.ndim>1: x=x.mean(1)
    return x,sr
def onsets(x,sr,gap=0.08):
    hop=int(.001*sr); e=np.array([np.sqrt(np.mean(x[i:i+hop]**2)+1e-14) for i in range(0,len(x)-hop,hop)]); e=20*np.log10(e/e.max())
    out=[]; i=0
    while i<len(e)-1:
        if e[i]>-12 and (i<5 or e[i-5]<e[i]-15):
            k=i
            a=max(0,(k-10)*hop); b=min(len(x),(k+10)*hop); w=np.abs(x[a:b]); thr=0.25*w.max()
            out.append(a+int(np.argmax(w>thr))); i+=int(gap*1000)
        else: i+=1
    return out
def bandenv(x,sr,lo,hi,hopms=1.0):
    sos=butter(4,[lo,min(hi,sr/2*0.95)],btype="band",fs=sr,output="sos"); y=sosfiltfilt(sos,x)
    hop=int(hopms/1000*sr); return np.array([np.sqrt(np.mean(y[i:i+hop]**2)+1e-14) for i in range(0,len(y)-hop,hop)])
