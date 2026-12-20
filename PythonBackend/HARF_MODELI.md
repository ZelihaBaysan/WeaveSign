# Harf tanıma geliştirme dalı

- Kelime GRU modeli ve kelime özellik çıkarma yolu korunur.
- 24 statik harf: mevcut Random Forest, üç yeni kamera karesinin olasılık ortalaması.
- Ğ, İ, Ö, Ş, Ü: 30 kare, ayrı dinamik GRU V2. Ğ_v1 ve Ğ_v2 olasılıkları toplanır.
- Hedef harf sadece model ailesini seçer; tahmin veya güven değerine eklenmez.
- Harf öğrenme ekranında statik kabul eşiği %55, dinamik eşik %70. Bu geçici ayar canlı testle tekrar belirlenmelidir; düello ve kelime eşikleri değiştirilmedi.
- Dinamik model dosyaları eksikse bu harfler reddedilir; rastgele RF tahmini yapılmaz.
- Yeni model eğitilmeden doğruluk artışı iddia edilemez.

## Windows

Unity Play modunu ve kamerayı kullanan uygulamaları kapatın.
`PythonBackend/tools/harf_modeli.bat` dosyasını açın.
1. Eski NPZ dosyasını değiştirmeden yeni veri toplayın. S/Space kaydı başlatır, Q çıkış; her kayıt saklanır. 6 gösterim ve DIGER için 15 örnek. DIGER için farklı ilgisiz duruşlar yapın. Mümkünse kayıtları farklı oturumlara, mesafelere ve kişilere dağıtın.
2. V2 eğitimini başlatın. Eski veriler + yeni eğitim örnekleri kullanılır; her yeni sınıfın son 5 örneği teste ayrılır. Rapor `WeaveSign-B/outputs/dynamic_letters_report_v2.json` altında oluşur. Aynı oturum örnekleri içerebileceği için bağımsız kişi testi yerine geçmez.
3. Yeni modelin kamera testini yapın (Space/S, Q).
4. Sunucuyu yeniden başlatın. `/health` içinde `dynamicLetterReady: true` görünmeli.
5. Unity'de 29 harfi ve örnek kelimeleri yeniden deneyin.

Araç `%USERPROFILE%/Desktop/WeaveSign-B` veri klasörünü ve mevcut .venv'yi kullanır. Model dosyalarını deney dalının PythonBackend/models klasörüne yazar; eski model dosyalarının üzerine yazmaz. Eğitim verisini GitHub'a yüklemez. Alternatif yollar için `WEAVESIGN_TRAINING_ROOT` ve `WEAVESIGN_MODEL_DIR` ortam değişkenlerini kullanın ve Python aracını doğrudan çalıştırın.

Gerekli bağımlılıklar: mevcut WeaveSign Python ortamı (TensorFlow, MediaPipe, OpenCV, NumPy, scikit-learn).
Teknik test: `python -m unittest discover -s PythonBackend/tests -p "test_letter_pipeline.py"`.
