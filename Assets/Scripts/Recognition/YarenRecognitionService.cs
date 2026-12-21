using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

public class YarenRecognitionService : RecognitionServiceBase
{
    [SerializeField]
    private string apiUrl =
        "http://127.0.0.1:8000/recognize";

    [SerializeField]
    private WebcamCapture webcamCapture;

    [Header("Countdown")]
    [SerializeField]
    private TMP_Text countdownText;


    // GRU kelime modeli için
    private const int WORD_SEQUENCE_LENGTH = 30;

    [Header("GRU - Kelime Kaydi")]
    [SerializeField, Range(1f, 3f)]
    private float wordCaptureDuration = 2f;

    // Dynamic letters use the same 2-second window as the new collector.
    private const int STATIC_LETTER_FRAMES = 3;

    public static bool IsDynamicLetter(string label)
    {
        switch (label)
        {
            case "Ğ":
            case "İ":
            case "Ö":
            case "Ş":
            case "Ü":
                return true;
            default:
                return false;
        }
    }


    [Serializable]
    private class ApiRequest
    {
        public string modelType;
        public string expectedLabel;

        // Harf modeli için
        public string imageBase64;

        // GRU kelime modeli için
        public string[] framesBase64;
    }


    [Serializable]
    private class ApiResponse
    {
        public string predictedLabel;
        public float confidence;
    }


    public override IEnumerator Recognize(
        RecognitionRequest request,
        Action<RecognitionResult> onResult
    )
    {
        // =================================================
        // KAMERA KONTROLÜ
        // =================================================

        if (webcamCapture == null)
        {
            Debug.LogError(
                "WebcamCapture baglanmamis."
            );

            onResult?.Invoke(
                new RecognitionResult("", 0f)
            );

            yield break;
        }


        webcamCapture.StartCamera();


        // Kamera hazır olana kadar bekle
        float timeout = 3f;
        float elapsed = 0f;

        while (
            !webcamCapture.IsCameraReady()
            && elapsed < timeout
        )
        {
            elapsed += Time.deltaTime;
            yield return null;
        }


        if (!webcamCapture.IsCameraReady())
        {
            Debug.LogError(
                "Kamera zamaninda hazir olmadi."
            );

            onResult?.Invoke(
                new RecognitionResult("", 0f)
            );

            yield break;
        }


        // =================================================
        // GERİ SAYIM
        // =================================================

        SetCountdownText("3");
        yield return new WaitForSeconds(1f);

        SetCountdownText("2");
        yield return new WaitForSeconds(1f);

        SetCountdownText("1");
        yield return new WaitForSeconds(1f);

        SetCountdownText("İŞARETİ YAP!");


        // =================================================
        // API REQUEST
        // =================================================

        ApiRequest apiRequest =
            new ApiRequest();

        apiRequest.modelType =
            request.modelType.ToString();

        apiRequest.expectedLabel =
            request.expectedLabel;


        // =================================================
        // KELİME / HAREKETLİ HARF -> 30 KARE
        // =================================================

        bool isWord = request.modelType == RecognitionModelType.Word;
        bool isDynamicLetter = !isWord && IsDynamicLetter(request.expectedLabel);
        if (isWord || isDynamicLetter)
        {
            Debug.Log(
                (isWord ? "GRU kelime modeli icin " : "GRU harf modeli icin ")
                + WORD_SEQUENCE_LENGTH
                + " kare toplanacak."
            );


            string[] frames =
                new string[
                    WORD_SEQUENCE_LENGTH
                ];


            int collectedFrames = 0;
            int attempts = 0;
            int identicalFrames = 0;

            float duration = isWord ? Mathf.Clamp(wordCaptureDuration, 1f, 3f) : 2f;
            float frameInterval = duration / (WORD_SEQUENCE_LENGTH - 1);
            float captureStart = Time.realtimeSinceStartup;
            float firstFrameTime = captureStart;
            float lastFrameTime = captureStart;
            float nextSampleTime = captureStart;
            float captureDeadline = captureStart + duration + (isWord ? 3f : 5f);
            string previousFrame = null;

            while (collectedFrames < WORD_SEQUENCE_LENGTH &&
                   Time.realtimeSinceStartup < captureDeadline)
            {
                float now = Time.realtimeSinceStartup;
                WebCamTexture camera = webcamCapture.GetTexture();

                // Sadece Unity'nin yeni kamera verisi aldigi kareyi kullan.
                if (now < nextSampleTime ||
                    !webcamCapture.IsCameraReady() ||
                    camera == null || !camera.didUpdateThisFrame)
                {
                    yield return null;
                    continue;
                }

                attempts++;
                string frameBase64 = webcamCapture.GetFrameBase64();

                if (!string.IsNullOrEmpty(frameBase64))
                {
                    if (previousFrame != null && frameBase64 == previousFrame)
                        identicalFrames++;

                    if (collectedFrames == 0)
                        firstFrameTime = now;

                    frames[collectedFrames] = frameBase64;
                    collectedFrames++;
                    previousFrame = frameBase64;
                    lastFrameTime = now;

                    // Geciken kareleri arka arkaya alarak telafi etme.
                    nextSampleTime = now + frameInterval;
                }

                // Ayni Unity karesinde ikinci kez kayit alma.
                if (collectedFrames < WORD_SEQUENCE_LENGTH)
                    yield return null;
            }

            Debug.Log(
                $"GRU KAYIT -> Hedef: {duration:F2} s" +
                $" | Gercek sure: {lastFrameTime - firstFrameTime:F2} s" +
                $" | Yeni kamera karesi: {collectedFrames}/{WORD_SEQUENCE_LENGTH}" +
                $" | Ayni ard arda Base64: {identicalFrames}" +
                $" | Deneme: {attempts}"
            );


            if (
                collectedFrames !=
                WORD_SEQUENCE_LENGTH
            )
            {
                SetCountdownText("");

                Debug.LogError(
                    "30 kare toplanamadi. "
                    + "Toplanan: "
                    + collectedFrames
                );

                onResult?.Invoke(
                    new RecognitionResult(
                        "",
                        0f
                    )
                );

                yield break;
            }


            apiRequest.framesBase64 =
                frames;

            apiRequest.imageBase64 =
                null;


            Debug.Log(
                "30 kare basariyla toplandi."
            );
        }


        // =================================================
        // STATİK HARF -> 3 KARE
        // =================================================

        else
        {
            // İşareti yapması için kısa süre
            yield return new WaitForSeconds(
                1.5f
            );


            // Sample distinct camera updates instead of trusting a single image.
            var frames = new System.Collections.Generic.List<string>();
            float deadline = Time.realtimeSinceStartup + 1f;
            while (frames.Count < STATIC_LETTER_FRAMES && Time.realtimeSinceStartup < deadline)
            {
                WebCamTexture camera = webcamCapture.GetTexture();
                if (webcamCapture.IsCameraReady() && camera != null && camera.didUpdateThisFrame)
                {
                    string frame = webcamCapture.GetFrameBase64();
                    if (!string.IsNullOrEmpty(frame))
                        frames.Add(frame);
                    if (frames.Count < STATIC_LETTER_FRAMES)
                        yield return new WaitForSecondsRealtime(0.08f);
                }
                else
                    yield return null;
            }

            if (frames.Count == 0)
            {
                SetCountdownText("");
                Debug.LogError("Kameradan goruntu alinamadi.");
                onResult?.Invoke(new RecognitionResult("", 0f));
                yield break;
            }

            apiRequest.imageBase64 = frames[0]; // backwards compatible
            apiRequest.framesBase64 = frames.ToArray();
        }


        // =================================================
        // API'YE GÖNDER
        // =================================================

        SetCountdownText(
            "TAHMİN EDİLİYOR..."
        );


        string json =
            JsonUtility.ToJson(
                apiRequest
            );


        byte[] bodyRaw =
            System.Text.Encoding.UTF8
                .GetBytes(json);


        using (
            UnityWebRequest webRequest =
                new UnityWebRequest(
                    apiUrl,
                    "POST"
                )
        )
        {
            webRequest.uploadHandler =
                new UploadHandlerRaw(
                    bodyRaw
                );

            webRequest.downloadHandler =
                new DownloadHandlerBuffer();


            webRequest.SetRequestHeader(
                "Content-Type",
                "application/json"
            );


            float apiStart = Time.realtimeSinceStartup;

            yield return
                webRequest.SendWebRequest();

            if (request.modelType == RecognitionModelType.Word)
            {
                Debug.Log(
                    $"GRU API -> Toplam: " +
                    $"{(Time.realtimeSinceStartup - apiStart) * 1000f:F0} ms"
                );
            }


            // =================================================
            // API HATA KONTROLÜ
            // =================================================

            if (
                webRequest.result !=
                UnityWebRequest.Result.Success
            )
            {
                SetCountdownText("");

                Debug.LogError(
                    "API hatasi: "
                    + webRequest.error
                );

                Debug.LogError(
                    "API cevabi: "
                    + webRequest
                        .downloadHandler
                        .text
                );

                onResult?.Invoke(
                    new RecognitionResult(
                        "",
                        0f
                    )
                );

                yield break;
            }


            // =================================================
            // API CEVABI
            // =================================================

            ApiResponse response =
                JsonUtility
                    .FromJson<ApiResponse>(
                        webRequest
                            .downloadHandler
                            .text
                    );


            if (response == null)
            {
                SetCountdownText("");

                Debug.LogError(
                    "API cevabi okunamadi."
                );

                onResult?.Invoke(
                    new RecognitionResult(
                        "",
                        0f
                    )
                );

                yield break;
            }


            RecognitionResult result =
                new RecognitionResult(
                    response.predictedLabel,
                    response.confidence
                );


            Debug.Log(
                "YAREN MODEL -> Model: "
                + request.modelType
                + " | Tahmin: "
                + result.predictedLabel
                + " | Skor: %"
                + Mathf.RoundToInt(
                    result.confidence
                    * 100f
                )
            );


            SetCountdownText("");


            onResult?.Invoke(
                result
            );
        }
    }


    private void SetCountdownText(
        string message
    )
    {
        if (countdownText != null)
        {
            countdownText.text =
                message;
        }

        Debug.Log(
            message
        );
    }
}
