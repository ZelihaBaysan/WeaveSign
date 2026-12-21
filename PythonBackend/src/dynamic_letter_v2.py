"""Train/infer a gated recurrent unit (GRU) with NumPy, no TF dependency.
The six sign variants are classified jointly. A separate rejection policy is used
because no labelled real non-sign clips were provided.
"""
import numpy as np

def sigmoid(x):
    return 1.0/(1.0+np.exp(-np.clip(x,-35.,35.)))

def softmax(x):
    z=x-x.max(axis=1,keepdims=True)
    p=np.exp(z)
    return p/p.sum(axis=1,keepdims=True)

def model_input(x, use_delta=True):
    x=np.asarray(x,np.float32)
    if not use_delta:
        return x
    delta=np.diff(x,axis=1,prepend=x[:,:1])
    return np.concatenate([x,delta],axis=2)

class NumpyGRU:
    # Standard reset-before GRU, with final + temporal-average readout.
    def __init__(self, input_dim=252, hidden=40, classes=6, seed=42, use_delta=None):
        rng=np.random.default_rng(seed)
        self.hidden=hidden
        self.params={}
        for gate in 'zrn':
            self.params['W'+gate]=(rng.normal(size=(input_dim,hidden))*np.sqrt(2/(input_dim+hidden))).astype(np.float32)
            q,_=np.linalg.qr(rng.normal(size=(hidden,hidden)))
            self.params['U'+gate]=q.astype(np.float32)
            self.params['b'+gate]=np.zeros(hidden,np.float32)
        self.params['bz'][:]=.5
        self.params['Wo']=(rng.normal(size=(2*hidden,classes))*np.sqrt(2/(2*hidden+classes))).astype(np.float32)
        self.params['bo']=np.zeros(classes,np.float32)
        self.use_delta=(input_dim==252) if use_delta is None else bool(use_delta)

    def forward(self,x,cache=False):
        p=self.params
        x=model_input(x,self.use_delta)
        B,T,_=x.shape; h=np.zeros((B,self.hidden),np.float32)
        hs=[]; states=[]
        # Precompute input terms; recurrence contains only hidden matrix multiplies.
        xz=x@p['Wz']+p['bz']; xr=x@p['Wr']+p['br']; xn=x@p['Wn']+p['bn']
        for t in range(T):
            hp=h
            z=sigmoid(xz[:,t]+hp@p['Uz'])
            r=sigmoid(xr[:,t]+hp@p['Ur'])
            n=np.tanh(xn[:,t]+(r*hp)@p['Un'])
            h=z*hp+(1-z)*n
            hs.append(h)
            if cache: states.append((hp,z,r,n,h))
        rep=np.concatenate([h,np.mean(hs,axis=0)],axis=1)
        probs=softmax(rep@p['Wo']+p['bo'])
        return (probs,(x,states,rep)) if cache else probs

    def loss_grad(self,x,y,weight_decay=1e-4):
        probs,(x,states,rep)=self.forward(x,True)
        p=self.params; B,T,D=x.shape
        loss=-np.log(np.maximum(probs[np.arange(B),y],1e-9)).mean()
        g={k:np.zeros_like(v) for k,v in p.items()}
        d=probs.copy(); d[np.arange(B),y]-=1.; d/=B
        g['Wo']=rep.T@d; g['bo']=d.sum(axis=0)
        dr=d@p['Wo'].T
        dh=dr[:,:self.hidden].copy()
        dm=dr[:,self.hidden:]/T
        for t in range(T-1,-1,-1):
            hp,z,r,n,h=states[t]; xt=x[:,t]
            dh+=dm
            dz=dh*(hp-n)
            dn=dh*(1-z)
            dhprev=dh*z
            an=dn*(1-n*n)
            g['Wn']+=xt.T@an; g['Un']+=(r*hp).T@an; g['bn']+=an.sum(axis=0)
            dq=an@p['Un'].T
            ar=dq*hp*r*(1-r)
            dhprev+=dq*r
            g['Wr']+=xt.T@ar;g['Ur']+=hp.T@ar;g['br']+=ar.sum(axis=0)
            dhprev+=ar@p['Ur'].T
            az=dz*z*(1-z)
            g['Wz']+=xt.T@az;g['Uz']+=hp.T@az;g['bz']+=az.sum(axis=0)
            dhprev+=az@p['Uz'].T
            dh=dhprev
        for k in p:
            if k[0] in ('W','U'):
                loss+=.5*weight_decay*np.sum(p[k]**2)
                g[k]+=weight_decay*p[k]
        return float(loss),g

    def predict(self,x,verbose=0):
        return self.forward(x)

    def save(self,path,labels,mean,std):
        np.savez_compressed(path,labels=np.asarray(labels,dtype=str),mean=mean,std=std,**self.params)

    @classmethod
    def load(cls,path):
        with np.load(path,allow_pickle=False) as f:
            labels=f['labels'].astype(str).tolist()
            mean=f['mean'].astype(np.float32)
            std=f['std'].astype(np.float32)
            if mean.shape not in ((126,),(252,)) or std.shape!=mean.shape or not np.isfinite(mean).all() or not np.isfinite(std).all() or (std<=0).any():
                raise ValueError("Invalid dynamic scaler")
            mode=str(f['preprocess'].item()) if 'preprocess' in f else 'normalized'
            if mode not in ('normalized','raw','hybrid') or (mean.shape[0]==252)!=(mode=='hybrid'):
                raise ValueError("Invalid GRU preprocessing mode")
            model=cls(f['Wz'].shape[0],f['Wz'].shape[1],len(labels),use_delta=bool(f['use_delta']) if 'use_delta' in f else None)
            model.preprocess=mode
            if model.params['Wz'].shape[0] != mean.shape[0] * (2 if model.use_delta else 1):
                raise ValueError("Invalid GRU input size")
            for k,arr in model.params.items():
                v=f[k]
                if v.shape!=arr.shape or not np.isfinite(v).all(): raise ValueError("Invalid GRU weight "+k)
                model.params[k]=v.astype(np.float32)
        return model,labels,mean,std

def mirror_raw(X):
    x=np.asarray(X,np.float32).reshape(-1,30,2,21,3)[:,:,::-1].copy()
    valid=np.any(abs(x)>1e-8,axis=(3,4))
    x[...,0]=1.-x[...,0]
    x[~valid]=0
    return x.reshape(-1,30,126)

def prepare_sequence_batch(X,mode):
    from .letter_pipeline import normalize_batch
    X=np.asarray(X,np.float32).reshape(-1,30,126)
    if mode=='normalized':
        return normalize_batch(X)
    if mode=='raw':
        return X
    if mode=='hybrid':
        return np.concatenate([normalize_batch(X),X],axis=2)
    raise ValueError(mode)

def portable_predict(model,mean,std,X):
    a=np.clip((prepare_sequence_batch(X,model.preprocess)-mean)/std,-12,12)
    b=np.clip((prepare_sequence_batch(mirror_raw(X),model.preprocess)-mean)/std,-12,12)
    return (model.predict(a)+model.predict(b))*.5
