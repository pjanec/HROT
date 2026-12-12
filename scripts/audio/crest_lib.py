import numpy as np
from lib import load
from v2 import onset
def orig_crest(p):
    x,sr=load(p); x=np.concatenate([np.zeros(int(.05*sr)),x]); x/=np.abs(x).max(); o=onset(x,sr); y=x[o:o+int(.5*sr)]
    return float(20*np.log10(1/np.sqrt(np.mean(y**2))))
