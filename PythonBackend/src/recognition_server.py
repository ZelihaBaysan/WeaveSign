from pathlib import Path
import base64
import json
from time import perf_counter

import cv2
import joblib
import mediapipe as mp
import numpy as np
import tensorflow as tf

from fastapi import FastAPI
from pydantic import BaseModel

from .letter_pipeline import (
    is_dynamic_letter, extract_frame, normalize_sequence, predict_label,
    static_probabilities, load_dynamic_bundle, dynamic_probabilities, MIN_HAND_FRAMES, THRESHOLD
)


# =========================================================
# PATHS
# =========================================================

PROJECT_ROOT = Path(__file__).resolve().parent.parent

LETTER_MODEL_PATH = (
    PROJECT_ROOT
    / "models"
    / "alphabet_random_forest_with_cedilla.pkl"
)

WORD_GRU_MODEL_PATH = (
    PROJECT_ROOT
    / "models"
    / "dynamic_words_gru.keras"
)

WORD_LABEL_PATH = (
    PROJECT_ROOT
    / "models"
    / "dynamic_words_labels.json"
)

WORD_SCALER_PATH = (
    PROJECT_ROOT
    / "models"
    / "dynamic_words_scaler.npz"
)

HAND_MODEL_PATH = (
    PROJECT_ROOT
    / "models"
    / "hand_landmarker.task"
)


# =========================================================
# AYARLAR
# =========================================================

SEQUENCE_LENGTH = 30
FEATURE_COUNT = 126

# False yaparak eski IMAGE moduyla karsilastirabilirsiniz.
WORD_USE_VIDEO_MODE = True
# Unity su anda gercek kare zamanlarini gondermiyor.
# 30 FPS varsayimiyla artan zaman damgalari kullanilir.
WORD_FRAME_INTERVAL_MS = 33


# =========================================================
# HARF MODELİ
# =========================================================

# Candidate is a portable Random Forest trained on the user's 24 static classes.
# The old pickle remains a fallback and is never overwritten.
from .static_letter_v2 import PortableForest
static_model_path = PROJECT_ROOT / "models" / "alphabet_rf_v2.npz"
try:
    letter_model = PortableForest(static_model_path)
    static_letter_version = "RF V2"
except Exception as error:
    print("RF V2 kullanilamadi, eski harf modeline donuluyor:", error)
    letter_model = joblib.load(LETTER_MODEL_PATH)
    letter_model.n_jobs = 1
    static_letter_version = "RF V1"
print("Statik harf modeli:", static_letter_version)

# Optional candidate. Missing or incompatible files must not break the word model.
try:
    dynamic_letter_bundle = load_dynamic_bundle(PROJECT_ROOT / "models", tf.keras)
except Exception as error:
    print("Dinamik harf GRU yuklenemedi:", error)
    dynamic_letter_bundle = None

print("Dinamik harf GRU V2 hazir:", dynamic_letter_bundle is not None)


# =========================================================
# GRU KELİME MODELİ
# =========================================================

word_model = tf.keras.models.load_model(
    WORD_GRU_MODEL_PATH
)

with open(
    WORD_LABEL_PATH,
    "r",
    encoding="utf-8"
) as file:
    word_class_names = json.load(file)

word_scaler = np.load(
    WORD_SCALER_PATH
)

word_mean = np.squeeze(
    word_scaler["mean"]
)

word_std = np.squeeze(
    word_scaler["std"]
)


print(
    "GRU kelime siniflari:",
    word_class_names
)


# =========================================================
# MEDIAPIPE
# =========================================================

BaseOptions = mp.tasks.BaseOptions

HandLandmarker = (
    mp.tasks.vision.HandLandmarker
)

HandLandmarkerOptions = (
    mp.tasks.vision.HandLandmarkerOptions
)

RunningMode = (
    mp.tasks.vision.RunningMode
)


hand_options = HandLandmarkerOptions(
    base_options=BaseOptions(
        model_asset_path=str(
            HAND_MODEL_PATH
        )
    ),
    running_mode=RunningMode.IMAGE,
    num_hands=2,
    min_hand_detection_confidence=0.3,
    min_hand_presence_confidence=0.3,
    min_tracking_confidence=0.3
)


hand_detector = (
    HandLandmarker.create_from_options(
        hand_options
    )
)


# Kelime dizileri icin ayri bir detector. Her istekte yeni takip
# oturumu acilir, boylece onceki kelimenin takibi tasinmaz.
word_hand_options = HandLandmarkerOptions(
    base_options=BaseOptions(model_asset_path=str(HAND_MODEL_PATH)),
    running_mode=RunningMode.VIDEO,
    num_hands=2,
    min_hand_detection_confidence=0.3,
    min_hand_presence_confidence=0.3,
    min_tracking_confidence=0.3
)


# Match the original dynamic-letter data collector. Separate from word options.
dynamic_letter_options = HandLandmarkerOptions(
    base_options=BaseOptions(model_asset_path=str(HAND_MODEL_PATH)),
    running_mode=RunningMode.VIDEO,
    num_hands=2,
    min_hand_detection_confidence=0.5,
    min_hand_presence_confidence=0.5,
    min_tracking_confidence=0.5
)


# =========================================================
# NORMALİZASYON
# =========================================================

def normalize_hand(landmarks):

    points = np.array(
        [
            [lm.x, lm.y, lm.z]
            for lm in landmarks
        ],
        dtype=np.float32
    )

    wrist = points[0].copy()

    points = points - wrist

    scale = np.linalg.norm(
        points[9]
    )

    if scale < 1e-6:
        scale = 1.0

    points = points / scale

    return points.flatten()


def extract_features_from_result(
    result
):

    left_hand = np.zeros(
        63,
        dtype=np.float32
    )

    right_hand = np.zeros(
        63,
        dtype=np.float32
    )

    if not result.hand_landmarks:

        return np.concatenate(
            [
                left_hand,
                right_hand
            ]
        )

    for i, landmarks in enumerate(
        result.hand_landmarks
    ):

        features = normalize_hand(
            landmarks
        )

        hand_name = None

        if (
            result.handedness
            and i < len(result.handedness)
            and len(result.handedness[i]) > 0
        ):

            hand_name = (
                result.handedness[i][0]
                .category_name
            )

        if hand_name == "Left":

            left_hand = features

        elif hand_name == "Right":

            right_hand = features

    return np.concatenate(
        [
            left_hand,
            right_hand
        ]
    )


# =========================================================
# BASE64 -> FEATURE
# =========================================================

def features_from_base64(
    image_base64: str,
    video_detector=None,
    timestamp_ms: int = 0,
    raw_coordinates: bool = False
):

    try:

        if "," in image_base64:

            image_base64 = (
                image_base64.split(
                    ",",
                    1
                )[1]
            )

        image_bytes = base64.b64decode(
            image_base64
        )

        image_array = np.frombuffer(
            image_bytes,
            dtype=np.uint8
        )

        frame = cv2.imdecode(
            image_array,
            cv2.IMREAD_COLOR
        )

        if frame is None:

            return None, False

        rgb = cv2.cvtColor(
            frame,
            cv2.COLOR_BGR2RGB
        )

        mp_image = mp.Image(
            image_format=mp.ImageFormat.SRGB,
            data=rgb
        )

        if video_detector is None:
            result = hand_detector.detect(mp_image)
        else:
            result = video_detector.detect_for_video(
                mp_image, timestamp_ms
            )

        features = (
            extract_frame(result) if raw_coordinates else extract_features_from_result(result)
        )

        hand_detected = bool(
            result.hand_landmarks
        )

        return (
            features,
            hand_detected
        )

    except Exception as error:

        print(
            "Goruntu isleme hatasi:",
            error
        )

        return None, False


# =========================================================
# FASTAPI
# =========================================================

app = FastAPI()


class RecognitionRequest(BaseModel):

    modelType: str

    expectedLabel: str | None = None

    # Harf için
    imageBase64: str | None = None

    # Kelime için 30 kare
    framesBase64: list[str] | None = None


class RecognitionResult(BaseModel):

    predictedLabel: str

    confidence: float


# =========================================================
# HEALTH
# =========================================================

@app.get("/health")
def health():

    return {
        "status": "ok",
        "dynamicLetterReady": dynamic_letter_bundle is not None,
        "staticLetterModel": static_letter_version,
        "staticLetterClasses": [str(c) for c in letter_model.classes_],
        "wordClasses": len(
            word_class_names
        )
    }


# =========================================================
# RECOGNIZE
# =========================================================

@app.post(
    "/recognize",
    response_model=RecognitionResult
)
def recognize(
    request: RecognitionRequest
):

    print(
        "Istek geldi:",
        request.modelType,
        "| Beklenen:",
        request.expectedLabel
    )


    # =====================================================
    # HARF
    # =====================================================

    if request.modelType.lower() == "letter":
        failed = RecognitionResult(predictedLabel="", confidence=0.0)
        # The selected exercise determines which model to use, not the prediction.
        if is_dynamic_letter(request.expectedLabel):
            if dynamic_letter_bundle is None:
                print("Dinamik harf GRU V2 hazir degil.")
                return failed
            if not request.framesBase64 or len(request.framesBase64) != SEQUENCE_LENGTH:
                print("Dinamik harf icin 30 kare gerekli.")
                return failed
            sequence = []
            valid_count = 0
            try:
                with HandLandmarker.create_from_options(dynamic_letter_options) as detector:
                    for i, frame in enumerate(request.framesBase64):
                        features, detected = features_from_base64(
                            frame, video_detector=detector, timestamp_ms=i * 69,
                            raw_coordinates=True
                        )
                        if detected and features is not None and np.any(features):
                            valid_count += 1
                            sequence.append(features)
                        else:
                            # Missing frames remain zero exactly as in training.
                            sequence.append(np.zeros(FEATURE_COUNT, dtype=np.float32))
                if valid_count < MIN_HAND_FRAMES:
                    print(f"HARF GRU: Yetersiz el algisi {valid_count}/30")
                    return failed
                model, labels, mean, std = dynamic_letter_bundle
                # All six Turkish dynamic variants in the supplied data use both hands.
                # This is a conservative coverage check, not a trained negative classifier.
                present = np.any(np.abs(np.asarray(sequence).reshape(30, 2, 63)) > 1e-8, axis=2)
                both_count = int(np.sum(present.all(axis=1)))
                if both_count < 18:
                    print(f"HARF GRU: Iki el yeterince gorunmuyor {both_count}/30")
                    return failed
                probabilities = dynamic_probabilities(model, sequence, mean, std)
                label, confidence, scores = predict_label(probabilities, labels, THRESHOLD)
                print(f"HARF GRU | El: {valid_count}/30 | {label} %{confidence*100:.2f} | {scores}")
                if label == "RED":
                    return RecognitionResult(predictedLabel="", confidence=confidence)
                return RecognitionResult(predictedLabel=label, confidence=confidence)
            except Exception as error:
                print("Dinamik harf isleme hatasi:", error)
                return failed

        # Static signs: use up to three fresh frames; old one-frame clients still work.
        frames = (request.framesBase64 or [])[:3]
        if not frames and request.imageBase64:
            frames = [request.imageBase64]
        observations = []
        for frame in frames:
            features, detected = features_from_base64(frame)
            if detected and features is not None:
                observations.append(features)
        probabilities = static_probabilities(letter_model, observations)
        if probabilities is None:
            print("HARF RF: Gecerli el goruntusu yok.")
            return failed
        best = int(np.argmax(probabilities))
        label = str(letter_model.classes_[best])
        confidence = float(probabilities[best])
        print(f"HARF {static_letter_version} | El: {len(observations)}/{len(frames)} | {label} %{confidence*100:.2f}")
        return RecognitionResult(predictedLabel=label, confidence=confidence)


    # =====================================================
    # KELİME - GRU
    # =====================================================

    elif request.modelType.lower() == "word":

        if not request.framesBase64:

            print(
                "Kelime icin framesBase64 gelmedi."
            )

            return RecognitionResult(
                predictedLabel="",
                confidence=0.0
            )


        if (
            len(request.framesBase64)
            != SEQUENCE_LENGTH
        ):

            print(
                "GRU frame sayisi hatali:",
                len(request.framesBase64)
            )

            return RecognitionResult(
                predictedLabel="",
                confidence=0.0
            )


        word_start = perf_counter()
        sequence = []
        valid_hand_frames = 0
        mode_name = "VIDEO" if WORD_USE_VIDEO_MODE else "IMAGE"

        def collect_features(video_detector=None):
            features_list = []
            detected_count = 0
            carried_count = 0
            last_features = None

            for index, frame_base64 in enumerate(request.framesBase64):
                features, hand_detected = features_from_base64(
                    frame_base64,
                    video_detector=video_detector,
                    timestamp_ms=index * WORD_FRAME_INTERVAL_MS
                )

                # Egitim verisi toplama koduyla ayni eksik kare kurali.
                if hand_detected and features is not None:
                    last_features = features.copy()
                    detected_count += 1
                elif last_features is not None:
                    features = last_features.copy()
                    carried_count += 1
                else:
                    features = np.zeros(FEATURE_COUNT, dtype=np.float32)

                features_list.append(features)

            return features_list, detected_count, carried_count

        detector_init_ms = 0.0
        carried_frames = 0

        if WORD_USE_VIDEO_MODE:
            try:
                init_start = perf_counter()
                with HandLandmarker.create_from_options(word_hand_options) as video_detector:
                    detector_init_ms = (perf_counter() - init_start) * 1000
                    processing_start = perf_counter()
                    sequence, valid_hand_frames, carried_frames = collect_features(video_detector)
                    processing_ms = (perf_counter() - processing_start) * 1000
            except Exception as error:
                print("VIDEO modu hatasi, IMAGE deneniyor:", error)
                mode_name = "IMAGE (fallback)"
                processing_start = perf_counter()
                sequence, valid_hand_frames, carried_frames = collect_features()
                processing_ms = (perf_counter() - processing_start) * 1000
        else:
            processing_start = perf_counter()
            sequence, valid_hand_frames, carried_frames = collect_features()
            processing_ms = (perf_counter() - processing_start) * 1000

        feature_ms = (perf_counter() - word_start) * 1000
        print(
            f"KELIME | Mod: {mode_name} | El: {valid_hand_frames}/{SEQUENCE_LENGTH}"
            f" | Telafi: {carried_frames} | Feature: {feature_ms:.0f} ms"
        )
        print(
            f"Detector kurulum: {detector_init_ms:.0f} ms"
            f" | 30 kare isleme: {processing_ms:.0f} ms"
        )


        # =================================================
        # KONTROL
        # =================================================

        if (
            len(sequence)
            != SEQUENCE_LENGTH
        ):

            print(
                "GRU sequence uzunlugu hatali:",
                len(sequence)
            )

            return RecognitionResult(
                predictedLabel="",
                confidence=0.0
            )


        minimum_valid_frames = int(
            SEQUENCE_LENGTH * 0.40
        )


        if (
            valid_hand_frames
            < minimum_valid_frames
        ):

            print(
                "GRU icin yeterli el yok:",
                f"{valid_hand_frames}/"
                f"{SEQUENCE_LENGTH}"
            )

            return RecognitionResult(
                predictedLabel="",
                confidence=0.0
            )


        # =================================================
        # 30 x 126
        # =================================================

        sequence = np.array(
            sequence,
            dtype=np.float32
        )


        print(
            "GRU sequence hazir:",
            sequence.shape,
            "| El:",
            f"{valid_hand_frames}/"
            f"{SEQUENCE_LENGTH}"
        )


        # =================================================
        # SCALER
        # =================================================

        sequence = (
            sequence - word_mean
        ) / word_std


        # =================================================
        # 1 x 30 x 126
        # =================================================

        sequence = np.expand_dims(
            sequence,
            axis=0
        )


        # =================================================
        # GRU TAHMİN
        # =================================================

        prediction_start = perf_counter()
        prediction = word_model.predict(
            sequence,
            verbose=0
        )[0]
        prediction_ms = (perf_counter() - prediction_start) * 1000
        top_indices = np.argsort(prediction)[-3:][::-1]
        print("Ilk 3 tahmin:", " | ".join(
            f"{word_class_names[i]} %{prediction[i] * 100:.2f}"
            for i in top_indices
        ))
        print(
            f"GRU: {prediction_ms:.0f} ms | "
            f"Python toplam: {(perf_counter() - word_start) * 1000:.0f} ms"
        )


        predicted_index = int(
            np.argmax(
                prediction
            )
        )


        confidence = float(
            prediction[
                predicted_index
            ]
        )


        predicted_label = (
            word_class_names[
                predicted_index
            ]
        )


        print(
            "WORD GRU ->",
            predicted_label,
            f"%{confidence * 100:.2f}"
        )


        return RecognitionResult(
            predictedLabel=predicted_label,
            confidence=confidence
        )


    # =====================================================
    # GEÇERSİZ MODEL
    # =====================================================

    print(
        "Bilinmeyen model tipi:",
        request.modelType
    )


    return RecognitionResult(
        predictedLabel="",
        confidence=0.0
    )
