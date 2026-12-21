"""Portable Random Forest inference and shared static-hand feature mapping."""
from pathlib import Path
import numpy as np

# Complement the 3D coordinates with distances which are invariant to camera-plane rotation.
_TIPS = (4, 8, 12, 16, 20)
_PAIRS = [(0, i) for i in range(1,21)] + [(i,j) for k,i in enumerate(_TIPS) for j in _TIPS[k+1:]] + [(i,i+3) for i in (5,9,13,17)] + [(2,4),(5,9),(9,13),(13,17)]
_I = np.array([p[0] for p in _PAIRS])
_J = np.array([p[1] for p in _PAIRS])


def mirror_hands(x):
    h = np.asarray(x, dtype=np.float32).reshape(-1,2,21,3)[:,::-1].copy()
    h[...,0] *= -1
    return h.reshape(-1,126)


def static_features(x):
    h = np.asarray(x, dtype=np.float32).reshape(-1,2,21,3)
    d = np.linalg.norm(h[:,:, _I] - h[:,:, _J], axis=-1)
    return np.concatenate([h.reshape(-1,126), d.reshape(len(h),-1)],axis=1)


class PortableForest:
    """Read tree nodes without reliance on the scikit-learn pickle version."""
    def __init__(self, file):
        with np.load(file, allow_pickle=False) as data:
            self.classes_ = data['classes']
            self.roots = data['roots']
            self.left = data['left']
            self.right = data['right']
            self.feature = data['feature']
            self.threshold = data['threshold']
            self.leaf_id = data['leaf_id']
            self.probs = data['probs'].astype(np.float32)
        n = len(self.feature)
        if not (len(self.left)==len(self.right)==len(self.threshold)==len(self.leaf_id)==n
                and len(self.classes_)==24 and self.probs.shape[1]==len(self.classes_)
                and len(self.roots)>0 and np.all((self.roots>=0)&(self.roots<n))):
            raise ValueError("Invalid static model bundle")

    def _predict(self,x):
        x = static_features(x)
        n = len(x)
        rows=np.arange(n)
        out=np.zeros((n,len(self.classes_)),np.float32)
        for root in self.roots:
            node=np.full(n,root,dtype=np.int32)
            while True:
                active=self.leaf_id[node]<0
                if not active.any(): break
                nd=node[active]
                sample=rows[active]
                node[active]=np.where(x[sample,self.feature[nd]]<=self.threshold[nd],self.left[nd],self.right[nd])
            out+=self.probs[self.leaf_id[node]]
        out/=len(self.roots)
        return out

    def predict_proba(self,x):
        x=np.asarray(x,dtype=np.float32).reshape(-1,126)
        p=(self._predict(x)+self._predict(mirror_hands(x)))*.5
        return p/p.sum(axis=1,keepdims=True)


def export_forest(model, path):
    roots=[]; ls=[]; rs=[]; fs=[]; ts=[]; ids=[]; probs=[]
    offset=0; start_id=0
    for est in model.estimators_:
        t=est.tree_
        leaf=t.children_left<0
        roots.append(offset)
        ls.append(np.where(leaf,-1,t.children_left+offset).astype(np.int32))
        rs.append(np.where(leaf,-1,t.children_right+offset).astype(np.int32))
        fs.append(t.feature.astype(np.int16))
        ts.append(t.threshold.astype(np.float32))
        leaf_ids=np.full(t.node_count,-1,np.int32)
        leaf_ids[leaf]=np.arange(start_id,start_id+leaf.sum(),dtype=np.int32)
        ids.append(leaf_ids)
        p=t.value[leaf,0,:]
        p=p/p.sum(axis=1,keepdims=True)
        probs.append(p.astype(np.float16))
        offset+=t.node_count
        start_id+=leaf.sum()
    np.savez_compressed(path, classes=np.asarray(model.classes_,dtype=str),roots=np.asarray(roots,np.int32),
                        left=np.concatenate(ls),right=np.concatenate(rs),feature=np.concatenate(fs),
                        threshold=np.concatenate(ts),leaf_id=np.concatenate(ids),probs=np.concatenate(probs))
