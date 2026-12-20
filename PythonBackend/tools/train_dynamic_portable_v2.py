"""Fit a genuine GRU on 30-frame clips and compare to raw-coordinate GRU.
No TensorFlow install is required. Holdout is the last ten recordings per variant.
"""
import argparse,sys,json,copy,time
from pathlib import Path
import numpy as np
from sklearn.metrics import accuracy_score,balanced_accuracy_score,classification_report,f1_score
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from src.dynamic_letter_v2 import NumpyGRU
from src.letter_pipeline import normalize_batch,canonical,scores_by_letter

def split_order(y):
    train=[];val=[];test=[]
    for c in np.unique(y):
        idx=np.flatnonzero(y==c)
        if len(idx)<25:raise ValueError("Not enough clips")
        train.extend(idx[:-18]);val.extend(idx[-18:-10]);test.extend(idx[-10:])
    return np.asarray(train),np.asarray(val),np.asarray(test)

def mirror_clip(x):
    h=x.reshape(30,2,21,3)[:,::-1].copy()
    h[...,0]*=-1
    return h.reshape(30,126)

def perturb(seq,rng,hard=False,mirror=False):
    x=seq.reshape(30,2,21,3).copy()
    # Shift/resample the motion in time (nearest frame preserves missing-hand markers).
    t=np.linspace(0,29,30)
    factor=rng.uniform(.8,1.2) if not hard else rng.uniform(.7,1.3)
    index=np.clip(np.rint((t-14.5)*factor+14.5+rng.uniform(-2,2)),0,29).astype(int)
    x=x[index]
    valid=np.any(abs(x)>1e-8,axis=(2,3))
    a=rng.uniform(-.20,.20) if not hard else rng.uniform(-.32,.32)
    rot=np.asarray([[np.cos(a),-np.sin(a)],[np.sin(a),np.cos(a)]],np.float32)
    x[...,:2]=(x[...,:2]@rot)*rng.uniform(.87,1.13)+rng.uniform(-.10,.10,(1,1,1,2))
    x[...,2]*=rng.uniform(.87,1.13)
    x+=rng.normal(0,.018 if not hard else .027,x.shape).astype(np.float32)
    x[~valid]=0.
    if hard or rng.random()<.3:
        n=rng.integers(1,4)
        for i in rng.choice(30,n,replace=False):
            x[i,rng.integers(2)]=0.
    x=x.reshape(30,126)
    if mirror or (not hard and rng.random()<.5):
        x=mirror_clip(x)
    return x

def train(x,y,vx,vy,normalized,seed=42):
    rng=np.random.default_rng(seed)
    mean=x.mean(axis=(0,1));std=np.maximum(x.std(axis=(0,1)),.015 if normalized else .002)
    scale=lambda a:np.clip((a-mean)/std,-12,12).astype(np.float32)
    model=NumpyGRU(252 if normalized else 126,40,len(np.unique(y)),seed)
    m={k:np.zeros_like(v) for k,v in model.params.items()};v={k:np.zeros_like(a) for k,a in model.params.items()}
    best=-1.;bestloss=100.;bestw=None;stale=0;step=0
    for epoch in range(1,81):
        # 2x train-only augmentation to improve placement, speed and handedness tolerance.
        if normalized:
            aug=np.stack([perturb(a,rng) for a in x])
            trainx=np.concatenate([x,aug]);trainy=np.tile(y,2)
        else:trainx=x;trainy=y
        trainx=scale(trainx)
        for ids in np.array_split(rng.permutation(len(trainy)),int(np.ceil(len(trainy)/24))):
            loss,g=model.loss_grad(trainx[ids],trainy[ids])
            norm=np.sqrt(sum(np.sum(q*q) for q in g.values()))
            if norm>3: g={k:q*(3/norm) for k,q in g.items()}
            step+=1;lr=.0025*.985**(epoch-1)
            for k,w in model.params.items():
                m[k]=.9*m[k]+.1*g[k];v[k]=.999*v[k]+.001*g[k]**2
                w-=lr*(m[k]/(1-.9**step))/(np.sqrt(v[k]/(1-.999**step))+1e-8)
        pv=model.predict(scale(vx))
        if normalized:
            pm=model.predict(scale(np.stack([mirror_clip(a) for a in vx])))
            pv=(pv+pm)*.5
        acc=float(np.mean(pv.argmax(1)==vy));vl=float(-np.log(np.maximum(pv[np.arange(len(vy)),vy],1e-9)).mean())
        if vl<bestloss-1e-4:
            bestloss=vl;best=acc;bestw=copy.deepcopy(model.params);stale=0
        else:stale+=1
        if epoch%10==0 or epoch==1: print(('normalized' if normalized else 'raw'),epoch,round(acc,4),round(vl,4),flush=True)
        if stale>=14 and epoch>=25:break
    model.params=bestw
    print('best val:',best,bestloss,flush=True)
    return model,mean,std

def evaluate(model,mean,std,x,y,classes,mirrored=False):
    xp=np.clip((x-mean)/std,-12,12)
    probs=model.predict(xp)
    if mirrored:
        xm=np.stack([mirror_clip(a) for a in x])
        probs=(probs+model.predict(np.clip((xm-mean)/std,-12,12)))*.5
    scores=[scores_by_letter(p,classes) for p in probs]
    pred=np.array([max(s,key=s.get) for s in scores])
    conf=np.array([max(s.values()) for s in scores])
    yy=np.array([canonical(s) for s in y])
    return {'variant_accuracy':float(np.mean(probs.argmax(1)==np.searchsorted(classes,y))),
      'letter_accuracy':float(np.mean(pred==yy)), 'macro_f1':float(f1_score(yy,pred,average='macro')), 'accepted_correct_70':float(np.mean((pred==yy)&(conf>=.7))), 'accepted_wrong_70':float(np.mean((pred!=yy)&(conf>=.7))), 'rejected_70':float(np.mean(conf<.7)),
      'per_letter':classification_report(yy,pred,output_dict=True,zero_division=0)}

def raw_stress(X):
    rng=np.random.default_rng(12)
    out=[]
    for seq in X:
        h=seq.reshape(30,2,21,3).copy()
        valid=np.any(abs(h)>1e-8,axis=(2,3))
        a=rng.uniform(-.25,.25); rot=np.array([[np.cos(a),-np.sin(a)],[np.sin(a),np.cos(a)]],np.float32)
        scale=rng.uniform(.75,1.25)
        center=np.median(h[valid][:,0,:2],axis=0)
        h[...,:2]=((h[...,:2]-center)@rot)*scale+center+rng.uniform(-.10,.10,(1,1,1,2))
        h[...,2]*=scale
        h[~valid]=0
        # Only simulated variations, not a substitute for actual camera testing.
        if rng.random()<.5:
            h=h[:,::-1].copy()
            h[...,0]=1.-h[...,0]
            h[:,0][~valid[:,1]]=0;h[:,1][~valid[:,0]]=0
        for i in rng.choice(30,3,replace=False):
            h[i,rng.integers(2)]=0
        t=np.clip(np.rint((np.arange(30)-14.5)*rng.uniform(.75,1.25)+14.5),0,29).astype(int)
        out.append(h[t].reshape(30,126))
    return np.asarray(out,np.float32)

def gradient_check():
    rng=np.random.default_rng(9);m=NumpyGRU(126,3,2)
    x=rng.normal(0,.4,(2,3,126)).astype(np.float32);y=np.array([0,1])
    loss,grad=m.loss_grad(x,y,0.)
    for k,ij in [('Wz',(5,1)),('Wr',(4,2)),('Wn',(3,0)),('Uz',(1,2)),('Un',(0,1)),('Ur',(1,1)),('Wo',(3,1))]:
        w=m.params[k];orig=float(w[ij]);eps=.002
        w[ij]=orig+eps;l1=m.loss_grad(x,y,0.)[0]
        w[ij]=orig-eps;l2=m.loss_grad(x,y,0.)[0];w[ij]=orig
        num=(l1-l2)/(2*eps)
        assert abs(num-grad[k][ij])<.0004,(k,num,grad[k][ij])
    print('GRU gradient check passed',flush=True)

def main():
    p=argparse.ArgumentParser();p.add_argument('npz',type=Path);p.add_argument('out',type=Path);a=p.parse_args();a.out.mkdir(parents=True,exist_ok=True)
    gradient_check()
    with np.load(a.npz,allow_pickle=False) as f:X=f['X'].astype(np.float32);y=f['y'].astype(str)
    assert X.shape==(len(y),30,126) and np.isfinite(X).all()
    classes=np.unique(y);assert len(classes)==6
    yi=np.searchsorted(classes,y);tr,va,te=split_order(y)
    normalized=normalize_batch(X)
    print('Dynamic split train/val/test',len(tr),len(va),len(te),flush=True)
    baseline,bm,bs=train(X[tr],yi[tr],X[va],yi[va],False)
    candidate,cm,cs=train(normalized[tr],yi[tr],normalized[va],yi[va],True)
    test_stress=raw_stress(X[te])
    report={'split':'last 10 per variant held out; previous 8 validation, first 32 trained. Recording/person IDs absent.',
        'train':len(tr),'validation':len(va),'test':len(te),
        'baseline_test':evaluate(baseline,bm,bs,X[te],y[te],classes),
        'candidate_test':evaluate(candidate,cm,cs,normalized[te],y[te],classes,True),
        'baseline_stress':evaluate(baseline,bm,bs,test_stress,y[te],classes),
        'candidate_stress':evaluate(candidate,cm,cs,normalize_batch(test_stress),y[te],classes,True),
        'negative_class':'No real negative clips. Confidence rejection is uncalibrated for non-sign input.',
        'stress_note':'Simulated transformations of held-out clips, not real independent webcam tests.'}
    path=a.out/'dynamic_letters_gru_portable_v2.npz';candidate.save(path,classes,cm,cs)
    restored,labels,mean,std=NumpyGRU.load(path)
    assert np.allclose(restored.predict((normalized[te]-mean)/std),candidate.predict((normalized[te]-cm)/cs))
    (a.out/'dynamic_report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    for k in ['baseline_test','candidate_test','baseline_stress','candidate_stress']: print(k,report[k]['letter_accuracy'],'accepted correct',report[k]['accepted_correct_70'],flush=True)
    print('Saved',path,path.stat().st_size,flush=True)

if __name__=='__main__':main()
