# Harf tanıma V2

- Kelime GRU, kelime etiketleri, scaler ve kelime özellik çıkarma yolu korunmuştur.
- Statik 24 harf: 3 kamera karesi, olasılık ortalaması; yeni taşınabilir Random Forest el yönü/ayna ve küçük açı değişimlerine yönelik artırılmış eğitim, eklem mesafeleri ve kamera örneği ağırlıkları kullanır. Model yoksa eski RF çalışır.
- Ğ, İ, Ö, Ş, Ü: 30 kare, ayrı 48 birimli gerçek GRU (güncelleme ve sıfırlama kapıları; NumPy ile eğitim/çıkarım). Ğ_v1 ve Ğ_v2 olasılıkları toplanır. Öğrenilen model, ön işleme ve scaler tek NPZ dosyasındadır. Eski 30 kelimelik TensorFlow GRU ayrı kalır.
- Hedef harf yalnızca model ailesini seçer, tahmini veya güveni artırmaz. Harf öğrenmede statik %55, dinamik %70 kabul eşiği kullanılır; diğer oyun kuralları değiştirilmez.
- Dinamik harf verisinde yalnızca bilinen işaretler vardır; gerçek ilgisiz el hareketlerinin ayrı sınıfı bulunmadığından düşük güven ve iki-el görünürlüğü kontrolü yapılır. Bu kontroller ilgisiz hareketleri güvenilir biçimde reddedeceği anlamına gelmez.
- Ham eğitim verisini veya izinsiz yeni model dosyalarını depoya eklemeyin. Bu V2 ağırlıkları yayın izniyle PythonBackend/models altında bulunur.

## Windows çalıştırma

1. Unity Play modunu durdurun ve daha önce çalışan Uvicorn terminalinde Ctrl+C basın.
2. PythonBackend/models klasöründeki V2 dosyalarını kontrol edin: alphabet_rf_v2.npz ve dynamic_letters_gru_robust_v2.npz.
3. WeaveSign_Harf_Sunucu.bat dosyasını açın. Sunucu /health cevabında staticLetterModel: RF V2 ve dynamicLetterReady: true görünmeli.
4. Unity Play ile 29 harfi, ardından örnek 30 kelime sınıfını test edin. Her doğru görünen yüzde genel model doğruluğu değil, tek tahminin güven skorudur.

## Yeniden eğitim (geliştirici)

PythonBackend klasöründen mevcut verilerle:

- python tools/train_static_v2.py /path/alphabet_landmarks_with_cedilla.csv /path/output
- python tools/train_dynamic_portable_v2.py /path/dynamic_turkish_letters.npz /path/output
- python tools/train_dynamic_robust_v2.py /path/dynamic_turkish_letters.npz /path/output
- python -m unittest discover -s tests -p "test_letter_pipeline.py"

Model değerlendirme: sıralı eğitim/doğrulama/test ayrımı; kayıt veya kişi kimlikleri olmadığından aynı oturumdan yakın örnek olabilir. Simüle edilmiş değişimler gerçek yeni kamera kaydı yerine geçmez. Yeni bağımsız kayıt ve özellikle ilgisiz el hareketi verisi eklenmeli. harf_modeli.bat aracı yeni kayıt ve gelecekte ayrı Keras deneyi için kullanılabilir. Taşınabilir GRU mevcutsa sunucu varsayılan olarak onu kullanır.
