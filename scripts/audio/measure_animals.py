import sys, json, numpy as np
from scipy.io import wavfile
from scipy.signal import resample_poly
import voice as voc
D="C:/Users/pjane/AppData/Local/Temp/claude/4b71931bac983b08/6d8d978b-d70f-48e5-a522-00e463b21844/scratchpad/dl_animals2/"
P="D:/Work/Unreal/sounds/sonniss_raw/Mechanical Wave - Farm Animals/"
A={ # name: file, call min/max s, f0 range, how many calls, roughness
 "dog_small":(D+"Barking_of_a_dog.wav",0.12,0.6,250,1200,3,0.08),
 "dog_big":(D+"Rottweiler_Barking.wav",0.08,0.6,90,700,3,0.10),
 "crow":(D+"Corvus_corone_-_Carrion_Crow_XC491193.wav",0.2,0.7,300,1500,3,0.15,0.03,-20),
 "raven":(D+"Corvus_corax_-_Northern_Raven_-_XC110257%2C_noisefiltered-cropped.wav",0.1,0.6,150,1200,3,0.12),
 "cow":(D+"Single_Cow_Moo.wav",1.0,4.0,60,400,1,0.0),
 "pig_grunt":(D+"Pig_grunt_-_Erdie.wav",0.2,1.0,60,500,1,0.05),
 "pig_squeal":(P+"ANMLFarm_Pig Squeal and Snort-18_MWSFX_FA.wav",0.15,1.5,300,2500,3,0.05),
 "rooster":(P+"BIRDFowl_Rooster Call-12_MWSFX_FA.wav",0.6,3.0,250,1500,1,0.03),
 "duck":("C:/Users/pjane/AppData/Local/Temp/claude/4b71931bac983b08/6d8d978b-d70f-48e5-a522-00e463b21844/scratchpad/dl_duck/Anas_platyrhynchos_-_Mallard_XC62258.wav",0.08,0.6,150,1200,4,0.05,0.03,-22),
 "goose":(P+"BIRDFowl_Goose Baby And Adult-02_MWSFX_FA.wav",0.1,0.8,250,1500,3,0.05)}
def load16(p):
    sr,x=wavfile.read(p); x=x.astype(float)
    if x.ndim>1: x=x.mean(1)
    return resample_poly(x,voc.FS,sr)/ (np.abs(x).max()+1e-9)
if __name__!='__main__': A=A
else:
  for nm in (sys.argv[1:] or A):
      f,mind,maxd,fmin,fmax,k,rough,*det=A[nm]; x=load16(f); cs=voc.calls(x,voc.FS,mind,maxd,*det)[:k]; cs=sorted(cs)
      M={"src":f.split("/")[-1],"rough":rough,"calls":[]}; orig=[]; syn=[]
      for (a,b,_) in cs:
          a=max(0,a-int(.02*voc.FS)); b=min(len(x),b+int(.03*voc.FS)); seg=x[a:b]; fr=voc.analyse_call(seg,fmin,fmax); M["calls"].append(fr)
          orig+= [seg/np.abs(seg).max(),np.zeros(int(.25*voc.FS))]
      raw=[voc.render_call(fr,seed=i+1,rough=rough) for i,fr in enumerate(M["calls"])]
      M["eq_db"]=voc.eq_measure(np.concatenate(orig),np.concatenate(raw))
      for y in raw:
          y=voc.eq_apply(y,M["eq_db"]); syn+=[y/np.abs(y).max(),np.zeros(int(.25*voc.FS))]
      json.dump(M,open(f"a_{nm}.json","w"))
      beep=0.2*np.sin(2*np.pi*1000*np.arange(int(.12*voc.FS))/voc.FS)
      o=np.concatenate(orig); s=np.concatenate(syn); s=s/np.sqrt(np.mean(s**2))*np.sqrt(np.mean(o**2)); pk=max(np.abs(o).max(),np.abs(s).max())
      out=np.concatenate([o/pk,np.zeros(voc.FS//2),beep,np.zeros(voc.FS//2),s/pk])*0.89
      wavfile.write(f"apair_{nm}.wav",48000,(resample_poly(out,3,1)*32767).astype(np.int16))
      nf=sum(len(c) for c in M["calls"]); print(f"{nm:11s} {len(cs)} calls, {nf} frames, ~{nf*(3+voc.ORD)} numbers, f0 median {np.median([q['f0'] for c in M['calls'] for q in c if q['v']>0.5] or [0]):.0f} Hz")
