"""Train and compare baseline RF with a mirrored, distance-feature Random Forest."""
import argparse,json,sys,time
from pathlib import Path
import numpy as np
import pandas as pd
from sklearn.ensemble import RandomForestClassifier
from sklearn.metrics import accuracy_score, balanced_accuracy_score, f1_score, classification_report
from sklearn.model_selection import train_test_split
from threadpoolctl import threadpool_limits

sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from src.static_letter_v2 import static_features,mirror_hands,export_forest,PortableForest

def split_order(y):
    train=[]; val=[]; test=[]
    for c in np.unique(y):
        i=np.flatnonzero(y==c)
        # Contiguous class-ordered slices, rather than a random split of webcam neighbours.
        p=int(len(i)*.70); q=int(len(i)*.85)
        train.extend(i[:p]); val.extend(i[p:q]); test.extend(i[q:])
    return np.asarray(train),np.asarray(val),np.asarray(test)

def split_runs(y):
    # The file has original class blocks and later, separate webcam class blocks.
    # Retain train, validation and final test rows inside each recorded block.
    # No capture-session/person identifiers exist, so results remain within-dataset.
    runs=np.split(np.arange(len(y)),np.flatnonzero(y[1:]!=y[:-1])+1)
    train=[]; val=[]; test=[]
    weights=np.ones(len(y),np.float32)
    seen=set()
    for idx in runs:
        if y[idx[0]] in seen: weights[idx]=2.5
        seen.add(y[idx[0]])
        p=int(len(idx)*.70);q=int(len(idx)*.85)
        train.extend(idx[:p]);val.extend(idx[p:q]);test.extend(idx[q:])
    return np.asarray(train),np.asarray(val),np.asarray(test),weights

def perturb_static(x,rng):
    h=x.reshape(-1,2,21,3).copy()
    present=np.any(abs(h)>1e-8, axis=(2,3))
    angle=rng.uniform(-.22,.22,len(h))
    co=np.cos(angle)[:,None,None];si=np.sin(angle)[:,None,None]
    xx=h[...,0].copy(); yy=h[...,1].copy()
    h[...,0]=xx*co-yy*si;h[...,1]=xx*si+yy*co
    h += rng.normal(0,.015,h.shape).astype(np.float32)
    h[:,:,0]=0
    h[~present]=0
    # restore the wrist->middle MCP norm used by the capture pipeline.
    norm=np.linalg.norm(h[:,:,9,:],axis=-1)
    h/=np.where(norm>1e-4,norm,1.)[:,:,None,None]
    return h.reshape(-1,126)

def metrics(y,p,classes):
    label=classes[p.argmax(axis=1)]
    return dict(accuracy=float(accuracy_score(y,label)), balanced_accuracy=float(balanced_accuracy_score(y,label)), macro_f1=float(f1_score(y,label,average="macro")),
                per_class=classification_report(y,label,output_dict=True,zero_division=0),
                threshold_55_correct=float(np.mean((label==y)&(p.max(axis=1)>=.55))),
                threshold_70_correct=float(np.mean((label==y)&(p.max(axis=1)>=.70))),
                wrong_accepted_55=float(np.mean((label!=y)&(p.max(axis=1)>=.55))))

def main():
    pa=argparse.ArgumentParser();pa.add_argument('csv',type=Path);pa.add_argument('out',type=Path);pa.add_argument('--jobs',type=int,default=4);pa.add_argument('--split',choices=['blocks','labels'],default='blocks');a=pa.parse_args()
    a.out.mkdir(parents=True,exist_ok=True)
    d=pd.read_csv(a.csv); y=d.label.astype(str).to_numpy();x=d.drop(columns='label').to_numpy(np.float32)
    expected=[f'{side}_{coord}{i}' for side in ('left','right') for i in range(21) for coord in 'xyz']
    assert list(d.columns[1:])==expected and len(np.unique(y))==24 and np.isfinite(x).all()
    tr,va,te,weights=split_runs(y) if a.split=="blocks" else (*split_order(y),np.ones(len(y),np.float32))
    print('Split train/val/test',len(tr),len(va),len(te),flush=True)
    print('Training baseline RF',flush=True)
    baseline=RandomForestClassifier(n_estimators=200,n_jobs=a.jobs,random_state=42)
    with threadpool_limits(1):
        baseline.fit(x[tr],y[tr])
    vb=metrics(y[va],baseline.predict_proba(x[va]),baseline.classes_)
    tb=metrics(y[te],baseline.predict_proba(x[te]),baseline.classes_)
    print('Baseline val/test',vb['accuracy'],tb['accuracy'],flush=True)
    del baseline
    # Model selection on validation only. No augmented or synthetic validation/test examples.
    variants=[
        ("mirror", False, False, 130, 19, 2),
        ("mirror_rotation_camera_weighted", True, True, 130, 19, 2),
        ("mirror_camera_weighted", False, True, 120, 18, 2),
    ]
    best=None; choice=None; val_reports={}
    for name,rotate,weighted,trees,depth,leaf in variants:
        trainx=np.concatenate([x[tr],mirror_hands(x[tr])]); trainy=np.tile(y[tr],2)
        trainw=np.tile(weights[tr] if weighted else np.ones(len(tr)),2)
        if rotate:
            aug=perturb_static(x[tr],np.random.default_rng(42))
            trainx=np.concatenate([trainx,aug,mirror_hands(aug)])
            trainy=np.tile(y[tr],4)
            trainw=np.tile(weights[tr] if weighted else np.ones(len(tr)),4)
        variant=RandomForestClassifier(n_estimators=trees,max_depth=depth,min_samples_leaf=leaf,class_weight='balanced_subsample',n_jobs=a.jobs,random_state=42)
        print('Training',name,flush=True)
        with threadpool_limits(1):
            variant.fit(static_features(trainx),trainy,sample_weight=trainw)
        prob=(variant.predict_proba(static_features(x[va]))+variant.predict_proba(static_features(mirror_hands(x[va]))))*.5
        vm=metrics(y[va],prob,variant.classes_)
        val_reports[name]=vm
        print('Validation',name,vm['accuracy'],vm['macro_f1'],vm['threshold_55_correct'],flush=True)
        if best is None or vm['macro_f1']>val_reports[choice]['macro_f1']:
            best=variant;choice=name
    candidate=best
    v=val_reports[choice]
    def pred(x):
        return (candidate.predict_proba(static_features(x))+candidate.predict_proba(static_features(mirror_hands(x))))*.5
    t=metrics(y[te],pred(x[te]),candidate.classes_)
    print('Selected',choice,'val/test',v['accuracy'],t['accuracy'],flush=True)
    # This file is the exact evaluated model, not a refit on the test data.
    model_path=a.out/'alphabet_rf_v2.npz';export_forest(candidate,model_path)
    portable=PortableForest(model_path);p=portable.predict_proba(x[te]); reference=pred(x[te]);maxerr=float(np.abs(p-reference).max())
    assert maxerr<.002, maxerr
    tport=metrics(y[te],p,portable.classes_)
    report={'split':('70/15/15 ordered inside each contiguous class block (including later webcam blocks); same recording sessions possible.' if a.split=='blocks' else '70/15/15 ordered within label; no recording/person IDs. Near-duplicates across splits possible.'), 'selected_variant':choice,'validation_candidates':val_reports,
            'rows':len(y),'train':len(tr),'validation':len(va),'test':len(te),'baseline_validation':vb,'baseline_test':tb,'candidate_validation':v,'candidate_test':tport,
            'portable_max_probability_error':maxerr,'model_bytes':model_path.stat().st_size}
    (a.out/'static_report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    print('Saved',model_path,model_path.stat().st_size,'bytes; portability error',maxerr,flush=True)

if __name__=='__main__':
    main()
