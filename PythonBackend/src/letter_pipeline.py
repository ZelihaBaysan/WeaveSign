"""Shared dynamic-letter preprocessing and decision helpers."""
import numpy as np
import unicodedata

SIGNS = ['Ğ_v1', 'Ğ_v2', 'İ', 'Ö', 'Ş', 'Ü']
OTHER = 'DIGER'
TARGETS = SIGNS + [OTHER]
N_FRAMES = 30
N_FEATURES = 126
MIN_HAND_FRAMES = 18
THRESHOLD = 0.70
N_SAMPLES = 15

DYNAMIC_LETTERS = frozenset("ĞİÖŞÜ")

def is_dynamic_letter(label):
    return bool(label) and unicodedata.normalize("NFC", label.strip()) in DYNAMIC_LETTERS

def canonical(label):
    return 'Ğ' if label in ('Ğ_v1', 'Ğ_v2') else str(label)


def scores_by_letter(probs, classes):
    scores = {}
    for p, label in zip(probs, classes):
        label = canonical(label)
        scores[label] = scores.get(label, 0.0) + float(p)
    return scores


def predict_label(probs, classes, threshold=None):
    scores = scores_by_letter(probs, classes)
    label = max(scores, key=scores.get)
    confidence = scores[label]
    if threshold is not None and (label == OTHER or confidence < threshold):
        return 'RED', confidence, scores
    return label, confidence, scores


def normalize_sequence(sequence):
    """Remove global x/y offset and scale, preserve relative/time motion.
    MediaPipe z is hand-relative; scale it without subtracting a wrist z.
    Missing hands remain exactly zero. One anchor and scale per whole clip.
    """
    x = np.asarray(sequence, dtype=np.float32).reshape(N_FRAMES, 2, 21, 3).copy()
    valid = np.any(np.abs(x) > 1e-8, axis=(2, 3))
    if not valid.any():
        return np.zeros((N_FRAMES, N_FEATURES), dtype=np.float32)
    hands = x[valid]
    anchor = np.median(hands[:, 0, :2], axis=0)
    sizes = np.linalg.norm(hands[:, 9, :2] - hands[:, 0, :2], axis=1)
    usable = sizes[sizes > 1e-4]
    scale = float(np.median(usable)) if len(usable) else 1.0
    hands[:, :, :2] = (hands[:, :, :2] - anchor) / scale
    hands[:, :, 2] /= scale
    x[valid] = hands
    x[~valid] = 0.0
    return x.reshape(N_FRAMES, N_FEATURES)


def normalize_batch(X):
    return np.stack([normalize_sequence(x) for x in X])


def extract_frame(result):
    hands = {'Left': np.zeros(63, dtype=np.float32), 'Right': np.zeros(63, dtype=np.float32)}
    for i, landmarks in enumerate(result.hand_landmarks or []):
        if i >= len(result.handedness) or not result.handedness[i]:
            continue
        side = result.handedness[i][0].category_name
        if side in hands and len(landmarks) == 21:
            hands[side] = np.asarray([[lm.x, lm.y, lm.z] for lm in landmarks], dtype=np.float32).ravel()
    return np.concatenate([hands['Left'], hands['Right']])



def static_probabilities(model, features):
    """Average probabilities across valid observations; skip missing hands."""
    valid = [np.asarray(f, dtype=np.float32) for f in features
             if f is not None and np.shape(f) == (N_FEATURES,)
             and np.isfinite(f).all() and np.any(f)]
    if not valid:
        return None
    x = np.stack(valid)
    if hasattr(model, "feature_names_in_"):
        import pandas as pd
        x = pd.DataFrame(x, columns=model.feature_names_in_)
    return np.asarray(model.predict_proba(x)).mean(axis=0)

def load_dynamic_bundle(directory, keras):
    """Return a validated optional V2 bundle. No fallback to an incompatible model."""
    import json
    from .dynamic_letter_v2 import NumpyGRU
    portable = directory / "dynamic_letters_gru_robust_v2.npz"
    if portable.is_file():
        model, labels, mean, std = NumpyGRU.load(portable)
        if len(labels) != len(SIGNS) or set(labels) != set(SIGNS):
            raise ValueError("Portable GRU etiketleri uyumsuz.")
        return model, labels, mean, std
    files = [directory / "dynamic_letters_gru_v2.keras",
             directory / "dynamic_letters_labels_v2.json",
             directory / "dynamic_letters_scaler_v2.npz"]
    if not all(f.is_file() for f in files):
        return None
    labels = json.loads(files[1].read_text(encoding="utf-8"))
    if len(labels) != len(TARGETS) or set(labels) != set(TARGETS):
        raise ValueError("Dinamik harf etiketleri uyumsuz.")
    with np.load(files[2], allow_pickle=False) as scaler:
        mean, std = scaler["mean"], scaler["std"]
    if mean.shape != (N_FEATURES,) or std.shape != (N_FEATURES,) or not np.isfinite(mean).all() or not np.isfinite(std).all() or np.any(std <= 0):
        raise ValueError("Dinamik harf scaler uyumsuz.")
    model = keras.models.load_model(files[0], compile=False)
    if tuple(model.input_shape[1:]) != (N_FRAMES, N_FEATURES) or model.output_shape[-1] != len(labels):
        raise ValueError("Dinamik harf model boyutu uyumsuz.")
    return model, labels, mean, std

def dynamic_probabilities(model, sequence, mean, std):
    """Use the exact preprocessing, scaler and mirror averaging used during validation."""
    from .dynamic_letter_v2 import NumpyGRU, portable_predict
    if isinstance(model, NumpyGRU):
        return portable_predict(model, mean, std, np.asarray(sequence)[None])[0]
    x = (normalize_sequence(sequence) - mean) / std
    return np.asarray(model(x[None], training=False))[0]
