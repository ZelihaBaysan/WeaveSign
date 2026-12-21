"""Select GRU preprocessing on clean and simulated-transform validation clips.
No real new negatives or new recording sessions are invented.
"""
import argparse,sys,json,copy
from pathlib import Path
import numpy as np
from sklearn.metrics import classification_report,f1_score
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from src.dynamic_letter_v2 import NumpyGRU
from src.letter_pipeline import normalize_batch,canonical,scores_by_letter
from train_dynamic_portable_v2 import split_order,gradient_check,evaluate,train as train_baseline,raw_stress

def mirror_raw(X):
    x=X.reshape(-1,30,2,21,3)[:,:,::-1].copy()
    valid=np.any(abs(x)>1e-8,axis=(3,4))
    x[...,0]=1.-x[...,0]
    x[~valid]=0
    return x.reshape(-1,30,126)

def transform_raw(X,rng,strong=False):
    out=[]
    for seq in X:
        h=seq.reshape(30,2,21,3).copy()
        valid=np.any(abs(h)>1e-8,axis=(2,3))
        a=rng.uniform(-.32,.32) if strong else rng.uniform(-.22,.22)
        rot=np.array([[np.cos(a),-np.sin(a)],[np.sin(a),np.cos(a)]],np.float32)
        scale=rng.uniform(.68,1.35) if strong else rng.uniform(.8,1.22)
        center=np.median(h[valid][:,0,:2],axis=0)
        h[...,:2]=((h[...,:2]-center)@rot)*scale+center+rng.uniform(-.13,.13,(1,1,1,2))
        h[...,2]*=scale
        h+=rng.normal(0,.002,h.shape).astype(np.float32)
        h[~valid]=0
        for i in rng.choice(30,rng.integers(0,5),replace=False):
            h[i,rng.integers(2)]=0
        tempo=rng.uniform(.68,1.35) if strong else rng.uniform(.82,1.18)
        t=np.clip(np.rint((np.arange(30)-14.5)*tempo+14.5+rng.uniform(-1.5,1.5)),0,29).astype(int)
        h=h[t].reshape(30,126)
        if rng.random()<.5: h=mirror_raw(h[None])[0]
        out.append(h)
    return np.asarray(out,np.float32)

def prep(X,mode):
    if mode=='normalized':
        return normalize_batch(X)
    if mode=='raw':
        return X
    if mode=='hybrid':
        return np.concatenate([normalize_batch(X),X],axis=2)
    raise ValueError(mode)

def predict(model,mean,std,X,mode):
    a=np.clip((prep(X,mode)-mean)/std,-12,12)
    b=np.clip((prep(mirror_raw(X),mode)-mean)/std,-12,12)
    return (model.predict(a)+model.predict(b))*.5

def measure(probs,y,classes):
    scores=[scores_by_letter(p,classes) for p in probs]
    pred=np.array([max(s,key=s.get) for s in scores]);conf=np.array([max(s.values()) for s in scores])
    yy=np.array([canonical(s) for s in y])
    return {'variant_accuracy':float(np.mean(probs.argmax(1)==np.searchsorted(classes,y))),
      'letter_accuracy':float(np.mean(pred==yy)), 'macro_f1':float(f1_score(yy,pred,average='macro')),
      'accepted_correct_70':float(np.mean((pred==yy)&(conf>=.7))), 'accepted_wrong_70':float(np.mean((pred!=yy)&(conf>=.7))), 'rejected_70':float(np.mean(conf<.7)),
      'per_letter':classification_report(yy,pred,output_dict=True,zero_division=0)}

def train_mode(X,y,V,vy,classes,mode,seed=42):
    rng=np.random.default_rng(seed)
    # Fit scaler from augmented TRAIN only. It sees both handedness arrangements.
    init=prep(np.concatenate([X,mirror_raw(X),transform_raw(X,rng,True)]),mode)
    mean=init.mean(axis=(0,1));std=np.maximum(init.std(axis=(0,1)),.015 if mode=='normalized' else .005)
    dim=init.shape[-1];del init
    model=NumpyGRU(dim*2,48,len(classes),seed,use_delta=True)
    m={k:np.zeros_like(v) for k,v in model.params.items()};v={k:np.zeros_like(a) for k,a in model.params.items()}
    val_stress=[transform_raw(V,np.random.default_rng(seed+i),True) for i in (111,222,333)]
    bestloss=float('inf');best=None;stale=0;step=0
    for ep in range(1,61):
        train=np.concatenate([X,mirror_raw(X),transform_raw(X,rng,True),transform_raw(X,rng,True)])
        ty=np.tile(y,4)
        train=np.clip((prep(train,mode)-mean)/std,-12,12).astype(np.float32)
        for ids in np.array_split(rng.permutation(len(ty)),int(np.ceil(len(ty)/32))):
            _,g=model.loss_grad(train[ids],ty[ids],weight_decay=2e-4)
            norm=np.sqrt(sum(np.sum(q*q) for q in g.values()))
            if norm>3: g={k:q*3/norm for k,q in g.items()}
            step+=1;lr=.002*.98**(ep-1)
            for k,w in model.params.items():
                m[k]=.9*m[k]+.1*g[k];v[k]=.999*v[k]+.001*g[k]**2
                w-=lr*(m[k]/(1-.9**step))/(np.sqrt(v[k]/(1-.999**step))+1e-8)
        probs=[predict(model,mean,std,vv,mode) for vv in [V]+val_stress]
        losses=[-np.log(np.maximum(p[np.arange(len(vy)),vy],1e-8)).mean() for p in probs]
        loss=float(.4*losses[0]+.6*np.mean(losses[1:]))
        if loss<bestloss-1e-4: bestloss=loss;best=copy.deepcopy(model.params);stale=0
        else:stale+=1
        if ep%10==0 or ep==1: print(mode,ep,'clean',round(np.mean(probs[0].argmax(1)==vy),3),'stress',round(np.mean([np.mean(p.argmax(1)==vy) for p in probs[1:]]),3),'loss',round(loss,4),flush=True)
        if stale>=10 and ep>=22:break
    model.params=best
    return model,mean,std,bestloss,val_stress

def main():
    ap=argparse.ArgumentParser();ap.add_argument('npz',type=Path);ap.add_argument('out',type=Path);a=ap.parse_args()
    gradient_check()
    with np.load(a.npz,allow_pickle=False) as f:X=f['X'].astype(np.float32);y=f['y'].astype(str)
    classes=np.unique(y);yi=np.searchsorted(classes,y);tr,va,te=split_order(y)
    previous=json.loads((a.out/'dynamic_report.json').read_text())
    best=None;selected=None;vmetrics={};minloss=float('inf')
    for mode in ('normalized','raw','hybrid'):
        model,mean,std,loss,vs=train_mode(X[tr],yi[tr],X[va],yi[va],classes,mode)
        clean=measure(predict(model,mean,std,X[va],mode),y[va],classes)
        pp=np.concatenate([predict(model,mean,std,z,mode) for z in vs]);stress=measure(pp,np.tile(y[va],len(vs)),classes)
        vmetrics[mode]={'clean':clean,'stress':stress,'selection_loss':loss}
        print('Validation',mode,'clean',clean['letter_accuracy'],'stress',stress['letter_accuracy'],'loss',loss,flush=True)
        if loss<minloss: minloss=loss;selected=mode;best=(model,mean,std)
    model,mean,std=best
    test=measure(predict(model,mean,std,X[te],selected),y[te],classes)
    stress=measure(predict(model,mean,std,raw_stress(X[te]),selected),y[te],classes)
    fresh_sim=np.concatenate([transform_raw(X[te],np.random.default_rng(i),True) for i in (99,666,12345)])
    sim=measure(predict(model,mean,std,fresh_sim,selected),np.tile(y[te],3),classes)
    report=dict(previous,first_candidate_test=previous['candidate_test'],first_candidate_stress=previous['candidate_stress'],
                candidate_test=test,candidate_stress=stress,additional_simulated_test=sim,selected_preprocessing=selected,validation_candidates=vmetrics,
                selection_note='Three candidate preprocessors selected using only clean + transformed validation loss. This second experiment was motivated by first test results; same test group reused, so results are exploratory, not a fresh final validation.')
    (a.out/'dynamic_robust_report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2))
    path=a.out/'dynamic_letters_gru_robust_v2.npz'
    np.savez_compressed(path,labels=classes,mean=mean,std=std,preprocess=np.asarray(selected),use_delta=np.array(True),**model.params)
    print('Selected',selected,'test',test['letter_accuracy'],'stress',stress['letter_accuracy'],'additional simulated',sim['letter_accuracy'],flush=True)
    print('Stress recall',{k:round(v['recall'],3) for k,v in stress['per_letter'].items() if isinstance(v,dict) and len(k)<3},flush=True)
    print('Saved',path,path.stat().st_size,flush=True)

if __name__=='__main__':main()
