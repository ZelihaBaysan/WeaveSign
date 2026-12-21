"""WeaveSign hareketli harf GRU araci. Kok klasorde calistirin.
python weavesign_harf_araci.py collect | train | test | check
Mevcut modelleri ve veri setlerini degistirmez.
"""
from pathlib import Path
import argparse
import os
import sys
import json
import time
import numpy as np

BACKEND = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(BACKEND))
from src.letter_pipeline import (
    SIGNS, OTHER, TARGETS, N_FRAMES, N_FEATURES, MIN_HAND_FRAMES,
    THRESHOLD, N_SAMPLES, canonical, predict_label, normalize_sequence,
    normalize_batch, extract_frame, load_dynamic_bundle, dynamic_probabilities
)

ROOT = Path(os.environ.get("WEAVESIGN_TRAINING_ROOT", str(BACKEND))).resolve()
OLD_DATA = ROOT / 'outputs' / 'dynamic_turkish_letters.npz'
NEW_DATA = ROOT / 'outputs' / 'dynamic_turkish_letters_v2_fresh.npz'
MODELS = Path(os.environ.get('WEAVESIGN_MODEL_DIR', str(ROOT / 'models'))).resolve()
OLD_MODEL = (ROOT / 'models') / 'dynamic_letters_gru.keras'
OLD_LABELS = (ROOT / 'models') / 'dynamic_letters_labels.json'
OLD_SCALER = (ROOT / 'models') / 'dynamic_letters_scaler.npz'
MODEL = MODELS / 'dynamic_letters_gru_v2.keras'
LABELS = MODELS / 'dynamic_letters_labels_v2.json'
SCALER = MODELS / 'dynamic_letters_scaler_v2.npz'
REPORT = ROOT / 'outputs' / 'dynamic_letters_report_v2.json'
HAND_MODEL = (ROOT / 'models') / 'hand_landmarker.task'
DISPLAY = {'Ğ_v1': 'G-breve 1 (acik)', 'Ğ_v2': 'G-breve 2 (kapali)', 'İ': 'I-dot', 'Ö': 'O-umlaut', 'Ş': 'S-cedilla', 'Ü': 'U-umlaut', OTHER: 'OTHER / ILGISIZ'}


def read_data(path):
    with np.load(path, allow_pickle=False) as data:
        X = np.asarray(data['X'], dtype=np.float32)
        y = np.asarray(data['y']).astype(str)
    if X.shape != (len(y), N_FRAMES, N_FEATURES) or not np.isfinite(X).all():
        raise ValueError(f'Gecersiz veri: {path}, X={X.shape}, y={y.shape}')
    return X, y


def save_data(sequences, labels):
    NEW_DATA.parent.mkdir(parents=True, exist_ok=True)
    temp = NEW_DATA.with_name(NEW_DATA.stem + '.tmp.npz')
    np.savez_compressed(temp, X=np.asarray(sequences, dtype=np.float32), y=np.asarray(labels))
    temp.replace(NEW_DATA)


def say(cv2, frame, title, subtitle=''):
    cv2.putText(frame, title, (16, 32), cv2.FONT_HERSHEY_SIMPLEX, .72, (255, 255, 255), 2)
    if subtitle:
        cv2.putText(frame, subtitle, (16, 64), cv2.FONT_HERSHEY_SIMPLEX, .55, (255, 255, 255), 1)


def capture_clip(cv2, mp, camera, options, timestamp, window):
    for n in [3, 2, 1]:
        deadline = time.monotonic() + .7
        while time.monotonic() < deadline:
            ok, frame = camera.read()
            if not ok:
                return None, timestamp, False
            say(cv2, frame, f'HAZIRLAN: {n}', 'Hareketi kayit baslayinca yap.')
            cv2.imshow(window, frame)
            if cv2.waitKey(1) & 255 == ord('q'):
                return None, timestamp, True
    images = []
    interval = 2.0 / (N_FRAMES - 1)
    next_sample = time.monotonic()
    deadline = next_sample + 5.0
    while len(images) < N_FRAMES and time.monotonic() < deadline:
        ok, frame = camera.read()
        if not ok:
            return None, timestamp, False
        now = time.monotonic()
        if now >= next_sample:
            images.append(frame.copy())
            next_sample = now + interval
        say(cv2, frame, f'KAYIT: {len(images)}/30')
        cv2.imshow(window, frame)
        if cv2.waitKey(1) & 255 == ord('q'):
            return None, timestamp, True
    if len(images) != N_FRAMES:
        print('30 kare zamaninda toplanamadi. Tekrar dene.')
        return None, timestamp, False
    frames = []
    detected = 0
    # The same 2-second capture window and synthetic timestamp cadence as Unity.
    # Restart the detector for every clip so earlier gestures cannot carry over.
    with mp.tasks.vision.HandLandmarker.create_from_options(options) as clip_detector:
        for i, frame in enumerate(images):
            ok, encoded = cv2.imencode('.jpg', frame, [cv2.IMWRITE_JPEG_QUALITY, 75])
            if ok:
                frame = cv2.imdecode(encoded, cv2.IMREAD_COLOR)
            rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
            image = mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb)
            result = clip_detector.detect_for_video(image, i * 69)
            feature = extract_frame(result)
            frames.append(feature)
            detected += int(np.any(feature))
    print(f'El algilanan kare: {detected}/30')
    if detected < MIN_HAND_FRAMES:
        print('Yeterli el algilanmadi. Kayit sayilmadi; tekrar dene.')
        return None, timestamp, False
    return np.asarray(frames, dtype=np.float32), timestamp, False


def camera_loop(mode, sample_count=N_SAMPLES):
    import cv2
    import mediapipe as mp
    if not HAND_MODEL.exists():
        raise FileNotFoundError(HAND_MODEL)
    window = 'WeaveSign Harf GRU V2'
    timestamp = -1
    sequences, labels = [], []
    if mode == 'collect' and NEW_DATA.exists():
        X, y = read_data(NEW_DATA)
        sequences, labels = list(X), list(y)
        print('Daha once kaydedilen yeni veriler bulundu; devam ediliyor.')
    if mode == 'test':
        # The default live test uses the installed trained portable GRU.
        # If the optional fresh-data Keras model was just trained, test it explicitly.
        if all(p.exists() for p in (MODEL, LABELS, SCALER)):
            import tensorflow as tf
            model = tf.keras.models.load_model(MODEL)
            classes = json.loads(LABELS.read_text(encoding='utf-8'))
            with np.load(SCALER) as s:
                mean, std = s['mean'], s['std']
        else:
            bundle = load_dynamic_bundle(MODELS, None)
            if bundle is None:
                raise FileNotFoundError("Egitilmis harf GRU modeli bulunamadi.")
            model, classes, mean, std = bundle
    options = mp.tasks.vision.HandLandmarkerOptions(
        base_options=mp.tasks.BaseOptions(model_asset_path=str(HAND_MODEL)),
        running_mode=mp.tasks.vision.RunningMode.VIDEO,
        num_hands=2, min_hand_detection_confidence=.5,
        min_hand_presence_confidence=.5, min_tracking_confidence=.5)
    camera = cv2.VideoCapture(0)
    camera.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
    camera.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
    camera.set(cv2.CAP_PROP_FPS, 30)
    if not camera.isOpened():
        camera.release()
        raise RuntimeError('Kamera acilamadi. Unity Play modunu kapat.')
    current = None
    preview = 'SPACE: Test | Q: Cikis'
    try:
        while True:
            if mode == 'collect':
                target = next((lab for lab in TARGETS if labels.count(lab) < sample_count), None)
                if target is None:
                    print(f'Tamamlandi: {len(labels)} sekans, {NEW_DATA}')
                    break
                if current != target:
                    current = target
                    print(f'\nYapilacak isaret: {target}')
                    if target == OTHER:
                        print('DIGER: farkli ilgisiz el isaretleri / notr el duruslari yap. Bu 6 gosterimi yapma.')
                    else:
                        print('Her kayitta hareketi normal sekilde tamamla; mesafeyi ve konumu biraz degistir.')
                preview = f'{DISPLAY.get(target, target)}: {labels.count(target)}/{sample_count}'
            ok, frame = camera.read()
            if not ok:
                print('Kamera okunamadi.'); break
            say(cv2, frame, preview, 'SPACE / S: Basla   Q: Cikis')
            cv2.imshow(window, frame)
            key = cv2.waitKey(1) & 255
            if key == ord('q'):
                break
            if key not in (32, ord('s')):
                continue
            clip, timestamp, abort = capture_clip(cv2, mp, camera, options, timestamp, window)
            if abort:
                break
            if clip is None:
                continue
            if mode == 'collect':
                sequences.append(clip); labels.append(target)
                save_data(sequences, labels)
                print(f'{target}: {labels.count(target)}/{sample_count} kaydedildi.')
            else:
                probs = dynamic_probabilities(model, clip, mean, std)
                lab, conf, scores = predict_label(probs, classes, THRESHOLD)
                top = max(scores, key=scores.get)
                show = DISPLAY.get(top, 'G-breve' if top == 'Ğ' else top)
                preview = f'{"RED" if lab == "RED" else show} / %{conf * 100:.1f}'
                print(f'\nTAHMIN: {lab} | En yuksek: {top} | Skor: %{conf * 100:.2f}')
                print('Tum skorlar:', ' | '.join(f'{k}: %{v*100:.2f}' for k, v in scores.items()))
    finally:
        camera.release()
        cv2.destroyAllWindows()
        if mode == 'collect':
            print('Yeni kayitlar korunuyor:', NEW_DATA)


def split_ordered(X, y, labels, val_count, test_count):
    train, val, test = [], [], []
    for label in labels:
        ix = np.flatnonzero(y == label)
        if len(ix) <= val_count + test_count:
            raise ValueError(f'{label}: yetersiz ornek ({len(ix)})')
        end = len(ix) - test_count
        train.extend(ix[:end - val_count])
        val.extend(ix[end - val_count:end])
        if test_count:
            test.extend(ix[end:])
    return tuple((X[np.asarray(ix, dtype=int)], y[np.asarray(ix, dtype=int)]) for ix in (train, val, test))


def train():
    import tensorflow as tf
    from sklearn.metrics import accuracy_score, classification_report
    from sklearn.utils.class_weight import compute_class_weight
    tf.keras.utils.set_random_seed(42)
    Xold, yold = read_data(OLD_DATA)
    Xfresh, yfresh = read_data(NEW_DATA)
    print('Eski:', Xold.shape, dict(zip(*np.unique(yold, return_counts=True))))
    print('Yeni:', Xfresh.shape, dict(zip(*np.unique(yfresh, return_counts=True))))
    if set(yold) != set(SIGNS) or set(yfresh) != set(TARGETS):
        raise ValueError('Tum 6 harf gosterimi ve DIGER icin yeni kayit gerekli.')
    if min(np.count_nonzero(yfresh == label) for label in TARGETS) < N_SAMPLES:
        raise ValueError('Once collect ile her sinifa 15 kayit tamamla.')
    (xo, yo), (vo, vy), _ = split_ordered(Xold, yold, SIGNS, 10, 0)
    (xn, yn), (vn, vyn), (xt, yt) = split_ordered(Xfresh, yfresh, TARGETS, 2, 5)
    Xtrain = normalize_batch(np.concatenate([xo, xn]))
    Xval = normalize_batch(np.concatenate([vo, vn]))
    Xtest = normalize_batch(xt)
    ytrain = np.concatenate([yo, yn]); yval = np.concatenate([vy, vyn])
    classes = sorted(TARGETS)
    index = {lab: i for i, lab in enumerate(classes)}
    ytr = np.asarray([index[v] for v in ytrain]); yva = np.asarray([index[v] for v in yval])
    mean = Xtrain.mean(axis=(0, 1)); std = Xtrain.std(axis=(0, 1))
    std = np.where(std < 1e-3, 1.0, std).astype(np.float32)
    Xtrain = (Xtrain - mean) / std; Xval = (Xval - mean) / std; Xtest = (Xtest - mean) / std
    print('Egitim/dogrulama/test:', len(ytr), len(yva), len(yt))
    # Keep test clips completely separate. Validation also separated by recording order.
    model = tf.keras.Sequential([
        tf.keras.Input(shape=(30, 126)), tf.keras.layers.GRU(48), tf.keras.layers.Dropout(.25),
        tf.keras.layers.Dense(32, activation='relu'), tf.keras.layers.Dropout(.25),
        tf.keras.layers.Dense(len(classes), activation='softmax')])
    model.compile(optimizer='adam', loss='sparse_categorical_crossentropy', metrics=['accuracy'])
    weights = compute_class_weight('balanced', classes=np.arange(len(classes)), y=ytr)
    class_weight = {i: float(min(w, 3.0)) for i, w in enumerate(weights)}
    model.fit(Xtrain, ytr, validation_data=(Xval, yva), epochs=60, batch_size=16,
              callbacks=[tf.keras.callbacks.EarlyStopping(monitor='val_loss', patience=10, restore_best_weights=True)],
              class_weight=class_weight, verbose=2)
    probs = model.predict(Xtest, verbose=0)
    expected = [canonical(x) for x in yt]
    predicted = [predict_label(p, classes)[0] for p in probs]
    evaluated = [OTHER if (pred := predict_label(p, classes, THRESHOLD)[0]) == 'RED' and t == OTHER else pred for p, t in zip(probs, expected)]
    print('\nV2 - Yeni, ayrilmis test kayitlari (35 ornek):')
    print(classification_report(expected, predicted, zero_division=0))
    print(f'Ham sinif dogrulugu: %{accuracy_score(expected, predicted)*100:.2f}')
    print(f'Red esigi {THRESHOLD:.2f} ile (DIGER reddedilmeli): %{accuracy_score(expected, evaluated)*100:.2f}')
    known = np.asarray([x != OTHER for x in yt])
    report = {'split': 'recording order; fresh last 5 per class held out; same session possible',
              'train': len(ytr), 'validation': len(yva), 'test': len(yt),
              'v2_test_accuracy': float(accuracy_score(expected, predicted)),
              'v2_known_only_accuracy': float(accuracy_score(np.asarray(expected)[known], np.asarray(predicted)[known])),
              'v2_threshold_accuracy': float(accuracy_score(expected, evaluated)), 'threshold': THRESHOLD,
              'other_rejected': int(sum(t == OTHER and predict_label(p, classes, THRESHOLD)[0] == 'RED' for p, t in zip(probs, expected)))}
    if all(p.exists() for p in [OLD_MODEL, OLD_LABELS, OLD_SCALER]):
        try:
            old_model = tf.keras.models.load_model(OLD_MODEL)
            old_classes = json.loads(OLD_LABELS.read_text(encoding='utf-8'))
            with np.load(OLD_SCALER) as s:
                old_inputs = (xt[known] - s['mean']) / s['std']
            old_probs = old_model.predict(old_inputs, verbose=0)
            old_pred = [predict_label(p, old_classes)[0] for p in old_probs]
            report['old_known_only_accuracy'] = float(accuracy_score(np.asarray(expected)[known], old_pred))
            print(f'Eski model / yeni ayni 30 harf kaydi: %{report["old_known_only_accuracy"]*100:.2f}')
            print(f'V2 model / yeni ayni 30 harf kaydi: %{report["v2_known_only_accuracy"]*100:.2f}')
        except Exception as error:
            print('Eski model karsilastirmasi yapilamadi:', error)
    MODELS.mkdir(parents=True, exist_ok=True)
    model.save(MODEL)
    LABELS.write_text(json.dumps(classes, ensure_ascii=False, indent=2), encoding='utf-8')
    np.savez(SCALER, mean=mean, std=std)
    REPORT.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    print('\nV2 KAYDEDILDI (ana proje/kelime modeli degismedi):', MODEL)
    print('Rapor:', REPORT)
    print('Not: Bu test ayni yeni kayit oturumundan ayrilmis orneklerdir; sonraki canli test gerekli.')


def self_check():
    rng = np.random.default_rng(42)
    a = rng.normal(.4, .05, (30, 2, 21, 3)).astype(np.float32)
    a[:, 1] = 0
    a[:, 0, 9, :2] += .1
    b = a.copy(); b[:, 0, :, :2] = b[:, 0, :, :2] * 1.5 + .2; b[:, 0, :, 2] *= 1.5
    n1 = normalize_sequence(a.reshape(30, 126)); n2 = normalize_sequence(b.reshape(30, 126))
    assert n1.shape == (30, 126) and np.isfinite(n1).all()
    assert np.all(n1[:, 63:] == 0)
    assert np.allclose(n1, n2, atol=2e-5)
    assert not normalize_sequence(np.zeros((30, 126))).any()
    assert predict_label([.25, .3, .45], ['Ğ_v1', 'Ğ_v2', 'İ'])[0] == 'Ğ'
    assert predict_label([.55, .45], ['İ', 'Ü'], THRESHOLD)[0] == 'RED'
    assert predict_label([.9, .1], [OTHER, 'İ'], THRESHOLD)[0] == 'RED'
    X = np.zeros((30, 30, 126)); y = np.array(['x']*15 + ['y']*15)
    parts = split_ordered(X, y, ['x', 'y'], 2, 5)
    assert [len(p[1]) for p in parts] == [16, 4, 10]
    print('Kontrol basarili: normalizasyon, eksik eller, etiket birlestirme, red ve veri ayirma.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description='WeaveSign hareketli harf GRU V2 araci')
    parser.add_argument('mode', choices=['collect', 'train', 'test', 'check'])
    args = parser.parse_args()
    if args.mode == 'check':
        self_check()
    elif args.mode == 'train':
        train()
    else:
        camera_loop(args.mode)
