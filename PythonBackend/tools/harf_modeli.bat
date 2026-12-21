@echo off
setlocal
chcp 65001 >nul
set "WEAVESIGN_TRAINING_ROOT=%USERPROFILE%\Desktop\WeaveSign-B"
set "WEAVESIGN_MODEL_DIR=%~dp0..\models"
set "PYTHON=%WEAVESIGN_TRAINING_ROOT%\.venv\Scripts\python.exe"
if not exist "%PYTHON%" (
    echo WeaveSign-B sanal ortami bulunamadi: "%PYTHON%"
    pause
    exit /b 1
)
if not exist "%WEAVESIGN_TRAINING_ROOT%\outputs\dynamic_turkish_letters.npz" (
    echo Eski egitim verisi bulunamadi.
    pause
    exit /b 1
)
:menu
echo.
echo 1. Yeni kamera verisi kaydet / yarim kalan kayda devam et
echo 2. GRU V2 egit ve ayri test raporu olustur
echo 3. GRU V2 kamera testi
echo 4. Teknik kontrol
echo 5. Cikis
choice /c 12345 /n /m "Secim: "
if errorlevel 5 exit /b
if errorlevel 4 goto check
if errorlevel 3 goto test
if errorlevel 2 goto train
if errorlevel 1 goto collect
:collect
"%PYTHON%" "%~dp0weavesign_harf_araci.py" collect
goto menu
:train
"%PYTHON%" "%~dp0weavesign_harf_araci.py" train
goto menu
:test
"%PYTHON%" "%~dp0weavesign_harf_araci.py" test
goto menu
:check
"%PYTHON%" "%~dp0weavesign_harf_araci.py" check
goto menu
